# 1030. Each analyzer rule is listed under the release that shipped it, and the gate checks it against the tag

- **Status:** Accepted
- **Date:** 2026-12-15
- **Deciders:** NCode Group
- **Amends:** 1026

## Context

[ADR-1026](1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md)
decision 3 has `NCode.Registration.Analyzers` list its rules in `AnalyzerReleases.Shipped.md` and
`AnalyzerReleases.Unshipped.md`, which the release tracking analyzers of Microsoft.CodeAnalysis.Analyzers read
(RS2008). [#93](https://github.com/NCodeGroup/Registration/issues/93), a story of the epic
[#88](https://github.com/NCodeGroup/Registration/issues/88), builds the package with both files and NCR0001 listed in
`AnalyzerReleases.Unshipped.md`. Microsoft's release tracking guide says that `AnalyzerReleases.Unshipped.md` holds the
rules the next release adds, removes or changes, and that once a release ships, its entries move under a
`## Release <version>` heading at the end of `AnalyzerReleases.Shipped.md`
([the guide](https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md),
read 2026-12-15). While a rule is listed as unshipped, a change of its category or severity edits its line, and no
release records the change. The build fails on a rule the two files don't list, but not on a rule left unshipped
after a release ships it.

`build/Update-PublicApi.ps1 -Release`, which the change that releases a version runs, moves the public API's unshipped
lines; the project template owns it, and it reads no analyzer release file. At the tags v1.2.0, v1.3.0 and v1.4.0,
`AnalyzerReleases.Shipped.md` lists no rule and `AnalyzerReleases.Unshipped.md` lists every rule the tag published
([#111](https://github.com/NCodeGroup/Registration/issues/111)). `/ship-plan` moves a plan to the next free version
when another plan releases its version before it, so a plan's version can change after the plan writes it, and CI's
checkout takes every branch and tag (`.github/workflows/ci.yml`).

## Decision

**The change that releases a version moves every entry of `AnalyzerReleases.Unshipped.md` under `## Release <version>`
at the end of `AnalyzerReleases.Shipped.md` with `build/Update-AnalyzerReleases.ps1 -Release <version>`, and the gate
fails on an entry listed under a release whose tag didn't ship it, or left unshipped after a tag shipped it.**

1. [`build/Update-AnalyzerReleases.ps1`](../../build/Update-AnalyzerReleases.ps1) `-Release <version>` appends a
   `## Release <version>` section to `AnalyzerReleases.Shipped.md` that holds the `### New Rules`, `### Removed Rules`
   and `### Changed Rules` tables, in that order, with the entries it moves, and leaves `AnalyzerReleases.Unshipped.md`
   its comment lines and the entries it keeps. When the tag `v<version>` exists, it moves only the entries that the
   tag's `AnalyzerReleases.Unshipped.md` lists, so a release already tagged is caught up without the entries of the
   changes made after it; otherwise it moves them all. It refuses a version that isn't `major.minor.patch` or isn't
   newer than every heading the file holds. Two entries are the same when their tables and every cell but Notes match.
2. The plan whose `Release:` line names a version runs it with that version, in the step right before its changelog
   step, whenever `AnalyzerReleases.Unshipped.md` lists an entry, as `AGENTS.md`'s convention for an analyzer rule
   says. `build/Update-PublicApi.ps1` stays the template's: the project's own script sits beside it, and no
   `project_owned_files` answer takes it over.
3. `build/Update-AnalyzerReleases.ps1 -Check` reads `AnalyzerReleases.Shipped.md`, `AnalyzerReleases.Unshipped.md` and
   `version.json`, and, with git, the version tags and the two files at each. It fails when a `## Release` heading
   isn't a version or doesn't follow an older one; when a heading's tag exists and lists one of the heading's entries
   neither as unshipped nor under the same heading as shipped; when a heading has no tag and isn't the version
   `version.json` gives; when an entry of `AnalyzerReleases.Unshipped.md` is one that a version tag merged into `HEAD`
   lists as unshipped; and when a read of a file or of git fails.
4. [`build/gate.ps1`](../../build/gate.ps1) runs the check's offline test,
   [`build/Test-UpdateAnalyzerReleases.ps1`](../../build/Test-UpdateAnalyzerReleases.ps1), and the check, in `-Fast`
   too, before the trimming proof.
5. The rules are listed under the releases that shipped them: NCR0001 under 1.2.0, NCR0002 and NCR0010 under 1.3.0,
   and NCR0003, NCR0004 and NCR0005 under 1.4.0.

## Options considered

- **An edit of `build/Update-PublicApi.ps1 -Release`.** Rejected: the template owns it, and a `project_owned_files`
  answer that takes it over would keep the project's copy apart from each template change to it, for a move that
  touches no public API file.
- **A move after the release, from the tag, such as by `raise-baseline.yml`.** Rejected: the template owns that
  workflow, and until the move lands, each change made after the release edits a shipped rule as an unshipped one.
- **A move with no check.** Rejected: a release change that leaves it out, or a plan that `/ship-plan` moves to
  another version after it writes its heading, leaves the files wrong and every build passing.
- **A check that compares the headings with `version.json` alone.** Rejected: a heading of a version another plan
  released, with a higher version in `version.json`, looks the same as a release that changed no rule, which only the
  tag's files tell apart.
- The project's own script, with a release mode and a check, run by the release change and the gate (chosen).

## Consequences

- `AnalyzerReleases.Unshipped.md` holds only the next release's entries, so a change to a shipped rule's category or
  severity needs its `### Changed Rules` entry, which the build asks for.
- A plan that `/ship-plan` moves to another version fails the gate until its heading names that version, as the
  check's message says.
- The check needs the version tags: a clone without them fails on every heading but the one `version.json` gives,
  until `git fetch --tags`; CI's checkout takes every tag.
- Smell: an entry of `AnalyzerReleases.Shipped.md` edited after its release, or a `## Release` heading written by hand.

## References

- [#111](https://github.com/NCodeGroup/Registration/issues/111),
  [#93](https://github.com/NCodeGroup/Registration/issues/93),
  [#88](https://github.com/NCodeGroup/Registration/issues/88).
- [`build/Update-AnalyzerReleases.ps1`](../../build/Update-AnalyzerReleases.ps1),
  [`build/Test-UpdateAnalyzerReleases.ps1`](../../build/Test-UpdateAnalyzerReleases.ps1),
  [`build/gate.ps1`](../../build/gate.ps1),
  [`AnalyzerReleases.Shipped.md`](../../src/NCode.Registration.Analyzers/AnalyzerReleases.Shipped.md),
  [`AnalyzerReleases.Unshipped.md`](../../src/NCode.Registration.Analyzers/AnalyzerReleases.Unshipped.md).
- [ADR-1026](1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md),
  [Microsoft's release tracking guide](https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md).
