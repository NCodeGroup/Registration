// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options that hold no <see cref="TaggedRecord" /> before the bind, so the configuration binder creates each one
/// through its constructor: as a property, as an element, as a constructor parameter and at depth.
/// </summary>
internal sealed class TaggedRecordOptions
{
    /// <summary>
    /// Gets or sets the tagged record, which holds no value until the binder creates one.
    /// </summary>
    public TaggedRecord? Tagged { get; set; }

    /// <summary>
    /// Gets or sets the tagged records, each an element that the binder creates.
    /// </summary>
    public List<TaggedRecord> Items { get; set; } = [];

    /// <summary>
    /// Gets or sets the wrapper, whose constructor parameter is a tagged record.
    /// </summary>
    public TaggedRecordWrapper? Wrapper { get; set; }

    /// <summary>
    /// Gets or sets the nested options, which hold no value until the binder creates them.
    /// </summary>
    public TaggedRecordOptions? Nested { get; set; }
}
