# 1021. BindStrictly reads the value a dictionary holds under each key as the binder does

- **Status:** Accepted (amended by 1022 and 1023)
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1016, 1019 and 1020

## Context

`BindStrictly` lists every key of a section that the bound type can't take in one exception (ADR-1013, ADR-1016) that
holds no configuration value (ADR-1017). Its mismatch finder binds each element alone (ADR-1016), compares the keys
under an object a property holds with that object's own type (ADR-1018, ADR-1020), and lists each key under a held
collection that can't be added to (ADR-1019). An experiment on 2026-12-14, with the binder version
`Directory.Packages.props` pins and `ErrorOnUnknownConfiguration` unset, binds keys under each kind of dictionary
ADR-1019 covers, a `SortedDictionary<TKey, TValue>` and nested dictionaries, holding a record, an interface value, a
collection, a struct, an object whose setter throws or null, under a key each holds and one it doesn't, at depth and in
an element. It shows:

- the binder converts each key, an enum ignoring case, reads the value held under it with the `TryGetValue` of the
  dictionary's `IDictionary<TKey, TValue>`, and binds the key onto that value inside a `catch` that drops the key on any
  exception, such as one from `TryGetValue` or a setter;
- it binds onto a held value that isn't a value type by the properties of the value's own type, calling no constructor
  and assigning nothing: under a `Dictionary<string, SizeRecord>` holding `["a"] = new SizeRecord(1)`, whose `Size` has
  no setter, `Map:a:Size` binds nothing; under a `Dictionary<string, IShape>` the keys bind to the class it holds; under
  a `Dictionary<string, IList<int>>` holding `["a"] = new[] { 1 }`, `Lookup:a:0` is added to the array, which throws,
  and is dropped;
- it assigns through the indexer a value it creates for a key the dictionary holds none or null under, a value it
  converts, a copy of a held array or read-only collection interface, and a held value type, whose copy it binds; the
  indexer of a dictionary whose `ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly` is true, such as a
  `ReadOnlyDictionary<TKey, TValue>`, an `ImmutableDictionary<TKey, TValue>` or a `FrozenDictionary<TKey, TValue>`,
  throws on each assignment, which drops the key;
- for an `IReadOnlyDictionary<TKey, TValue>` property, with or without a setter, it binds into a
  `Dictionary<TKey, TValue>` copy of the held entries with the default comparer, which it assigns only through a setter;
  it reads every other dictionary with its own comparer.

## Decision

**The mismatch finder reads the value a dictionary holds under each configured key as the binder does and decides from
that value, never from the value type alone: the keys under a value the binder binds onto are compared with that value's
own type, as ADR-1020 compares a value a property holds, and a key whose value the binder creates is checked as ADR-1016
says.**

1. The finder converts each key as the binder does and reads the value held under it with the `TryGetValue` of the
   dictionary's `IDictionary<TKey, TValue>`; for an `IReadOnlyDictionary<TKey, TValue>` property it takes the first held
   entry whose key equals the converted key by default equality, as the copy does. A dictionary the property doesn't
   hold, or whose holder the finder can't tell (ADR-1020 decision 5), holds no value, and null is no value.
2. The value and child keys of a key under a held value are compared with that value's own type, at any depth and in an
   element, as ADR-1018 decision 8 and ADR-1020 decisions 1 and 3 compare a value a property holds: `Map:a:Size` above
   is `<property name> has no setter`, a collection the value is or holds is bound as ADR-1019 says, so `Lookup:a:0`
   above is `the held Int32[] can't be added to`, and a dictionary it is or holds is read by this decision. A held value
   is never checked as one the binder creates, so a held interface value is no mismatch.
3. A key the dictionary holds no value under is checked as a value the binder creates, as ADR-1016 decisions 2 and 5
   check an element.
4. In a dictionary the binder can't assign a value in, a key is a mismatch at its own path unless the binder keeps the
   held value: one that isn't a value type, under a value type that isn't an array or a read-only collection interface,
   for a key whose value the binder doesn't convert. The reason is `no property of <type name> takes this key` for a
   declared immutable, frozen or read-only dictionary type (ADR-1016 decision 3),
   `the held <type name> can't be added to` for a held dictionary whose `IsReadOnly` is true (ADR-1019 decision 3), and
   `<property name> has no setter` for the copy of an `IReadOnlyDictionary<TKey, TValue>` property with no setter
   (ADR-1019 decision 2). An indexer that refuses a value while `IsReadOnly` is false is read as one that takes it, as
   ADR-1019 decision 3 reads every collection.
5. An exception from `TryGetValue` propagates inside a `TargetInvocationException`, as a getter's does (ADR-1018
   decision 3), and one from enumerating a copied dictionary as the binder raises it. When it found no mismatch under a
   held value that is neither bound from a value nor a collection, the finder creates a copy of the value's type from
   its constructor's keys, as ADR-1020 decision 4 creates an object, binds the key onto the copy with
   `ConfigurationBinder.Bind`, and lets every exception but the binder's refusal to create an object inside the copy
   propagate, so a setter's exception, which the binder drops, propagates as for a property (ADR-1016 decision 4). The
   finder never binds onto the held value, and every value there converts, so no bind quotes a value (ADR-1017).
6. ADR-1016 decision 7, and its consequence that a dictionary holding an interface value under a configured key is
   reported, are replaced by decisions 1 to 3; its decision 3 holds for a dictionary as decision 4 says, and its
   decision 5 binds alone only a value the binder creates. ADR-1016's other decisions hold.
7. ADR-1019 decision 6 is replaced by decisions 1 and 2; ADR-1019's Context and decision 2, which say the binder binds
   no key into an `IReadOnlyDictionary<TKey, TValue>` property with no setter, and its decision 3 hold for a dictionary
   as decision 4 says. ADR-1019's other decisions hold.
8. ADR-1020 decision 6 is replaced by decisions 1 and 2, and its decision 8 covers a value a dictionary holds through
   decision 2. ADR-1020's other decisions, ADR-1017 and ADR-1018 hold.

## Options considered

- **The value type alone, as for a value the binder creates.** Rejected: it lists a held interface value that binds, and
  misses a key dropped under a held value.
- **The key bound onto the held value.** Rejected: it changes the caller's object before the bind, also when another key
  is a mismatch, and adds the keys of a collection the value holds twice.
- **Every key of a read-only dictionary a mismatch.** Rejected: a configuration that binds would fail.
- Each value read as the binder reads it, and a setter's exception raised on a copy (chosen).

## Consequences

- One start lists each key the binder drops under a value a dictionary holds, such as `Map:a:Size` and `Lookup:a:0`, and
  a held interface value binds its keys. ADR-1019's consequence on a collection inside a value a dictionary holds, and
  ADR-1020's known gap, close.
- Before the bind, the finder calls `TryGetValue`, or enumerates a copied dictionary, once for each configured key, and
  creates a copy of each held value whose keys hold no mismatch, so that type's constructor and setters run once more,
  as an element's do.
- Known gap: when its constructor's keys can't create a copy of a held value's type, such as a
  `record Endpoint(string Host)` with no `Host` key, an exception a setter of the held value throws is dropped with its
  key ([#75](https://github.com/NCodeGroup/Registration/issues/75)).
- Smell: a dictionary initialized with a value whose properties only its constructor sets, configured with keys for that
  constructor.

## References

- `src/NCode.Registration/StrictBinding/ConfigurationMismatchFinder.cs`,
  `src/NCode.Registration/StrictBinding/CollectionTarget.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md),
  [ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md),
  [ADR-1018](1018-bindstrictly-reports-a-property-whose-type-the-binder-cant-create-by-its-key-path-as-it-reports-an-element.md),
  [ADR-1019](1019-bindstrictly-reports-each-key-under-a-held-collection-that-cant-be-added-to.md),
  [ADR-1020](1020-bindstrictly-compares-the-keys-under-an-object-a-property-holds-with-that-objects-own-properties.md).
- [#72](https://github.com/NCodeGroup/Registration/issues/72),
  [#74](https://github.com/NCodeGroup/Registration/issues/74).
