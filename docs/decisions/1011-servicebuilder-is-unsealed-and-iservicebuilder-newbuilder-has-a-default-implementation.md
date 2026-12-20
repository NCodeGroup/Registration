# 1011. ServiceBuilder is unsealed, and IServiceBuilder.NewBuilder has a default implementation

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group

## Context

NCodeGroup/identity's `IdentityServerBuilder`, `IdentityBffBuilder`, `ManagementConsoleBuilder` and
`EndpointGroupBuilder` each implement `ServiceCollection` and a `NewBuilder<T>()` that only delegates, and the first
three call `AddRegistrationMarker<T>()` in their constructors, because `ServiceBuilder<TMarker>` is `sealed` and
`IServiceBuilder.NewBuilder<T>()` has no body (local clone at `0d68bc648`, read 2026-12-13). A default interface member
is reached through the interface: a class that inherits it doesn't expose it through its own type. In an experiment
on 2026-12-13, a wrapper that implements only the interface's collection property gets a default `NewBuilder`,
through the interface, that returns a builder over the wrapped collection.

## Decision

**`ServiceBuilder<TMarker>` is a `public class` that a composition root's builder derives from, and
`IServiceBuilder.NewBuilder<TNewMarker>()` has a default body, so neither a derived builder nor a wrapper repeats
them.**

1. `ServiceBuilder<TMarker>` is neither `sealed` nor `abstract`. Its public constructor,
   `ServiceBuilder(IServiceCollection)`, registers the marker, and a derived builder calls it; the constructor that
   skips the marker stays `internal`.
2. Its `ServiceCollection` and `NewBuilder<TNewMarker>()` aren't `virtual`: a derived builder adds members, such as
   the builders of its prerequisites, and never changes how it gets the collection or creates a builder.
3. `IServiceBuilder.NewBuilder<TNewMarker>()` has the default body `ServiceCollection.NewBuilder<TNewMarker>()`, so
   a builder that implements `IServiceBuilder` or `IServiceBuilder<TMarker>` with only `ServiceCollection`, such as a
   group builder that wraps another, gets it.
4. `ServiceBuilder<TMarker>` keeps its public `NewBuilder<TNewMarker>()`, so a call through the class's type
   compiles.

## Options considered

- **A `protected` constructor that registers the marker.** Rejected: the public constructor does the same, and a test
  creates a prerequisite's builder with it.
- **An `abstract` base class.** Rejected: a test and a library registration need a builder they can create.
- **`sealed`, and an interface member without a body.** Rejected: each composition root repeats three members.
- **`virtual` members.** Rejected: no builder needs another collection or another way to create a builder.
- An unsealed class and a default interface body (chosen).

## Consequences

- A composition root's builder is `class XBuilder : ServiceBuilder<X>, IXBuilder`, with only its own members.
- A wrapper that implements only the interface calls `NewBuilder` through the interface, or declares it on its own
  type.
- Smell: a builder that calls `AddRegistrationMarker` in its constructor, or implements `NewBuilder` only to delegate.

## References

- `src/NCode.Registration/ServiceBuilder.cs`, `src/NCode.Registration/IServiceBuilder.cs`.
- [ADR-1004](1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md): Every library registration returns a marker builder, so a missing prerequisite fails to compile.
- [#36](https://github.com/NCodeGroup/Registration/issues/36),
  [#41](https://github.com/NCodeGroup/Registration/issues/41).
