// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Creates the copy of a value a dictionary holds that the mismatch finder binds the value's keys onto, to raise an
/// exception the configuration binder drops: from its constructor's keys, as the binder creates an object, else with
/// its only public constructor from what the held value's properties hold, and never one that holds an object of the
/// held value's under which a key binds.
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
        var copy = ConfigurationElementProbe.Create(section, type) ?? CreateFromHeld(held);
        if (copy is null || SharesKeyedObject(section, held, copy))
        {
            return null;
        }

        return copy;
    }

    /// <summary>
    /// Creates a copy with the held value's type's only public constructor, passing each parameter what the held
    /// value's property of the parameter's name holds.
    /// </summary>
    /// <param name="held">The value the dictionary holds.</param>
    /// <returns>
    /// The copy; <see langword="null" /> when the type has no public constructor or several, a parameter has no
    /// property of its name whose type it takes, or the constructor throws.
    /// </returns>
    /// <exception cref="TargetInvocationException">A getter of the held value threw.</exception>
    // See ADR-1022 decision 1.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static object? CreateFromHeld(object held)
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

            arguments[index] = property.GetValue(held);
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
    /// Says whether a copy holds, in a property that a key with child keys names, the very object the held value's
    /// property holds, so binding the key onto the copy would change the held value.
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
            var copyValue = member.Property?.GetValue(copy);
            if (heldValue is not null && ReferenceEquals(heldValue, copyValue))
            {
                return true;
            }
        }

        return false;
    }
}
