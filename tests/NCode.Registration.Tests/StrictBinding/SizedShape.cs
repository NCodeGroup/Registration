// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A <see cref="ShapeBase" /> whose size only its constructor sets, for a property whose declared type is the base
/// class and whose value is of this type.
/// </summary>
/// <param name="size">The size, which only the constructor sets.</param>
internal sealed class SizedShape(int size) : ShapeBase
{
    /// <summary>
    /// Gets the size, which has no setter.
    /// </summary>
    public int Size { get; } = size;
}
