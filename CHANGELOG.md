# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Until the first stable release, the [Unreleased] section describes the product as it is, not its changes.

## [Unreleased]

### Added

- `NCode.Registration`, a package for the current LTS of .NET that depends only on Microsoft.Extensions.DependencyInjection.Abstractions and Microsoft.Extensions.Configuration.Binder and holds no library's marker, published to nuget.org through trusted publishing. ([#5](https://github.com/NCodeGroup/Registration/issues/5), [ADR-1002](docs/decisions/1002-the-package-is-published-by-publish-yml-through-nuget-org-trusted-publishing.md), [ADR-1006](docs/decisions/1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md))
- Marker builders: a library's marker is an empty `readonly struct` implementing `IRegistrationMarker<TMarker>`, its `Add…Library()` returns `IServiceBuilder<TMarker>`, and a registration that needs another library extends that library's builder, so a missing prerequisite doesn't compile. `NewBuilder<TMarker>()` and `new ServiceBuilder<TMarker>(…)` register the marker and throw `InvalidOperationException` when it is already registered, `GetOrAddBuilder<TMarker>()` shares one marker among several registrations, and `IsRegistered<TMarker>()` reports it. ([#5](https://github.com/NCodeGroup/Registration/issues/5), [ADR-1004](docs/decisions/1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md))
- `TryAddEnumerableInstance<TService>(instance)` registers an instance as one of several singletons of a service, once per instance. ([#5](https://github.com/NCodeGroup/Registration/issues/5))
- `BindStrictly(instance)` binds an `IConfigurationSection` so that a key at any depth that maps to no property, or a value its property can't take, throws `InvalidOperationException` naming the section and the bound type. ([#5](https://github.com/NCodeGroup/Registration/issues/5), [ADR-1005](docs/decisions/1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md))
