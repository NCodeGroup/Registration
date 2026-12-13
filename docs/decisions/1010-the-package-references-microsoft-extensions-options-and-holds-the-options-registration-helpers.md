# 1010. The package references Microsoft.Extensions.Options and holds the options registration helpers

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group
- **Amends:** 1006

## Context

A library that binds options with this package writes
`services.AddOptions<T>().Configure(o => section.BindStrictly(o)).ValidateOnStart()`, and registers each validator as
a `ServiceDescriptor` of `IValidateOptions<T>` passed to `TryAddEnumerable`. `git grep` counts 56 `BindStrictly(`,
59 `ValidateOnStart()` and 111 `IValidateOptions<` in NCodeGroup/identity, 5, 5 and 21 in NCodeGroup/Secrets, and 0,
11 and 24 in NCodeGroup/Jose (local clones at identity `0d68bc648`, Secrets `95a7b9d` and Jose `7fdddcf`, read
2026-12-13). identity's `BffLibraryRegistration` also registers a `ConfigurationChangeTokenSource<BffOptions>` by
hand, and its `IdentityServerBuilderExtensions.ThrowOnUnknownSubsection` checks a section's children against a list.

`AddOptions`, `ValidateOnStart`, `IValidateOptions<T>`, `IOptionsFactory<T>` and `IOptionsChangeTokenSource<T>` are in
Microsoft.Extensions.Options, which depends on Microsoft.Extensions.DependencyInjection.Abstractions and
Microsoft.Extensions.Primitives. `ConfigurationChangeTokenSource<T>` is in
Microsoft.Extensions.Options.ConfigurationExtensions. Microsoft.Extensions.Logging.Abstractions, which holds `ILogger`,
depends on Microsoft.Extensions.DependencyInjection.Abstractions alone (the packages of the versions
`Directory.Packages.props` pins, read 2026-12-13). identity, Secrets and Jose each reference
Microsoft.Extensions.Options and Microsoft.Extensions.Logging.Abstractions.
[ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md)
gives the package two dependencies.

## Decision

**`NCode.Registration` references Microsoft.Extensions.Options and Microsoft.Extensions.Logging.Abstractions, and
holds the helpers that register strictly bound, validated options.** Decision 1 takes the place of ADR-1006's two
dependencies.

1. The package depends on Microsoft.Extensions.DependencyInjection.Abstractions,
   Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Options and
   Microsoft.Extensions.Logging.Abstractions, at the versions `Directory.Packages.props` pins, and on no other package.
2. `ServiceCollectionExtensions` gives `IServiceCollection`, where `TOptions : class`:
   - `AddStrictOptions<TOptions>(IConfigurationSection section)` and
     `AddStrictOptions<TOptions>(string name, IConfigurationSection section)`, which add the options under the name,
     `Options.DefaultName` for the first, bind them with `BindStrictly`, call `ValidateOnStart()`, register the change
     token source of [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
     and return the `OptionsBuilder<TOptions>`;
   - `AddOptionsValidator<TOptions, TValidator>()`, where `TValidator : class, IValidateOptions<TOptions>`, which
     registers the validator as a singleton `IValidateOptions<TOptions>` through `TryAddEnumerableSingleton`
     ([ADR-1009](1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md)),
     so it registers once, and returns the collection.
3. `StrictConfigurationBindingExtensions` gives `IConfigurationSection`
   `ThrowOnUnknownChildren(IEnumerable<string> allowedKeys)`, which checks the direct children of a parent section that
   several options types read, as ADR-1013 says.
4. The package references no Microsoft.Extensions.Options.ConfigurationExtensions: its
   `ConfigurationChangeTokenSource<T>` signals every reload, which ADR-1013's token source doesn't, and `BindStrictly`
   binds where its `Bind` overloads would.

## Options considered

- **A second package, such as `NCode.Registration.Options`.** Rejected: ADR-1006 rejects two packages that release
  together for the same libraries, and every consumer references Microsoft.Extensions.Options already.
- **The options helpers in each library.** Rejected: the three-call chain and the validator descriptor stay at every
  call site, and each library handles a reload its own way.
- **Microsoft.Extensions.Options.ConfigurationExtensions as well.** Rejected: decision 4.
- This package (chosen).

## Consequences

- A consumer restores Microsoft.Extensions.Options, Microsoft.Extensions.Primitives and
  Microsoft.Extensions.Logging.Abstractions with the package.
- A library registers a strictly bound options type in one call, and each validator in one call.
- Smell: `AddOptions<…>().Configure(…)` with `BindStrictly` in a library that uses this package, or a fifth package
  dependency.

## References

- `src/NCode.Registration/NCode.Registration.csproj`, `Directory.Packages.props`.
- [ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md),
  [ADR-1009](1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md),
  [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md).
- [project-template ADR-0106](project-template/0106-configuration-binds-strictly-and-is-validated-at-startup.md).
- [#36](https://github.com/NCodeGroup/Registration/issues/36),
  [#40](https://github.com/NCodeGroup/Registration/issues/40).
