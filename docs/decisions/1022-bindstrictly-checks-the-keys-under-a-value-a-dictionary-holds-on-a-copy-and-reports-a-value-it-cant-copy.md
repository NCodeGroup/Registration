# 1022. BindStrictly checks the keys under a value a dictionary holds on a copy, and reports a value it can't copy

- **Status:** Accepted
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1013 and 1021

## Context

`BindStrictly` lists every key of a section that the bound type can't take in one exception (ADR-1013, ADR-1016)
that holds no configuration value (ADR-1017). The binder binds the keys under a value a dictionary holds onto that
value inside a `catch` around each entry, which drops an exception a setter throws with its key, so the mismatch
finder binds them onto a copy of the value to raise it (ADR-1021 decision 5). An experiment on 2026-12-14, with the
binder version `Directory.Packages.props` pins and `ErrorOnUnknownConfiguration` unset, on held records, classes and
structs whose setters throw for some values, at depth and in an element, shows:

- the binder calls no constructor for a held value: for `["a"] = new Endpoint("h")`, a `record Endpoint(string Host)`
  whose `Port` setter throws for `0`, `Map:a:Port` binds `5` and drops `0` with the setter's exception;
- a copy from the keys of the constructor's parameters alone, as the binder creates an object (ADR-1020 decision 4),
  exists only when they give every parameter without a default value, so that type, with no `Map:a:Host`, has none;
- the type's only public constructor, called with what the held value's properties of its parameters' names hold,
  creates a copy, unless the type has no public constructor or several, or the constructor rejects those values;
- for `["a"] = new Link("h", new Guard())`, a `record Link(string Host, Guard Guard)`, `Map:a:Guard:Port` binds onto
  the held `Guard` itself, so a copy passed that `Guard` shares it, while one passed a copy of it holds its own;
- the binder reads the getter of a held value's property whose key has child keys, and of one with a public setter
  whose key has no value, to set back what it returns, and no other getter;
- a key under an array that a property with a setter holds, such as `Map:a:Hosts:0` for
  `["a"] = new Hosted("h", ["z"])`, binds onto a new array that the binder assigns, so the held array never changes;
- a copy whose property holds the held value's own object, such as a static one, passes a key bound under it on.

## Decision

**The finder raises the exception of the keys under a held value on a copy that holds none of the held value's
objects under which a key binds: from its constructor's keys, as ADR-1021 decision 5 creates it, else with the type's
only public constructor, passing each parameter what the key of the held value's property of its name gives, or what
that property holds. Without such a copy, the value's key is the mismatch
`the held <type name> can't be copied to check its keys`.**

1. When the constructor's keys create no copy, the finder calls the held value's type's only public constructor. It
   matches each parameter to the held value's public property of the parameter's name, ignoring case as the binder
   matches them, whatever key the property has, and passes it what that key gives, as the binder binds it onto the
   property: for child keys, a copy of the object the property holds, made as the held value's is, so the keys bind
   onto an object of the copy's own, the object itself when it can't be copied, which decision 2 judges, or none
   when the property holds none, which the binder creates on the copy as on the held value; for a value, the value
   converted to the property's type; without the key, what the property holds, read with its getter. It makes no
   copy when the type has no public constructor or several, when a parameter has no such property or its type can't
   take the property's type, or when the constructor throws, whose exception it drops, since the binder calls no
   constructor for a held value. A getter's exception propagates when the binder reads that getter too, as ADR-1018
   decision 3 says; the exception of a getter with no public setter and no key, which the binder never reads, is
   dropped, and no copy is made.
2. A copy whose property, named by a key with child keys, holds the very object the held value's property holds isn't
   used, from the constructor's keys or not, since binding the key would change the held value before the bind; a
   property that holds no object in both shares none, and an array is never shared, since the binder binds its keys
   onto a new array that it assigns.
3. The finder binds the keys onto the copy with `ConfigurationBinder.Bind`, as ADR-1021 decision 5 says: every
   exception but the binder's refusal to create an object inside the copy propagates, so a setter's exception
   propagates as for a property (ADR-1016 decision 4), and no bind quotes a value (ADR-1017).
4. Without a copy, the held value's key, at its full path, such as `Map:a`, is the mismatch
   `the held <type name> can't be copied to check its keys`, naming the held value's own type, listed with every other
   mismatch and without a value. ADR-1013 decision 2's reasons include it.
5. ADR-1021 decision 5 holds with decisions 1 to 4: a setter's exception under a held value is raised whether or
   not the constructor's keys create a copy, so the known gap in ADR-1021's Consequences, a setter's exception
   dropped with its key when they create none, doesn't exist. ADR-1021's other decisions hold.

## Options considered

- **The keys bound onto the held value.** Rejected, as in ADR-1021: it changes the caller's object before the bind.
- **A memberwise clone.** Rejected: it shares every object of the held value, event handlers included.
- **An instance created without a constructor.** Rejected: its initializers never run, so its setters can misbehave.
- **The key dropped without a copy.** Rejected: the silent drop ADR-1016 rules out.
- **Each parameter passed what the held value's property holds.** Rejected: an object a parameter takes under which
  a key binds is shared, so the `Link` above, which binds, would be reported.
- **A parameter's object created from its key alone.** Rejected: an object its key can't create, such as an
  `Endpoint` with no `Host` key, would make no copy where a copy made as the held value's is exists.
- **Every getter's exception propagated.** Rejected: one the binder never reads would fail a start the binder binds.
- A copy from the keys, else from what the keys of the held value's properties give and what they hold, sharing no
  keyed object, else a report (chosen).

## Consequences

- One start raises `Map:a:Port` with `0` above, and `Map:a:Guard:Port` with `0` under the `Link` above, at any depth
  and in an element, and binds `5`.
- Before the bind, such a held value's constructor runs once more, as does the constructor of each object copied for
  it (ADR-1016).
- A held value of a type with no public constructor or several, whose constructor rejects what the copy passes it,
  whose copy holds its object under a key, such as one an initializer shares, or whose getter with no public setter
  and no key throws, makes its key a mismatch even where every setter takes its value.
- A setter that changes an object the copy received from the held value changes the held value before the bind.
- Smell: a dictionary initialized with a value a factory method makes, configured with keys under that value.

## References

- `src/NCode.Registration/StrictBinding/HeldValueCopy.cs`,
  `src/NCode.Registration/StrictBinding/ConfigurationElementProbe.cs`,
  `src/NCode.Registration/StrictBinding/ConfigurationMismatchFinder.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md),
  [ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md),
  [ADR-1018](1018-bindstrictly-reports-a-property-whose-type-the-binder-cant-create-by-its-key-path-as-it-reports-an-element.md),
  [ADR-1020](1020-bindstrictly-compares-the-keys-under-an-object-a-property-holds-with-that-objects-own-properties.md),
  [ADR-1021](1021-bindstrictly-reads-the-value-a-dictionary-holds-under-each-key-as-the-binder-does.md).
- `docs/site/guides/bind-configuration-strictly.mdx`.
- [#75](https://github.com/NCodeGroup/Registration/issues/75).
