// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// Finds every key of a configuration section, at any depth, that a bound type can't take as the configuration binder
/// binds it. It binds each element of a collection alone, to find an element that the binder leaves out, and the
/// section of a property whose value the binder creates, to find a type the binder can't create.
/// </summary>
// See ADR-1013, ADR-1016, ADR-1018, ADR-1019 and ADR-1020.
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
        finder.FindInSection(section, boundType, target, canAssign: false);
        return finder.Mismatches ?? (IReadOnlyList<ConfigurationMismatch>)[];
    }

    /// <summary>
    /// Says whether the binder can fill the object that a property with no setter already holds: it binds the keys of
    /// a value type onto a copy that it discards, since it can't assign the copy to the property.
    /// </summary>
    /// <param name="type">The type of the property.</param>
    /// <returns><see langword="true" /> when the binder binds child keys into the held object.</returns>
    // See ADR-1020 decision 3.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static bool CanFillInPlace(Type type) =>
        !type.IsValueType
        && !BoundTypeRules.IsBoundFromValue(type)
        && BoundTypeRules.CanAddInPlace(type);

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
    /// Says whether the binder can refuse to create a member's value for the child keys of its key: a type that isn't
    /// a configuration section, that the binder doesn't create with a public parameterless constructor, and that it
    /// binds neither from a value nor as a collection.
    /// </summary>
    /// <param name="section">The configuration section of the member's key.</param>
    /// <param name="type">The member's type.</param>
    /// <returns><see langword="true" /> when the key has child keys and the binder can refuse the type.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static bool CanRefuseToCreate(IConfigurationSection section, Type type) =>
        type != typeof(IConfigurationSection)
        && !BoundTypeRules.IsCreatedWithParameterlessConstructor(type)
        && !BoundTypeRules.IsBoundFromValue(type)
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
    /// Finds the type of a collection that the binder adds a section's child keys to and can't add to: the collection
    /// that the section's property, or the bound instance, holds, unless the binder assigns a copy of it, as it does
    /// for an array or a read-only collection interface when it can assign one.
    /// </summary>
    /// <param name="type">The collection type the section binds to, as its property or the bound instance has it.</param>
    /// <param name="target">The object the binder binds the section's child keys onto.</param>
    /// <param name="canAssign">Whether the binder can assign the section's value.</param>
    /// <returns>
    /// The held collection's type when its <c>ICollection&lt;T&gt;.IsReadOnly</c> is <see langword="true" />;
    /// <see langword="null" /> when the binder can add the keys, or when the property holds no collection or the finder
    /// can't tell.
    /// </returns>
    // See ADR-1019 decisions 2 and 3.
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    private static Type? FindReadOnlyHeldType(Type type, BindingTarget target, bool canAssign)
    {
        if (canAssign && !BoundTypeRules.CanAddInPlace(type))
        {
            // The binder adds the keys to a copy of the held collection, which it assigns.
            return null;
        }

        var held = target.HoldsValue == true ? target.Instance : null;
        if (held is null || !BoundTypeRules.IsReadOnlyCollection(type, held))
        {
            return null;
        }

        return held.GetType();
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
    /// Compares a section's value and child keys with the type they bind to: the child keys of a collection with the
    /// section's own type, whatever its property holds, and the child keys of a property that holds any other object,
    /// with that object's own type.
    /// </summary>
    /// <param name="section">The configuration section to compare.</param>
    /// <param name="type">The type the section binds to, as its property, parameter or collection declares it.</param>
    /// <param name="target">The object the binder binds the section's child keys onto.</param>
    /// <param name="canAssign">
    /// Whether the binder can assign the section's value: <see langword="false" /> for the bound instance and for a
    /// property with no setter.
    /// </param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInSection(
        IConfigurationSection section,
        Type type,
        BindingTarget target,
        bool canAssign
    )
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
            // The binder binds a collection by the section's own type, whatever the object its property holds.
            var readOnlyHeldType = FindReadOnlyHeldType(type, target, canAssign);
            FindInElements(children, type, elementType, readOnlyHeldType);
            return;
        }

        var boundType = FindBoundType(type, target);
        if (BoundTypeRules.IsBoundFromValue(boundType))
        {
            var typeName = ConfigurationMismatchMessage.TypeName(boundType);
            foreach (var child in children)
            {
                var reason = UnknownKeyReason(typeName);
                AddMismatch(child.Path, reason);
            }

            return;
        }

        FindInMembers(children, boundType, target);
    }

    /// <summary>
    /// Compares child keys with the collection type they bind into, compares the value and child keys of each key
    /// the collection takes with its element type, and binds each such element that holds no mismatch alone, to
    /// find one the binder leaves out.
    /// </summary>
    /// <param name="children">The child keys to compare.</param>
    /// <param name="type">The collection type the keys bind into.</param>
    /// <param name="elementType">The collection's element type, or a dictionary's value type.</param>
    /// <param name="readOnlyHeldType">
    /// The type of the held collection that the binder adds the keys to and can't add to; <see langword="null" /> when
    /// it can add them.
    /// </param>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private void FindInElements(
        List<IConfigurationSection> children,
        Type type,
        Type elementType,
        Type? readOnlyHeldType
    )
    {
        var takesNoKey =
            BoundTypeRules.IsFixedCollection(type) || BoundTypeRules.IsUnboundSet(type);
        var typeName = ConfigurationMismatchMessage.TypeName(type);
        string? heldReason = null;
        if (readOnlyHeldType is not null)
        {
            var heldTypeName = ConfigurationMismatchMessage.TypeName(readOnlyHeldType);
            heldReason = HeldCollectionReason(heldTypeName);
        }

        foreach (var child in children)
        {
            if (takesNoKey || !BoundTypeRules.TryConvertKey(type, child.Key, out _))
            {
                // The binder drops a key it can't add to the collection, with its value and child keys.
                var reason = UnknownKeyReason(typeName);
                AddMismatch(child.Path, reason);
                continue;
            }

            if (heldReason is not null)
            {
                // The held collection's Add throws, so the binder drops the key with its value and child keys.
                AddMismatch(child.Path, heldReason);
                continue;
            }

            var countBefore = MismatchCount;
            var elementTarget = BindingTarget.Created(elementType, child);
            FindInSection(child, elementType, elementTarget, canAssign: true);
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
        FindInSection(section, member.MemberType, target, canAssign: true);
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
        FindInSection(section, member.MemberType, target, canAssign: false);
    }
}
