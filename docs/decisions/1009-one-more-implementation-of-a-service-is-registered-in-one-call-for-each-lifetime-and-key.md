# 1009. One more implementation of a service is registered in one call, for each lifetime and key

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group

## Context

A library that registers one of several implementations of a service writes
`var descriptor = ServiceDescriptor.Singleton<TService, TImplementation>();` and then
`services.TryAddEnumerable(descriptor);`. `git grep` counts 294 `TryAddEnumerable(` calls in NCodeGroup/identity, 41
in NCodeGroup/Jose and 23 in NCodeGroup/Secrets, and Jose calls `TryAddEnumerableInstance` 13 times, in loops over its
algorithm, key-type and curve instances (local clones at identity `0d68bc648`, Jose `7fdddcf` and Secrets `95a7b9d`,
read 2026-12-13). `TryAddEnumerable` is in Microsoft.Extensions.DependencyInjection.Abstractions, which the package
references
([ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md)).
With the version `Directory.Packages.props` pins, it skips a descriptor whose service type, service key and
implementation type match one already registered, and throws `ArgumentException` when the implementation type is the
service type, and a keyed descriptor with a `null` key is unkeyed (experiment, 2026-12-13).

## Decision

**`ServiceCollectionExtensions` gives `IServiceCollection` one `TryAddEnumerable…` call per lifetime, each with a
keyed form, and a bulk form of `TryAddEnumerableInstance`, so one more implementation takes one line.**

1. In its `extension(IServiceCollection serviceCollection)` block, where `TService : class` and
   `TImplementation : class, TService`:
   - `TryAddEnumerableSingleton<TService, TImplementation>()`,
     `TryAddEnumerableScoped<TService, TImplementation>()` and
     `TryAddEnumerableTransient<TService, TImplementation>()`;
   - `TryAddEnumerableKeyedSingleton<TService, TImplementation>(object? serviceKey)`,
     `TryAddEnumerableKeyedScoped<TService, TImplementation>(object? serviceKey)` and
     `TryAddEnumerableKeyedTransient<TService, TImplementation>(object? serviceKey)`, where a `null` key registers
     unkeyed, as `ServiceDescriptor.KeyedSingleton` does.
2. Each builds the `ServiceDescriptor` of its lifetime and passes it to `TryAddEnumerable`, so a repeated call
   registers once and another implementation of the same service registers beside it, and each returns the
   collection.
3. `TryAddEnumerableInstances<TService>(IEnumerable<TService> instances)`, where `TService : class`, calls
   `TryAddEnumerableInstance` for each instance in order and returns the collection. A `null` element throws
   `ArgumentException` naming `instances` before any instance registers.
4. A `null` collection or `instances` throws `ArgumentNullException` naming the parameter, as the other extensions
   do.
5. A registration through a factory, or of a keyed instance, keeps `ServiceDescriptor` and `TryAddEnumerable`: the
   helpers cover the type pairs and instances that the consumers repeat.
6. The helpers add no package dependency.

## Options considered

- **One method that takes a `ServiceLifetime`.** Rejected: Microsoft.Extensions names the lifetime in the method, as
  `TryAddSingleton` does, and a lifetime argument hides it in the call's arguments.
- **`Add…` names.** Rejected: an `Add…` method registers on every call, and these register once.
- **The descriptor at each call site.** Rejected: the two-statement pattern stays at every registration.
- One call per lifetime and key (chosen).

## Consequences

- One more implementation is one line, and its lifetime shows in the method's name.
- `TryAddEnumerableSingleton<TService, TService>()` throws, as `TryAddEnumerable` does for an implementation type that
  is its service type.
- Smell: `ServiceDescriptor.Singleton`, `Scoped` or `Transient` with two type arguments passed straight to
  `TryAddEnumerable` in a library that uses this package.

## References

- `src/NCode.Registration/ServiceCollectionExtensions.cs`.
- [ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md): The package holds only the builder and strict binding, and each library's marker stays in that library's package.
- [#36](https://github.com/NCodeGroup/Registration/issues/36),
  [#38](https://github.com/NCodeGroup/Registration/issues/38).
