# 1016. BindStrictly binds each collection element alone, so no key of a bound section is dropped silently

- **Status:** Accepted (amended by 1018 and 1021)
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1013

## Context

`BindStrictly` compares the keys of a section with the bound type, reports every mismatch at once, and binds a
section with no mismatch as the binder binds it
([ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md)).
The configuration binder binds each element of a list, array, set or dictionary inside a `catch` that drops the
element when binding it throws, unless `BinderOptions.ErrorOnUnknownConfiguration` is set. An experiment on
2026-12-14, with the binder version `Directory.Packages.props` pins and that option unset, shows:

- an element whose setter throws, in a `List<T>`, an array, a `HashSet<T>` and as a `Dictionary<string, T>` value,
  is dropped and nothing is raised, while the same setter on a property raises a `TargetInvocationException`;
- an element of an interface or abstract type, with or without child keys, and an element of a type bound through
  its constructor whose keys miss a parameter without a default value, are dropped, while for a property of that
  type the binder raises an `InvalidOperationException` of its own;
- an element whose parameterless constructor throws is dropped, while for a property the binder raises an
  `InvalidOperationException` around a `TargetInvocationException`;
- the binder raises its refusal to create a type, such as an interface, an abstract type, a type with no public
  constructor or with several public constructors with parameters, or a type bound through its constructor whose
  keys miss a parameter, as an `InvalidOperationException` that holds no inner exception, while it raises an
  exception that a setter, a constructor or a type converter threw as it is or inside an `InvalidOperationException`
  of its own;
- an element with no child keys and an empty or null value, such as `{}` in a JSON array, is created with its
  constructor, while `ConfigurationBinder.Get` with its type creates nothing for it;
- an element inside an element binds inside its own collection's `catch`, so binding the outer element raises
  nothing for it;
- every key of a dictionary keyed by a type other than `string`, an enum or an integer type, and of an `ISet<T>`
  or `IReadOnlySet<T>` whose `T` is neither `string` nor an enum, is dropped;
- an element bound as the only element of a `List<T>`, through an `IConfiguration` whose only child is the
  element, is added exactly when the binder adds it to its own collection;
- a `HashSet<T>` given two equal elements holds one, and two keys that differ only in case, from two providers,
  are one configuration key, which a dictionary binds once with the value of the provider added last;
- with `ErrorOnUnknownConfiguration` set, the binder raises an `InvalidOperationException` around the exception an
  element raised, and it also raises for a key that `[ConfigurationKeyName]` names, since it compares keys with
  property names.

## Decision

**No key of a section that `BindStrictly` binds is dropped silently: each one takes effect, is reported by its
full key path in the mismatch exception, or, when code the caller owns throws, propagates as ADR-1013 decision 4
says. To hold that for collections, `BindStrictly` binds each element alone with the binder and checks it before
it binds the section.**

1. The rule covers every element of a list, array or set and every value of a dictionary, at any depth, including
   a collection inside an element, whether the section has other mismatches or none.
2. An element that the binder leaves out because its type can't be created from configuration, such as an
   interface, an abstract type, a type with no usable constructor or a type bound through its constructor whose
   keys miss a parameter without a default value, is a mismatch at the element's full key path with the reason
   `<type name> can't be created from configuration`, where `<type name>` is the element type, named as ADR-1013
   decision 2 names a type. It is listed in the same exception and order as every other mismatch, and the message
   never holds its value. An element that is a collection, such as an array, with no child keys and an empty or
   null value, such as `[]` in a JSON file, is no mismatch: the binder binds it as an empty collection or leaves
   it out, and either way it holds nothing the operator wrote.
3. A key of a dictionary keyed by a type other than `string`, an enum or an integer type, and a key of an
   `ISet<T>` or `IReadOnlySet<T>` whose `T` is neither `string` nor an enum, is a mismatch with the reason
   `no property of <type name> takes this key`, as a key of an immutable or read-only collection is.
4. An exception that a setter or constructor of an element throws propagates as the binder raises it for a
   property, never inside the mismatch exception: a `TargetInvocationException` from a setter or a constructor
   with parameters, and the binder's `InvalidOperationException` around a `TargetInvocationException` from a
   parameterless constructor. One rule covers a property and an element.
5. When the mismatch finder has compared an element with its element type and found no mismatch in it, it binds
   the element alone with `ConfigurationBinder.Get`, as the only element of a `List<T>` of the element type,
   through an `IConfiguration` whose only child is the element, with `ErrorOnUnknownConfiguration` unset. The
   element takes effect when the list holds it. When it doesn't, the finder binds it once more to raise the
   exception the binder dropped: an element with child keys with `ConfigurationBinder.Get` and the element type,
   which binds it as a property, and an element with no child keys into the list again with
   `ErrorOnUnknownConfiguration` set, taking the inner exception, which is the one creating the element raised;
   with no child key, the option judges no key. An `InvalidOperationException` that holds no inner exception is
   the binder's refusal to create the element and makes the element a mismatch as decision 2 says. Any other
   exception propagates unchanged, as decision 4 says for a setter or constructor: the binder raises an exception
   that code the caller owns threw, such as a setter, a constructor or a type converter, as it is or inside an
   `InvalidOperationException` of its own. The binder raises an exception for every element it leaves out, so a
   second bind that raises nothing comes only from code that behaves differently from one bind to the next; that
   element is a mismatch too, so its key isn't dropped silently. The finder doesn't bind an element in which it
   found a mismatch, since binding it raises that mismatch again.
6. Configuration keys match ignoring case, so two keys that differ only in case are one key before the binder
   sees them, and a dictionary binds that key once. Each element binds alone, so an element equal to another by a
   set's comparer, and a key equal to another by a dictionary's comparer, takes effect: the set or dictionary
   holds its value. Neither is a mismatch.
7. A dictionary value is checked as a value the binder creates, so a dictionary that already holds a value under
   a key, of a type the binder can't create, such as an interface, is reported by decision 2, although the binder
   would bind onto the value it holds.
8. ADR-1013 decision 1 gains the mismatches of decisions 2 and 3, its decision 2 their reasons, and its decision 4
   covers an element as decision 4 here says; its decision 5's section with no mismatch is one in which every
   element has bound alone. ADR-1013's other decisions hold.

## Options considered

- **`ErrorOnUnknownConfiguration` on every bind.** Rejected: it raises for a key that `[ConfigurationKeyName]`
  names, and it wraps an element's exception in its own, so the rule for a setter would differ between a property
  and an element.
- **Counting the elements of the bound instance after the bind.** Rejected: the binder has already dropped the
  exception, and a set or dictionary can hold fewer elements than keys without dropping any.
- **Rules in the finder that copy how the binder creates a type, or binding each collection in `BindStrictly`.**
  Rejected: both copy private binder rules that an update can change, and the first can't see a setter or
  constructor that throws.
- Each element bound alone with the binder and checked (chosen).

## Consequences

- Before the section binds, each element binds once alone, and once more when the binder leaves it out; an element
  inside other elements binds again inside each of them, so its setters and constructor can run more than once.
- A dictionary that already holds a value of an interface or abstract type under a configured key is reported;
  declare its value type as a type the binder can create.
- The mismatch finder requires dynamic code, as `BindStrictly` does
  ([ADR-1014](1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md)).
- Outside every collection, a property whose type the binder can't create raises the binder's own
  `InvalidOperationException`, which names the type and not the key path: it stops the bind, so no key is dropped
  silently, but it isn't in the mismatch exception.
- Smell: a test that expects an element to be missing after `BindStrictly` returns, or a `catch` around
  `BindStrictly` that expects only `InvalidOperationException`.

## References

- `src/NCode.Registration/StrictBinding/ConfigurationMismatchFinder.cs`,
  `src/NCode.Registration/StrictBinding/ConfigurationElementProbe.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1014](1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md).
- [#55](https://github.com/NCodeGroup/Registration/issues/55).
