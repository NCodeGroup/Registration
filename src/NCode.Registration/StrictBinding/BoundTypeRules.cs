// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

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
