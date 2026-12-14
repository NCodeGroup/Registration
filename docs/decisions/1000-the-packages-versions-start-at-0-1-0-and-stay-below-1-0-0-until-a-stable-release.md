# 1000. The package's versions start at 0.1.0 and stay below 1.0.0 until a stable release

- **Status:** Superseded by 1024 (amended by 1015)
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

nuget.org lists no `NCode.Registration`, and lists only `0.0.1-alpha` for `NCode.Identity.Registration`, the package the
code comes from (nuget.org, read 2026-12-05). `version.json` holds `0.1.0`. The Landing section of `AGENTS.md` says
`pre-release: untracked` and `release: tag+release`. The API is unchanged in NCode.Identity, but under another
namespace and package ID, and `GetOrAddBuilder` and `TryAddEnumerableInstance` are in its `PublicAPI.Unshipped.txt` at
v0.7.4. Its consumers, NCode.Identity (v0.7.4) and NCode.Jose (major version 0 until its own stable release,
[NCodeGroup/identity ADR-1545](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1545-the-ncode-jose-packages-carry-the-familys-version-until-they-move-to-their-own-repository.md)
decision 3), are pre-release.

## Decision

**The package's version line starts at 0.1.0, with no prerelease label, and stays at major version 0 under
`pre-release: untracked` until a plan whose `Release:` line names v1.0.0.**

1. `version.json` holds `0.1.0`, and the release that first publishes the package is v0.1.0
   ([#5](https://github.com/NCodeGroup/Registration/issues/5)).
2. 0.1.0 is above every version nuget.org lists for `NCode.Identity.Registration`, so the builder's versions rise across
   the move, as ADR-1545 decision 3 does for NCode.Jose.
3. No prerelease label
   ([project-template ADR-0075](project-template/0075-a-releases-version-carries-no-prerelease-label.md)): nuget.org
   lists 0.1.0 as stable, so `dotnet add package NCode.Registration` installs it without `--prerelease`.
4. Until 1.0.0: no package validation baseline
   ([project-template ADR-0157](project-template/0157-a-pre-release-library-sets-no-package-validation-baseline.md)),
   the changelog is a catalog
   ([project-template ADR-0015](project-template/0015-a-pre-release-project-describes-the-product-as-it-is.md)), and a
   breaking change raises the minor version with no deprecation path.
5. v1.0.0 comes once NCode.Jose and NCode.Identity build against the published package and no change to its public API
   is pending; from then every compatibility rule binds
   ([project-template ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md),
   [project-template ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md)).

## Options considered

- **1.0.0.** Rejected: binds a validation baseline from its first listing and a major version for every break, for a
  namespace no release has carried and members its source lists as unshipped, while both consumers are pre-release.
- **A labelled version such as `0.1.0-alpha`.** Rejected: ADR-0075.
- **`0.0.2`, continuing the source's line.** Rejected: a patch raise reads as a fix, and ADR-1545 raises the minor.
- 0.1.0 (chosen).

## Consequences

- #5's plan has `Release: v0.1.0`.
- Under `untracked` a 0.y.z consumer gets no compatibility promise (ADR-0015 decision 1), which holds while every
  consumer is an NCode Group product that takes each release by a reviewed update, and the project sets
  `pre-release: tracked` once a consumer outside NCode Group must keep working.
- Smell: a labelled release, a validation baseline before 1.0.0.

## References

- `version.json`, `AGENTS.md`.
- [project-template ADR-0015](project-template/0015-a-pre-release-project-describes-the-product-as-it-is.md),
  [project-template ADR-0075](project-template/0075-a-releases-version-carries-no-prerelease-label.md),
  [project-template ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md),
  [project-template ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md),
  [project-template ADR-0157](project-template/0157-a-pre-release-library-sets-no-package-validation-baseline.md).
- [NCodeGroup/identity ADR-1541](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1541-the-registration-builder-is-ncode-registration-a-standalone-package-in-a-repository-of-its-own.md),
  [NCodeGroup/identity ADR-1545](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1545-the-ncode-jose-packages-carry-the-familys-version-until-they-move-to-their-own-repository.md).
- <https://www.nuget.org/packages/NCode.Identity.Registration>.
- [#4](https://github.com/NCodeGroup/Registration/issues/4).
