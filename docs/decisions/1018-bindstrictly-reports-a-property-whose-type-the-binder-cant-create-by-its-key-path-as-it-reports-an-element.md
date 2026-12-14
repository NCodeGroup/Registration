# 1018. BindStrictly reports a property whose type the binder can't create by its key path, as it reports an element

- **Status:** Accepted (amended by 1019, 1020 and 1023)
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1016 and 1017

## Context

`BindStrictly` reports every mismatch of a section in one exception, each by its full key path (ADR-1013), binds
each element of a collection alone to find one that the binder leaves out because it can't create its type (ADR-1016
decision 5), and throws no exception that holds a configuration value (ADR-1017); the References link all three. An
experiment on 2026-12-14, with the binder version `Directory.Packages.props` pins and `ErrorOnUnknownConfiguration`
unset, shows:

- a property that holds no value, with child keys, of an interface, an abstract type, a type with no public
  constructor or with several public constructors with parameters, a delegate, `Type`, `IConfiguration`, or a type
  bound through its constructor whose keys miss a parameter without a default value, makes the binder raise its
  refusal to create the type, an `InvalidOperationException` with no inner exception that names the type or a
  parameter and never the key path or a value; a nullable annotation and an `init` accessor change nothing;
- the binder raises that refusal at any depth, for a property of an object that a property holds or that the binder
  creates, and for a constructor parameter, while for a property of a collection element it drops the element;
- such a property with an empty value, or with another value and no child keys, binds nothing and raises nothing;
- a property that holds a value when the binder reaches it, set before the bind or by the constructor of an object
  the binder creates, is bound onto by the properties of the value's own type, whatever the property's type;
- the binder creates a value type, `Nullable<T>` included, and a class that isn't abstract and has a public
  parameterless constructor with that constructor, so it refuses neither;
- a property with no setter that holds no value binds nothing for its child keys and raises nothing;
- `object` and a type that its `TypeConverter` converts from a string bind from a value, an `IConfigurationSection`
  property takes the section itself, and a non-generic `IEnumerable` has no property for a child key;
- the binder reads the getter of a public property of an object it binds, even one the section has no key for, and
  raises a getter's exception inside a `TargetInvocationException`, as `PropertyInfo.GetValue` does;
- a section with child keys, bound alone as the only element of a `List<T>`, is created exactly when the binder
  creates the value of a property of type `T` that holds none; an element with an empty value and no child keys is
  created with its type's constructor alone, for a type with a public parameterless constructor or a constructor
  whose parameters all have default values, and is dropped otherwise, also when the constructor throws.

## Decision

**A property whose value the binder has to create for its child keys, and can't, is a mismatch at its full key path
with the reason `<type name> can't be created from configuration`, which ADR-1016 decision 2 gives an element, so one
rule covers a property and an element. The mismatch finder reads the value the property holds before the bind, and
binds the property's section alone as it binds an element.**

1. A property, or a parameter of the constructor the binder creates a type with, is a mismatch when its section has
   child keys, it holds no value before the bind, and the binder can't create its type for those keys, such as an
   interface, an abstract type, a type with no usable constructor, or a type bound through its constructor whose keys
   miss a parameter without a default value. `<type name>` is the property's type, named as ADR-1013 decision 2 names
   a type. The rule holds at any depth: on the bound instance, on an object that a property holds, and on an object
   the binder creates, such as a collection element or another property's value. The mismatch is listed in the same
   exception and order as every other mismatch, and the message never holds a value.
2. The finder checks only a property whose type isn't `IConfigurationSection`, isn't bound from a value or as a
   collection, whose elements ADR-1016 covers, and is neither a value type nor a class that isn't abstract and has a
   public parameterless constructor, which the binder always creates. It checks no property in whose section it found
   a mismatch, as it binds no element that holds one. A section with an empty value is no mismatch, and one with
   another value is the mismatch ADR-1013 decision 1 gives a value where child keys are expected.
3. A property that holds a value is no mismatch: the binder binds onto it. The finder reads the value with the
   property's getter, as the binder does, on the object the binder binds the property's section onto: the bound
   instance, another property's value, or, for an object the binder creates, an instance the finder creates as the
   binder creates an element with an empty value and no child keys, with its constructor alone. A constructor
   parameter holds no value. The finder reads a getter, and creates such an instance, only when a check of decision 1,
   decision 5 or decision 8 needs it, and an exception a getter throws propagates as the binder raises it. A
   `Nullable<T>` is created as its underlying type, which the binder creates from child keys.
4. For a property that holds no value, the finder binds its section alone with `ConfigurationBinder.Get`, as the only
   element of a `List<T>` of the property's type, and judges the result as ADR-1016 decision 5 judges an element's:
   when the list holds it, the binder creates the value; when the binder refuses, the property is a mismatch; any
   other exception, which code the caller owns threw, propagates unchanged, as ADR-1013 decision 4 says.
5. A property with no setter that holds no value, with child keys, is the mismatch `<property name> has no setter`,
   which ADR-1013 decision 1 gives a value for such a property, since the binder binds none of its keys.
6. Inside an object the finder can't create without keys, such as one of a type bound through its constructor, the
   finder can't tell whether a property holds a value and checks none: when the binder refuses inside that object,
   the object's own check, by decision 1 or ADR-1016 decision 5, reports the object's key path with its type. Inside
   an object whose constructor throws, the constructor's exception propagates, as ADR-1013 decision 4 says.
7. ADR-1016 decisions 2 and 4 and ADR-1017 decision 2 cover a property as decisions 1 and 4 say: the finder binds a
   property alone only when it found no mismatch in it, and the instance decision 3 creates binds no key, so no bind
   raises an exception that quotes a value. Their other decisions hold.
8. The finder compares the child keys of a property that holds a value with the type of that value, not the property's
   type, since the binder binds the keys onto the held object by its own type: a key that only a derived type takes,
   for a property of an interface, an abstract type, a base class or `object`, is no mismatch, and a key that the
   value's type doesn't take is a mismatch that names the value's type. Inside an object the finder can't create
   without keys, it compares with the property's type, as decision 6 says.

## Options considered

- **The binder's refusal for a property, raised as it is.** Rejected: it names the type, not the key path, and isn't
  listed with the other mismatches, so an operator fixes one per start.
- **Rules in the finder that copy how the binder creates a type.** Rejected, as ADR-1016 rejects them for an element:
  a binder update can change them. The finder's one rule, that the binder creates a value type and a class that isn't
  abstract and has a public parameterless constructor, only spares such a type the bind alone.
- **A check of the declared type alone.** Rejected: a property of an interface type that holds a value binds, and
  reporting it would fail a valid configuration.
- **The refusal caught in the bind of the section.** Rejected: it names no key, and that bind runs only once the
  section has no other mismatch.
- The held value read with the getter, and the section bound alone as an element's is (chosen).

## Consequences

- One start lists a property whose type the binder can't create, by its key path, with every other mismatch.
- Before the bind, the finder reads the getter of each property whose section has child keys, and creates once more an
  object the binder creates when such a property belongs to it. A property bound alone runs the constructors and
  setters of its keys once more, before the bind, as an element's do (ADR-1016), so an exception one of them throws
  shows while other mismatches are unreported. A setter or constructor of a class that isn't abstract and has a public
  parameterless constructor, outside every collection, runs only once the section has no mismatch, as ADR-1017 says.
- Inside an object of a type bound through its constructor, a property the binder can't create that holds no value is
  reported at that object's key path, with that object's type.
- The keys under a property that holds a value are compared with the value's own type, as the binder binds them.
- Smell: a `catch` around `BindStrictly` that expects the binder's `Cannot create instance of type` message, or an
  interface property that holds no value and expects its keys to bind.

## References

- `src/NCode.Registration/StrictBinding/ConfigurationMismatchFinder.cs`,
  `src/NCode.Registration/StrictBinding/BindingTarget.cs`,
  `src/NCode.Registration/StrictBinding/ConfigurationElementProbe.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md),
  [ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md).
- `docs/site/guides/bind-configuration-strictly.mdx`.
- [#65](https://github.com/NCodeGroup/Registration/issues/65).
