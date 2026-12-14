# 1024. v1.0.0 is the first stable release, and every compatibility rule binds from its tag

- **Status:** Accepted
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Supersedes:** 1000

## Context

[ADR-1000](1000-the-packages-versions-start-at-0-1-0-and-stay-below-1-0-0-until-a-stable-release.md) keeps the
package's versions below 1.0.0 under `pre-release: untracked` until a plan whose `Release:` line names v1.0.0, once
NCode.Jose and NCode.Identity build against the package and no change to its public API is pending.
[ADR-1015](1015-v1-0-0-freezes-the-api-these-records-decide-once-jose-secrets-and-identity-build-against-its-candidate.md)
names the API v1.0.0 freezes, the members ADR-1009 to ADR-1014 decide, and the validation that stands for building
against the published package.

The validation packs the code of v0.14.0 as the release candidate and builds NCode.Jose, NCode.Secrets and
NCode.Identity against it
([#45, validation result](https://github.com/NCodeGroup/Registration/issues/45#issuecomment-7711759799), read
2026-12-14). Jose and Secrets build and pass their tests; Secrets restores once its `Microsoft.Extensions.*` pins reach
the patch the package depends on, as [api-compatibility.md](../api-compatibility.md) says of the dependency floor.
Identity builds, and the 23 of its assertions that fail expect a strict binding message that names a bare key or
carries an inner exception, where the message names the full key path
([ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md))
and holds no configuration value
([ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md)).
No call fails to compile. Every story of [#35](https://github.com/NCodeGroup/Registration/issues/35) that changes the
public API is closed, and `src/NCode.Registration/PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` list the same
API at v0.14.0 as at v1.0.0.

The plan whose `Release:` line names the first stable version ends the pre-release, and the Landing key keeps
`untracked`, which records that the tags below 1.0.0 have no changelog section
([project-template ADR-0015](project-template/0015-a-pre-release-project-describes-the-product-as-it-is.md) decision
6). After the first stable release, the public API evolves additively
([project-template ADR-0131](project-template/0131-public-api-is-tracked-and-evolves-compatibly.md)), and a breaking
change, or a change to validation or security behavior that a consumer can observe, is a major version
([project-template ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md)).
A pre-release library sets no package validation baseline before its first stable release
([project-template ADR-0157](project-template/0157-a-pre-release-library-sets-no-package-validation-baseline.md)),
the project sets its first baseline itself, to a version nuget.org lists
([project-template ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md)), and
`.github/workflows/raise-baseline.yml` raises only a baseline that is set
([project-template ADR-0150](project-template/0150-a-workflow-raises-the-package-validation-baseline-after-each-release.md)).

## Decision

**NCode.Registration 1.0.0 is the package's first stable release. It ships the API ADR-1015 freezes, every line of
which `src/NCode.Registration/PublicAPI.Shipped.txt` lists, and from its tag, v1.0.0, every compatibility rule
binds.**

1. The release. `version.json` holds `1.0.0`, and its `assemblyVersion` precision, `major`, gives the assembly version
   `1.0.0.0`, which every 1.x release keeps. The merge of the pull request whose `Release:` line names v1.0.0 has
   `.github/workflows/tag-release.yml` tag the merge commit `v1.0.0` and publish the GitHub release from the
   `## [1.0.0]` section of `CHANGELOG.md`, and `.github/workflows/publish.yml` pushes the package to nuget.org
   ([ADR-1002](1002-the-package-is-published-by-publish-yml-through-nuget-org-trusted-publishing.md)).
2. The API. `./build/Update-PublicApi.ps1 -Release` moves every line into `PublicAPI.Shipped.txt`, so
   `PublicAPI.Unshipped.txt` holds only `#nullable enable` at the release, and after it each change since the last
   release. The frozen API is the seven types and the members ADR-1015 decisions 1 and 2 name, with the parts that
   [api-compatibility.md](../api-compatibility.md) says count as much as the signatures.
3. The rules. From v1.0.0 an addition is a minor release and a fix a patch; a removal is marked `[Obsolete]` in a
   minor release and deleted in the next major; and a change that breaks a signature, its nullability or a part
   api-compatibility.md lists is a major release (project-template ADR-0131 and ADR-0136).
4. Strict binding's behavior is validation and security behavior (project-template ADR-0136). A 1.x release never
   refuses a section that an earlier 1.x release binds with `BindStrictly`, `ThrowOnUnknownChildren` or
   `AddStrictOptions`, and keeps `InvalidOperationException` as the type of the exception that `BindStrictly` and
   `ThrowOnUnknownChildren` throw for a key they refuse, the first line of its message and its lines, each
   `- '<full key path>': <reason>` for `BindStrictly` and `- '<full key path>'` for `ThrowOnUnknownChildren`
   (ADR-1013 decisions 2 and 6), that it holds no configuration value (ADR-1017), and the event ID 1001 and category
   `NCode.Registration.StrictOptions` of the Error log of a reload that doesn't bind. An exception that the caller's
   own code throws, such as a setter's, propagates as the binder raises it, and these rules leave it out (ADR-1013
   decision 4, ADR-1017 decision 4). A reason's wording isn't part of it: a minor release may reword one, and its
   changelog entry says so.
5. The baseline. The release sets no `PackageValidationBaselineVersion`, since nuget.org lists 1.0.0 only once the
   release publishes it (project-template ADR-0157). The first change after nuget.org lists 1.0.0 sets it to `1.0.0`
   in `Directory.Build.props` (project-template ADR-0147), and from then `raise-baseline.yml` raises it after each
   release (project-template ADR-0150).
6. The changelog. The `## [1.0.0]` section of `CHANGELOG.md` describes everything 1.0.0 ships: the `## [Unreleased]`
   catalog and every entry file of `changelog.d/` move into it. Each later plan writes its changes to an entry file,
   under Keep a Changelog's groups
   ([project-template ADR-0081](project-template/0081-changelog-entries-are-a-file-per-plan-and-the-merge-settles-the-version.md)),
   and the Landing key keeps `pre-release: untracked`, as project-template ADR-0015 decision 6 says.

## Options considered

- **Hold 1.0.0 until identity's assertions pass.** Rejected: they expect messages that ADR-1013 and ADR-1017 decide
  and 1.0.0 freezes, so identity updates them in its own repository.
- **Set the baseline to 0.14.0 in the release, so that `raise-baseline.yml` raises it to 1.0.0.** Rejected:
  project-template ADR-0157 sets no baseline before the first stable release, a pre-release baseline compares with a
  version that is owed no compatibility, and the `PublicAPI.*.txt` files already show no change since v0.14.0.
- **Set `pre-release: tracked` with the release.** Rejected: project-template ADR-0015 decision 6 keeps `untracked`;
  with `tracked`, each version tag below 1.0.0 counts as a release without a changelog section, which
  `.template/Get-PlanState.ps1` reports as `changelog-backfill` to every later plan.
- **Leave strict binding's behavior out of the rules.** Rejected: a consumer's host starts or fails by it, and the
  consumers' tests read the key paths in its messages, as identity's do.
- **Make each reason's wording part of the rules.** Rejected: a clearer wording would need a major release.
- 1.0.0 with these rules (chosen).

## Consequences

- From the merge of v1.0.0, `.template/Get-PlanState.ps1` prints `pre-release: no`, each plan's entry file records
  its changes under Keep a Changelog's groups, and a plan that would break the API asks which version takes it.
- A removal waits for 2.0.0, after a 1.x release that marks it `[Obsolete]`.
- Once v1.0.0 is merged, `.template/Test-Readme.ps1` expects the `## Project` block of `README.md` to describe
  `CHANGELOG.md` as what changed in each release, and `./.template/Test-Readme.ps1 -Fix` renders it.
- Smells: a 1.x release whose `PublicAPI.Unshipped.txt` holds a `*REMOVED*` line; a 1.x release that refuses a
  section an earlier one binds; a `Directory.Build.props` without `PackageValidationBaselineVersion` once nuget.org
  lists 1.0.0.

## References

- `version.json`, `src/NCode.Registration/PublicAPI.Shipped.txt`, `CHANGELOG.md`, `AGENTS.md`,
  [api-compatibility.md](../api-compatibility.md).
- [ADR-1000](1000-the-packages-versions-start-at-0-1-0-and-stay-below-1-0-0-until-a-stable-release.md),
  [ADR-1002](1002-the-package-is-published-by-publish-yml-through-nuget-org-trusted-publishing.md),
  [ADR-1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md),
  [ADR-1015](1015-v1-0-0-freezes-the-api-these-records-decide-once-jose-secrets-and-identity-build-against-its-candidate.md),
  [ADR-1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md).
- [Project-template ADR-0015](project-template/0015-a-pre-release-project-describes-the-product-as-it-is.md),
  [project-template ADR-0081](project-template/0081-changelog-entries-are-a-file-per-plan-and-the-merge-settles-the-version.md),
  [project-template ADR-0131](project-template/0131-public-api-is-tracked-and-evolves-compatibly.md),
  [project-template ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md),
  [project-template ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md),
  [project-template ADR-0150](project-template/0150-a-workflow-raises-the-package-validation-baseline-after-each-release.md),
  [project-template ADR-0157](project-template/0157-a-pre-release-library-sets-no-package-validation-baseline.md).
- [#35](https://github.com/NCodeGroup/Registration/issues/35),
  [#45](https://github.com/NCodeGroup/Registration/issues/45),
  [#46](https://github.com/NCodeGroup/Registration/issues/46).
