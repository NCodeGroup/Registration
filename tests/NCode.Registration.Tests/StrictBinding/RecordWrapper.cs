// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor and that holds a <see cref="SizeRecord" />.
/// </summary>
/// <param name="Count">The count, which a configuration key can name.</param>
internal sealed record RecordWrapper(int Count)
{
    /// <summary>
    /// Gets or sets the held size, a <see cref="SizeRecord" /> from its initializer.
    /// </summary>
    public SizeRecord Held { get; set; } = new(1);
}
