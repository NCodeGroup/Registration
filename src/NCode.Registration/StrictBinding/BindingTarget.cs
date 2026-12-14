// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// The object that the configuration binder binds a section's child keys onto, read only when a check of the mismatch
/// finder needs it: the instance bound, the value a property holds before the bind, or an instance the binder creates.
/// </summary>
/// <param name="hasInstance">Whether the binder binds onto an instance that already exists.</param>
/// <param name="findHoldsValue">Finds whether the property holds a value, or null when the finder can't tell.</param>
/// <param name="findInstance">Finds the object the child keys bind onto, or null when none or unknown.</param>
// See ADR-1018 decisions 3, 5 and 6.
internal class BindingTarget(
    bool hasInstance,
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
        new(hasInstance: true, static () => true, () => instance);

    /// <summary>
    /// Creates the target of a section whose object the binder creates, such as an element of a collection or a
    /// parameter of a constructor.
    /// </summary>
    /// <param name="type">The type the binder creates.</param>
    /// <returns>The target, which holds no value before the bind.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public static BindingTarget Created(Type type) =>
        new(
            hasInstance: false,
            static () => false,
            () => ConfigurationElementProbe.CreateEmpty(type)
        );

    /// <summary>
    /// Gets whether the binder binds onto an instance that already exists, so it never calls a constructor.
    /// </summary>
    public bool HasInstance { get; } = hasInstance;

    /// <summary>
    /// Gets whether the section's property holds a value before the bind: <see langword="null" /> when the finder can't
    /// tell, as for a property of an object it can't create.
    /// </summary>
    public bool? HoldsValue => HoldsValueSource.Value;

    /// <summary>
    /// Gets the object the binder binds the section's child keys onto: the value held, or an instance the binder
    /// creates with its constructor alone; <see langword="null" /> when there is none or the finder can't tell.
    /// </summary>
    public object? Instance => InstanceSource.Value;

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
    /// <returns>The member's target, which reads the member only when a check needs it.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    public BindingTarget ForMember(ConfigurationMember member)
    {
        if (member.Property is not { } property)
        {
            // The binder creates the value of a constructor parameter from its keys.
            return Created(member.MemberType);
        }

        var held = new Lazy<object?>(() => ReadProperty(property));
        return new BindingTarget(
            hasInstance: !member.HasSetter,
            () => HoldsPropertyValue(held),
            () => FindPropertyInstance(member, held)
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
    /// holds none, the instance the binder creates and assigns through its setter.
    /// </summary>
    /// <param name="member">The property's member.</param>
    /// <param name="held">The value the property holds.</param>
    /// <returns>The object; <see langword="null" /> when there is none or the finder can't tell.</returns>
    [RequiresUnreferencedCode(StrictBindingRequirements.UnreferencedCodeMessage)]
    [RequiresDynamicCode(StrictBindingRequirements.DynamicCodeMessage)]
    private object? FindPropertyInstance(ConfigurationMember member, Lazy<object?> held)
    {
        if (held.Value is { } value)
        {
            return value;
        }

        if (Instance is null || !member.HasSetter)
        {
            return null;
        }

        return ConfigurationElementProbe.CreateEmpty(member.MemberType);
    }
}
