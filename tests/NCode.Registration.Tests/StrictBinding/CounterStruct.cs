// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A value type with one settable property, for a property of a test's options that holds a value type.
/// </summary>
internal struct CounterStruct
{
    /// <summary>
    /// Gets or sets the count, which a configuration key can name.
    /// </summary>
    public int Count { get; set; }
}
