// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Finds every key of a configuration section, at any depth, that a bound type can't take as the configuration binder
/// binds it. It binds each element of a collection alone, to find an element that the binder leaves out.
/// </summary>
// See ADR-1013 and ADR-1016.
internal class ConfigurationMismatchFinder
{
    /// <summary>
    /// Finds every mismatch of a section with the type of an instance that already exists.
    /// </summary>
    /// <param name="section">The configuration section to compare.</param>
    /// <param name="boundType">The type of the instance the section binds to.</param>
    /// <returns>The mismatches, in the order they were found.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static IReadOnlyList<ConfigurationMismatch> Find(
        IConfigurationSection section,
        Type boundType
    )
    {
        var finder = new ConfigurationMismatchFinder();
        finder.FindInSection(section, boundType, hasInstance: true);
        return finder.Mismatches ?? (IReadOnlyList<ConfigurationMismatch>)[];
    }

    /// <summary>
    /// Says whether the binder can fill the object that a property with no setter already holds.
    /// </summary>
    /// <param name="type">The type of the property.</param>
    /// <returns><see langword="true" /> when the binder binds child keys into the held object.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static bool CanFillInPlace(Type type) =>
        !BoundTypeRules.IsBoundFromValue(type) && BoundTypeRules.CanAddInPlace(type);

    /// <summary>
    /// Gets the reason for a key that the bound type takes no value or child keys for.
    /// </summary>
    /// <param name="typeName">The name of the type that takes no such key.</param>
    /// <returns>The reason, as the mismatch message words it.</returns>
    private static string UnknownKeyReason(string typeName) =>
        $"no property of {typeName} takes this key";

    /// <summary>
    /// Gets the reason for an element that the binder leaves out because it can't create the element's type.
    /// </summary>
    /// <param name="typeName">The name of the element's type.</param>
    /// <returns>The reason, as the mismatch message words it.</returns>
    private static string CannotCreateReason(string typeName) =>
        $"{typeName} can't be created from configuration";

    /// <summary>
    /// Gets or sets the mismatches found so far, in the order they were found; null until the first one, since a
    /// section that matches has none.
    /// </summary>
    private List<ConfigurationMismatch>? Mismatches { get; set; }

    /// <summary>
    /// Gets the number of mismatches found so far.
    /// </summary>
    private int MismatchCount => Mismatches?.Count ?? 0;

    /// <summary>
    /// Records a mismatch.
    /// </summary>
    /// <param name="path">The full configuration path of the key.</param>
    /// <param name="reason">Why the bound type can't take the key.</param>
    private void AddMismatch(string path, string reason)
    {
        var mismatch = new ConfigurationMismatch(path, reason);
        (Mismatches ??= []).Add(mismatch);
    }

    /// <summary>
    /// Compares a section's value and child keys with the type they bind to.
    /// </summary>
    /// <param name="section">The configuration section to compare.</param>
    /// <param name="type">The type the section binds to.</param>
    /// <param name="hasInstance">Whether the binder binds onto an instance that already exists.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInSection(IConfigurationSection section, Type type, bool hasInstance)
    {
        if (type == typeof(IConfigurationSection))
        {
            return;
        }

        var value = section.Value;
        var isBoundFromValue = BoundTypeRules.IsBoundFromValue(type);
        if (value is not null && isBoundFromValue)
        {
            if (!BoundTypeRules.CanConvert(type, value))
            {
                var typeName = ConfigurationMismatchMessage.TypeName(type);
                AddMismatch(section.Path, $"the value can't be converted to {typeName}");
            }

            return;
        }

        var children = section.GetChildren().ToList();
        if (children.Count == 0)
        {
            if (!string.IsNullOrEmpty(value))
            {
                var typeName = ConfigurationMismatchMessage.TypeName(type);
                AddMismatch(section.Path, $"{typeName} is bound from child keys, not a value");
            }

            return;
        }

        if (BoundTypeRules.TryGetElementType(type, out var elementType))
        {
            FindInElements(children, type, elementType);
            return;
        }

        if (isBoundFromValue)
        {
            var typeName = ConfigurationMismatchMessage.TypeName(type);
            foreach (var child in children)
            {
                var reason = UnknownKeyReason(typeName);
                AddMismatch(child.Path, reason);
            }

            return;
        }

        FindInMembers(children, type, hasInstance);
    }

    /// <summary>
    /// Compares child keys with the collection type they bind into, compares the value and child keys of each key
    /// the collection takes with its element type, and binds each such element that holds no mismatch alone, to
    /// find one the binder leaves out.
    /// </summary>
    /// <param name="children">The child keys to compare.</param>
    /// <param name="type">The collection type the keys bind into.</param>
    /// <param name="elementType">The collection's element type, or a dictionary's value type.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInElements(List<IConfigurationSection> children, Type type, Type elementType)
    {
        var takesNoKey =
            BoundTypeRules.IsFixedCollection(type) || BoundTypeRules.IsUnboundSet(type);
        var typeName = ConfigurationMismatchMessage.TypeName(type);
        foreach (var child in children)
        {
            if (takesNoKey || !BoundTypeRules.CanConvertKey(type, child.Key))
            {
                // The binder drops a key it can't add to the collection, with its value and child keys.
                var reason = UnknownKeyReason(typeName);
                AddMismatch(child.Path, reason);
                continue;
            }

            var countBefore = MismatchCount;
            FindInSection(child, elementType, hasInstance: false);
            if (MismatchCount != countBefore)
            {
                // Binding an element that holds a mismatch raises that mismatch again, so it isn't bound alone.
                continue;
            }

            if (ConfigurationElementProbe.IsLeftOut(child, elementType))
            {
                var elementTypeName = ConfigurationMismatchMessage.TypeName(elementType);
                var reason = CannotCreateReason(elementTypeName);
                AddMismatch(child.Path, reason);
            }
        }
    }

    /// <summary>
    /// Compares child keys with the members of the type they bind to.
    /// </summary>
    /// <param name="children">The child keys to compare.</param>
    /// <param name="type">The type the keys bind to.</param>
    /// <param name="hasInstance">Whether the binder binds onto an instance that already exists.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInMembers(List<IConfigurationSection> children, Type type, bool hasInstance)
    {
        var memberType = Nullable.GetUnderlyingType(type) ?? type;
        var members = ConfigurationMemberMap.Create(memberType, hasInstance);
        var typeName = ConfigurationMismatchMessage.TypeName(type);
        foreach (var child in children)
        {
            if (!members.TryGetValue(child.Key, out var member))
            {
                var reason = UnknownKeyReason(typeName);
                AddMismatch(child.Path, reason);
                continue;
            }

            if (member.HasSetter)
            {
                FindInSection(child, member.MemberType, hasInstance: false);
            }
            else if (child.Value is null && CanFillInPlace(member.MemberType))
            {
                // The binder fills the object that a property with no setter already holds.
                FindInSection(child, member.MemberType, hasInstance: true);
            }
            else if (child.Value is not null || child.GetChildren().Any())
            {
                AddMismatch(child.Path, $"{member.Name} has no setter");
            }
        }
    }
}
