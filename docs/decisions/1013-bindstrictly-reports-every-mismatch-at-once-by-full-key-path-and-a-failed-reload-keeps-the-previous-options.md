# 1013. BindStrictly reports every mismatch at once by full key path, and a failed reload keeps the previous options

- **Status:** Accepted (amended by 1016, 1017, 1022 and 1023)
- **Date:** 2026-12-13
- **Deciders:** NCode Group
- **Amends:** 1005

## Context

`BindStrictly` sets `BinderOptions.ErrorOnUnknownConfiguration` and rewraps the binder's first error
([ADR-1005](1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md)). With the binder version
`Directory.Packages.props` pins, an experiment on 2026-12-13 shows:

- unknown keys at two depths report only the outer one's, by its name alone, such as `'Bad'` on `Greeting`;
- an unknown key in a list element, a dictionary value or an array element reports only
  `binding has failed. The likely cause is an invalid configuration value.`;
- of two values that can't be converted, only the first is reported;
- a value for a property with no setter binds nothing and reports nothing;
- a value where an object is expected is reported with the value itself, such as
  `Failed to convert configuration value 'a' at 'Greeting:Nested' to type 'Inner'.`;
- a key that `[ConfigurationKeyName]` names is reported as unknown;
- an exception a property setter throws arrives as a `TargetInvocationException`;
- options bound with `BindStrictly` and registered with a `ConfigurationChangeTokenSource<T>` make
  `IConfigurationRoot.Reload()` throw an `AggregateException` that holds the mismatch, and
  `IOptionsMonitor<T>.CurrentValue` throws until the configuration matches again.

[Project-template ADR-0106](project-template/0106-configuration-binds-strictly-and-is-validated-at-startup.md)
decision 5 keeps the previous values after a reload that fails, and logs every failure at Error.

## Decision

**`BindStrictly` finds every mismatch in the section before it reports, and throws one `InvalidOperationException`
that names each by its full key path; options that `AddStrictOptions` registers take a reload only once it binds and
validates.** Decision 2 takes the place of ADR-1005 decision 3.

1. A mismatch, at any depth, including in a list, array or dictionary element and in a type bound through its
   constructor, is:
   - a key that maps to no property, matched ignoring case, by the property's `[ConfigurationKeyName]` where it has
     one and by its name otherwise, and by its constructor's parameter names for a type bound through its constructor;
   - a value that its property's type can't be converted from;
   - a value where the property's type is bound from child keys;
   - a value for a property with no setter. Child keys of a property with no setter, whose object the binder fills in
     place, still bind.
2. The message is the line `The configuration section '<section path>' does not match <type name>:`, then one line
   for each mismatch, `- '<full key path>': <reason>`, ordered by key path, ordinal ignoring case, and joined with
   `Environment.NewLine`. The reasons are `no property of <type name> takes this key`,
   `the value can't be converted to <type name>`, `<type name> is bound from child keys, not a value` and
   `<property name> has no setter`. No message holds a configuration value, since a value can be a secret.
3. The inner exception is the binder's exception when the binder raised one, and none otherwise.
4. An exception a property setter throws propagates as the binder raises it, never inside the mismatch exception.
5. An absent section binds nothing, and a section with no mismatch binds as the binder binds it. After a throw, the
   instance's state is unspecified, and the caller discards it.
6. `ThrowOnUnknownChildren(allowedKeys)`
   ([ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md))
   compares the section's direct children with the list, ignoring case, and throws `InvalidOperationException` with
   the line `The configuration section '<section path>' has keys that no options type takes:`, then one line for each
   such key, `- '<full key path>'`, ordered and joined as in decision 2.
7. `AddStrictOptions` registers an `IOptionsChangeTokenSource<TOptions>` for its name over the section's reload
   token. On a reload it creates the options through `IOptionsFactory<TOptions>`, which binds strictly and runs every
   validator. When that succeeds it signals, and `IOptionsMonitor<TOptions>` takes the values. When that throws, it
   logs the exception at Error through an `ILogger` of category `NCode.Registration.StrictOptions` and doesn't signal,
   so `IOptionsMonitor<TOptions>` keeps the previous values and `Reload()` doesn't throw. `IOptions<TOptions>` keeps
   the values bound at start, and `IOptionsSnapshot<TOptions>` binds in each scope and throws while the configuration
   doesn't match.
8. ADR-1005 decisions 1, 2 and 4 hold.

## Options considered

- **The binder's first error, rewrapped.** Rejected: an operator fixes one key per restart, without its path.
- **A message that quotes the value.** Rejected: a value can be a secret, and the key path finds it.
- **`ConfigurationChangeTokenSource<T>` for a reload.** Rejected: a bad reload throws from `Reload()` and leaves
  `IOptionsMonitor<T>` throwing, against project-template ADR-0106 decision 5.
- **A monitor that caches the last good value.** Rejected: it stands in for `IOptionsMonitor<T>` for every options
  type, where a change token source is one registration.
- A full report, and a reload checked before it signals (chosen).

## Consequences

- One start shows every mismatch in a section.
- A reload binds twice, once to check it and once in `IOptionsMonitor<T>`.
- Code that reacts to a reload reads `IOptionsMonitor<T>`, never `IOptionsSnapshot<T>`.
- Smell: a test that expects the binder's own message, or a message that holds a configuration value.

## References

- `src/NCode.Registration/StrictConfigurationBindingExtensions.cs`.
- [ADR-1005](1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md),
  [ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md).
- [Project-template ADR-0106](project-template/0106-configuration-binds-strictly-and-is-validated-at-startup.md).
- [#36](https://github.com/NCodeGroup/Registration/issues/36),
  [#39](https://github.com/NCodeGroup/Registration/issues/39),
  [#40](https://github.com/NCodeGroup/Registration/issues/40).
