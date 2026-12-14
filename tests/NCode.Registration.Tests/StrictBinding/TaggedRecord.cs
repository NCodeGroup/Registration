// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// A record that the configuration binder binds through its constructor and whose list properties hold, from their
/// initializers, a list it can't add to, a list it adds to, and no list.
/// </summary>
/// <param name="Count">The count, which a configuration key can name.</param>
internal sealed record TaggedRecord(int Count)
{
    /// <summary>
    /// Gets or sets the tags, an array held as a list, which the binder can't add to.
    /// </summary>
    public IList<int> Tags { get; set; } = new[] { 1 };

    /// <summary>
    /// Gets or sets the added numbers, a list held as a list, which the binder adds to.
    /// </summary>
    public IList<int> Added { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the missing numbers, which hold no list until the binder creates one.
    /// </summary>
    public IList<int>? Missing { get; set; }
}
