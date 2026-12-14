// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Finds every key of a configuration section, at any depth, that a bound type can't take as the configuration binder
/// binds it. It binds each element of a collection alone, to find an element that the binder leaves out, and the
/// section of a property whose value the binder creates, to find a type the binder can't create, and reads the value
/// a dictionary holds under each key, as the binder does, to compare the keys under it with that value's own type.
/// </summary>
// See ADR-1013, ADR-1016, ADR-1018, ADR-1019, ADR-1020, ADR-1021, ADR-1022 and ADR-1023.
internal class ConfigurationMismatchFinder
{
    /// <summary>
    /// Finds every mismatch of a section with an instance that already exists.
    /// </summary>
    /// <param name="section">The configuration section to compare.</param>
    /// <param name="instance">The instance the section binds onto.</param>
    /// <returns>The mismatches, in the order they were found.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static IReadOnlyList<ConfigurationMismatch> Find(
        IConfigurationSection section,
        object instance
    )
    {
        var finder = new ConfigurationMismatchFinder();
        var boundType = instance.GetType();
        var target = BindingTarget.Existing(instance);
        finder.FindInSection(section, boundType, target);
        return finder.Mismatches ?? (IReadOnlyList<ConfigurationMismatch>)[];
    }

    /// <summary>
    /// Says whether the binder can fill the object that a property with no setter already holds, for a key with child
    /// keys and no value, whatever converter the property's type has: it binds the keys of a value type onto a copy
    /// that it discards, since it can't assign the copy to the property, and copies a read-only collection interface,
    /// of which it keeps only the values a read-only dictionary holds.
    /// </summary>
    /// <param name="type">The type of the property.</param>
    /// <returns><see langword="true" /> when the binder binds child keys into the held object.</returns>
    // See ADR-1020 decision 3, ADR-1021 decision 4 and ADR-1023 decision 1.
    private static bool CanFillInPlace(Type type) =>
        !type.IsValueType
        && (
            BoundTypeRules.CanAddInPlace(type) || BoundTypeRules.IsReadOnlyDictionaryInterface(type)
        );

    /// <summary>
    /// Says whether the binder keeps the value a dictionary holds under a key, binding onto it without assigning it
    /// through the indexer: a held value that isn't a value type, of a value type it doesn't copy or convert to.
    /// </summary>
    /// <param name="section">The configuration section of the dictionary's key.</param>
    /// <param name="valueType">The dictionary's value type.</param>
    /// <param name="entry">The value the dictionary holds under the key; null when it holds none.</param>
    /// <returns><see langword="true" /> when the binder keeps the held value.</returns>
    // See ADR-1021 decision 4.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static bool KeepsEntry(IConfigurationSection section, Type valueType, object? entry) =>
        entry is not null
        && !entry.GetType().IsValueType
        && BoundTypeRules.CanAddInPlace(valueType)
        && (section.Value is null || !BoundTypeRules.IsBoundFromValue(valueType));

    /// <summary>
    /// Gets the reason for a key that the bound type takes no value or child keys for.
    /// </summary>
    /// <param name="typeName">The name of the type that takes no such key.</param>
    /// <returns>The reason, as the mismatch message words it.</returns>
    private static string UnknownKeyReason(string typeName) =>
        $"no property of {typeName} takes this key";

    /// <summary>
    /// Gets the reason for an element that the binder leaves out, or a property whose value it can't create, because
    /// it can't create the type.
    /// </summary>
    /// <param name="typeName">The name of the element's or the property's type.</param>
    /// <returns>The reason, as the mismatch message words it.</returns>
    private static string CannotCreateReason(string typeName) =>
        $"{typeName} can't be created from configuration";

    /// <summary>
    /// Gets the reason for a key of a property that the binder can neither assign nor fill in place.
    /// </summary>
    /// <param name="memberName">The name of the property.</param>
    /// <returns>The reason, as the mismatch message words it.</returns>
    private static string NoSetterReason(string memberName) => $"{memberName} has no setter";

    /// <summary>
    /// Gets the reason for a key that the binder adds to a collection a property holds, which can't be added to.
    /// </summary>
    /// <param name="typeName">The name of the held collection's type.</param>
    /// <returns>The reason, as the mismatch message words it.</returns>
    // See ADR-1019 decision 3.
    private static string HeldCollectionReason(string typeName) =>
        $"the held {typeName} can't be added to";

    /// <summary>
    /// Gets the reason for the key of a value that a dictionary holds, whose keys the finder can check on no copy.
    /// </summary>
    /// <param name="typeName">The name of the held value's type.</param>
    /// <returns>The reason, as the mismatch message words it.</returns>
    // See ADR-1022 decision 4.
    private static string UncopiedReason(string typeName) =>
        $"the held {typeName} can't be copied to check its keys";

    /// <summary>
    /// Says whether the binder can refuse to create a member's value for the child keys of its key: a type that isn't
    /// a configuration section, that the binder doesn't create with a public parameterless constructor, and that it
    /// doesn't bind as a collection, whatever converter it has.
    /// </summary>
    /// <param name="section">The configuration section of the member's key.</param>
    /// <param name="type">The member's type.</param>
    /// <returns><see langword="true" /> when the key has child keys and the binder can refuse the type.</returns>
    // See ADR-1023 decision 2.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static bool CanRefuseToCreate(IConfigurationSection section, Type type) =>
        type != typeof(IConfigurationSection)
        && !BoundTypeRules.IsCreatedWithParameterlessConstructor(type)
        && !BoundTypeRules.TryGetElementType(type, out _)
        && section.GetChildren().Any();

    /// <summary>
    /// Gets the type the binder binds a section's child keys by, for a type it doesn't bind as a collection: the type
    /// of the object that the section's property holds before the bind, since the binder binds onto a held object by
    /// its own type, else the section's type.
    /// </summary>
    /// <param name="type">The type the section binds to.</param>
    /// <param name="target">The object the binder binds the section's child keys onto.</param>
    /// <returns>
    /// The type of the held object; <paramref name="type"/> when the property holds none or the finder can't tell.
    /// </returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private static Type FindBoundType(Type type, BindingTarget target)
    {
        var held = target.HoldsValue == true ? target.Instance : null;
        return held?.GetType() ?? type;
    }

    /// <summary>
    /// Finds the reason for a key whose value the binder can't keep in its collection: a declared immutable, frozen or
    /// read-only collection, a held one that can't be added to, or a dictionary copy that no setter takes.
    /// </summary>
    /// <param name="collection">The collection the keys bind into.</param>
    /// <returns>The reason; <see langword="null" /> when the binder keeps every value it binds for a key.</returns>
    /// <exception cref="System.Reflection.TargetInvocationException">
    /// The collection's <c>IsReadOnly</c> threw.
    /// </exception>
    // See ADR-1016 decision 3, ADR-1019 decisions 2 and 3, and ADR-1021 decision 4.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static string? FindLostReason(CollectionTarget collection)
    {
        var type = collection.Type;
        if (BoundTypeRules.IsFixedCollection(type))
        {
            var typeName = ConfigurationMismatchMessage.TypeName(type);
            return UnknownKeyReason(typeName);
        }

        var readOnlyType = collection.FindReadOnlyType();
        if (readOnlyType is not null)
        {
            // The held collection's Add, or its indexer, throws.
            var readOnlyTypeName = ConfigurationMismatchMessage.TypeName(readOnlyType);
            return HeldCollectionReason(readOnlyTypeName);
        }

        var target = collection.Target;
        if (collection.IsCopied && !target.CanAssign && target.MemberName is { } memberName)
        {
            // A property with no setter can't take the copy the binder binds the keys into.
            return NoSetterReason(memberName);
        }

        return null;
    }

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
    /// Compares a section's value and child keys with the type they bind to: a value with a type the binder converts it
    /// to, the child keys of a collection with the section's own type, whatever its property holds, and the child keys
    /// of a property that holds any other object with that object's own type, whatever converter it has.
    /// </summary>
    /// <param name="section">The configuration section to compare.</param>
    /// <param name="type">The type the section binds to, as its property, parameter or collection declares it.</param>
    /// <param name="target">
    /// The object the binder binds the section's child keys onto, which says whether the binder can assign it.
    /// </param>
    // See ADR-1023 decisions 2 and 3.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInSection(IConfigurationSection section, Type type, BindingTarget target)
    {
        if (type == typeof(IConfigurationSection))
        {
            return;
        }

        var value = section.Value;
        if (value is not null && BoundTypeRules.IsBoundFromValue(type))
        {
            FindInValue(section, type, value);
            return;
        }

        var children = section.GetChildren().ToList();
        if (!string.IsNullOrEmpty(value))
        {
            // The binder binds the type from child keys and drops the value.
            var typeName = ConfigurationMismatchMessage.TypeName(type);
            AddMismatch(section.Path, $"{typeName} is bound from child keys, not a value");
        }

        if (children.Count == 0)
        {
            return;
        }

        if (BoundTypeRules.TryGetElementType(type, out var elementType))
        {
            // The binder binds a collection by the section's own type, whatever the object its property holds.
            var collection = new CollectionTarget(type, elementType, target);
            FindInElements(children, collection);
            return;
        }

        // The binder binds child keys by the properties of the object it binds them onto, whatever its converter.
        var boundType = FindBoundType(type, target);
        FindInMembers(children, boundType, target);
    }

    /// <summary>
    /// Compares a section's value with a type that the binder converts it to, and reports the section's child keys,
    /// which the binder drops for the value.
    /// </summary>
    /// <param name="section">The configuration section, which has a value.</param>
    /// <param name="type">The type the binder converts the value to.</param>
    /// <param name="value">The section's value, which is never reported.</param>
    // See ADR-1023 decision 3.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private void FindInValue(IConfigurationSection section, Type type, string value)
    {
        var typeName = ConfigurationMismatchMessage.TypeName(type);
        if (!BoundTypeRules.CanConvert(type, value))
        {
            AddMismatch(section.Path, $"the value can't be converted to {typeName}");
        }

        if (section.GetChildren().Any())
        {
            // The binder converts the value and drops the child keys.
            AddMismatch(section.Path, $"{typeName} is bound from a value, not child keys");
        }
    }

    /// <summary>
    /// Compares child keys with the collection they bind into: a key with the value a dictionary holds under it, and
    /// otherwise with the element type, as an element the binder creates.
    /// </summary>
    /// <param name="children">The child keys to compare.</param>
    /// <param name="collection">The collection the keys bind into.</param>
    // See ADR-1021 decisions 1 to 4.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInElements(List<IConfigurationSection> children, CollectionTarget collection)
    {
        var type = collection.Type;
        var elementType = collection.ElementType;
        var isUnboundSet = BoundTypeRules.IsUnboundSet(type);
        var lostReason = FindLostReason(collection);
        foreach (var child in children)
        {
            if (isUnboundSet || !BoundTypeRules.TryConvertKey(type, child.Key, out var key))
            {
                // The binder drops a key it can't add to the collection, with its value and child keys.
                var typeName = ConfigurationMismatchMessage.TypeName(type);
                var reason = UnknownKeyReason(typeName);
                AddMismatch(child.Path, reason);
                continue;
            }

            var entry = key is null ? null : collection.FindEntry(key);
            if (lostReason is not null && !KeepsEntry(child, elementType, entry))
            {
                // The binder drops the key, with its value and child keys, since it can't keep its value.
                AddMismatch(child.Path, lostReason);
                continue;
            }

            if (entry is null)
            {
                FindInElement(child, elementType);
            }
            else
            {
                FindInEntry(child, elementType, entry);
            }
        }
    }

    /// <summary>
    /// Compares a key whose value the binder creates with the element type, and binds the element alone when it holds
    /// no mismatch, to find one the binder leaves out.
    /// </summary>
    /// <param name="section">The configuration section of the element's key.</param>
    /// <param name="elementType">The collection's element type, or a dictionary's value type.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInElement(IConfigurationSection section, Type elementType)
    {
        var countBefore = MismatchCount;
        var target = BindingTarget.Created(elementType, section);
        FindInSection(section, elementType, target);
        if (MismatchCount != countBefore)
        {
            // Binding an element that holds a mismatch raises that mismatch again, so it isn't bound alone.
            return;
        }

        if (ConfigurationElementProbe.IsLeftOut(section, elementType))
        {
            var elementTypeName = ConfigurationMismatchMessage.TypeName(elementType);
            var reason = CannotCreateReason(elementTypeName);
            AddMismatch(section.Path, reason);
        }
    }

    /// <summary>
    /// Compares a key that a dictionary holds a value under with that value's own type, which the binder binds onto
    /// without a constructor, and binds the key onto a copy to raise a setter's exception, which the binder drops, or
    /// reports the key when no copy can be made.
    /// </summary>
    /// <param name="section">The configuration section of the dictionary's key.</param>
    /// <param name="valueType">The dictionary's value type.</param>
    /// <param name="entry">The value the dictionary holds under the key.</param>
    // See ADR-1021 decisions 2 and 5, ADR-1022 and ADR-1023 decision 4.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInEntry(IConfigurationSection section, Type valueType, object entry)
    {
        var countBefore = MismatchCount;
        var target = BindingTarget.Entry(entry);
        FindInSection(section, valueType, target);
        if (MismatchCount != countBefore)
        {
            // Binding a value that holds a mismatch raises that mismatch again, so it isn't bound alone.
            return;
        }

        var entryType = entry.GetType();
        if (BoundTypeRules.TryGetElementType(entryType, out _))
        {
            // The binder binds a held collection's elements, which the finder checked.
            return;
        }

        if (!section.GetChildren().Any())
        {
            return;
        }

        if (!ConfigurationElementProbe.TryRaiseForEntry(section, entry))
        {
            // No copy can check the keys, and the binder drops each one whose setter throws.
            var typeName = ConfigurationMismatchMessage.TypeName(entryType);
            var reason = UncopiedReason(typeName);
            AddMismatch(section.Path, reason);
        }
    }

    /// <summary>
    /// Compares child keys with the members of the type they bind to.
    /// </summary>
    /// <param name="children">The child keys to compare.</param>
    /// <param name="type">The type the keys bind to.</param>
    /// <param name="target">The object the binder binds the keys onto.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInMembers(
        List<IConfigurationSection> children,
        Type type,
        BindingTarget target
    )
    {
        var memberType = Nullable.GetUnderlyingType(type) ?? type;
        var members = ConfigurationMemberMap.Create(memberType, target.HasInstance);
        var typeName = ConfigurationMismatchMessage.TypeName(type);
        foreach (var child in children)
        {
            if (!members.TryGetValue(child.Key, out var member))
            {
                var reason = UnknownKeyReason(typeName);
                AddMismatch(child.Path, reason);
                continue;
            }

            var memberTarget = target.ForMember(member, child);
            if (member.HasSetter)
            {
                FindInSettableMember(child, member, memberTarget);
            }
            else if (child.Value is null && CanFillInPlace(member.MemberType))
            {
                FindInHeldMember(child, member, memberTarget);
            }
            else if (child.Value is not null || child.GetChildren().Any())
            {
                var reason = NoSetterReason(member.Name);
                AddMismatch(child.Path, reason);
            }
        }
    }

    /// <summary>
    /// Compares the value and child keys of a member that the binder assigns with the member's type, or with the type
    /// of the object the member holds, and reports the member's key when the member holds no value and the binder
    /// can't create one for its child keys.
    /// </summary>
    /// <param name="section">The configuration section of the member's key.</param>
    /// <param name="member">The member: a property with a setter, or a constructor parameter.</param>
    /// <param name="target">The object the binder binds the section's child keys onto.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInSettableMember(
        IConfigurationSection section,
        ConfigurationMember member,
        BindingTarget target
    )
    {
        var countBefore = MismatchCount;
        FindInSection(section, member.MemberType, target);
        if (MismatchCount != countBefore)
        {
            // Binding a member that holds a mismatch raises that mismatch again, so it isn't bound alone.
            return;
        }

        if (!CanRefuseToCreate(section, member.MemberType))
        {
            return;
        }

        if (target.HoldsValue != false)
        {
            // The binder binds onto a value the property holds; inside an object the finder can't create, it can't
            // tell, and that object's own check reports what the binder refuses.
            return;
        }

        if (ConfigurationElementProbe.IsLeftOut(section, member.MemberType))
        {
            var typeName = ConfigurationMismatchMessage.TypeName(member.MemberType);
            var reason = CannotCreateReason(typeName);
            AddMismatch(section.Path, reason);
        }
    }

    /// <summary>
    /// Compares the child keys of a property with no setter with the type of the object it holds, and reports the
    /// property's key when it holds no object, since the binder then binds none of them.
    /// </summary>
    /// <param name="section">The configuration section of the property's key.</param>
    /// <param name="member">The property, which has no setter.</param>
    /// <param name="target">The object the property holds.</param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInHeldMember(
        IConfigurationSection section,
        ConfigurationMember member,
        BindingTarget target
    )
    {
        var hasChildKeys = section.GetChildren().Any();
        if (hasChildKeys && target.HoldsValue == false)
        {
            var reason = NoSetterReason(member.Name);
            AddMismatch(section.Path, reason);
            return;
        }

        // The binder fills the object that a property with no setter already holds.
        FindInSection(section, member.MemberType, target);
    }
}
