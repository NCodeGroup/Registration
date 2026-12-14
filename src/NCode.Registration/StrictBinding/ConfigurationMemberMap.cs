// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Maps the configuration keys that a type takes to the members they bind to, as the configuration binder keys them.
/// </summary>
internal static class ConfigurationMemberMap
{
    /// <summary>
    /// Maps each configuration key that the binder binds to a member of a type, ignoring the key's case.
    /// </summary>
    /// <param name="type">The type a configuration section binds to.</param>
    /// <param name="hasInstance">
    /// Whether the binder binds onto an instance that already exists, so it never calls a constructor.
    /// </param>
    /// <returns>The members by the configuration key that binds to each.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public static IReadOnlyDictionary<string, ConfigurationMember> Create(
        Type type,
        bool hasInstance
    )
    {
        ParameterInfo[] parameters = hasInstance ? [] : GetConstructorParameters(type);
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var capacity = parameters.Length + properties.Length;
        var members = new Dictionary<string, ConfigurationMember>(
            capacity,
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var parameter in parameters)
        {
            var name = parameter.Name ?? string.Empty;
            var parameterMember = new ConfigurationMember(
                name,
                parameter.ParameterType,
                HasSetter: true,
                Property: null
            );
            // A key two members share keeps the first one added, here and below, so a constructor parameter wins over
            // a property with the same key.
            members.TryAdd(name, parameterMember);
        }

        foreach (var property in properties)
        {
            if (
                property.GetMethod is not { IsPublic: true }
                || property.GetIndexParameters().Length != 0
            )
            {
                continue;
            }

            if (parameters.Any(parameter => parameter.Name == property.Name))
            {
                continue;
            }

            var hasSetter = property.SetMethod is { IsPublic: true };
            var key = GetKey(property);
            var propertyMember = new ConfigurationMember(
                property.Name,
                property.PropertyType,
                hasSetter,
                property
            );
            // A property whose key an earlier member has is left out.
            members.TryAdd(key, propertyMember);
        }

        return members;
    }

    /// <summary>
    /// Gets the parameters of the constructor that the binder creates a type with.
    /// </summary>
    /// <param name="type">The type a configuration section binds to.</param>
    /// <returns>The constructor's parameters, or none when the binder doesn't use a constructor.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static ParameterInfo[] GetConstructorParameters(Type type)
    {
        if (type.IsValueType || type.IsAbstract)
        {
            return [];
        }

        // The binder creates a type through its constructor only when its one public constructor takes parameters.
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        return constructors.Length == 1 ? constructors[0].GetParameters() : [];
    }

    /// <summary>
    /// Gets the configuration key that binds to a property.
    /// </summary>
    /// <param name="property">The property to key.</param>
    /// <returns>The key that <see cref="ConfigurationKeyNameAttribute" /> names, else the property's name.</returns>
    private static string GetKey(PropertyInfo property)
    {
        var attribute = property.GetCustomAttribute<ConfigurationKeyNameAttribute>();
        return attribute is null || string.IsNullOrWhiteSpace(attribute.Name)
            ? property.Name
            : attribute.Name;
    }
}
