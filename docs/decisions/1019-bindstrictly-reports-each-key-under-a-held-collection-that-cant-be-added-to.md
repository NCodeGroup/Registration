# 1019. BindStrictly reports each key under a held collection that can't be added to

- **Status:** Accepted (amended by 1020 and 1021)
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1018

## Context

`BindStrictly` reports every mismatch of a section in one exception, each by its full key path (ADR-1013), so that no
key of a bound section is dropped silently (ADR-1016), reads the value a property holds before the bind with its getter
(ADR-1018 decision 3), and throws no exception that holds a configuration value (ADR-1017); the References link them.
An experiment on 2026-12-14, with the binder version `Directory.Packages.props` pins and `ErrorOnUnknownConfiguration`
unset, binds one key under a property of each collection interface, with a setter and without one, that holds an
array, an `ArraySegment<T>`, a `ReadOnlyCollection<T>`, a `List<T>`, an `ImmutableArray<T>`, an `ImmutableList<T>`, a
`HashSet<T>`, a `ReadOnlySet<T>`, a `FrozenSet<T>`, an `ImmutableHashSet<T>`, a `Dictionary<TKey, TValue>`, a
`ReadOnlyDictionary<TKey, TValue>`, a `FrozenDictionary<TKey, TValue>`, an `ImmutableDictionary<TKey, TValue>` or
null, on the bound object, at depth and as a property of a list element. It shows:

- the binder chooses how it binds a section's child keys by the type of the section's property, constructor parameter
  or element, never by the type of the value the property holds: the keys under an `object` property that holds a
  `List<T>` bind to the list's properties, so a key such as `0` binds nothing;
- for an array, `IEnumerable<T>`, `IReadOnlyCollection<T>`, `IReadOnlyList<T>`, `IReadOnlySet<T>` or
  `IReadOnlyDictionary<TKey, TValue>` property with a setter, it copies what the property holds into an array, a
  `HashSet<T>` or a `Dictionary<TKey, TValue>` of its own, adds every key and assigns the copy, whatever the property
  holds; with no setter, it binds no key;
- for every other collection type, such as `IList<T>`, `ICollection<T>`, `ISet<T>`, `IDictionary<TKey, TValue>`,
  `List<T>` and `Collection<T>`, it adds each key to the collection the property holds, through `ICollection<T>.Add`
  or the `IDictionary<TKey, TValue>` indexer, with a setter or without one, and creates a collection only for a
  property with a setter that holds null;
- adding to a collection whose `ICollection<T>.IsReadOnly` is true throws `NotSupportedException`, which the binder
  catches, dropping the key with its value and child keys and raising nothing; an array, an `ArraySegment<T>`, a
  `ReadOnlyCollection<T>`, an `ImmutableArray<T>`, an `ImmutableList<T>`, a `Collection<T>` over an array, a
  `ReadOnlySet<T>`, a `FrozenSet<T>`, an `ImmutableHashSet<T>`, a `ReadOnlyDictionary<TKey, TValue>`, a
  `FrozenDictionary<TKey, TValue>` and an `ImmutableDictionary<TKey, TValue>`, empty or not, report `IsReadOnly` as
  true, while a `List<T>`, a `HashSet<T>`, a `Dictionary<TKey, TValue>` and a `Collection<T>` over a list report it
  false and take every key;
- the binder binds the same way at any depth and for a property of a list element, which it creates with its
  constructor, so the property's initializer gives the property the value it holds;
- an array bound as the instance itself, which the binder can't assign, takes no key;
- an `ISet<T>` or `IReadOnlySet<T>` of anything but `string` or an enum, and a dictionary keyed by anything but
  `string`, an enum or an integer type, take no key whatever the property holds, as ADR-1016 decision 3 says.

## Decision

**A key that the binder adds to a collection a property holds, when that collection can't be added to, is a mismatch
at its full key path with the reason `the held <type name> can't be added to`. The mismatch finder binds a collection
by the type of its section's property, as the binder does, and reads `ICollection<T>.IsReadOnly` of the collection
that property holds.**

1. The finder compares a section's child keys as the keys of a collection exactly when the type of the section's
   property, constructor parameter or element, or the type of the bound instance, is one the binder binds as a list,
   array, set or dictionary, and each reason for those keys names that type, except decision 3's. For any other type,
   ADR-1018 decision 8 holds: the child keys of a property that holds a value are compared with the value's own type,
   so a key under an `object` property that holds a list is a key no property of the list takes.
2. The binder adds the keys to the collection that the section's property or the bound instance holds, unless it
   assigns a copy: it copies what a property of an array, `IEnumerable<T>`, `IReadOnlyCollection<T>`,
   `IReadOnlyList<T>`, `IReadOnlySet<T>` or `IReadOnlyDictionary<TKey, TValue>` type with a setter holds. It binds no
   key into such a property with no setter, which the finder reports as `<property name> has no setter`, or into an
   array bound as the instance, which decision 3 reports.
3. When the collection that decision 2 adds the keys to reports `ICollection<T>.IsReadOnly` as true, through the
   `ICollection<T>` that the section's type is or implements, each key under the section is a mismatch with the reason
   `the held <type name> can't be added to`, where `<type name>` is the held collection's own type, named as ADR-1013
   decision 2 names a type: an array, a read-only wrapper, an immutable or frozen collection, or any collection of the
   caller's that is read-only. A key that ADR-1016 decision 3 already reports, of a set or dictionary the binder binds
   no key of, or of a declared immutable, frozen or read-only collection type, keeps that reason. The finder compares
   nothing under such a key and binds no element of it alone, since the binder drops it whole. The mismatch is listed
   in the same exception and order as every other mismatch, and the message never holds a value.
4. A held collection that reports `IsReadOnly` as false, a property with a setter that holds null, and a collection
   the binder copies take every key, so none of their keys is a mismatch for that reason: their elements are compared
   and bound alone as ADR-1016 says.
5. The finder reads `IsReadOnly` only for a section with child keys whose property holds a value, after it reads that
   value with the getter as ADR-1018 decision 3 says, and an exception that `IsReadOnly` throws propagates inside a
   `TargetInvocationException`, as a getter's does: it comes from code the caller owns.
6. The rule holds wherever the finder reads what a property holds (ADR-1018 decision 3): on the bound instance, on an
   object that a property holds, and on an object the binder creates, such as a list element. Inside an object the
   finder can't create without keys, it can't tell what a property holds (ADR-1018 decision 6), and a value that a
   dictionary already holds under a key is checked as one the binder creates (ADR-1016 decision 7), so a collection
   held there isn't read.
7. ADR-1018 decision 8 holds for a type the binder doesn't bind as a collection, as decision 1 says. ADR-1018's other
   decisions, ADR-1016 and ADR-1017 hold.

## Options considered

- **A list of read-only collection types, as for a declared immutable, frozen or read-only type.** Rejected: an
  array, an `ArraySegment<T>`, a `Collection<T>` over an array and a collection the caller writes can't be added to
  without being of a listed type, while `IsReadOnly` is the contract that `ICollection<T>.Add` keeps.
- **The held value's type for every check, collections included.** Rejected: the binder binds by the property's type,
  so a read-only collection that a read-only interface property with a setter holds takes every key, as a copy, and a
  list that an `object` property holds takes none.
- **The property's section bound alone, as an element's is.** Rejected: a section bound alone fills a collection of
  its own and never reaches the held one, and the binder drops a key it can't add without raising anything.
- **One mismatch at the property's own path.** Rejected: the binder drops each key under it, and a declared immutable,
  frozen or read-only collection already lists each key.
- Each key under a held collection that reports `IsReadOnly`, with each collection compared by its property's type
  (chosen).

## Consequences

- One start lists each key that an array or a read-only collection held by a list, set or dictionary property drops,
  with every other mismatch.
- A property of a read-only collection interface with a setter takes every key, whatever it holds.
- Before the bind, the finder reads `IsReadOnly` of each held collection whose section has child keys, running that
  collection's code once more.
- A collection that a property holds inside an object of a type bound through its constructor, or inside a value
  that a dictionary already holds, drops a key it can't add without a report.
- Smell: an `IList<T>` or `ICollection<T>` property initialized with an array or an immutable collection and meant to
  take configured elements.

## References

- `src/NCode.Registration/StrictBinding/ConfigurationMismatchFinder.cs`,
  `src/NCode.Registration/StrictBinding/BoundTypeRules.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md),
  [ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md),
  [ADR-1018](1018-bindstrictly-reports-a-property-whose-type-the-binder-cant-create-by-its-key-path-as-it-reports-an-element.md).
- `docs/site/guides/bind-configuration-strictly.mdx`.
- [#68](https://github.com/NCodeGroup/Registration/issues/68).
