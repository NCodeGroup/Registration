# 1020. BindStrictly compares the keys under an object a property holds with that object's own properties

- **Status:** Accepted (amended by 1021 and 1023)
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1018 and 1019

## Context

`BindStrictly` lists every key of a section that the bound type can't take, by its full key path, in one exception, so
that no key is dropped silently (ADR-1013, ADR-1016), and none of its exceptions holds a configuration value (ADR-1017);
its mismatch finder reads the value a property holds before the bind and compares the keys under a held value with the
value's own type (ADR-1018), and lists each key under a collection that a property holds and that can't be added to
(ADR-1019). The References link all five. An experiment on 2026-12-14, with the binder version
`Directory.Packages.props` pins and `ErrorOnUnknownConfiguration` unset, shows:

- a property that holds an object when the binder reaches it is bound onto, whether it has a setter, an `init` accessor,
  the `required` modifier or no setter, and whatever its nullable annotation: the binder calls no constructor, binds
  each child key to a property of the object's own type, a derived type's included, and drops, raising nothing, a key
  whose property has no setter, such as one that names a constructor parameter whose property is get-only, and a key
  that names a constructor parameter with no property;
- the same holds at any depth: for an object that another property holds, for a property of an element of a list, and
  for a property of an object the binder creates through its constructor, which holds what that constructor and the
  property's initializer give it before the binder binds its keys;
- the binder adds each key under a collection that such a property holds to that collection, as ADR-1019 records for
  every held collection, so a key under an array that an `IList<T>` property of a record bound through its constructor
  holds from its initializer is dropped, and nothing is raised;
- a property with a setter that holds no value is created through its type's constructor from the keys that name its
  parameters, so those keys bind, and the binder refuses to create a type whose constructor has a parameter with no
  property of that name;
- the binder creates a value type, `Nullable<T>` included, with its parameterless constructor and never calls one with
  parameters; it binds the keys under a value type that a property holds onto a copy, assigns the copy through the
  property's setter, and discards it for a property with no setter, so every key under such a property is dropped and
  nothing is raised;
- a section that holds only the child keys that name constructor parameters, bound alone as the only element of a
  `List<T>`, is created with their values exactly when the binder can create the type from them, and binds no other key;
  a key whose value the binder can't convert, a parameter without a default value that has no key, a type the binder
  can't create and a constructor that throws each leave it out, and the bind raises nothing;
- a dictionary that already holds a value under a configured key binds that key's child keys onto the value it holds.

## Decision

**An object that exists when the binder reaches it is bound in place, so the mismatch finder compares its child keys
with the properties of its own type alone: a key whose property has no setter, such as one that names a constructor
parameter whose property is get-only, is the mismatch `<property name> has no setter` at its full key path. A property
that holds no value is compared as an object the binder creates, its constructor's parameters included, and the finder
creates such an object as the binder does, from the keys of its constructor's parameters, to tell what its own
properties hold.**

1. A property that holds a value when the binder reaches it, with a setter, an `init` accessor or the `required`
   modifier, or with no setter and a type that isn't a value type, whatever its nullable annotation, is bound in place.
   The finder maps each of its child keys to a property of the held value's own type, which ADR-1018 decision 8 names,
   and never to a constructor parameter. A key whose property has no setter is the mismatch
   `<property name> has no setter`, which ADR-1013 decision 1 gives a value for such a property, at the key's full path,
   such as `Held:Size`, and a key that no property takes, such as one that names a constructor parameter with no
   property, is `no property of <type name> takes this key`, naming the held value's type. Each is listed in the same
   exception and order as every other mismatch, and the message never holds a value.
2. A property with a setter that holds no value, and a parameter of a constructor, which holds none, are mapped as an
   object the binder creates: a key that names a parameter of the constructor the binder creates the type with binds to
   that parameter, and ADR-1018 decision 1 judges whether the binder can create the type.
3. A property with no setter whose type is a value type, `Nullable<T>` included, is the mismatch
   `<property name> has no setter` at its own path when its section has child keys, since the binder binds them onto a
   copy that it discards. A value type that a property with a setter holds, or that the binder creates, is mapped by its
   properties alone, since the binder never calls a value type's constructor with parameters.
4. To tell what a property of an object the binder creates holds, the finder creates that object as the binder does,
   from the child keys of the object's section that name a parameter of the constructor the binder creates the type
   with, and binds no other key. It binds a section that holds only those keys with `ConfigurationBinder.Get`, as the
   only element of a `List<T>` of the type, with `ErrorOnUnknownConfiguration` unset, so the bind raises nothing and no
   exception quotes a value; with no such key, it binds the empty element that ADR-1018 decision 3 binds, which the
   binder creates with its constructor alone. The rule covers an element of a list, array, set or dictionary, a
   parameter of a constructor and a property with a setter that holds no value, at any depth. The finder creates such an
   object only when a check needs what one of its properties holds.
5. When the binder can't create the object from those keys, because a key's value can't be converted, a parameter
   without a default value has no key, the type can't be created or its constructor throws, the finder can't tell what
   the object's properties hold. It maps a property with a setter there as one that holds no value, by decision 2,
   compares its keys with the property's type, and checks it by no rule that needs its value, so it reports no key that
   the created object could take. The object's own checks report the cause: the key whose value can't be converted, the
   object's path with `<type name> can't be created from configuration`, or the constructor's exception, which
   propagates as ADR-1013 decision 4 says. Once the cause is fixed, the next bind compares the object's properties by
   decisions 1 to 3.
6. A value that a dictionary already holds under a configured key stays checked as a value the binder creates, as
   ADR-1016 decision 7 says, and the finder reads no dictionary's entries.
7. ADR-1018 decision 3 creates an object the binder creates as decision 4 says, from its constructor's keys, and reads a
   property's getter for decision 1 too. ADR-1018 decision 6 holds only for the objects decision 5 names, so a property
   inside an object bound through its constructor, whose type the binder can't create and which holds no value, is a
   mismatch at its own path with its own type by ADR-1018 decision 1. ADR-1018 decision 8's object that the finder can't
   create is one decision 5 names, and ADR-1018 decision 7 covers decision 4's bind, which raises nothing. ADR-1018's
   other decisions hold.
8. ADR-1019 decision 6 holds only for the objects decision 5 names and for a value that a dictionary already holds,
   which decision 6 keeps: the finder reads what a property holds inside an object it creates by decision 4, so a key
   under a collection that such a property holds and that can't be added to is the mismatch
   `the held <type name> can't be added to` at its full key path by ADR-1019 decision 3, such as `Point:Tags:0` for a
   `record Point(int X)` whose `IList<int> Tags` property holds an array from its initializer, at any depth, in an
   element and in a parameter of a constructor. ADR-1019's other decisions hold.

## Options considered

- **A property's accessors decide, and a property with a setter is mapped as an object the binder creates, or a key that
  either mapping takes is no mismatch.** Rejected: the binder binds onto the object such a property holds and drops a
  key that names a constructor parameter whose property is get-only, the silent drop that ADR-1016 rules out.
- **An object the binder creates is created with its constructor alone, as an empty element is.** Rejected: a type bound
  through its constructor with a parameter without a default value can't be created without keys, so a key dropped under
  one of its properties goes unreported.
- **An object the binder creates is created by binding its whole section.** Rejected: the bind assigns each property
  that holds no value, which then reads as holding one, and runs every setter once more.
- **`ErrorOnUnknownConfiguration`.** Rejected, as ADR-1016 rejects it: it judges a key by its property's name alone, so
  a key whose property has no setter passes, and it raises for a key that `[ConfigurationKeyName]` names.
- The held value's properties alone, and an object the binder creates made from its constructor's keys (chosen).

## Consequences

- One start lists every key that the binder drops under a held object, such as `Held:Size` for a held record whose
  `Size` only its constructor sets, and the child keys of a struct property with no setter, by full key path, with every
  other mismatch; a property inside an object bound through its constructor, whose type the binder can't create, is
  listed at its own path.
- One start lists each key under a collection that can't be added to and that a property holds inside an object bound
  through its constructor, such as `Point:Tags:0` in decision 8, as `the held Int32[] can't be added to`. ADR-1019's
  consequence that such a collection drops a key without a report holds only inside a value that a dictionary already
  holds; inside an object that decision 5 names, the cause that the object's own check reports stops the bind until it
  is fixed.
- A key meant for a constructor parameter of an object that a property holds binds only through a property with a setter
  or an `init` accessor; for the binder to call the constructor, declare the property without an initializer.
- Before the bind, the finder creates an object bound through its constructor from its constructor's keys, so that
  constructor runs once more with those values, as an element's does (ADR-1016); an exception it throws there is
  dropped, and the object's own check raises it.
- Known gap: a key that the binder drops under a value a dictionary already holds, such as one that names a constructor
  parameter whose property is get-only, or one under a collection that value holds and that can't be added to, is
  reported only where a value the binder creates would drop it too, since decision 6 keeps ADR-1016 decision 7; later
  records decide how the finder reads a dictionary's entries
  ([#72](https://github.com/NCodeGroup/Registration/issues/72),
  [#74](https://github.com/NCodeGroup/Registration/issues/74)).
- Smell: a property with an initializer, of a type whose constructor sets a get-only property, configured with a key
  meant for that constructor parameter.

## References

- `src/NCode.Registration/StrictBinding/BindingTarget.cs`,
  `src/NCode.Registration/StrictBinding/ConfigurationElementProbe.cs`,
  `src/NCode.Registration/StrictBinding/ConstructorKeysSection.cs`,
  `src/NCode.Registration/StrictBinding/ConfigurationMismatchFinder.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md),
  [ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md),
  [ADR-1018](1018-bindstrictly-reports-a-property-whose-type-the-binder-cant-create-by-its-key-path-as-it-reports-an-element.md),
  [ADR-1019](1019-bindstrictly-reports-each-key-under-a-held-collection-that-cant-be-added-to.md).
- `docs/site/guides/bind-configuration-strictly.mdx`.
- [#69](https://github.com/NCodeGroup/Registration/issues/69),
  [#71](https://github.com/NCodeGroup/Registration/issues/71).
