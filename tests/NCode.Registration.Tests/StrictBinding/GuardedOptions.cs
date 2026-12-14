// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose setter throws for a port that isn't positive, as a setter the caller owns can.
/// </summary>
internal sealed class GuardedOptions
{
    /// <summary>
    /// Gets or sets the port, which must be positive.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The port set isn't positive.</exception>
    public int Port
    {
        get;
        set => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;
}
