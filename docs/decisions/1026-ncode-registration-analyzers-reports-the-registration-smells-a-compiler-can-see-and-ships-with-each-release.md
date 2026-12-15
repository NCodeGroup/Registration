# 1026. NCode.Registration.Analyzers reports the registration smells a compiler can see, and ships with each release

- **Status:** Accepted (amended by 1030)
- **Date:** 2026-12-14
- **Deciders:** NCode Group

## Context

The records and the guides name the smells of a registration that uses `NCode.Registration`: each record's
Consequences names one, and each guide's `## Pitfalls` says what a reader writes, what happens and what to write
instead. A person finds them in a review, or the host finds them when it starts. Some show in one call or one
declaration, such as `ConfigurationBinder.Bind` on a section
([ADR-1005](1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md)) or a `ServiceDescriptor` passed
to `TryAddEnumerable`
([ADR-1009](1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md)). Others
depend on the keys a host configures, how often a host calls a registration or how a service reads its options, which
only the running host sees.

A Roslyn analyzer reaches a project through a NuGet package that holds its assembly under `analyzers/dotnet/cs/`,
which the compiler loads for C# projects only
([NuGet's analyzer conventions](https://learn.microsoft.com/en-us/nuget/guides/analyzers-conventions), read
2026-12-14). Microsoft.CodeAnalysis.Analyzers asks an analyzer assembly to target netstandard2.0 (RS1041) and to
reference only the assemblies every compiler provides (RS1038), which leaves out Microsoft.CodeAnalysis.Workspaces,
the assembly a code fix needs, and to list each release's rules in `AnalyzerReleases.Shipped.md` and
`AnalyzerReleases.Unshipped.md` (RS2008)
([the rules' list](https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/Microsoft.CodeAnalysis.Analyzers.md),
read 2026-12-14). An analyzer loads only in a compiler at least as new as the Microsoft.CodeAnalysis it references:
Roslyn 5.0.0, which brings C# 14, needs Visual Studio 2026 version 18.0 or later
([Roslyn version support](https://learn.microsoft.com/en-us/visualstudio/extensibility/roslyn-version-support),
[Roslyn's NuGet packages](https://github.com/dotnet/roslyn/blob/main/docs/wiki/NuGet-packages.md), read 2026-12-14).
A NuGet package marked as a development dependency is left out of the dependencies of a package that references it
([the nuspec reference](https://learn.microsoft.com/en-us/nuget/reference/nuspec#developmentdependency), read
2026-12-14).

## Decision

**`NCode.Registration.Analyzers` is a package of its own, built in this repository and released with
`NCode.Registration` at the same version, that reports the ten smells below as warnings in a C# project that
references `NCode.Registration`. `NCode.Registration` doesn't depend on it, and gains no member for it.**

1. The rules. Each reports only in a compilation that references `NCode.Registration`, finds each type and member it
   checks by its metadata name, and has the default severity Warning:

   | ID | Reports | Write instead | Named in |
   | --- | --- | --- | --- |
   | NCR0001 | a call to a `Bind` overload of `ConfigurationBinder` | `BindStrictly` | ADR-1005, Bind configuration strictly |
   | NCR0002 | `OptionsBuilder<TOptions>.Configure` with a delegate that calls `BindStrictly` | `AddStrictOptions<TOptions>(section)`, which also calls `ValidateOnStart()` | ADR-1010, Bind configuration strictly |
   | NCR0003 | `TryAddEnumerable` of a descriptor that `ServiceDescriptor.Singleton`, `Scoped`, `Transient`, `KeyedSingleton`, `KeyedScoped` or `KeyedTransient` makes with two type arguments | `TryAddEnumerableSingleton<TService, TImplementation>()` or the overload of its lifetime and key | ADR-1009 |
   | NCR0004 | `TryAddEnumerable` of a descriptor that `ServiceDescriptor.Singleton<TService>` makes from an instance | `TryAddEnumerableInstance<TService>(instance)` | Write a library registration |
   | NCR0005 | a `TryAddEnumerable…<TService, TImplementation>` call whose two type arguments are one type, which throws `ArgumentException` | the service the callers resolve as `TService` | Write a library registration |
   | NCR0006 | `IsRegistered<TMarker>()` or `GetBuilder<TMarker>()` on an `IServiceCollection`, in a method that returns an `IServiceBuilder<T>` | extend `IServiceBuilder<TMarker>` | ADR-1004, ADR-1012, Write a library registration |
   | NCR0007 | `NewBuilder<TMarker>()` on a builder whose own marker is `TMarker`, which throws `InvalidOperationException` | `return builder;` | Require another library |
   | NCR0008 | `AddRegistrationMarker<TMarker>()` in a constructor or member initializer of a class derived from `ServiceBuilder<TMarker>`, which throws `InvalidOperationException` | nothing: the base constructor registers the marker | ADR-1011, Write a library registration |
   | NCR0009 | a parameter whose type implements `IRegistrationMarker<T>` | a parameter of type `IServiceBuilder<T>` | Require another library |
   | NCR0010 | `UnconditionalSuppressMessage` for `IL2026` or `IL3050` on a member that calls `BindStrictly` or `AddStrictOptions` | keep the warning | ADR-1014, Bind configuration strictly |

2. No rule reports these smells:
   - The shape of an options type, such as a list property that holds an array or a get-only `object` property
     (ADR-1018 to ADR-1023 and the Pitfalls of Bind configuration strictly): whether one is a smell depends on the keys
     a host configures, and `BindStrictly` reports each by its key path when the host starts.
   - A test that builds its provider without validation, never validates the options, expects the binder's message or
     an inner exception, or expects an element to be missing (ADR-1013, ADR-1016 to ADR-1018 and the Pitfalls of Test a
     library's registration): no call shows what a test goes on to resolve or assert.
     [ADR-1027](1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md)
     gives a test the calls for a validated provider, the startup check and the keys an exception rejects.
   - A smell that depends on how a host calls a registration or reads its options: `NewBuilder` in a registration that
     runs more than once, a parent section no `ThrowOnUnknownChildren` checks, and `IOptionsSnapshot<TOptions>` or
     `IOptions<TOptions>` for options a reload or a name changes (Write a library registration, Register strict
     options).
   - An `Add…Library()` that extends or returns `IServiceCollection`
     ([ADR-1004](1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md)):
     whether a library has a prerequisite shows in its services' constructors, not in its registration's signature.
   - A marker in a package other than its library's, and a builder that implements `NewBuilder` only to delegate
     ([ADR-1011](1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md)): the
     first is a package layout no compilation sees, and the second does what the default body does.
   - A smell that shows in a log, an environment, a constructor's behavior or the text of a message, such as a
     misspelled section name, a key that holds both a value and child keys, a search of a log for a value, a
     constructor with a side effect that the binder calls, or a value a setter's own exception quotes: no call or
     declaration shows what the data holds or what the code does.
   - A smell that depends on the order of a test's calls, or that the compiler reports: whether
     `new ServiceBuilder<TMarker>(services)` follows a registration of the library shows in no single call, and the
     default `NewBuilder` called through a wrapper's own type doesn't compile.
   - A smell of this repository, such as a fifth package dependency
     ([ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)):
     the repository's own checks find them.
3. The package:
   - is the project `src/NCode.Registration.Analyzers/`, which targets netstandard2.0 (RS1041) and references only
     Microsoft.CodeAnalysis.CSharp, with `PrivateAssets="all"`, at the version `Directory.Packages.props` pins, no newer
     than the compiler of the SDK `global.json` selects (RS1038);
   - holds its assembly under `analyzers/dotnet/cs/` and none under `lib/`, is marked as a development dependency, and
     depends on no package;
   - takes the version `version.json` gives every project, so each release that `publish.yml` publishes
     ([ADR-1002](1002-the-package-is-published-by-publish-yml-through-nuget-org-trusted-publishing.md)) ships it beside
     `NCode.Registration`, at the same version;
   - lists its rules in `AnalyzerReleases.Shipped.md` and `AnalyzerReleases.Unshipped.md` (RS2008), adds a rule only in
     a minor or major release, and never changes or reuses a rule's ID;
   - gives each rule a help link to the site's page for the analyzer, which names the record and the guide behind it;
   - has no code fix: a code fix needs Microsoft.CodeAnalysis.Workspaces, which RS1038 keeps out of the analyzer's
     assembly, and a record of its own decides one.
4. [#88](https://github.com/NCodeGroup/Registration/issues/88) builds the package.

## Options considered

- **The analyzer inside the `NCode.Registration` package.** Rejected: every consumer would take its warnings with a
  minor release, so a build that treats warnings as errors would break on an upgrade that adds a rule, in a release
  that [docs/api-compatibility.md](../api-compatibility.md) keeps compatible.
- **A dependency of `NCode.Registration` on the analyzer package.** Rejected: the same break on an upgrade, and a fifth
  package dependency, which
  [ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)
  rules out.
- **A repository of its own.** Rejected: the rules follow this package's API, so they change and release with it.
- **Rules at the severity Info.** Rejected: a project opts in by referencing the package, and `.editorconfig` lowers
  any rule it doesn't want.
- **Each smell the records and guides name.** Rejected: a rule that guesses at the keys a host configures, or at how a
  host calls a registration, reports code that works.
- A package of its own in this repository, released with `NCode.Registration` (chosen).

## Consequences

- A library or host references `NCode.Registration.Analyzers` with `PrivateAssets="all"`, at the version of
  `NCode.Registration` it references, and sees the ten smells as warnings while it builds.
- A rule a minor release adds can fail the build of a project that treats warnings as errors when it takes that
  release of the analyzer; the release's notes name each rule it adds.
- A smell that a record or a guide names and no rule here reports gets a rule only through a record that amends this
  one.
- `Directory.Build.props` gives every packable project `NCode.Registration`'s package validation baseline; the
  analyzer's project overrides `PackageValidationBaselineVersion` to empty, so package validation compares its pack with
  no published package, until nuget.org lists a version of it.
- Smell: a rule that reports in a project that doesn't reference `NCode.Registration`, or one ID for two rules.

## References

- [#83](https://github.com/NCodeGroup/Registration/issues/83),
  [#88](https://github.com/NCodeGroup/Registration/issues/88).
- [ADR-1004](1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md),
  [ADR-1005](1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md),
  [ADR-1009](1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md),
  [ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md),
  [ADR-1011](1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md),
  [ADR-1012](1012-a-registered-library-is-queried-listed-and-its-builder-recovered-at-run-time-outside-a-librarys-registration.md),
  [ADR-1014](1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md),
  [ADR-1027](1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md).
- The guides [Bind configuration strictly](https://registration.ncode.io/guides/bind-configuration-strictly/),
  [Write a library registration](https://registration.ncode.io/guides/write-a-library-registration/) and
  [Require another library](https://registration.ncode.io/guides/require-another-library/).
