# 1015. v1.0.0 freezes the API these records decide, once Jose, Secrets and identity build against its candidate

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group
- **Amends:** 1000

## Context

[ADR-1000](1000-the-packages-versions-start-at-0-1-0-and-stay-below-1-0-0-until-a-stable-release.md) decision 5 holds
v1.0.0 until NCode.Jose and NCode.Identity build against the published package and no change to its public API is
pending, and a package published to check that is the release itself. NCode.Secrets references the package too
(`src/NCode.Secrets.Abstractions/NCode.Secrets.Abstractions.csproj`, local clone of NCodeGroup/Secrets at `95a7b9d`,
read 2026-12-13). Under `pre-release: untracked`, the project is pre-release until a version tag of 1.0.0 or later,
the plan whose `Release:` line names the first stable version moves the changelog's catalog into that version's
section, and the Landing key keeps `untracked`
([project-template ADR-0015](project-template/0015-a-pre-release-project-describes-the-product-as-it-is.md) decisions
1 and 6). From v1.0.0, the public API evolves backward-compatibly
([project-template ADR-0131](project-template/0131-public-api-is-tracked-and-evolves-compatibly.md)), and a break is a
major version
([project-template ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md)).

## Decision

**v1.0.0's public API is the API `src/NCode.Registration/PublicAPI.Shipped.txt` lists at this record, with the
members ADR-1009 to ADR-1014 decide, and it releases once Jose, Secrets and identity build and pass their tests
against its release candidate.**

1. The types are `IRegistrationMarker<TMarker>`, `IServiceBuilder`, `IServiceBuilder<TMarker>`,
   `ServiceBuilder<TMarker>`, `ServiceCollectionExtensions`, `ServiceProviderExtensions` and
   `StrictConfigurationBindingExtensions`.
2. The members beyond `PublicAPI.Shipped.txt` are: on `IServiceCollection`, the six `TryAddEnumerable…` type-pair
   helpers and `TryAddEnumerableInstances`
   ([ADR-1009](1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md)),
   both `AddStrictOptions` overloads and `AddOptionsValidator`
   ([ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)),
   and `GetRegistrationMarkers` and `GetBuilder`
   ([ADR-1012](1012-a-registered-library-is-queried-listed-and-its-builder-recovered-at-run-time-outside-a-librarys-registration.md));
   on `IConfigurationSection`, `ThrowOnUnknownChildren` (ADR-1010); on `IServiceProvider`, `IsRegistered`
   (ADR-1012); the unsealed `ServiceBuilder<TMarker>` and the default body of `IServiceBuilder.NewBuilder`
   ([ADR-1011](1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md)); and
   the attributes of
   [ADR-1014](1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md).
3. A public member that no record decides doesn't ship in 1.0.0: it waits for a record of its own and a minor
   release.
4. The validation story ([#45](https://github.com/NCodeGroup/Registration/issues/45)) packs the release candidate to a
   local feed and shows that NCode.Jose, NCode.Secrets and NCode.Identity each build and pass their tests against it.
   That stands for ADR-1000's "build against the published package"; a failure is an issue that blocks the release
   story.
5. ADR-1000's "no change to its public API is pending" holds once every story of
   [#35](https://github.com/NCodeGroup/Registration/issues/35) that changes the public API is closed, and the release
   story ([#46](https://github.com/NCodeGroup/Registration/issues/46)) shows it: `./build/Update-PublicApi.ps1 -Release`
   leaves each `PublicAPI.Unshipped.txt` holding only `#nullable enable`.
6. The pre-release period ends with the plan whose `Release:` line names v1.0.0: it moves the `## [Unreleased]`
   catalog and every `changelog.d/` entry into the `1.0.0` section, sets `version.json` to `1.0.0`, and records the
   release in a decision record that supersedes ADR-1000. The Landing key keeps `untracked`, as project-template
   ADR-0015 decision 6 says, and from the v1.0.0 tag every compatibility rule binds.

## Options considered

- **Publish 1.0.0, then validate.** Rejected: a failure then needs another release, and a break a 2.0.0.
- **A labelled candidate on nuget.org, such as `1.0.0-rc.1`.** Rejected:
  [project-template ADR-0075](project-template/0075-a-releases-version-carries-no-prerelease-label.md).
- **Freeze the API that `PublicAPI.Shipped.txt` lists.** Rejected: the three consumers keep the registration code
  ADR-1009 to ADR-1012 remove, and #35 settles the API before its rules bind.
- The API of these records, checked against its candidate (chosen).

## Consequences

- 1.0.0 waits for every story of #35 that changes the public API, and for #45.
- From 1.0.0, an addition is a minor release and a break a major one.
- Smell: a public member of 1.0.0 that no record names.

## References

- `src/NCode.Registration/PublicAPI.Shipped.txt`, `version.json`, `AGENTS.md`.
- [ADR-1000](1000-the-packages-versions-start-at-0-1-0-and-stay-below-1-0-0-until-a-stable-release.md): The package's versions start at 0.1.0 and stay below 1.0.0 until a stable release.
- [Project-template ADR-0015](project-template/0015-a-pre-release-project-describes-the-product-as-it-is.md),
  [project-template ADR-0075](project-template/0075-a-releases-version-carries-no-prerelease-label.md),
  [project-template ADR-0131](project-template/0131-public-api-is-tracked-and-evolves-compatibly.md),
  [project-template ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md).
- [#35](https://github.com/NCodeGroup/Registration/issues/35),
  [#36](https://github.com/NCodeGroup/Registration/issues/36),
  [#45](https://github.com/NCodeGroup/Registration/issues/45),
  [#46](https://github.com/NCodeGroup/Registration/issues/46).
