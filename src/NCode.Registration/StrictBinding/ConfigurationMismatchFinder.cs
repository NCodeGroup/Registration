// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Finds every key of a configuration section, at any depth, that a bound type can't take as the configuration binder
/// binds it.
/// </summary>
internal class ConfigurationMismatchFinder
{
    private List<ConfigurationMismatch> Mismatches { get; } = [];

    /// <summary>
    /// Finds every mismatch of a section with the type of an instance that already exists.
    /// </summary>
    /// <param name="section">The configuration section to compare.</param>
    /// <param name="boundType">The type of the instance the section binds to.</param>
    /// <returns>The mismatches, in the order they were found.</returns>
    public static IReadOnlyList<ConfigurationMismatch> Find(
        IConfigurationSection section,
        Type boundType
    )
    {
        var finder = new ConfigurationMismatchFinder();
        finder.FindInSection(section, boundType, hasInstance: true);
        return finder.Mismatches;
    }

    /// <summary>
    /// Records a mismatch.
    /// </summary>
    /// <param name="path">The full configuration path of the key.</param>
    /// <param name="reason">Why the bound type can't take the key.</param>
    private void AddMismatch(string path, string reason) =>
        Mismatches.Add(new ConfigurationMismatch(path, reason));

    /// <summary>
    /// Says whether the binder can fill the object that a property with no setter already holds.
    /// </summary>
    /// <param name="type">The type of the property.</param>
    /// <returns><see langword="true" /> when the binder binds child keys into the held object.</returns>
    private static bool CanFillInPlace(Type type) =>
        !BoundTypeRules.IsBoundFromValue(type) && BoundTypeRules.CanAddInPlace(type);

    /// <summary>
    /// Compares a section's value and child keys with the type they bind to.
    /// </summary>
    /// <param name="section">The configuration section to compare.</param>
    /// <param name="type">The type the section binds to.</param>
    /// <param name="hasInstance">Whether the binder binds onto an instance that already exists.</param>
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
            foreach (var child in children)
            {
                FindInSection(child, elementType, hasInstance: false);
            }

            return;
        }

        if (isBoundFromValue)
        {
            var typeName = ConfigurationMismatchMessage.TypeName(type);
            foreach (var child in children)
            {
                AddMismatch(child.Path, $"no property of {typeName} takes this key");
            }

            return;
        }

        FindInMembers(children, type, hasInstance);
    }

    /// <summary>
    /// Compares child keys with the members of the type they bind to.
    /// </summary>
    /// <param name="children">The child keys to compare.</param>
    /// <param name="type">The type the keys bind to.</param>
    /// <param name="hasInstance">Whether the binder binds onto an instance that already exists.</param>
    private void FindInMembers(List<IConfigurationSection> children, Type type, bool hasInstance)
    {
        var memberType = Nullable.GetUnderlyingType(type) ?? type;
        var members = ConfigurationMemberMap.Create(memberType, hasInstance);
        var typeName = ConfigurationMismatchMessage.TypeName(type);
        foreach (var child in children)
        {
            if (!members.TryGetValue(child.Key, out var member))
            {
                AddMismatch(child.Path, $"no property of {typeName} takes this key");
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
