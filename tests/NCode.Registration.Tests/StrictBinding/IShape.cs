// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// An interface, which the configuration binder can't create, for a property or an element of a test's options.
/// </summary>
internal interface IShape
{
    /// <summary>
    /// Gets or sets the radius, which a configuration key can name.
    /// </summary>
    int Radius { get; set; }
}
