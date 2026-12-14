# Architecture

How NCode.Registration is built. [assurance-case.md](assurance-case.md) explains why the design meets its security
requirements.

## Components

The package holds these types, all in namespace `NCode.Registration`:

| Component | Role |
|---|---|
| `IRegistrationMarker<TMarker>` | The interface each library's marker, an empty `readonly struct`, implements, so the type system names the library ([ADR-1004](decisions/1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md)). |
| `IServiceBuilder`, `IServiceBuilder<TMarker>` | The builder over one `IServiceCollection` that a library's `Add…Library()` returns and the libraries that need it extend. `NewBuilder` has a default body, so a builder that wraps another implements only `ServiceCollection` ([ADR-1011](decisions/1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md)). |
| `ServiceBuilder<TMarker>` | The builder's implementation, which a composition root's builder derives from; its constructor registers the marker ([ADR-1011](decisions/1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md)). |
| `ServiceCollectionExtensions` | `NewBuilder`, `GetOrAddBuilder`, `GetBuilder`, `AddRegistrationMarker`, `IsRegistered`, `GetRegistrationMarkers`, `TryAddEnumerableInstance`, `TryAddEnumerableInstances` and a `TryAddEnumerable…` call for each lifetime, keyed and unkeyed ([ADR-1009](decisions/1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md), [ADR-1012](decisions/1012-a-registered-library-is-queried-listed-and-its-builder-recovered-at-run-time-outside-a-librarys-registration.md)), and `AddStrictOptions` and `AddOptionsValidator` ([ADR-1010](decisions/1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)), on `IServiceCollection`. `AddStrictOptions` registers the internal `StrictBinding/StrictOptionsChangeTokenSource<TOptions>`, which signals a reload only once the options bind and validate. |
| `ServiceProviderExtensions` | `IsRegistered` on `IServiceProvider`, which says whether the provider resolves a library's marker ([ADR-1012](decisions/1012-a-registered-library-is-queried-listed-and-its-builder-recovered-at-run-time-outside-a-librarys-registration.md)). |
| `StrictConfigurationBindingExtensions` | `BindStrictly` and `ThrowOnUnknownChildren` on `IConfigurationSection`, which finds every mismatch with the internal types in `StrictBinding/` before it binds ([ADR-1005](decisions/1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md), [ADR-1013](decisions/1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md)). |

The package depends only on Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Options and Microsoft.Extensions.Logging.Abstractions ([ADR-1010](decisions/1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)), and holds no library's marker ([ADR-1006](decisions/1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md)).

## Design Rules

- Decisions the design rests on are recorded in [decisions/](decisions/README.md).
- Warnings are errors ([ADR-0100](decisions/project-template/0100-warnings-are-errors-in-every-project.md)), and
  disallowed APIs are banned at build time
  ([ADR-0102](decisions/project-template/0102-disallowed-apis-are-banned-at-build-time.md)).
- The public API is tracked and evolves compatibly
  ([ADR-0131](decisions/project-template/0131-public-api-is-tracked-and-evolves-compatibly.md)), and each package is
  validated against the last published package
  ([ADR-0147](decisions/project-template/0147-packages-are-validated-against-the-last-published-package.md)).

## Build and Release

CI runs the project's commands on every pull request
(`.github/workflows/ci.yml`). Releases are tagged and published as
[ADR-0016](decisions/project-template/0016-releases-are-tagged-and-published-when-their-pull-request-merges.md)
records. `publish.yml` tests and packs the tagged commit, pushes to nuget.org through trusted publishing from the
`nuget` environment, which takes release tags only, and calls `release-provenance.yml` and `raise-baseline.yml`
([ADR-0137](decisions/project-template/0137-the-release-workflow-starts-package-publishing.md),
[ADR-0151](decisions/project-template/0151-release-follow-ups-are-jobs-publish-calls.md)).
