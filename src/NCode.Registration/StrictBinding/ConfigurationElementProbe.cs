// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Binds one element of a list, array, set or dictionary alone, as the configuration binder binds each element into
/// its collection, to find an element that the binder leaves out without raising the exception that binding it threw.
/// It binds a property's section alone the same way, to find a property whose value the binder can't create, creates
/// an object from its constructor's keys alone, to read what the object's properties hold, and binds the keys of a
/// value a dictionary holds onto a copy of that value, to raise the exception that the binder drops.
/// </summary>
// See ADR-1016 decision 5, ADR-1017 decision 3, ADR-1018 decisions 3 and 4, ADR-1020 decision 4, ADR-1021 decision 5
// and ADR-1022.
internal static class ConfigurationElementProbe
{
    /// <summary>
    /// Gets an element with an empty value and no child keys, which the binder creates with its constructor alone.
    /// </summary>
    private static EmptyConfigurationSection EmptyElement { get; } = new("0", "0", string.Empty);

    /// <summary>
    /// Creates an instance of a type as the binder creates it for a section, before it binds the section's other keys:
    /// from the child keys that name a parameter of the constructor it creates the type with, and no other key. With no
    /// such key, it creates the instance as it creates an element with an empty value and no child keys: with its
    /// constructor alone.
    /// </summary>
    /// <param name="section">The configuration section the binder creates the instance for.</param>
    /// <param name="type">
    /// The type to create; for a nullable value type, the underlying type, which the binder creates from child keys.
    /// </param>
    /// <returns>
    /// The instance; <see langword="null" /> when the binder creates none from those keys, such as for a key whose
    /// value it can't convert, a type it can't create from them, or a constructor that throws.
    /// </returns>
    // See ADR-1020 decision 4.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static object? Create(IConfigurationSection section, Type type)
    {
        var createdType = Nullable.GetUnderlyingType(type) ?? type;
        var members = ConfigurationMemberMap.Create(createdType, hasInstance: false);
        var keys = new List<IConfigurationSection>();
        foreach (var child in section.GetChildren())
        {
            if (members.TryGetValue(child.Key, out var member) && member.Property is null)
            {
                keys.Add(child);
            }
        }

        IConfigurationSection element =
            keys.Count == 0 ? EmptyElement : new ConstructorKeysSection(section, keys);
        var configuration = new SingleElementConfiguration(element);
        var listType = typeof(List<>).MakeGenericType(createdType);
        var bound = configuration.Get(listType);
        return bound is IList { Count: 1 } list ? list[0] : null;
    }

    /// <summary>
    /// Says whether the binder leaves an element out of its collection for a reason of its own, such as a type it
    /// can't create from configuration.
    /// </summary>
    /// <param name="element">The configuration section of the element, or of a property bound as one.</param>
    /// <param name="elementType">
    /// The collection's element type, a dictionary's value type, or the type of a property bound as an element.
    /// </param>
    /// <returns>
    /// <see langword="true" /> when the binder leaves the element out; <see langword="false" /> when it binds the
    /// element or the element is an empty collection, which holds nothing to leave out.
    /// </returns>
    /// <exception cref="TargetInvocationException">
    /// A setter, or a constructor with parameters, of the element threw, as the binder raises it for a property.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The element's parameterless constructor or a type converter threw, inside the exception the binder raises for
    /// a property.
    /// </exception>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static bool IsLeftOut(IConfigurationSection element, Type elementType)
    {
        var configuration = new SingleElementConfiguration(element);
        var listType = typeof(List<>).MakeGenericType(elementType);
        var bound = configuration.Get(listType);
        if (bound is ICollection { Count: 1 })
        {
            return false;
        }

        var hasChildKeys = element.GetChildren().Any();
        var isEmpty = !hasChildKeys && string.IsNullOrEmpty(element.Value);
        if (isEmpty && BoundTypeRules.TryGetElementType(elementType, out _))
        {
            // An empty collection holds nothing the operator wrote: the binder binds it as an empty collection or
            // leaves it out.
            return false;
        }

        if (hasChildKeys)
        {
            RaiseWithChildKeys(element, elementType);
        }
        else
        {
            RaiseWithoutChildKeys(configuration, listType);
        }

        // The binder refused to create the element. It raises an exception for every element it leaves out, so a
        // second bind that raises nothing comes only from code that behaves differently from one bind to the next;
        // the element is reported then too, so its key isn't dropped silently.
        return true;
    }

    /// <summary>
    /// Binds the child keys of a value that a dictionary already holds onto a copy of the value, which
    /// <see cref="HeldValueCopy.Create" /> creates, only to raise an exception that code the caller owns throws, such
    /// as a setter, which the binder drops inside its catch around each entry.
    /// </summary>
    /// <param name="entry">The configuration section of the dictionary's key, which has child keys.</param>
    /// <param name="value">The value the dictionary holds under the key.</param>
    /// <returns>
    /// <see langword="true" /> when the keys were bound onto a copy; <see langword="false" /> when no copy that shares
    /// no object a key binds under with the held value can be created, so the keys can't be checked.
    /// </returns>
    /// <exception cref="TargetInvocationException">
    /// A getter, a setter, or a constructor with parameters, threw.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A parameterless constructor or a type converter threw, inside the binder's own exception.
    /// </exception>
    // See ADR-1021 decision 5 and ADR-1022.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static bool TryRaiseForEntry(IConfigurationSection entry, object value)
    {
        var copy = HeldValueCopy.Create(entry, value);
        if (copy is null)
        {
            return false;
        }

        try
        {
            entry.Bind(copy);
        }
        // Any other exception, such as one that a setter, a constructor or a type converter threw, propagates.
        catch (InvalidOperationException exception) when (IsRefusal(exception))
        {
            // The binder refused to create an object nested in the copy, which holds only what its constructor's
            // keys set. The held value holds that object, or the finder would have listed its key, and the binder
            // binds onto it: no mismatch.
        }

        return true;
    }

    /// <summary>
    /// Binds an element with child keys alone as the binder binds a property, which raises the exception that
    /// binding it in its collection threw, and lets every exception but the binder's refusal to create the element
    /// propagate unchanged.
    /// </summary>
    /// <param name="element">The configuration section of the element, or of a property bound as one.</param>
    /// <param name="elementType">
    /// The collection's element type, a dictionary's value type, or the type of a property bound as an element.
    /// </param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private static void RaiseWithChildKeys(IConfigurationSection element, Type elementType)
    {
        try
        {
            // Bound only for the exception it raises; the element itself is dropped.
            _ = element.Get(elementType);
        }
        // Any other exception, such as one that a setter, a constructor or a type converter threw, propagates.
        catch (InvalidOperationException exception) when (IsRefusal(exception))
        {
            // The binder can't create the element's type, which makes the element a mismatch.
        }
    }

    /// <summary>
    /// Binds an element with no child keys into a list again, with
    /// <see cref="BinderOptions.ErrorOnUnknownConfiguration" /> set, so the binder raises the exception that
    /// creating the element threw inside an exception of its own; with no child key, the option judges no key. The
    /// exception that creating the element threw propagates, unless it is the binder's refusal to create the element.
    /// </summary>
    /// <param name="configuration">The configuration whose only child is the element.</param>
    /// <param name="listType">The list of the element type that the element binds into.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private static void RaiseWithoutChildKeys(
        SingleElementConfiguration configuration,
        Type listType
    )
    {
        try
        {
            // Bound only for the exception it raises; the list itself is dropped.
            _ = configuration.Get(listType, ReportErrors);
        }
        // The binder raises the exception that creating the element threw inside an exception of its own.
        catch (InvalidOperationException exception) when (exception.InnerException is { } raised)
        {
            if (!IsRefusal(raised))
            {
                // A setter, a constructor or a type converter threw: the exception propagates as for a property.
                ExceptionDispatchInfo.Throw(raised);
            }
        }
    }

    /// <summary>
    /// Sets the binder to raise the exception that binding an element throws instead of dropping the element.
    /// </summary>
    /// <param name="options">The binder's options.</param>
    private static void ReportErrors(BinderOptions options) =>
        options.ErrorOnUnknownConfiguration = true;

    /// <summary>
    /// Says whether the binder raised an exception because it can't create an element's type from configuration: it
    /// raises that refusal as an <see cref="InvalidOperationException" /> that holds no other exception, and an
    /// exception that a setter, a constructor or a type converter threw as it is or inside an exception of its own.
    /// </summary>
    /// <param name="exception">The exception the binder raised.</param>
    /// <returns><see langword="true" /> when the binder refused to create the element.</returns>
    private static bool IsRefusal(Exception exception) =>
        exception is InvalidOperationException { InnerException: null };
}
