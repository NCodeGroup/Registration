// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Collections.ObjectModel;

namespace NCode.Registration.Tests.StrictBinding;

/// <summary>
/// Options whose collection properties hold collections from their initializers: some that the configuration binder
/// adds keys to and can't, since they are read-only, and some it adds keys to, copies or creates.
/// </summary>
internal sealed class HeldCollectionOptions
{
    /// <summary>
    /// Gets or sets the numbers, an array held as a list, which the binder can't add to.
    /// </summary>
    public IList<int> Numbers { get; set; } = new[] { 1 };

    /// <summary>
    /// Gets the fixed numbers, an array held as a list by a property with no setter, which the binder can't add to.
    /// </summary>
    public IList<int> Fixed { get; } = new[] { 1 };

    /// <summary>
    /// Gets or sets the counts, a read-only collection held as a collection, which the binder can't add to.
    /// </summary>
    public ICollection<int> Counts { get; set; } = ReadOnlyCollection<int>.Empty;

    /// <summary>
    /// Gets or sets the immutable numbers, an immutable array held as a list, which the binder can't add to.
    /// </summary>
    public IList<int> Immutable { get; set; } = ImmutableArray<int>.Empty;

    /// <summary>
    /// Gets or sets the wrapped numbers, a collection over an array, which the binder can't add to.
    /// </summary>
    public Collection<int> Wrapped { get; set; } = new(new[] { 1 });

    /// <summary>
    /// Gets or sets the tags, a read-only set held as a set, which the binder can't add to.
    /// </summary>
    public ISet<string> Tags { get; set; } = ReadOnlySet<string>.Empty;

    /// <summary>
    /// Gets or sets the ports, a read-only dictionary held as a dictionary, which the binder can't add to.
    /// </summary>
    public IDictionary<string, int> Ports { get; set; } = ReadOnlyDictionary<string, int>.Empty;

    /// <summary>
    /// Gets or sets the added numbers, a list held as a list, which the binder adds to.
    /// </summary>
    public IList<int> Added { get; set; } = new List<int>();

    /// <summary>
    /// Gets or sets the missing numbers, which hold no list until the binder creates one.
    /// </summary>
    public IList<int>? Missing { get; set; }

    /// <summary>
    /// Gets or sets the copied numbers, an immutable array held as a read-only list, which the binder copies into an
    /// array of its own.
    /// </summary>
    public IReadOnlyList<int> Copied { get; set; } = ImmutableArray.Create(1);

    /// <summary>
    /// Gets or sets the labels, a read-only set held as a read-only set, which the binder copies into a set of its own.
    /// </summary>
    public IReadOnlySet<string> Labels { get; set; } = ReadOnlySet<string>.Empty;

    /// <summary>
    /// Gets or sets the limits, a read-only dictionary held as a read-only dictionary, which the binder copies into a
    /// dictionary of its own.
    /// </summary>
    public IReadOnlyDictionary<string, int> Limits { get; set; } =
        ReadOnlyDictionary<string, int>.Empty;

    /// <summary>
    /// Gets or sets the codes, a set of integers held as a set, whose keys the binder binds none of.
    /// </summary>
    public ISet<int> Codes { get; set; } = new HashSet<int>();

    /// <summary>
    /// Gets or sets the boxed numbers, a list held as an object, which the binder binds by the list's properties.
    /// </summary>
    public object Boxed { get; set; } = new List<int>();
}
