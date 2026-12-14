// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options with two properties of type <see cref="SizeRecord" />, one that holds a value and one that holds none, for a
/// property or an element of a test's options.
/// </summary>
internal sealed class RecordHolder
{
    /// <summary>
    /// Gets or sets the held size, a <see cref="SizeRecord" /> from its initializer.
    /// </summary>
    public SizeRecord Held { get; set; } = new(1);

    /// <summary>
    /// Gets or sets the missing size, which holds no value until one is set.
    /// </summary>
    public SizeRecord? Missing { get; set; }
}
