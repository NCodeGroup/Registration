// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// An abstract class, which the configuration binder can't create, for a property or an element of a test's options.
/// </summary>
internal abstract class ShapeBase
{
    /// <summary>
    /// Gets or sets the radius, which a configuration key can name.
    /// </summary>
    public int Radius { get; set; }
}
