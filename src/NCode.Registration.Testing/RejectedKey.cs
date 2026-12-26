// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Testing;

/// <summary>
/// A configuration key that strict binding rejected, read from a line of the message of the exception it threw.
/// </summary>
/// <param name="Path">The full configuration path of the key, such as <c>Queue:Capcity</c>.</param>
/// <param name="Reason">
/// Why the key was rejected, or <see langword="null"/> when its line gives no reason, as a line of
/// <c>ThrowOnUnknownChildren</c> does.
/// </param>
/// <seealso href="/guides/test-a-library-registration/"/>
public sealed record RejectedKey(string Path, string? Reason);
