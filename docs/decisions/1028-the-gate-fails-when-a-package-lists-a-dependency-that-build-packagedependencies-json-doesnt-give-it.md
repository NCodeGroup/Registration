# 1028. The gate fails when a package lists a dependency that build/PackageDependencies.json doesn't give it

- **Status:** Accepted
- **Date:** 2026-12-14
- **Deciders:** NCode Group

## Context

[ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md)
and
[ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md)
decide the packages `NCode.Registration` depends on, and a consumer restores each of them with it. A Dependabot update
of a NuGet group, such as [pull request #33](https://github.com/NCodeGroup/Registration/pull/33), can add a
`PackageReference` to Microsoft.Extensions.Configuration to the package's project, so that its nuspec lists a
dependency no record allows. The build, the tests, package validation and CI pass, because the project builds with
it, and only a review finds it ([#57](https://github.com/NCodeGroup/Registration/issues/57)).

The full gate's Definition of Done packs each packable project into `artifacts/packages` (`build/dod.ps1`), and
`-Fast` packs nothing. A `.nupkg` is a zip that holds the package's `.nuspec` at its root, whose `dependencies` lists
each dependency's id in a group for each target framework. A reference with `PrivateAssets="all"`, such as
JetBrains.Annotations, isn't listed (ADR-1006 decision 2). ADR-1026 and ADR-1027 decide two more packages and their
dependencies.

## Decision

**`build/PackageDependencies.json` is the one place that lists, for each package this repository packs, the ids of
the packages it depends on, as the records decide them, and the full gate fails when a pack's nuspec lists a
dependency its entry doesn't give, naming the dependency's id, or leaves out one it gives.**

1. The file maps each package's id to an array of its dependencies' ids; `NCode.Registration` has the four of
   ADR-1010 decision 1. A change that adds a package, or changes a package's dependencies, changes its entry in the
   same pull request, as [#88](https://github.com/NCodeGroup/Registration/issues/88) and
   [#89](https://github.com/NCodeGroup/Registration/issues/89) do for the packages
   [ADR-1026](1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md)
   and
   [ADR-1027](1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md)
   decide.
2. [`build/Assert-PackageDependencies.ps1`](../../build/Assert-PackageDependencies.ps1) reads each `.nupkg` in
   `artifacts/packages`, its nuspec's id and the id of each dependency in every group, and compares them with the
   package's entry, ignoring case as NuGet does. It fails on a dependency the entry doesn't give, one the entry gives
   that the nuspec doesn't list, a package with no entry, a package that isn't a readable zip or holds no nuspec, a
   nuspec that isn't valid XML or has no id, a dependency with no id, a file that isn't valid JSON, no `.nupkg` and no
   file.
3. [`build/gate.ps1`](../../build/gate.ps1) runs the check's offline test,
   [`build/Test-AssertPackageDependencies.ps1`](../../build/Test-AssertPackageDependencies.ps1), with the other
   offline tests, in `-Fast` too. Without `-Fast` it empties `artifacts/packages` before the Definition of Done packs,
   and runs the check after it, so CI's gate checks every pack.
4. The check compares ids, not versions: `Directory.Packages.props` pins the versions, and
   [docs/api-compatibility.md](../api-compatibility.md) says how they move.

## Options considered

- **A check of the project's `PackageReference` items.** Rejected: the nuspec is what a consumer restores, including
  what an import or a `ProjectReference` adds, which those items don't show.
- **The allowed ids read from the records' text.** Rejected: a record is written for people, and a reworded sentence
  would change the check.
- **A failure only for a dependency outside the entry.** Rejected: a nuspec misread as listing nothing would pass, and
  a dependency dropped without its record would leave the record wrong.
- **A test in a test project.** Rejected: the tests run before the pack, which is what the check reads.
- The file, and a check of every pack in the full gate (chosen).

## Consequences

- A change that adds a dependency to a package, by hand or by Dependabot, fails CI's gate with the dependency's id
  until a record decides it and its entry lists it.
- `./build/gate.ps1 -Fast` checks no pack; the full gate and CI do.
- A package added to the repository fails the gate until the file has its entry.
- Smell: an entry in `build/PackageDependencies.json` that no record decides, or a dependency removed from a package
  with its entry left as it was.

## References

- [#57](https://github.com/NCodeGroup/Registration/issues/57),
  [#88](https://github.com/NCodeGroup/Registration/issues/88),
  [#89](https://github.com/NCodeGroup/Registration/issues/89),
  [pull request #33](https://github.com/NCodeGroup/Registration/pull/33).
- [`build/PackageDependencies.json`](../../build/PackageDependencies.json),
  [`build/Assert-PackageDependencies.ps1`](../../build/Assert-PackageDependencies.ps1),
  [`build/Test-AssertPackageDependencies.ps1`](../../build/Test-AssertPackageDependencies.ps1),
  [`build/gate.ps1`](../../build/gate.ps1).
- [ADR-1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md),
  [ADR-1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md),
  [ADR-1026](1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md),
  [ADR-1027](1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md).
