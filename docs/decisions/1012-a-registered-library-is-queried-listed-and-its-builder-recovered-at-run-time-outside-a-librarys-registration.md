# 1012. A registered library is queried, listed and its builder recovered at run time, outside a library's registration

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group
- **Amends:** 1006

## Context

A host that asks whether a library is registered resolves its marker by hand, as NCodeGroup/identity's
`BffBlazorLibraryRequirement` does with `services.GetService<IRegistrationMarker<BffBlazorLibrary>>() is null`, and
code that holds only the `IServiceCollection` can't get back the builder of a library registered elsewhere, so
identity's `IIdentityServerBuilder` carries a builder property for each library it needs (local clone at `0d68bc648`,
read 2026-12-13).
[ADR-1004](1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md)
keeps a registration that checks `IsRegistered` for a prerequisite as a smell, because the check fails at run time and
depends on order. An `IServiceProvider` can't list its service types.

## Decision

**The package tells whether a library is registered, from an `IServiceProvider` or an `IServiceCollection`, lists the
markers an `IServiceCollection` registers, and gives back a registered library's builder, for composition roots,
hosts and diagnostics; a library's registration still takes its prerequisite's builder.**

1. `ServiceProviderExtensions`, a static class in namespace `NCode.Registration`, gives `IServiceProvider`
   `IsRegistered<TMarker>()`, which is `true` when the provider resolves a non-keyed `IRegistrationMarker<TMarker>`.
   A `null` provider throws `ArgumentNullException`.
2. `ServiceCollectionExtensions` gives `IServiceCollection`:
   - `GetRegistrationMarkers()`, which returns an `IReadOnlyList<Type>` of the marker types the collection registers,
     in the order they were registered;
   - `GetBuilder<TMarker>()`, which returns a builder over the collection, without registering the marker, when the
     marker is registered, and otherwise throws `InvalidOperationException` with the message
     `Services for '<the marker's full name>' have not been registered.`
3. A marker counts as registered only as a non-keyed registration whose service type is
   `IRegistrationMarker<TMarker>`, which `AddRegistrationMarker<TMarker>()` makes, in `IsRegistered`,
   `GetRegistrationMarkers` and `GetBuilder` alike.
4. `IServiceProvider` gets no listing: it can't enumerate its service types, and a list would need a second
   registration for each marker.
5. ADR-1004 holds: a library's `Add…()` takes its prerequisite's builder, and never calls `GetBuilder` or
   `IsRegistered` for it.
6. [ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md) decision 1 holds with seven types:
   `ServiceProviderExtensions` joins its six.

## Options considered

- **A registry service that each marker registration adds to.** Rejected: a second registration for each marker, and
  a public type for diagnostics alone.
- **A `TryGetBuilder` that returns `null` for an absent marker.** Rejected: an absent library at that point is a
  composition error, which the exception names.
- **`GetOrAddBuilder` alone.** Rejected: it registers the marker, which hides a library that no one added.
- Queries for hosts and diagnostics (chosen).

## Consequences

- A host checks a library as it starts with `provider.IsRegistered<T>()`, and logs `services.GetRegistrationMarkers()`.
- A composition root gets a builder back from the collection instead of carrying one property for each library.
- Smell: a library's `Add…()` that calls `GetBuilder` or `IsRegistered` for a prerequisite (ADR-1004).

## References

- `src/NCode.Registration/ServiceCollectionExtensions.cs`.
- [ADR-1004](1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md),
  [ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md).
- [#36](https://github.com/NCodeGroup/Registration/issues/36),
  [#37](https://github.com/NCodeGroup/Registration/issues/37),
  [#42](https://github.com/NCodeGroup/Registration/issues/42).
