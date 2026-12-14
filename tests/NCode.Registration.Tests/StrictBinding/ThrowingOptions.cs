// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose parameterless constructor throws, as a constructor the caller owns can.
/// </summary>
internal sealed class ThrowingOptions
{
    /// <summary>
    /// Throws, so the options are never created.
    /// </summary>
    /// <exception cref="NotSupportedException">Always.</exception>
    public ThrowingOptions() => throw new NotSupportedException("The options can't be made.");

    /// <summary>
    /// Gets or sets the port, which a configuration key can name.
    /// </summary>
    public int Port { get; set; }
}
