// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record whose size only its constructor sets, so a configuration key under an object that holds one is a key the
/// binder drops.
/// </summary>
/// <param name="Size">The size, which only the constructor sets.</param>
internal sealed record SizeRecord(int Size)
{
    /// <summary>
    /// Gets the size, which has no setter.
    /// </summary>
    public int Size { get; } = Size;
}
