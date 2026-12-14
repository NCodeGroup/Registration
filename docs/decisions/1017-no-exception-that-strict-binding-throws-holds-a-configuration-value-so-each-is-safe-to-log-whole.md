# 1017. No exception that strict binding throws holds a configuration value, so each is safe to log whole

- **Status:** Accepted
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1013

## Context

`BindStrictly` reports every mismatch of a section in one `InvalidOperationException` whose message names each key by
its full path and never its value, since a value can be a secret
([ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md)
decision 2). ADR-1013 decision 3 makes the binder's own exception its inner exception, which `BindStrictly` takes by
binding the section once more with `BinderOptions.ErrorOnUnknownConfiguration` set. An exception's `ToString()` holds
the messages of its inner exceptions, and a host writes it when it fails to start, as the package's log of a reload
that doesn't bind does. An experiment on 2026-12-14, with the binder version `Directory.Packages.props` pins, shows:

- the binder's exception for a value that its property's type can't be converted from quotes the value, whether
  `ErrorOnUnknownConfiguration` is set or not, such as
  `Failed to convert configuration value 'secret-number' at 'S:Count' to type 'System.Int32'.`, and so do the type
  converter's exceptions inside it;
- with `ErrorOnUnknownConfiguration` set, its exception for a value where an object is expected quotes the value too,
  such as `Failed to convert configuration value 'secret-value' at 'S:Nested' to type 'Inner'.`, and for a list
  element it raises that exception inside one of its own; with the option unset, it binds nothing for such a value
  and raises nothing;
- so the `ToString()` of the mismatch exception for either value holds the value, in a host's log of a failed start
  and in the package's log of a failed reload, while its message doesn't;
- the binder's refusal to create a type, such as
  `Cannot create instance of type 'IShape' because it is either abstract or an interface.`, or a type bound through
  its constructor whose keys miss a parameter, and its exception for a parameterless constructor that throws,
  `Failed to create instance of type '<type name>'.` around a `TargetInvocationException`, name a type or a
  parameter and no value;
- with `ErrorOnUnknownConfiguration` set, the binder raises the exception that an element of a collection raised
  inside one of its own, whose message names the option and no value;
- an exception that a setter throws reaches the caller inside a `TargetInvocationException`, with the setter's own
  message, which can quote the value, such as an `ArgumentOutOfRangeException` whose text ends `Actual value was 0.`;
- the mismatch message names every key by its full path, with the reason and the type, which covers everything the
  binder's messages say but the value.

## Decision

**No exception that `BindStrictly` or `ThrowOnUnknownChildren` throws holds a configuration value, in its message or
in an inner exception, so each is safe to log whole, `ToString()` included. Decision 1 takes the place of ADR-1013
decision 3.**

1. The mismatch exception has no inner exception.
2. `BindStrictly` calls the binder only on a section in which it finds no mismatch, and never sets
   `ErrorOnUnknownConfiguration`. The mismatch finder binds an element alone
   ([ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md)
   decision 5) only when it found no mismatch in it. It converts each value with the type converter the binder uses
   and reports each value that converter refuses and each value where an object is expected, so neither bind makes
   the binder raise an exception that quotes a value.
3. The finder's bind of an element with no child keys, the one bind that sets `ErrorOnUnknownConfiguration`, lets
   only the exception inside the binder's own propagate, as ADR-1016 decision 5 says: the exception that creating the
   element raised, which is the binder's `Failed to create instance of type '<type name>'.` around a
   `TargetInvocationException` from a parameterless constructor, and names no value. The binder's own exception
   around it never leaves the package, and its refusal to create the element makes the element a mismatch.
4. An exception that code the caller owns throws, such as a setter or a constructor of the bound type or of an
   element, propagates as the binder raises it, as ADR-1013 decision 4 and ADR-1016 decision 4 say: it is the
   caller's, and the package doesn't wrap, read or redact it.
5. The exception that a reload logs at Error (ADR-1013 decision 7) is the one creating the options threw, so a
   mismatch in a reload is logged without a value; a validator's exception and one from the caller's own code are
   the caller's, as decision 4 says.
6. The strict binding guides say that the exceptions `BindStrictly` throws for a mismatch and
   `ThrowOnUnknownChildren` throws are safe to log whole, `ToString()` included, and that an exception from the
   caller's own code is the caller's to treat.
7. ADR-1013's other decisions and ADR-1016's decisions hold.

## Options considered

- **The binder's exception as the inner exception.** Rejected: its message and the type converter's exceptions
  inside it quote the value, which `ToString()` shows and a host writes when it fails to start.
- **The binder's exception with each value taken out of its message.** Rejected: the package would read and rebuild
  the messages of the binder and of the type converters, which an update of either can change, and what is left
  holds nothing the mismatch message lacks.
- **Advice to log only the message.** Rejected: a host logs a failed start with `ToString()`, which the caller
  doesn't control.
- No inner exception, and no bind of a section with a mismatch (chosen).

## Consequences

- A host's log of a failed start and the package's log of a failed reload hold no configuration value from a
  mismatch.
- A section with a mismatch binds nothing onto the instance, and a setter or constructor outside every collection
  runs only once the section has no mismatch, so an exception it throws shows then; a setter or constructor of an
  element runs as the finder binds the element alone.
- A type converter of the caller's that accepts a value once and refuses it the next time makes the binder raise its
  conversion exception, which quotes the value; that converter is code the caller owns, as decision 4 says.
- Smell: a test or a caller that reads the mismatch exception's `InnerException`, or a `catch` that expects the
  binder's message.

## References

- `src/NCode.Registration/StrictConfigurationBindingExtensions.cs`,
  `src/NCode.Registration/StrictBinding/ConfigurationElementProbe.cs`.
- [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md).
- `docs/site/guides/bind-configuration-strictly.mdx`, `docs/site/guides/register-strict-options.mdx`.
- [#56](https://github.com/NCodeGroup/Registration/issues/56).
