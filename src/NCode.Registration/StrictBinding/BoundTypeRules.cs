// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers.Text;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Says how the configuration binder binds a type: from a value, as a collection, or by its members.
/// </summary>
internal static class BoundTypeRules
{
    /// <summary>
    /// Finds the type that the binder binds each child key of a collection to.
    /// </summary>
    /// <param name="type">The type a configuration section binds to.</param>
    /// <param name="elementType">
    /// The collection's element type, or a dictionary's value type; null when the type isn't bound as a collection.
    /// </param>
    /// <returns>Whether the binder binds the type as a collection.</returns>
    public static bool TryGetElementType(Type type, [NotNullWhen(true)] out Type? elementType)
    {
        if (type.IsArray)
        {
            elementType = type.GetElementType();
            return elementType is not null;
        }

        if (type.IsInterface && type.IsConstructedGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            if (definition == typeof(IReadOnlyDictionary<,>))
            {
                elementType = type.GenericTypeArguments[1];
                return true;
            }

            if (
                definition == typeof(IEnumerable<>)
                || definition == typeof(IReadOnlyCollection<>)
                || definition == typeof(IReadOnlyList<>)
                || definition == typeof(IReadOnlySet<>)
            )
            {
                elementType = type.GenericTypeArguments[0];
                return true;
            }
        }

        var dictionary = FindGenericInterface(type, typeof(IDictionary<,>));
        if (dictionary is not null)
        {
            elementType = dictionary.GenericTypeArguments[1];
            return true;
        }

        var collection = FindGenericInterface(type, typeof(ICollection<>));
        if (collection is not null)
        {
            elementType = collection.GenericTypeArguments[0];
            return true;
        }

        elementType = null;
        return false;
    }

    /// <summary>
    /// Gets whether the binder binds child keys into an instance that a property with no setter already holds: it adds
    /// to neither an array nor an instance it reaches through a read-only collection interface.
    /// </summary>
    /// <param name="type">The type of the property with no setter.</param>
    /// <returns>Whether the binder fills the instance the property holds.</returns>
    public static bool CanAddInPlace(Type type)
    {
        if (type.IsArray)
        {
            return false;
        }

        if (!type.IsInterface || !type.IsConstructedGenericType)
        {
            return true;
        }

        var definition = type.GetGenericTypeDefinition();
        return definition != typeof(IEnumerable<>)
            && definition != typeof(IReadOnlyCollection<>)
            && definition != typeof(IReadOnlyList<>)
            && definition != typeof(IReadOnlySet<>)
            && definition != typeof(IReadOnlyDictionary<,>);
    }

    /// <summary>
    /// Gets whether the binder binds the type from a configuration value rather than from child keys.
    /// </summary>
    /// <param name="type">The type a configuration section binds to.</param>
    /// <returns>Whether the binder converts a value to the type.</returns>
    public static bool IsBoundFromValue(Type type)
    {
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        if (underlyingType == typeof(object) || underlyingType == typeof(byte[]))
        {
            return true;
        }

        var converter = TypeDescriptor.GetConverter(underlyingType);
        return converter.CanConvertFrom(typeof(string));
    }

    /// <summary>
    /// Gets whether the binder converts the value to the type.
    /// </summary>
    /// <param name="type">The type a configuration value binds to.</param>
    /// <param name="value">The configuration value, which is never reported.</param>
    /// <returns>Whether the binder converts the value to the type.</returns>
    public static bool CanConvert(Type type, string value)
    {
        var underlyingType = Nullable.GetUnderlyingType(type);
        if (underlyingType is not null)
        {
            return value.Length == 0 || CanConvert(underlyingType, value);
        }

        if (type == typeof(object))
        {
            return true;
        }

        var converter = TypeDescriptor.GetConverter(type);
        if (!converter.CanConvertFrom(typeof(string)))
        {
            // byte[], which the binder decodes from base64
            return Base64.IsValid(value);
        }

        try
        {
            converter.ConvertFromInvariantString(value);
            return true;
        }
        // A type converter signals a value it can't convert with any exception, and the binder catches them all.
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Finds a constructed generic interface that a type is, or implements.
    /// </summary>
    /// <param name="type">The type to search.</param>
    /// <param name="definition">The generic type definition of the interface to find.</param>
    /// <returns>The constructed interface, or null when the type doesn't implement it.</returns>
    private static Type? FindGenericInterface(Type type, Type definition)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == definition)
        {
            return type;
        }

        var interfaces = type.GetInterfaces();
        return Array.Find(interfaces, candidate =>
            candidate.IsGenericType && candidate.GetGenericTypeDefinition() == definition
        );
    }
}
