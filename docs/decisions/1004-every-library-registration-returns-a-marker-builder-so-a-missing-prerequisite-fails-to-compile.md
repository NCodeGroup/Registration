# 1004. Every library registration returns a marker builder, so a missing prerequisite fails to compile

- **Status:** Accepted
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

A library that registers on a bare `IServiceCollection` gives the compiler nothing to check, so a capability added
without the library it needs is a silent misconfiguration found late.
[NCodeGroup/identity ADR-1069](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1069-di-registration-proves-every-prerequisite-at-compile-time-through-marker-builders.md)
decides the builders for NCode.Identity, and this package carries them for every library that uses it.

## Decision

**Every library's `Add…Library()` returns `IServiceBuilder<TMarker>` for its own marker, and every registration that
needs another library extends that library's `IServiceBuilder<TMarker>`, so a missing prerequisite or a wrong order
fails to compile.**

1. A marker is an empty `readonly struct` implementing `IRegistrationMarker<TMarker>`, such as
   `public readonly struct ExampleLibrary : IRegistrationMarker<ExampleLibrary>;`.
2. `new ServiceBuilder<TMarker>(…)` and `NewBuilder<TNewMarker>()` register the marker as a singleton
   `IRegistrationMarker<TMarker>` through `AddRegistrationMarker<TMarker>()`, which throws `InvalidOperationException`
   when it is already registered; `IsRegistered<TMarker>()` reports it; `GetOrAddBuilder<TMarker>()` gives several
   registrations one shared marker, registered by the first.
3. The receiver is the primary prerequisite: `AddXLibrary()` extends the prerequisite's builder, calls
   `NewBuilder<XLibrary>()` and returns `IServiceBuilder<XLibrary>`; a library with no prerequisite extends
   `IServiceCollection`.
4. A second prerequisite is a required `IServiceBuilder<…>` parameter, a compile-time witness only; a marker value is
   never the witness, since anyone can write `default`.
5. A registration that adds to a library returns the builder it extends; a helper several libraries call extends the
   non-generic `IServiceBuilder`.
6. At run time there is one flat `IServiceCollection`, which `IServiceBuilder.ServiceCollection` exposes.

## Options considered

- **Plain `IServiceCollection` extensions.** Rejected: nothing proves a prerequisite.
- **An `IsRegistered` check in each registration.** Rejected: fails at run time and depends on order.
- **A marker value parameter.** Rejected: forgeable with `default`.
- Marker builders (chosen).

## Consequences

- A library that registers without a builder gives up the proof.
- Registering a marker twice throws.
- Smell: a registration that checks `IsRegistered` for a prerequisite instead of taking its builder, or an
  `Add…Library()` that returns `IServiceCollection`.

## References

- [NCodeGroup/identity ADR-1069](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1069-di-registration-proves-every-prerequisite-at-compile-time-through-marker-builders.md).
- [`src/NCode.Identity.Registration`](https://github.com/NCodeGroup/identity/tree/v0.7.4/src/NCode.Identity.Registration)
  (`IRegistrationMarker.cs`, `ServiceBuilder.cs`, `ServiceCollectionExtensions.cs`).
- [ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md): The package holds only the builder and strict binding, and each library's marker stays in that library's package.
- [#4](https://github.com/NCodeGroup/Registration/issues/4).
