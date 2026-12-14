# 1023. BindStrictly binds a key's child keys by its object's properties and its value by conversion, whatever its type

- **Status:** Accepted
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1013, 1018, 1020 and 1021

## Context

`BindStrictly` lists every key of a section that the bound type can't take in one exception (ADR-1013, ADR-1016)
that holds no configuration value (ADR-1017). Its mismatch finder compares the child keys under a held object with
that object's own properties (ADR-1018 decision 8, ADR-1020) and tells a type bound from a value by its
`TypeConverter`, as the binder does. An experiment on 2026-12-14, with the binder version `Directory.Packages.props`
pins and `ErrorOnUnknownConfiguration` unset, on properties of `object`, `string`, `Uri`, an enum, `Nullable<T>`,
`System.Drawing.Point` and a `TypeConverter` class, with a setter or none, holding an object or none, at depth, in an
element and in a dictionary, shows:

- the binder converts a key's own value alone: for a key with a value, of `object` or a type its `TypeConverter`
  converts from a string, it converts the value and drops the key's child keys; for a key of any other type with a
  value and child keys, it binds the child keys and drops the value;
- for a key with child keys and no value, it binds them to the properties of the object it binds onto, whatever
  converter the type has: the object a property holds, one it creates through the type's constructor, an `Object`
  with no property for `object`, and a value a dictionary holds, so `public object Value { get; } = new Retry();`
  takes `Mail:Value:Count`, and a `List<Point>` takes `Points:0:X`;
- a property with no setter that holds no object, or whose type is a value type, binds none of its child keys, and
  for a type it can't create from them, such as `Uri`, it raises its refusal for a property and drops an element;
  neither `Uri` nor `string` has a property with a setter, so no child key under them binds either way.

## Decision

**The binder's converter applies to a key's own value alone, so the finder compares a key's child keys with the
properties of the object they bind onto whatever its type, and a key that has both a value and child keys, of which
the binder keeps one and drops the other, is a mismatch.**

1. A property with no setter whose type isn't a value type, `object` and a type the binder converts from a string
   included, takes the child keys that name the properties of the object it holds, as ADR-1020 decision 1 says, at
   any depth and in an element: `Mail:Value:Count` above is no mismatch, a key the object's type has no property for
   is `no property of <type name> takes this key` at its full path, naming the object's own type, and the child keys
   of such a property that holds no object are `<property name> has no setter` at its path (ADR-1018 decision 5).
2. A key with child keys and no value is compared, wherever it is, with the properties of the type the binder binds it
   by, whatever converter that type has: the held object's own type (ADR-1018 decision 8), or the declared type of an
   object the binder creates, whose constructor's parameters ADR-1020 decision 2 maps. ADR-1018 decisions 1 and 4
   check such a property that holds no value, and ADR-1021 decision 5 and ADR-1022 a value a dictionary holds.
3. A key with a value and child keys, of a type the binder converts the value to, is the mismatch
   `<type name> is bound from a value, not child keys` at its full path, besides any mismatch of the value. Of any
   other type, a value that isn't empty is the mismatch `<type name> is bound from child keys, not a value` at the
   key's path, as ADR-1013 decision 1 gives it without child keys, and the child keys are compared by decision 2; an
   empty value is no mismatch (ADR-1018 decision 2). ADR-1013 decision 2's reasons include the first, and its
   decision 1 holds for a value with child keys too.
4. ADR-1020 decision 1 holds for every type that isn't a value type, as decision 1 says. ADR-1018's Context, where
   `object` and a type its `TypeConverter` converts from a string bind from a value, holds for a key with a value,
   and ADR-1018 decision 2 checks a property of such a type whose key has child keys and no value. ADR-1021 decision
   5 copies a held value whatever converter its type has, once decision 3 finds no mismatch in its key. Their other
   decisions hold.

## Options considered

- **A type converted from a string never takes child keys.** Rejected: `Mail:Value:Count` above would be reported.
- **A key with a value and child keys judged by one of them.** Rejected: the binder drops the other silently.
- Child keys compared with their object's properties whatever its type, and a key with both reported (chosen).

## Consequences

- One start binds child keys under a no-setter `object` property that holds an object and under any value of a type
  converted from a string, and lists a key with both a value and child keys, such as two environment variables give.
- Such a type that the binder can't create for child keys its properties take, such as a record whose constructor's
  key is missing, is `<type name> can't be created from configuration`. A child key that no property with a setter
  takes is a mismatch of its own instead, such as `Host has no setter` at `Address:Host` under a `Uri` property and
  `Length has no setter` under a `string` one, and the type's refusal isn't listed beside it.
- Smell: a property declared `object`, with no setter, configured with child keys; declare the object's own type.

## References

- `src/NCode.Registration/StrictBinding/ConfigurationMismatchFinder.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md),
  [ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md),
  [ADR-1018](1018-bindstrictly-reports-a-property-whose-type-the-binder-cant-create-by-its-key-path-as-it-reports-an-element.md),
  [ADR-1020](1020-bindstrictly-compares-the-keys-under-an-object-a-property-holds-with-that-objects-own-properties.md),
  [ADR-1021](1021-bindstrictly-reads-the-value-a-dictionary-holds-under-each-key-as-the-binder-does.md),
  [ADR-1022](1022-bindstrictly-checks-the-keys-under-a-value-a-dictionary-holds-on-a-copy-and-reports-a-value-it-cant-copy.md).
- `docs/site/guides/bind-configuration-strictly.mdx`.
- [#77](https://github.com/NCodeGroup/Registration/issues/77).
