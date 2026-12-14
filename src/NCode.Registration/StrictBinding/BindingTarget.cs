// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// The object that the configuration binder binds a section's child keys onto, read only when a check of the mismatch
/// finder needs it: the instance bound, the value a property holds before the bind, or an instance the binder creates.
/// </summary>
/// <param name="isReadOnly">
/// Whether the binder can't assign the section's object, so it binds only onto one that exists: the instance bound, or
/// the value of a property with no setter.
/// </param>
/// <param name="memberName">
/// The name of the property whose value the target is; null for the bound instance, an element, a constructor parameter
/// and a value a dictionary holds.
/// </param>
/// <param name="findHoldsValue">Finds whether the property holds a value, or null when the finder can't tell.</param>
/// <param name="findInstance">Finds the object the child keys bind onto, or null when none or unknown.</param>
// See ADR-1018 decisions 3, 5 and 6, ADR-1020 decisions 1, 2, 4 and 5, and ADR-1021 decisions 2 and 4.
internal class BindingTarget(
    bool isReadOnly,
    string? memberName,
    Func<bool?> findHoldsValue,
    Func<object?> findInstance
)
{
    /// <summary>
    /// Creates the target of a section bound onto an instance that exists before the bind.
    /// </summary>
    /// <param name="instance">The instance bound.</param>
    /// <returns>The target, which holds the instance.</returns>
    public static BindingTarget Existing(object instance) =>
        new(isReadOnly: true, memberName: null, static () => true, () => instance);

    /// <summary>
    /// Creates the target of a section whose object the binder creates, such as an element of a collection or a
    /// parameter of a constructor.
    /// </summary>
    /// <param name="type">The type the binder creates.</param>
    /// <param name="section">The configuration section the binder creates the object for.</param>
    /// <returns>The target, which holds no value before the bind.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static BindingTarget Created(Type type, IConfigurationSection section) =>
        new(
            isReadOnly: false,
            memberName: null,
            static () => false,
            () => ConfigurationElementProbe.Create(section, type)
        );

    /// <summary>
    /// Creates the target of a key whose value a dictionary already holds, which the binder binds onto, calling no
    /// constructor, and can assign through the dictionary's indexer.
    /// </summary>
    /// <param name="value">The value the dictionary holds under the key.</param>
    /// <returns>The target, which holds the value.</returns>
    // See ADR-1021 decision 2.
    public static BindingTarget Entry(object value) =>
        new(isReadOnly: false, memberName: null, static () => true, () => value);

    /// <summary>
    /// Gets whether the binder can assign the section's object: <see langword="false" /> for the bound instance and for
    /// the value of a property with no setter.
    /// </summary>
    public bool CanAssign => !IsReadOnly;

    /// <summary>
    /// Gets whether the binder binds onto an instance that exists before the bind, so it never calls a constructor:
    /// the instance bound, the value of a property with no setter, or a value that a property with a setter holds.
    /// </summary>
    public bool HasInstance => IsReadOnly || HoldsValue == true;

    /// <summary>
    /// Gets whether the section's property holds a value before the bind: <see langword="null" /> when the finder can't
    /// tell, as for a property of an object it can't create.
    /// </summary>
    public bool? HoldsValue => HoldsValueSource.Value;

    /// <summary>
    /// Gets the object the binder binds the section's child keys onto: the value held, or an instance the binder
    /// creates from the keys of its constructor's parameters alone; <see langword="null" /> when there is none or the
    /// finder can't tell.
    /// </summary>
    public object? Instance => InstanceSource.Value;

    /// <summary>
    /// Gets the name of the property whose value the target is, for the reason of a key that the binder drops because
    /// the property has no setter; null for the bound instance, an element, a constructor parameter and a value a
    /// dictionary holds.
    /// </summary>
    public string? MemberName { get; } = memberName;

    /// <summary>
    /// Gets whether the binder can't assign the section's object, so it binds only onto one that exists.
    /// </summary>
    private bool IsReadOnly { get; } = isReadOnly;

    /// <summary>
    /// Gets whether the section's property holds a value, found once, when first read.
    /// </summary>
    private Lazy<bool?> HoldsValueSource { get; } = new(findHoldsValue);

    /// <summary>
    /// Gets the object the binder binds the section's child keys onto, found once, when first read.
    /// </summary>
    private Lazy<object?> InstanceSource { get; } = new(findInstance);

    /// <summary>
    /// Creates the target of a member of this target's object.
    /// </summary>
    /// <param name="member">The member a child key binds to.</param>
    /// <param name="section">The configuration section of the child key.</param>
    /// <returns>The member's target, which reads the member only when a check needs it.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public BindingTarget ForMember(ConfigurationMember member, IConfigurationSection section)
    {
        if (member.Property is not { } property)
        {
            // The binder creates the value of a constructor parameter from its keys.
            return Created(member.MemberType, section);
        }

        var held = new Lazy<object?>(() => ReadProperty(property));
        return new BindingTarget(
            isReadOnly: !member.HasSetter,
            member.Name,
            () => HoldsPropertyValue(held),
            () => FindPropertyInstance(member, section, held)
        );
    }

    /// <summary>
    /// Reads the value a property of this target's object holds before the bind, with its getter, as the binder does.
    /// </summary>
    /// <param name="property">The property to read.</param>
    /// <returns>The value; <see langword="null" /> when the property holds none or the finder can't tell.</returns>
    private object? ReadProperty(PropertyInfo property)
    {
        var instance = Instance;
        return instance is null ? null : property.GetValue(instance);
    }

    /// <summary>
    /// Says whether a property of this target's object holds a value before the bind.
    /// </summary>
    /// <param name="held">The value the property holds.</param>
    /// <returns>Whether it holds one; <see langword="null" /> when the finder can't tell.</returns>
    private bool? HoldsPropertyValue(Lazy<object?> held)
    {
        if (Instance is null)
        {
            return null;
        }

        return held.Value is not null;
    }

    /// <summary>
    /// Finds the object the binder binds a property's child keys onto: the value it holds, or, for a property that
    /// holds none, the instance the binder creates from the keys of its constructor's parameters and assigns through
    /// its setter.
    /// </summary>
    /// <param name="member">The property's member.</param>
    /// <param name="section">The configuration section of the property's key.</param>
    /// <param name="held">The value the property holds.</param>
    /// <returns>The object; <see langword="null" /> when there is none or the finder can't tell.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private object? FindPropertyInstance(
        ConfigurationMember member,
        IConfigurationSection section,
        Lazy<object?> held
    )
    {
        if (held.Value is { } value)
        {
            return value;
        }

        if (Instance is null || !member.HasSetter)
        {
            return null;
        }

        return ConfigurationElementProbe.Create(section, member.MemberType);
    }
}
