# 1027. NCode.Registration.Testing holds a validated provider, a startup check and a reader of rejected keys, for any test framework

- **Status:** Accepted
- **Date:** 2026-12-14
- **Deciders:** NCode Group

## Context

The guide [Test a library's registration](https://registration.ncode.io/guides/test-a-library-registration/) tests a
registration with `NCode.Registration` and the dependency injection and options packages alone:
`new ServiceBuilder<TMarker>(services)` stands in for a prerequisite, `GetBuilder<TMarker>()` and
`GetOrAddBuilder<TMarker>()` get a builder back, `IsRegistered<TMarker>()` and `GetRegistrationMarkers()` check the
markers, and `IStartupValidator.Validate()` binds and validates the options as a host does when it starts. Its samples
compile against Microsoft.Extensions.DependencyInjection, which holds `BuildServiceProvider(ServiceProviderOptions)`,
and Microsoft.Extensions.Options, which holds `IStartupValidator`, with no host package
(`tests/NCode.Registration.Site.Tests/NCode.Registration.Site.Tests.csproj`). `NCode.Registration` references
Microsoft.Extensions.DependencyInjection.Abstractions, not Microsoft.Extensions.DependencyInjection
([ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)).

The guide's Pitfalls name what such a test gets wrong: a provider built without `ValidateOnBuild` and
`ValidateScopes`, which passes while a service's dependency is missing; a test that never validates the options, so a
key no property takes goes unnoticed; and a check of the binder's message or an inner exception, which the exception
`BindStrictly` throws doesn't hold. That exception's message lists each key on a line of its own,
`- '<full key path>': <reason>` for `BindStrictly` and `- '<full key path>'` for `ThrowOnUnknownChildren`, and every
1.x release keeps those lines ([docs/api-compatibility.md](../api-compatibility.md),
[ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md)).

## Decision

**`NCode.Registration.Testing` is a package of its own, built in this repository and released with
`NCode.Registration` at the same version, that holds a validated provider, a startup check and a reader of the keys
strict binding rejects, references no test framework, and adds no member to `NCode.Registration`.**

1. Its public API, in the namespace `NCode.Registration.Testing`, declared as extension members of a static class
   `RegistrationTestingExtensions`, as `NCode.Registration` declares its own:
   - `BuildValidatedProvider()` on `IServiceCollection`, which returns the `ServiceProvider` that
     `BuildServiceProvider` builds with `ValidateOnBuild` and `ValidateScopes` set;
   - `ValidateStartup()` on `IServiceProvider`, which resolves `IStartupValidator` and calls its `Validate()`, and
     validates nothing when the provider has none, since no options were registered with `ValidateOnStart()`;
   - `GetRejectedKeys()` on `Exception`, which returns an `IReadOnlyList<RejectedKey>`, one for each line
     `- '<full key path>': <reason>` or `- '<full key path>'` of the exception's message, or of the message of each
     exception an `AggregateException` holds, in their order, and throws `ArgumentException` when it finds none, so a
     test never passes on an exception that rejected no key;
   - `RejectedKey`, a `sealed record` with the `string Path` of the key and its `string? Reason`, which is `null` for a
     `ThrowOnUnknownChildren` line.
2. It holds nothing `NCode.Registration` or the dependency injection and options packages already give a test: no
   stand-in for a prerequisite beyond `new ServiceBuilder<TMarker>(services)` and `GetOrAddBuilder<TMarker>()`, no
   check of the markers beyond `IsRegistered<TMarker>()` and `GetRegistrationMarkers()`, and no host.
3. It references no test framework: each member returns a value or throws the exception the provider, the validator or
   the member throws, which xUnit, NUnit, MSTest and TUnit each report as a failed test. Its own tests run on the
   test framework `Directory.Packages.props` pins, as the repository's other tests do.
4. The package:
   - is the project `src/NCode.Registration.Testing/`, which targets the framework `NCode.Registration` targets;
   - depends on `NCode.Registration` at its own version, and on Microsoft.Extensions.DependencyInjection and
     Microsoft.Extensions.Options at the versions `Directory.Packages.props` pins, and on no other package;
   - takes the version `version.json` gives every project, so each release that `publish.yml` publishes
     ([ADR-1002](1002-the-package-is-published-by-publish-yml-through-nuget-org-trusted-publishing.md)) ships it beside
     `NCode.Registration`, at the same version;
   - tracks its public API in its own `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`, and keeps it compatible
     in every release that ships it, as [docs/api-compatibility.md](../api-compatibility.md) says.
5. [#89](https://github.com/NCodeGroup/Registration/issues/89) builds the package, and the guide shows its members, each
   sample a compiled test
   ([ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md)).

## Options considered

- **A package for each test framework, with that framework's assertions.** Rejected: each would release with that
  framework's versions, for members that report a failure by throwing in any framework.
- **A harness that registers, builds and validates in one call.** Rejected: it hides the registration a test is
  about, and a library's test registers what that test needs.
- **The members in `NCode.Registration`.** Rejected: members a test alone uses would join the 1.x API, and
  `BuildValidatedProvider()` needs Microsoft.Extensions.DependencyInjection, a fifth package dependency, which ADR-1010
  rules out.
- A package of its own in this repository, released with `NCode.Registration` (chosen).

## Consequences

- A test writes `services.BuildValidatedProvider()`, `provider.ValidateStartup()` and `exception.GetRejectedKeys()`,
  and asserts on a key's path and reason, never on the binder's message.
- `GetRejectedKeys()` reads the lines every 1.x release keeps; a major release that changes them changes the reader
  in the same release.
- `Directory.Build.props` gives every packable project `NCode.Registration`'s package validation baseline; the
  testing package's project overrides `PackageValidationBaselineVersion` to empty, so package validation compares its
  pack with no published package, until nuget.org lists a version of it.
- Smell: a member that names a test framework's type, or a member `NCode.Registration` or the dependency injection and
  options packages already give a test.

## References

- [#84](https://github.com/NCodeGroup/Registration/issues/84),
  [#89](https://github.com/NCodeGroup/Registration/issues/89).
- [ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md),
  [ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md),
  [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md).
- `tests/NCode.Registration.Site.Tests/Guides/TestALibraryRegistrationSamples.cs`, the guide's samples.
