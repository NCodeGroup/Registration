# 1005. BindStrictly fails on a configuration key that no property takes

- **Status:** Accepted (amended by 1013)
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

By default `Microsoft.Extensions.Configuration.Binder` ignores a key that maps to no property, so a misspelled or
misplaced key looks like an absent one and the host runs on defaults. `BinderOptions.ErrorOnUnknownConfiguration` makes
the binder throw `InvalidOperationException` for such a key.
[NCodeGroup/identity ADR-1137](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1137-configuration-binds-strictly-and-every-option-timer-period-and-retention-is-validated-at-startup.md)
decision 1 binds every options type this way.

## Decision

**`BindStrictly(object instance)`, an extension of `IConfigurationSection` in `StrictConfigurationBindingExtensions`,
binds the section with `ErrorOnUnknownConfiguration` set, so a key at any depth that maps to no property, or a value
its property's type can't take, throws `InvalidOperationException`.**

1. A null section or instance throws `ArgumentNullException`.
2. An absent section binds nothing.
3. The message is `The configuration section '<section path>' does not match <type name>: <binder message>`, with the
   binder's exception as its inner exception.
4. A library that binds options with this package binds them with `BindStrictly` and registers them with
   `ValidateOnStart`, so the error stops the host as it starts.

## Options considered

- **The binder's default.** Rejected: silent.
- **A validator comparing keys with properties.** Rejected: repeats the binder and misses nested objects.
- `BindStrictly` (chosen).

## Consequences

- A key kept for later use fails.
- One section that two options types read is split.
- Smell: `.Bind(` on a configuration section in a library that uses this package.

## References

- [NCodeGroup/identity ADR-1137](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1137-configuration-binds-strictly-and-every-option-timer-period-and-retention-is-validated-at-startup.md).
- [`src/NCode.Identity.Registration`](https://github.com/NCodeGroup/identity/tree/v0.7.4/src/NCode.Identity.Registration)
  (`StrictConfigurationBindingExtensions.cs`).
- [#4](https://github.com/NCodeGroup/Registration/issues/4).
