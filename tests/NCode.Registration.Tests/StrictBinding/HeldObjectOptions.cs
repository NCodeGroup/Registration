// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose properties are declared with types that the configuration binder converts a key's own value to, and
/// hold an object or none, with a setter or with none, at depth, in a list and in dictionaries.
/// </summary>
internal sealed class HeldObjectOptions
{
    /// <summary>
    /// Gets the value, an object with no setter holding a <see cref="CircleShape" />.
    /// </summary>
    public object Value { get; } = new CircleShape();

    /// <summary>
    /// Gets the empty value, an object with no setter that holds none.
    /// </summary>
    public object? Empty { get; }

    /// <summary>
    /// Gets the price, a <see cref="ConvertibleRecord" /> with no setter.
    /// </summary>
    public ConvertibleRecord Price { get; } = new(1);

    /// <summary>
    /// Gets or sets the held record.
    /// </summary>
    public ConvertibleRecord Held { get; set; } = new(1);

    /// <summary>
    /// Gets or sets the missing record, which holds none until set.
    /// </summary>
    public ConvertibleRecord? Missing { get; set; }

    /// <summary>
    /// Gets or sets the records.
    /// </summary>
    public List<ConvertibleRecord> Records { get; set; } = [];

    /// <summary>
    /// Gets or sets the map, which holds a <see cref="ConvertibleRecord" /> under a.
    /// </summary>
    public Dictionary<string, ConvertibleRecord> Map { get; set; } = new() { ["a"] = new(1) };

    /// <summary>
    /// Gets or sets the boxes, which hold a <see cref="GuardedOptions" /> under a.
    /// </summary>
    public Dictionary<string, object> Boxes { get; set; } = new() { ["a"] = new GuardedOptions() };

    /// <summary>
    /// Gets or sets the nested options, which the binder creates.
    /// </summary>
    public HeldObjectOptions? Nested { get; set; }

    /// <summary>
    /// Gets or sets the options in a list.
    /// </summary>
    public List<HeldObjectOptions> Items { get; set; } = [];
}
