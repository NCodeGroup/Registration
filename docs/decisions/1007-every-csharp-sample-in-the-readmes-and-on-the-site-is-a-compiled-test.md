# 1007. Every C# sample in the READMEs and on the site is a compiled test

- **Status:** Accepted (amended by 1025, 1029 and 1031)
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

`README.md`, `src/NCode.Registration/README.md` and the documentation site's pages
([ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md))
show C#, and a sample typed into a page drifts from the API with nothing failing. NCode.Disposables keeps both kinds as
compiled tests
([its ADR-1000](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1000-readme-samples-are-compiled-tests-that-markdownsnippets-copies-into-the-readmes.md),
[ADR-1010](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1010-site-samples-are-compiled-tests-in-a-project-of-their-own-included-by-key-when-the-site-is-built.md))
and records what shapes that: MarkdownSnippets can't write into an `.mdx` page, whose MDX rejects its HTML comments; a
library's own test project can see internal members a reader can't; and MarkdownSnippets and the site's build read
sample keys from every C# file, in one key space, and read some marker lines differently. `build/dod.ps1` is
template-owned and has no stage for any of it
([project-template ADR-0117](project-template/0117-one-definition-of-done-gates-every-change.md)).

## Decision

**Every C# sample in the READMEs and on the site's pages is a region of a compiled, passing xUnit test: MarkdownSnippets
copies the READMEs' samples from the tests, and the site's build includes a page's samples by key. `build/gate.ps1`
checks both, then runs the Definition of Done.**

1. A README sample is a region in `tests/NCode.Registration.Tests`: a sample of type declarations in
   `ReadmeSamples/`, in the namespace `ReadmeSamples`, and a sample of statements in a fact of `ReadmeSamplesTests`
   that asserts what the README says of it. `dotnet mdsnippets` (MarkdownSnippets.Tool, in
   `.config/dotnet-tools.json`) writes each `snippet: <Key>` line of the READMEs as its region, with the
   `InPlaceOverwrite` convention and `OmitSnippetLinks` from `mdsnippets.json`.
2. A site sample is a region in `tests/NCode.Registration.Site.Tests`, which the library grants no
   `InternalsVisibleTo`, in the namespace `SiteSamples`, so it compiles only as a consumer's code would. A page's
   samples are in one file named for the page, in a folder named for its folder:
   `docs/site/guides/require-another-library.mdx` has `Guides/RequireAnotherLibrarySamples.cs`. Each sample has a
   fact named `<Key>Sample_Runs`; a sample of type declarations sits beside the class, and its fact uses the types.
   CSharpier formats the project to 90 columns, so a sample fits the page's content column.
3. A page includes a sample with an empty fenced block whose info string is `cs snippet=<Key>`, holds no copy of C#
   that must compile, and may include a README sample by its key. `mdsnippets.json` excludes `*.mdx` and `*.astro`.
4. A key is PascalCase letters and digits, defined once in the repository whatever its letter case; a site sample's
   key starts with `Site`, and no other key does.
5. `build/gate.ps1`, which CI and the Landing section's `gate` run, restores the tools, runs
   `build/Assert-SampleKeys.ps1` (the markers and keys), `build/Assert-Markdown.ps1` (fails when `dotnet mdsnippets`
   changes a README or a page) and `build/Assert-ApiMap.ps1` (the API map's data lists every line of
   `src/NCode.Registration/PublicAPI.Shipped.txt` once), each after its offline test, then `build/dod.ps1`. The
   scripts are NCode.Disposables' at v9.1.0, with this repository's names.
6. A sample is code a reader copies into a host, so it names an `IServiceCollection` local or extension receiver
   `services`, as Microsoft's documentation and the pages' prose do. The library and its unit tests name it
   `serviceCollection`, after the parameter of the library's public API; that naming doesn't apply to a sample.
7. `tests/NCode.Registration.Site.Tests` names `samples.runsettings`, beside its project file, as its
   `RunSettingsFilePath`, and that file excludes every module from Microsoft.CodeCoverage's collection, so a site
   sample never counts as coverage of the library: the Coverage stage of `build/dod.ps1` measures
   `NCode.Registration` through `tests/NCode.Registration.Tests` alone.

## Options considered

- Samples typed into the READMEs and pages. Rejected: nothing fails when the API changes.
- MarkdownSnippets writing into the pages too. Rejected: MDX rejects its markers.
- Site samples in `tests/NCode.Registration.Tests`. Rejected: that project could use members a reader can't.
- The checks as stages of `build/dod.ps1`. Rejected: the template owns it, and an update would drop them.
- Samples that name an `IServiceCollection` `serviceCollection`, as the unit tests do. Rejected: a reader's host code,
  Microsoft's documentation and the pages' prose say `services`.
- Site samples counted as coverage of the library. Rejected: a library line only a sample runs passes the 90%/80%
  coverage gate untested.
- Run settings that exclude only the `NCode.Registration` module. Rejected: a package the solution adds would need
  its own exclusion; excluding every module needs none, and the samples' own code is test code the gate leaves out.
- Compiled tests, copied into the READMEs and included in the pages by key, checked by a project gate (chosen).

## Consequences

- A README sample changes in its test, then `dotnet mdsnippets` runs; an edit inside a README's `<!-- snippet: -->`
  block is overwritten.
- A sample that uses an internal member fails the build of `tests/NCode.Registration.Site.Tests`.
- The gate doesn't build the site: a page that names a key no test defines fails `.github/workflows/docs.yml`.
- A change that ships a public member adds its entry to `docs/site/_components/data/api-map.json`, or the gate fails.
- A library line that only a site sample runs is uncovered in the gate's Coverage stage, so a sample never stands in
  for a unit test.

## References

- `tests/NCode.Registration.Tests/ReadmeSamples/`, `tests/NCode.Registration.Tests/ReadmeSamplesTests.cs`,
  `tests/NCode.Registration.Site.Tests/`, `tests/NCode.Registration.Site.Tests/samples.runsettings`,
  `mdsnippets.json`, `build/gate.ps1`
- [ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md):
  the site.
- [#6](https://github.com/NCodeGroup/Registration/issues/6)
- [#17](https://github.com/NCodeGroup/Registration/issues/17)
