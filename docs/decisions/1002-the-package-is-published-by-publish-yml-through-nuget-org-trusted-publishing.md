# 1002. The package is published by publish.yml through nuget.org trusted publishing

- **Status:** Accepted
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

`.github/workflows/tag-release.yml` tags and publishes a GitHub release as a pull request with a `Release:` line
merges, and starts `.github/workflows/publish.yml`
([project-template ADR-0016](project-template/0016-releases-are-tagged-and-published-when-their-pull-request-merges.md),
[project-template ADR-0137](project-template/0137-the-release-workflow-starts-package-publishing.md)). `publish.yml`'s
`pack` job tests and packs the tagged commit with no credential, its `publish` job runs in the `nuget` environment and
exchanges the job's OIDC token for a short-lived nuget.org API key through trusted publishing, and its `provenance` and
`baseline` jobs follow
([project-template ADR-0135](project-template/0135-packages-are-published-from-a-github-release-through-trusted-publishing.md),
[project-template ADR-0138](project-template/0138-package-versions-come-from-version-json-through-nerdbank-gitversioning.md),
[project-template ADR-0151](project-template/0151-release-follow-ups-are-jobs-publish-calls.md)). A nuget.org trusted
publishing policy applies to every package its owner holds and locks to the repository's IDs at its first successful
publish (Microsoft Learn,
["Trusted Publishing"](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing), read 2026-12-05).

## Decision

**`NCode.Registration` reaches nuget.org only through the template's `publish.yml`, from the release a merge publishes,
through nuget.org trusted publishing in a `nuget` environment, with no API key stored anywhere.**

1. Every release publishes, since the default branch is always deployable
   ([project-template ADR-0063](project-template/0063-the-default-branch-is-always-deployable-and-the-merge-gate-is-the-only-gate.md));
   no maintainer picks releases.
2. Set up once, before v0.1.0: on nuget.org, a trusted publishing policy for repository owner `NCodeGroup`, repository
   `Registration` and workflow file `publish.yml`, held by the nuget.org account that owns NCode Group's packages; in
   the repository, the `nuget` environment, whose deployment rule takes only tags matching `v*` and which has no
   required reviewers, and the variable `NUGET_USER` naming that account.
3. No secret holds a nuget.org API key.
4. Each release carries its provenance and an SBOM (ADR-0151).

## Options considered

- **An API key in a repository secret.** Rejected: a long-lived credential to rotate, and a leaked key publishes
  anything its owner holds.
- **`dotnet nuget push` from a maintainer's machine.** Rejected: no provenance, and the package isn't built from the
  tagged commit by CI.
- **A maintainer choosing which releases publish.** Rejected: a release of this repository is its package.
- The template's `publish.yml` with trusted publishing (chosen).

## Consequences

- A release's publish job fails until the policy, environment and variable exist, which a package owner and a
  repository administrator set up ([#5](https://github.com/NCodeGroup/Registration/issues/5)).
- Smell: a nuget.org key in a secret, or a `nuget push` outside `publish.yml`.

## References

- `.github/workflows/publish.yml`, `.github/workflows/tag-release.yml`.
- [project-template ADR-0016](project-template/0016-releases-are-tagged-and-published-when-their-pull-request-merges.md),
  [project-template ADR-0063](project-template/0063-the-default-branch-is-always-deployable-and-the-merge-gate-is-the-only-gate.md),
  [project-template ADR-0135](project-template/0135-packages-are-published-from-a-github-release-through-trusted-publishing.md),
  [project-template ADR-0137](project-template/0137-the-release-workflow-starts-package-publishing.md),
  [project-template ADR-0138](project-template/0138-package-versions-come-from-version-json-through-nerdbank-gitversioning.md),
  [project-template ADR-0151](project-template/0151-release-follow-ups-are-jobs-publish-calls.md).
- [Microsoft Learn, "Trusted Publishing"](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing).
- [#4](https://github.com/NCodeGroup/Registration/issues/4),
  [#5](https://github.com/NCodeGroup/Registration/issues/5).
