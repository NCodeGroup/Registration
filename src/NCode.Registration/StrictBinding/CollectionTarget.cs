// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// The list, array, set or dictionary that the configuration binder binds a section's child keys into, read only when a
/// check of the mismatch finder needs it.
/// </summary>
/// <param name="type">The collection type: the type of the section's property or element, or of the instance.</param>
/// <param name="elementType">The collection's element type, or a dictionary's value type.</param>
/// <param name="target">The object the binder binds the section's child keys onto: the collection held, if any.</param>
// See ADR-1019 decisions 2 and 3, and ADR-1021 decisions 1 and 4.
internal class CollectionTarget(Type type, Type elementType, BindingTarget target)
{
    /// <summary>
    /// Gets the collection type the section binds to.
    /// </summary>
    public Type Type { get; } = type;

    /// <summary>
    /// Gets the collection's element type, or a dictionary's value type.
    /// </summary>
    public Type ElementType { get; } = elementType;

    /// <summary>
    /// Gets the object the binder binds the section's child keys onto.
    /// </summary>
    public BindingTarget Target { get; } = target;

    /// <summary>
    /// Gets whether the binder binds the keys into a copy of the collection held, as it does for an array and a
    /// read-only collection interface.
    /// </summary>
    public bool IsCopied => !BoundTypeRules.CanAddInPlace(Type);

    /// <summary>
    /// Finds the type of the held collection that the binder adds the keys to and can't add to; the binder adds none to
    /// a copy it assigns.
    /// </summary>
    /// <returns>
    /// The held collection's type when its <c>ICollection&lt;T&gt;.IsReadOnly</c> is <see langword="true" />;
    /// <see langword="null" /> otherwise, or when the finder can't tell.
    /// </returns>
    /// <exception cref="TargetInvocationException">The collection's <c>IsReadOnly</c> threw.</exception>
    // See ADR-1019 decisions 2 and 3.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public Type? FindReadOnlyType()
    {
        if (Target.CanAssign && IsCopied)
        {
            // The binder adds the keys to a copy of the held collection, which it assigns.
            return null;
        }

        var held = FindHeld();
        if (held is null || !BoundTypeRules.IsReadOnlyCollection(Type, held))
        {
            return null;
        }

        return held.GetType();
    }

    /// <summary>
    /// Finds the value that the held dictionary holds under a key, as the binder reads it: with the <c>TryGetValue</c>
    /// of its <c>IDictionary&lt;TKey, TValue&gt;</c>, or, for a dictionary the binder copies, from the held entries by
    /// the key type's default equality, as the copy compares keys.
    /// </summary>
    /// <param name="key">The dictionary key, converted as the binder converts the configuration key.</param>
    /// <returns>The value; <see langword="null" /> when there is none or the finder can't tell.</returns>
    /// <exception cref="TargetInvocationException">The dictionary's <c>TryGetValue</c> threw.</exception>
    // See ADR-1021 decision 1.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    public object? FindEntry(object key)
    {
        var held = FindHeld();
        if (held is null)
        {
            return null;
        }

        return IsCopied ? FindCopiedEntry(held, key) : ReadEntry(held, key);
    }

    /// <summary>
    /// Finds the value of the first entry of a dictionary whose key equals a key by the key type's default equality.
    /// </summary>
    /// <param name="dictionary">The held dictionary.</param>
    /// <param name="key">The dictionary key.</param>
    /// <returns>The value; <see langword="null" /> when no entry has the key.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static object? FindCopiedEntry(object dictionary, object key)
    {
        if (dictionary is not IEnumerable entries)
        {
            return null;
        }

        foreach (var entry in entries)
        {
            var entryType = entry?.GetType();
            var keyProperty = entryType?.GetProperty(nameof(KeyValuePair<object, object>.Key));
            var entryKey = keyProperty?.GetValue(entry);
            if (!Equals(entryKey, key))
            {
                continue;
            }

            var valueProperty = entryType?.GetProperty(nameof(KeyValuePair<object, object>.Value));
            return valueProperty?.GetValue(entry);
        }

        return null;
    }

    /// <summary>
    /// Reads the value a dictionary holds under a key with the <c>TryGetValue</c> of its
    /// <c>IDictionary&lt;TKey, TValue&gt;</c>, as the binder does.
    /// </summary>
    /// <param name="dictionary">The held dictionary.</param>
    /// <param name="key">The dictionary key.</param>
    /// <returns>The value; <see langword="null" /> when the dictionary holds none under the key.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private object? ReadEntry(object dictionary, object key)
    {
        var dictionaryInterface = BoundTypeRules.FindDictionaryInterface(Type);
        var tryGetValue = dictionaryInterface?.GetMethod(
            nameof(IDictionary<object, object>.TryGetValue)
        );
        if (tryGetValue is null)
        {
            return null;
        }

        object?[] arguments = [key, null];
        var found = tryGetValue.Invoke(dictionary, arguments);
        return found is true ? arguments[1] : null;
    }

    /// <summary>
    /// Finds the collection the section's property, or the bound instance, holds.
    /// </summary>
    /// <returns>The collection; <see langword="null" /> when there is none or the finder can't tell.</returns>
    private object? FindHeld() => Target.HoldsValue == true ? Target.Instance : null;
}
