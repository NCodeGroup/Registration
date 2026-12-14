// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A dictionary whose <c>TryGetValue</c> throws, as a caller's can, for a test of a value the configuration binder
/// reads from a dictionary.
/// </summary>
// IDictionary is listed again so the explicit TryGetValue below re-implements the one the binder calls (CS0540).
internal sealed class ThrowingLookup
    : Dictionary<string, CircleShape>,
        IDictionary<string, CircleShape>
{
    /// <summary>
    /// Throws, as <c>TryGetValue</c> of a caller's dictionary can.
    /// </summary>
    /// <param name="key">The key to look up.</param>
    /// <param name="value">Never set.</param>
    /// <returns>Never returns.</returns>
    bool IDictionary<string, CircleShape>.TryGetValue(
        string key,
        [MaybeNullWhen(false)] out CircleShape value
    ) => throw new NotSupportedException("The lookup fails.");
}
