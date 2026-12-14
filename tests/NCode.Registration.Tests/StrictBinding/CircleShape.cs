// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A class that implements <see cref="IShape" />, which the configuration binder can create, for a value that a
/// property of a test's options holds.
/// </summary>
internal sealed class CircleShape : IShape
{
    /// <summary>
    /// Gets or sets the radius, which a configuration key can name.
    /// </summary>
    public int Radius { get; set; }

    /// <summary>
    /// Gets or sets the color, which a configuration key can name, though <see cref="IShape" /> has no such property.
    /// </summary>
    public string? Color { get; set; }
}
