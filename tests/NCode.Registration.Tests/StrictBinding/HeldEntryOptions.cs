// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose dictionary properties hold values from their initializers, which the configuration binder reads with
/// <c>TryGetValue</c> and binds onto, or replaces when it can't.
/// </summary>
internal sealed class HeldEntryOptions
{
    /// <summary>
    /// Gets or sets the sizes, a dictionary that holds a record whose size has no setter.
    /// </summary>
    public Dictionary<string, SizeRecord> Sizes { get; set; } = new() { ["a"] = new(1) };

    /// <summary>
    /// Gets or sets the shapes, a dictionary of an interface that holds a circle, which the binder binds onto by the
    /// circle's own type.
    /// </summary>
    public Dictionary<string, IShape> Shapes { get; set; } = new() { ["a"] = new CircleShape() };

    /// <summary>
    /// Gets or sets the lookup, a dictionary of lists that holds an array, which the binder can't add to, and a list,
    /// which it adds to.
    /// </summary>
    public Dictionary<string, IList<int>> Lookup { get; set; } =
        new() { ["a"] = new[] { 1 }, ["list"] = new List<int>() };

    /// <summary>
    /// Gets or sets the counters, a dictionary that holds a value type, which the binder replaces with a new one.
    /// </summary>
    public Dictionary<string, CounterStruct> Counters { get; set; } = new() { ["a"] = new() };

    /// <summary>
    /// Gets or sets the days, a dictionary keyed by an enumeration that holds a record under Monday.
    /// </summary>
    public Dictionary<DayOfWeek, SizeRecord> Days { get; set; } =
        new() { [DayOfWeek.Monday] = new(1) };

    /// <summary>
    /// Gets or sets the any-case sizes, a dictionary that compares its keys without case and holds a record under
    /// the key A.
    /// </summary>
    public Dictionary<string, SizeRecord> AnyCase { get; set; } =
        new(StringComparer.OrdinalIgnoreCase) { ["A"] = new(1) };

    /// <summary>
    /// Gets or sets the groups, a dictionary of dictionaries that holds a dictionary, which holds a record.
    /// </summary>
    public Dictionary<string, Dictionary<string, SizeRecord>> Groups { get; set; } =
        new() { ["a"] = new() { ["b"] = new(1) } };

    /// <summary>
    /// Gets or sets the guarded options, a dictionary that holds an object whose port setter throws.
    /// </summary>
    public Dictionary<string, GuardedOptions> Guarded { get; set; } = new() { ["a"] = new() };

    /// <summary>
    /// Gets or sets the empty shapes, a dictionary of an interface that holds null under a key.
    /// </summary>
    public Dictionary<string, IShape?> Empty { get; set; } = new() { ["a"] = null };
}
