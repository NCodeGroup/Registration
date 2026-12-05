# 1001. The code arrives as a copy at an NCodeGroup/identity release tag, without its history

- **Status:** Accepted
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

The code is
[`src/NCode.Identity.Registration`](https://github.com/NCodeGroup/identity/tree/v0.7.4/src/NCode.Identity.Registration)
(ten files: the project, `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, `README.md` and six `.cs` files) and
[`tests/NCode.Identity.Registration.Tests`](https://github.com/NCodeGroup/identity/tree/v0.7.4/tests/NCode.Identity.Registration.Tests)
(the project and three test files) in NCodeGroup/identity. At v0.7.4 five commits touch those paths, each the squash of
an identity pull request that changes many other paths, each subject ending in that pull request's number, such as
`(#949)`, and the oldest, `(#763)`, gives the files these paths. GitHub links `#949` in a commit message to the
repository holding the commit. Both repositories are Apache-2.0, copyright NCode Group, with the same two-line SPDX
header.

## Decision

**The code and tests arrive as a copy of `src/NCode.Identity.Registration` and `tests/NCode.Identity.Registration.Tests`
at an NCodeGroup/identity release tag, without their Git history, and the commit that adds the copy names the tag and
its commit.**

1. The tag is the newest NCodeGroup/identity release when the copying plan runs, and holds
   [NCodeGroup/identity ADR-1541](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1541-the-registration-builder-is-ncode-registration-a-standalone-package-in-a-repository-of-its-own.md);
   v0.7.4 is commit `349901caba90707bc799bb9e88f54d66590d0f8f`.
2. The copy lands in `src/NCode.Registration` and `tests/NCode.Registration.Tests` and changes only what ADR-1541 and
   this repository need: namespace `NCode.Registration`, project names, no `IStartupPrerequisite` or `HealthCheckTags`
   and no API line for them (ADR-1541 decision 2), a comment that cites an identity record cites this repository's
   record instead, such as `// See ADR-1137.` citing
   [ADR-1005](1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md), and the template's build
   rules; no behavior differs.
3. The commit message and its pull request's description say `Copied from NCodeGroup/identity <tag> (<commit>)`.
4. The history before the copy stays in NCodeGroup/identity at the tag.

## Options considered

- **The history carried with `git filter-repo` on those paths and merged with `--allow-unrelated-histories`.**
  Rejected: rewritten commits match no identity commit and lose signatures, their `(#NNN)` subjects link this
  repository's unrelated issues, commits that changed many paths appear to change only these, and the history before
  #763 is under other paths.
- **`git subtree` or a submodule.** Rejected: the code lives here, not in identity's layout.
- A copy citing the tag (chosen).

## Consequences

- `git log` and `git blame` here start at the copy, and earlier lines are blamed in identity at the tag.
- [#5](https://github.com/NCodeGroup/Registration/issues/5) follows this record.
- Smell: a file here, outside the changelog and decision records, that names NCode.Identity, or a commit message that
  links an identity pull request by a bare `#NNN`.

## References

- [`src/NCode.Identity.Registration`](https://github.com/NCodeGroup/identity/tree/v0.7.4/src/NCode.Identity.Registration),
  [`tests/NCode.Identity.Registration.Tests`](https://github.com/NCodeGroup/identity/tree/v0.7.4/tests/NCode.Identity.Registration.Tests).
- [NCodeGroup/identity ADR-1541](https://github.com/NCodeGroup/identity/blob/v0.7.4/docs/decisions/1541-the-registration-builder-is-ncode-registration-a-standalone-package-in-a-repository-of-its-own.md).
- [#4](https://github.com/NCodeGroup/Registration/issues/4),
  [#5](https://github.com/NCodeGroup/Registration/issues/5).
