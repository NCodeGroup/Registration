// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Creates the copy of a value a dictionary holds that the mismatch finder binds the value's keys onto, to raise an
/// exception the configuration binder drops: from its constructor's keys, as the binder creates an object, else with
/// its only public constructor from what the keys of the held value's properties give, or what they hold, and never
/// one that holds an object of the held value's under which a key binds.
/// </summary>
// See ADR-1022.
internal static class HeldValueCopy
{
    /// <summary>
    /// Creates a copy of a held value that holds none of its objects under which a key of the section binds.
    /// </summary>
    /// <param name="section">The configuration section of the dictionary's key.</param>
    /// <param name="held">The value the dictionary holds under the key.</param>
    /// <returns>The copy; <see langword="null" /> when the finder can create no such copy.</returns>
    /// <exception cref="TargetInvocationException">A getter of the held value or of the copy threw.</exception>
    // See ADR-1022 decisions 1 and 2.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static object? Create(IConfigurationSection section, object held)
    {
        var type = held.GetType();
        var copy = ConfigurationElementProbe.Create(section, type) ?? CreateFromHeld(section, held);
        if (copy is null || SharesKeyedObject(section, held, copy))
        {
            return null;
        }

        return copy;
    }

    /// <summary>
    /// Creates a copy with the held value's type's only public constructor, passing each parameter what
    /// <see cref="CreateArgument" /> creates from the key of the held value's property of the parameter's name.
    /// </summary>
    /// <param name="section">The configuration section of the dictionary's key.</param>
    /// <param name="held">The value the dictionary holds.</param>
    /// <returns>
    /// The copy; <see langword="null" /> when the type has no public constructor or several, a parameter has no
    /// property of its name whose type it takes, a getter the binder never reads throws, or the constructor throws.
    /// </returns>
    /// <exception cref="TargetInvocationException">A getter that the binder reads too threw.</exception>
    // See ADR-1022 decision 1.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private static object? CreateFromHeld(IConfigurationSection section, object held)
    {
        var type = held.GetType();
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        if (constructors.Length != 1)
        {
            // With no public constructor, or several, nothing tells which one made the held value.
            return null;
        }

        var constructor = constructors[0];
        var parameters = constructor.GetParameters();
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var arguments = new object?[parameters.Length];
        for (var index = 0; index < parameters.Length; index++)
        {
            var property = FindParameterProperty(properties, parameters[index]);
            if (property is null)
            {
                // The held value's properties don't say what the constructor took.
                return null;
            }

            var keyName = ConfigurationMemberMap.GetKey(property);
            var key = section.GetSection(keyName);
            try
            {
                arguments[index] = CreateArgument(key, property, held);
            }
            // The binder reads the getter of a property whose key has child keys, or that has a public setter, so
            // that getter's exception propagates.
            catch (TargetInvocationException)
                when (!key.GetChildren().Any() && property.SetMethod is not { IsPublic: true })
            {
                // The binder never reads this getter, so its exception is dropped, and no copy is made.
                return null;
            }
        }

        try
        {
            return constructor.Invoke(arguments);
        }
        // The constructor's own exception arrives inside this one; any other exception propagates.
        catch (TargetInvocationException)
        {
            // The constructor rejects what the held value's properties hold, so no copy is made.
            return null;
        }
    }

    // See ADR-1022 decision 1.
    /// <summary>
    /// Finds the property of the held value's type that a constructor parameter takes: the one whose name matches the
    /// parameter's, ignoring case, whatever key its <see cref="ConfigurationKeyNameAttribute" /> gives it, when the
    /// parameter's type takes the property's type.
    /// </summary>
    /// <param name="properties">The public instance properties of the held value's type.</param>
    /// <param name="parameter">The constructor's parameter.</param>
    /// <returns>The property; <see langword="null" /> when there is none.</returns>
    private static PropertyInfo? FindParameterProperty(
        PropertyInfo[] properties,
        ParameterInfo parameter
    )
    {
        var name = parameter.Name ?? string.Empty;
        var property = properties.FirstOrDefault(candidate =>
            candidate.GetMethod is { IsPublic: true }
            && candidate.GetIndexParameters().Length == 0
            && string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase)
        );
        if (property is null || !parameter.ParameterType.IsAssignableFrom(property.PropertyType))
        {
            return null;
        }

        return property;
    }

    /// <summary>
    /// Creates what a constructor parameter takes from the key of the held value's property that it takes, as the
    /// binder binds that key onto the property: for child keys, a copy of the object the property holds, made as the
    /// held value's is, so the keys bind onto an object of the copy's own; for a value, the value converted to the
    /// property's type; without the key, what the property holds.
    /// </summary>
    /// <param name="key">The configuration section of the property's key.</param>
    /// <param name="property">The held value's property that the parameter takes.</param>
    /// <param name="held">The value the dictionary holds.</param>
    /// <returns>
    /// What the parameter takes; for child keys, <see langword="null" /> when the property holds no object, which the
    /// binder creates on the copy as on the held value, and the object itself when it can't be copied, which
    /// <see cref="SharesKeyedObject" /> finds.
    /// </returns>
    /// <exception cref="TargetInvocationException">The property's getter threw.</exception>
    // See ADR-1022 decision 1.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private static object? CreateArgument(
        IConfigurationSection key,
        PropertyInfo property,
        object held
    )
    {
        if (key.GetChildren().Any())
        {
            var heldValue = property.GetValue(held);
            if (heldValue is null)
            {
                // The binder creates an object for the keys when it binds the copy, as it does on the held value.
                return null;
            }

            return Create(key, heldValue) ?? heldValue;
        }

        if (key.Value is not null)
        {
            // The binder sets the property to the converted value without reading its getter.
            return key.Get(property.PropertyType);
        }

        return property.GetValue(held);
    }

    /// <summary>
    /// Says whether a copy holds, in a property that a key with child keys names, the very object the held value's
    /// property holds, so binding the key onto the copy would change the held value; an array never counts, since the
    /// binder binds its keys onto a new array that it assigns.
    /// </summary>
    /// <param name="section">The configuration section of the dictionary's key.</param>
    /// <param name="held">The value the dictionary holds.</param>
    /// <param name="copy">The copy of the held value.</param>
    /// <returns><see langword="true" /> when the copy shares such an object with the held value.</returns>
    /// <exception cref="TargetInvocationException">A getter of the held value or of the copy threw.</exception>
    // See ADR-1022 decision 2.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static bool SharesKeyedObject(IConfigurationSection section, object held, object copy)
    {
        var type = held.GetType();
        var members = ConfigurationMemberMap.Create(type, hasInstance: true);
        foreach (var (key, member) in members)
        {
            var child = section.GetSection(key);
            if (!child.GetChildren().Any())
            {
                // A key without child keys binds through the copy's own setter.
                continue;
            }

            var heldValue = member.Property?.GetValue(held);
            if (heldValue is Array)
            {
                // The binder binds an array's keys onto a new array that it assigns, so the held one never changes.
                continue;
            }

            var copyValue = member.Property?.GetValue(copy);
            if (heldValue is not null && ReferenceEquals(heldValue, copyValue))
            {
                return true;
            }
        }

        return false;
    }
}
