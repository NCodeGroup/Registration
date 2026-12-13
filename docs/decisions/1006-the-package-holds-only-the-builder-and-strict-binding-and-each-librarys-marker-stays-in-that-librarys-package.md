# 1006. The package holds only the builder and strict binding, and each library's marker stays in that library's package

- **Status:** Accepted (amended by 1010 and 1012)
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

[NCodeGroup/identity ADR-1541](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1541-the-registration-builder-is-ncode-registration-a-standalone-package-in-a-repository-of-its-own.md)
makes the builder a standalone package that NCode.Jose and NCode.Identity both reference. `NCode.Identity.Registration`
also holds `IStartupPrerequisite` and `HealthCheckTags`, which only NCode.Identity's composition uses. The code's
`[PublicAPI]` attributes come from JetBrains.Annotations, whose attributes are `[Conditional("JETBRAINS_ANNOTATIONS")]`
and reach no assembly
([NCodeGroup/Buffers ADR-1022](https://github.com/NCodeGroup/Buffers/blob/v5.7.1/docs/decisions/1022-jetbrains-annotations-is-a-build-time-reference-not-a-package-dependency.md)).

## Decision

**`NCode.Registration` holds `IRegistrationMarker<TMarker>`, `IServiceBuilder`, `IServiceBuilder<TMarker>`,
`ServiceBuilder<TMarker>`, `ServiceCollectionExtensions` and `StrictConfigurationBindingExtensions`, in namespace
`NCode.Registration`, depends only on `Microsoft.Extensions.DependencyInjection.Abstractions` and
`Microsoft.Extensions.Configuration.Binder`, and holds no library's marker.**

1. Those six types, under those names (ADR-1541 decision 1).
2. JetBrains.Annotations and any analyzer are referenced with `PrivateAssets="all"`, so the package lists only the two
   dependencies its assembly loads, as NCodeGroup/Buffers ADR-1022 decides.
3. Each library's marker stays in that library's package, its `.Abstractions` package where it has one, so an
   abstractions-only consumer can name its builder (ADR-1541 decision 3).
4. No host composition contract, such as a startup prerequisite or a health-check tag, is in the package; nothing in it
   names an NCode.Identity concept.

## Options considered

- **`IStartupPrerequisite` and `HealthCheckTags` here too.** Rejected: no library outside NCode.Identity uses them.
- **Markers here.** Rejected: this package would know every library and release with each.
- **The builder and strict binding as two packages.** Rejected: two small packages that release together for the same
  libraries.
- **JetBrains.Annotations as a dependency.** Rejected: every consumer restores a package no assembly loads.
- This package (chosen).

## Consequences

- A type added here serves any library's registration.
- Smell: a type that names an NCode.Identity concept, a library's marker here, or a third package dependency.

## References

- [NCodeGroup/identity ADR-1541](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1541-the-registration-builder-is-ncode-registration-a-standalone-package-in-a-repository-of-its-own.md),
  [NCodeGroup/identity ADR-1069](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1069-di-registration-proves-every-prerequisite-at-compile-time-through-marker-builders.md).
- [NCodeGroup/Buffers ADR-1022](https://github.com/NCodeGroup/Buffers/blob/v5.7.1/docs/decisions/1022-jetbrains-annotations-is-a-build-time-reference-not-a-package-dependency.md).
- [ADR-1004](1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md),
  [ADR-1005](1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md).
- [#4](https://github.com/NCodeGroup/Registration/issues/4),
  [#5](https://github.com/NCodeGroup/Registration/issues/5).
