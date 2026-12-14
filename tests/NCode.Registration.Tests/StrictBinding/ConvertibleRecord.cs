// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel;

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor and whose <see cref="TypeConverter" /> says it
/// converts from a string, so the binder takes a key's own value as one of it, with an amount setter that throws for a
/// negative amount.
/// </summary>
/// <param name="Size">The size, which a configuration key can name.</param>
[TypeConverter(typeof(StringConverter))]
internal sealed record ConvertibleRecord(int Size)
{
    /// <summary>
    /// Gets or sets the amount, which must not be negative.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The amount set is negative.</exception>
    public int Amount
    {
        get;
        set => field = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }
}
