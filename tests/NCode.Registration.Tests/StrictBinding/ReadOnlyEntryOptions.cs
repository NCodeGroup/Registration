// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose dictionary properties hold values in dictionaries that the configuration binder can't assign a value
/// in: some that it binds onto the values of, and some that it copies.
/// </summary>
internal sealed class ReadOnlyEntryOptions
{
    /// <summary>
    /// Gets or sets the shapes, a read-only dictionary held as a dictionary that holds a circle under a.
    /// </summary>
    public IDictionary<string, CircleShape> Shapes { get; set; } =
        new Dictionary<string, CircleShape> { ["a"] = new() }.AsReadOnly();

    /// <summary>
    /// Gets or sets the declared shapes, a read-only dictionary held as its own type that holds a circle under a.
    /// </summary>
    public ReadOnlyDictionary<string, CircleShape> Declared { get; set; } =
        new Dictionary<string, CircleShape> { ["a"] = new() }.AsReadOnly();

    /// <summary>
    /// Gets or sets the immutable sizes, an immutable dictionary that holds a record under a.
    /// </summary>
    public ImmutableDictionary<string, SizeRecord> Immutable { get; set; } =
        new Dictionary<string, SizeRecord> { ["a"] = new(1) }.ToImmutableDictionary();

    /// <summary>
    /// Gets or sets the frozen counters, a frozen dictionary that holds a value type under a.
    /// </summary>
    public FrozenDictionary<string, CounterStruct> Frozen { get; set; } =
        new Dictionary<string, CounterStruct> { ["a"] = new() }.ToFrozenDictionary();

    /// <summary>
    /// Gets the shared shapes, a read-only dictionary held by a property with no setter that holds a circle under a,
    /// which the binder binds onto.
    /// </summary>
    public IReadOnlyDictionary<string, CircleShape> Shared { get; } =
        new Dictionary<string, CircleShape> { ["a"] = new() };

    /// <summary>
    /// Gets or sets the copied sizes, a read-only dictionary that compares its keys case-insensitively and holds a
    /// record under the key A, which the binder copies into a dictionary of its own.
    /// </summary>
    public IReadOnlyDictionary<string, SizeRecord> Copied { get; set; } =
        new Dictionary<string, SizeRecord>(StringComparer.OrdinalIgnoreCase) { ["A"] = new(1) };

    /// <summary>
    /// Gets or sets the objects, a read-only dictionary held as a dictionary of objects that holds a circle under a,
    /// which the binder binds the child keys of a onto, and to which it assigns the value of a through the indexer.
    /// </summary>
    public IDictionary<string, object> Objects { get; set; } =
        new Dictionary<string, object> { ["a"] = new CircleShape() }.AsReadOnly();

    /// <summary>
    /// Gets or sets the names, a read-only dictionary held as a dictionary of strings that holds a string under a, to
    /// which the binder assigns the value of a through the indexer.
    /// </summary>
    public IDictionary<string, string> Names { get; set; } =
        new Dictionary<string, string> { ["a"] = "x" }.AsReadOnly();

    /// <summary>
    /// Gets or sets the arrays, a read-only dictionary held as a dictionary of arrays that holds an array under a,
    /// which the binder copies and assigns through the indexer.
    /// </summary>
    public IDictionary<string, int[]> Arrays { get; set; } =
        new Dictionary<string, int[]> { ["a"] = [1] }.AsReadOnly();

    /// <summary>
    /// Gets or sets the read-only lists, a read-only dictionary held as a dictionary of read-only lists that holds a
    /// list under a, which the binder copies and assigns through the indexer.
    /// </summary>
    public IDictionary<string, IReadOnlyList<int>> Lists { get; set; } =
        new Dictionary<string, IReadOnlyList<int>> { ["a"] = [1] }.AsReadOnly();
}
