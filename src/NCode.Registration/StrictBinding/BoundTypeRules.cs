// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers.Text;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Says how the configuration binder binds a type: from a value, as a collection, or by its members.
/// </summary>
internal static class BoundTypeRules
{
    /// <summary>
    /// Gets the generic type definitions of the collections whose <c>Add</c> throws, by interface or base type: the
    /// immutable, frozen and read-only collections.
    /// </summary>
    private static FrozenSet<Type> FixedCollectionDefinitions { get; } =
    [
        typeof(IImmutableList<>),
        typeof(IImmutableSet<>),
        typeof(IImmutableDictionary<,>),
        typeof(FrozenSet<>),
        typeof(FrozenDictionary<,>),
        typeof(ReadOnlyCollection<>),
        typeof(ReadOnlyDictionary<,>),
        typeof(ReadOnlySet<>),
    ];

    /// <summary>
    /// Gets the integer types the binder converts a dictionary's key to.
    /// </summary>
    private static FrozenSet<Type> IntegerKeyTypes { get; } =
    [
        typeof(sbyte),
        typeof(byte),
        typeof(short),
        typeof(ushort),
        typeof(int),
        typeof(uint),
        typeof(long),
        typeof(ulong),
    ];

    /// <summary>
    /// Gets the generic type definitions of the read-only collection interfaces, which the binder binds by creating a
    /// collection of its own: it never adds to an instance it reaches through one.
    /// </summary>
    private static FrozenSet<Type> ReadOnlyInterfaceDefinitions { get; } =
    [
        typeof(IEnumerable<>),
        typeof(IReadOnlyCollection<>),
        typeof(IReadOnlyList<>),
        typeof(IReadOnlySet<>),
        typeof(IReadOnlyDictionary<,>),
    ];

    /// <summary>
    /// Finds the type that the binder binds each child key of a collection to.
    /// </summary>
    /// <param name="type">The type a configuration section binds to.</param>
    /// <param name="elementType">
    /// The collection's element type, or a dictionary's value type; null when the type isn't bound as a collection.
    /// </param>
    /// <returns>Whether the binder binds the type as a collection.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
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
            if (ReadOnlyInterfaceDefinitions.Contains(definition))
            {
                var index = definition == typeof(IReadOnlyDictionary<,>) ? 1 : 0;
                elementType = type.GenericTypeArguments[index];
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
    /// Gets whether the binder binds child keys into the instance that a property or the bound instance holds, rather
    /// than into a copy that it assigns: it adds to neither an array nor an instance it reaches through a read-only
    /// collection interface, and binds no key into one that it can't assign.
    /// </summary>
    /// <param name="type">The type of the property, or of the bound instance.</param>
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
        return !ReadOnlyInterfaceDefinitions.Contains(definition);
    }

    /// <summary>
    /// Gets whether the binder creates the type with a public parameterless constructor, which it never refuses to
    /// do: a value type, or a class that isn't abstract and has such a constructor.
    /// </summary>
    /// <param name="type">The type of a property or of a constructor parameter.</param>
    /// <returns>Whether the binder creates the type without reading a key.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public static bool IsCreatedWithParameterlessConstructor(Type type)
    {
        if (type.IsValueType)
        {
            return true;
        }

        if (type.IsAbstract)
        {
            return false;
        }

        var constructor = type.GetConstructor(Type.EmptyTypes);
        return constructor is not null;
    }

    /// <summary>
    /// Gets whether the binder binds the type from a configuration value rather than from child keys.
    /// </summary>
    /// <param name="type">The type a configuration section binds to.</param>
    /// <returns>Whether the binder converts a value to the type.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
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
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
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
    /// Gets whether the binder drops every child key of a collection type because the collection's <c>Add</c> throws:
    /// an immutable, frozen or read-only collection.
    /// </summary>
    /// <param name="type">A type the binder binds as a collection.</param>
    /// <returns>Whether the binder adds no child key to the collection.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public static bool IsFixedCollection(Type type)
    {
        var interfaces = type.GetInterfaces();
        if (Array.Exists(interfaces, HasFixedCollectionDefinition))
        {
            return true;
        }

        for (Type? current = type; current is not null; current = current.BaseType)
        {
            if (HasFixedCollectionDefinition(current))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets whether a collection that the binder adds child keys to in place throws on each add, so the binder drops
    /// every key: its <c>ICollection&lt;T&gt;.IsReadOnly</c> is true, as for an array, a read-only wrapper, and an
    /// immutable or frozen collection.
    /// </summary>
    /// <param name="type">
    /// The collection type the binder binds the collection as, which is or implements <c>ICollection&lt;T&gt;</c>.
    /// </param>
    /// <param name="collection">The collection held, an instance of <paramref name="type" />.</param>
    /// <returns>Whether the binder adds no child key to the collection.</returns>
    /// <exception cref="TargetInvocationException">The collection's <c>IsReadOnly</c> threw.</exception>
    // See ADR-1019 decision 3.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public static bool IsReadOnlyCollection(Type type, object collection)
    {
        var collectionInterface = FindGenericInterface(type, typeof(ICollection<>));
        var isReadOnlyProperty = collectionInterface?.GetProperty(
            nameof(ICollection<object>.IsReadOnly)
        );
        var isReadOnly = isReadOnlyProperty?.GetValue(collection);
        return isReadOnly is true;
    }

    /// <summary>
    /// Gets whether the binder drops every child key of a set interface, <c>ISet&lt;T&gt;</c> or
    /// <c>IReadOnlySet&lt;T&gt;</c>, because it binds such a set only of strings or enums.
    /// </summary>
    /// <param name="type">A type the binder binds as a collection.</param>
    /// <returns>Whether the binder adds no child key to the set.</returns>
    public static bool IsUnboundSet(Type type)
    {
        if (!type.IsInterface || !type.IsConstructedGenericType)
        {
            return false;
        }

        var definition = type.GetGenericTypeDefinition();
        if (definition != typeof(ISet<>) && definition != typeof(IReadOnlySet<>))
        {
            return false;
        }

        var elementType = type.GenericTypeArguments[0];
        return elementType != typeof(string) && !elementType.IsEnum;
    }

    /// <summary>
    /// Converts a child key of a collection type to the key that the binder looks up in the dictionary it binds the
    /// type as: it drops a key that doesn't convert to an enum or integer key type, and every key of a dictionary keyed
    /// by any other type but a string.
    /// </summary>
    /// <param name="type">A type the binder binds as a collection.</param>
    /// <param name="key">The child key.</param>
    /// <param name="convertedKey">
    /// The dictionary key: the child key itself for a string key, the enum value it names ignoring case, or the integer
    /// it converts to; <see langword="null" /> when the binder doesn't bind the type as a dictionary or drops the key.
    /// </param>
    /// <returns>Whether the binder adds the child key to the collection.</returns>
    // See ADR-1021 decision 1.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public static bool TryConvertKey(Type type, string key, out object? convertedKey)
    {
        convertedKey = null;
        var keyType = FindDictionaryKeyType(type);
        if (keyType is null)
        {
            return true;
        }

        if (keyType.IsEnum)
        {
            return Enum.TryParse(keyType, key, ignoreCase: true, out convertedKey);
        }

        if (!IntegerKeyTypes.Contains(keyType))
        {
            // A string key needs no conversion, and the binder drops every key of a dictionary keyed by another type.
            if (keyType != typeof(string))
            {
                return false;
            }

            convertedKey = key;
            return true;
        }

        try
        {
            convertedKey = Convert.ChangeType(key, keyType, CultureInfo.CurrentCulture);
            return true;
        }
        // The binder converts an integer key with Convert.ChangeType in the current culture and drops the key on any
        // exception.
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Finds the <c>IDictionary&lt;TKey, TValue&gt;</c> that a type is, or implements, through which the binder reads
    /// the value a dictionary it binds in place holds under a key, with <c>TryGetValue</c>.
    /// </summary>
    /// <param name="type">A type the binder binds as a collection.</param>
    /// <returns>The constructed interface, or null when the type doesn't implement it.</returns>
    // See ADR-1021 decision 1.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public static Type? FindDictionaryInterface(Type type) =>
        FindGenericInterface(type, typeof(IDictionary<,>));

    /// <summary>
    /// Gets whether a type is <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c>, whose held dictionary the binder copies,
    /// with or without a setter, binding each key onto the value the copy holds under it.
    /// </summary>
    /// <param name="type">The type of a property, an element or a dictionary's value.</param>
    /// <returns>Whether the type is a read-only dictionary interface.</returns>
    // See ADR-1021 decision 4.
    public static bool IsReadOnlyDictionaryInterface(Type type) =>
        type.IsInterface
        && type.IsConstructedGenericType
        && type.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>);

    /// <summary>
    /// Finds a constructed generic interface that a type is, or implements.
    /// </summary>
    /// <param name="type">The type to search.</param>
    /// <param name="definition">The generic type definition of the interface to find.</param>
    /// <returns>The constructed interface, or null when the type doesn't implement it.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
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

    /// <summary>
    /// Gets whether a type is constructed from one of <see cref="FixedCollectionDefinitions" />.
    /// </summary>
    /// <param name="type">The type to check.</param>
    /// <returns>Whether the type is an immutable, frozen or read-only collection type.</returns>
    private static bool HasFixedCollectionDefinition(Type type)
    {
        if (!type.IsGenericType)
        {
            return false;
        }

        var definition = type.GetGenericTypeDefinition();
        return FixedCollectionDefinitions.Contains(definition);
    }

    /// <summary>
    /// Finds the key type of the dictionary that the binder binds a collection type as.
    /// </summary>
    /// <param name="type">A type the binder binds as a collection.</param>
    /// <returns>The dictionary's key type, or null when the binder doesn't bind the type as a dictionary.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static Type? FindDictionaryKeyType(Type type)
    {
        if (IsReadOnlyDictionaryInterface(type))
        {
            return type.GenericTypeArguments[0];
        }

        var dictionary = FindDictionaryInterface(type);
        return dictionary?.GenericTypeArguments[0];
    }
}
