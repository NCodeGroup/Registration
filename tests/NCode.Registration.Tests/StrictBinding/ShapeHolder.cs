// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options with two properties of an interface type, one that holds no value and one that holds a
/// <see cref="CircleShape" />, for a property or an element of a test's options.
/// </summary>
internal sealed class ShapeHolder
{
    /// <summary>
    /// Gets or sets the shape, which holds no value until one is set.
    /// </summary>
    public IShape? Shape { get; set; }

    /// <summary>
    /// Gets or sets the held shape, a <see cref="CircleShape" /> from its initializer.
    /// </summary>
    public IShape Held { get; set; } = new CircleShape();
}
