// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options that hold <see cref="HeldCollectionOptions" /> at depth: in a property that holds a value, and as the
/// elements of a list, which the configuration binder creates with their initializers.
/// </summary>
internal sealed class HeldCollectionHolder
{
    /// <summary>
    /// Gets or sets the nested options, which hold a value from the initializer.
    /// </summary>
    public HeldCollectionOptions Nested { get; set; } = new();

    /// <summary>
    /// Gets or sets the options in a list, each created by the binder.
    /// </summary>
    public List<HeldCollectionOptions> Items { get; set; } = [];
}
