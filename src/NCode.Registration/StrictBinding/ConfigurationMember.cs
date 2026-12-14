// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;

namespace NCode.Registration.StrictBinding;

/// <summary>
/// A member of a bound type that a configuration key binds to: a property, or a parameter of the constructor the
/// binder creates the type with.
/// </summary>
/// <param name="Name">The member's name, as the type declares it.</param>
/// <param name="MemberType">The type the key's value or child keys bind to.</param>
/// <param name="HasSetter">Whether the binder can assign the member a value.</param>
/// <param name="Property">The property; null for a constructor parameter, which holds no value before the bind.</param>
internal readonly record struct ConfigurationMember(
    string Name,
    Type MemberType,
    bool HasSetter,
    PropertyInfo? Property
);
