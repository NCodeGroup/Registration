# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Until the first stable release, the [Unreleased] section describes the product as it is, not its changes.

## [Unreleased]

### Added

- `NCode.Registration`, a package for the current LTS of .NET that depends only on Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Options and Microsoft.Extensions.Logging.Abstractions and holds no library's marker, published to nuget.org through trusted publishing. ([#5](https://github.com/NCodeGroup/Registration/issues/5), [#40](https://github.com/NCodeGroup/Registration/issues/40), [ADR-1002](docs/decisions/1002-the-package-is-published-by-publish-yml-through-nuget-org-trusted-publishing.md), [ADR-1006](docs/decisions/1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md), [ADR-1010](docs/decisions/1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md))
- Marker builders: a library's marker is an empty `readonly struct` implementing `IRegistrationMarker<TMarker>`, its `Add…Library()` returns `IServiceBuilder<TMarker>`, and a registration that needs another library extends that library's builder, so a missing prerequisite doesn't compile. `NewBuilder<TMarker>()` and `new ServiceBuilder<TMarker>(…)` register the marker and throw `InvalidOperationException` when it is already registered, `GetOrAddBuilder<TMarker>()` shares one marker among several registrations, and `IsRegistered<TMarker>()` reports it. ([#5](https://github.com/NCodeGroup/Registration/issues/5), [ADR-1004](docs/decisions/1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md))
- `TryAddEnumerableInstance<TService>(instance)` registers an instance as one of several singletons of a service, once per instance. ([#5](https://github.com/NCodeGroup/Registration/issues/5))
- `BindStrictly(instance)` binds an `IConfigurationSection` strictly: every key at any depth, in lists, arrays, dictionaries and types bound through their constructor too, that maps to no property, whose value its property can't take, whose value stands where child keys are expected, or whose value is for a property with no setter, is listed in one `InvalidOperationException` by its full key path, with the reason and never the value; a section that matches binds as the binder binds it. ([#5](https://github.com/NCodeGroup/Registration/issues/5), [#39](https://github.com/NCodeGroup/Registration/issues/39), [ADR-1005](docs/decisions/1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md), [ADR-1013](docs/decisions/1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md))
