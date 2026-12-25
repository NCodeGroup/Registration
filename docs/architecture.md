# Architecture

How NCode.Registration is built. [assurance-case.md](assurance-case.md) explains why the design meets its security
requirements.

## Components

The package holds these types, all in namespace `NCode.Registration`:

| Component | Role |
|---|---|
| `IRegistrationMarker<TMarker>` | The interface each library's marker, an empty `readonly struct`, implements, so the type system names the library ([ADR-1004](decisions/1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md)). |
| `IServiceBuilder`, `IServiceBuilder<TMarker>` | The builder over one `IServiceCollection` that a library's `Add…Library()` returns and the libraries that need it extend. `NewBuilder` has a default body, so a builder that wraps another implements only `ServiceCollection` ([ADR-1011](decisions/1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md)). |
| `ServiceBuilder<TMarker>` | The builder's implementation, which a composition root's builder derives from and a test creates to stand in for a prerequisite's builder; its public constructor registers the marker, and its members aren't virtual ([ADR-1011](decisions/1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md)). |
| `ServiceCollectionExtensions` | `NewBuilder`, `GetOrAddBuilder`, `GetBuilder`, `AddRegistrationMarker`, `IsRegistered`, `GetRegistrationMarkers`, `TryAddEnumerableInstance`, `TryAddEnumerableInstances` and a `TryAddEnumerable…` call for each lifetime, keyed and unkeyed ([ADR-1009](decisions/1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md), [ADR-1012](decisions/1012-a-registered-library-is-queried-listed-and-its-builder-recovered-at-run-time-outside-a-librarys-registration.md)), and `AddStrictOptions` and `AddOptionsValidator` ([ADR-1010](decisions/1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)), on `IServiceCollection`. `AddStrictOptions` registers the internal `StrictBinding/StrictOptionsChangeTokenSource<TOptions>`, which signals a reload only once the options bind and validate, and otherwise logs the exception at Error, with event ID 1001, under the category `NCode.Registration.StrictOptions`, through the internal `Logging/Log` ([ADR-1013](decisions/1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md)). |
| `ServiceProviderExtensions` | `IsRegistered` on `IServiceProvider`, which says whether the provider resolves a library's marker ([ADR-1012](decisions/1012-a-registered-library-is-queried-listed-and-its-builder-recovered-at-run-time-outside-a-librarys-registration.md)). |
| `StrictConfigurationBindingExtensions` | `BindStrictly` and `ThrowOnUnknownChildren` on `IConfigurationSection`. `BindStrictly` finds every mismatch with the internal `StrictBinding/ConfigurationMismatchFinder` before it binds: it binds each element of a collection, and each property whose type the binder can refuse to create, alone first, reads what a property or a dictionary holds as the binder does, and checks the keys under a value a dictionary holds on a copy ([ADR-1005](decisions/1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md), [ADR-1013](decisions/1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md), [ADR-1016](decisions/1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md) to [ADR-1023](decisions/1023-bindstrictly-binds-a-keys-child-keys-by-its-objects-properties-and-its-value-by-conversion-whatever-its-type.md)). No exception either throws holds a configuration value ([ADR-1017](decisions/1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md)). |

The package depends only on Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Configuration.Binder, Microsoft.Extensions.Options and Microsoft.Extensions.Logging.Abstractions ([ADR-1010](decisions/1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)), and holds no library's marker ([ADR-1006](decisions/1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md)).

The package sets `IsAotCompatible`: `BindStrictly` and both `AddStrictOptions` overloads carry
`RequiresUnreferencedCode` and `RequiresDynamicCode`, every other member is trim and AOT safe, and the package
suppresses no trim or AOT warning
([ADR-1014](decisions/1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md)).

`NCode.Registration.Testing`, a second package that each release ships beside `NCode.Registration` at the same
version, holds `RegistrationTestingExtensions`, whose `BuildValidatedProvider`, `ValidateStartup` and
`GetRejectedKeys` a library's tests call, and the `RejectedKey` record, in namespace `NCode.Registration.Testing`. It
depends only on `NCode.Registration`, Microsoft.Extensions.DependencyInjection and Microsoft.Extensions.Options, and
on no test framework, and `GetRejectedKeys` reads the lines of the message that strict binding throws, which every
1.x release keeps
([ADR-1027](decisions/1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md)).

`NCode.Registration.Analyzers`, a third package that each release ships beside `NCode.Registration` at the same
version, reports the registration smells a compiler can see as warnings in a C# project that references
`NCode.Registration`. It targets netstandard2.0, references only Microsoft.CodeAnalysis.CSharp, at the version
`Directory.Packages.props` pins, holds its assembly under `analyzers/dotnet/cs/`, is a development dependency and
depends on no package. Each rule is an internal analyzer of its own, such as `BindStrictlyAnalyzer` for NCR0001,
whose descriptor `DiagnosticDescriptors` holds with a help link to the rule's section of the site's analyzers page,
and `AnalyzerReleases.Shipped.md` and `AnalyzerReleases.Unshipped.md` list the rules
([ADR-1026](decisions/1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md)):
the change that releases a version moves the unshipped ones under that version's heading in
`AnalyzerReleases.Shipped.md` with `build/Update-AnalyzerReleases.ps1`
([ADR-1030](decisions/1030-each-analyzer-rule-is-listed-under-the-release-that-shipped-it-and-the-gate-checks-it-against-the-tag.md)).

## Design Rules

- Decisions the design rests on are recorded in [decisions/](decisions/README.md).
- The public API is stable from v1.0.0, the package's first stable release: it is the API ADR-1009 to ADR-1014
  decide, frozen once NCode.Jose, NCode.Secrets and NCode.Identity build against its release candidate
  ([ADR-1015](decisions/1015-v1-0-0-freezes-the-api-these-records-decide-once-jose-secrets-and-identity-build-against-its-candidate.md),
  [ADR-1024](decisions/1024-v1-0-0-is-the-first-stable-release-and-every-compatibility-rule-binds-from-its-tag.md),
  [#45](https://github.com/NCodeGroup/Registration/issues/45)), and [api-compatibility.md](api-compatibility.md)
  says how it evolves.
- Warnings are errors ([ADR-0100](decisions/project-template/0100-warnings-are-errors-in-every-project.md)), and
  disallowed APIs are banned at build time
  ([ADR-0102](decisions/project-template/0102-disallowed-apis-are-banned-at-build-time.md)).
- The public API is tracked and evolves compatibly
  ([ADR-0131](decisions/project-template/0131-public-api-is-tracked-and-evolves-compatibly.md)), and each package is
  validated against the last published package
  ([ADR-0147](decisions/project-template/0147-packages-are-validated-against-the-last-published-package.md)).

## Documentation

The site at <https://registration.ncode.io/> is built from `docs/site/` by NCodeGroup/docs' toolchain through
`build/site.mjs`
([ADR-1003](decisions/1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md),
[ADR-1008](decisions/1008-the-repository-holds-a-copy-of-the-docs-toolchains-launcher-as-build-site-mjs.md)). Every C#
sample in the READMEs and on the site is a compiled, passing test
([ADR-1007](decisions/1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md)), and the site's
API reference is generated from the XML documentation of `NCode.Registration` and `NCode.Registration.Testing`
([ADR-1031](decisions/1031-the-site-s-api-reference-is-generated-from-the-two-packages-xml-documentation-and-the-api-map-is-removed.md)).

## Build and Release

CI runs the project's commands on every pull request (`.github/workflows/ci.yml`). Its gate, `build/gate.ps1`, checks
the samples' keys, that the READMEs' samples match their tests, that each analyzer rule a release tag shipped is
listed under that release
([ADR-1030](decisions/1030-each-analyzer-rule-is-listed-under-the-release-that-shipped-it-and-the-gate-checks-it-against-the-tag.md)),
publishes `tests/NCode.Registration.TrimmedApp` trimmed and runs it, then runs the Definition of Done,
`build/dod.ps1`, and last checks that each package lists exactly the dependencies `build/PackageDependencies.json`
gives it
([ADR-1028](decisions/1028-the-gate-fails-when-a-package-lists-a-dependency-that-build-packagedependencies-json-doesnt-give-it.md)).
Releases are tagged and published as
[ADR-0016](decisions/project-template/0016-releases-are-tagged-and-published-when-their-pull-request-merges.md) records.
`publish.yml` tests and packs the tagged commit, pushes to nuget.org through trusted publishing from the `nuget`
environment, which takes release tags only, and calls `release-provenance.yml` and `raise-baseline.yml`
([ADR-0137](decisions/project-template/0137-the-release-workflow-starts-package-publishing.md),
[ADR-0151](decisions/project-template/0151-release-follow-ups-are-jobs-publish-calls.md)).
