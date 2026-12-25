# 1029. The API map lists every public API line of NCode.Registration and NCode.Registration.Testing

- **Status:** Superseded by 1031
- **Date:** 2026-12-14
- **Deciders:** NCode Group
- **Amends:** 1007

## Context

[ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md) decision 5 has
`build/gate.ps1` run `build/Assert-ApiMap.ps1`, and says that the API map's data lists every line of
`src/NCode.Registration/PublicAPI.Shipped.txt` once; its Consequences say a change that ships a public member adds
its entry to `docs/site/_components/data/api-map.json`, or the gate fails.
[ADR-1027](1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md)
decides a second package, `NCode.Registration.Testing`, whose public API files are in `src/NCode.Registration.Testing/`,
and [ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md)
decision 1 holds the map to the public API files. A check that reads the files of `NCode.Registration` alone passes a
public member of the testing package that has no entry, so the map page, where a reader finds a public type or member,
leaves it out and nothing fails.

## Decision

**`build/Assert-ApiMap.ps1` reads the `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` of
`src/NCode.Registration` and `src/NCode.Registration.Testing`, and the gate fails when a line of either is in no entry
of the API map or in more than one.**

1. The script keeps the folder of each package whose public API the map lists in a list in its own text, and reads
   them in that order. A package's public API lines are the lines of its `PublicAPI.Shipped.txt`, leaving out each
   one a `*REMOVED*` line of its own `PublicAPI.Unshipped.txt` names, then the other lines of that file. The lines
   of every package pool into one public API, which every entry of the map is checked against.
2. An entry names no package: each line carries the namespace of its package, `NCode.Registration` or
   `NCode.Registration.Testing`, so no line of one package stands for a line of the other.
3. Each package's `PublicAPI.Unshipped.txt` exists and its `PublicAPI.Shipped.txt` holds a line, so a misread file
   fails the check, as it does for `NCode.Registration`'s.
4. [`build/Test-AssertApiMap.ps1`](../../build/Test-AssertApiMap.ps1) tests every rule offline, with fixture folders
   that hold both packages' files, and `build/gate.ps1` runs it before the check, in `-Fast` too. A package added to
   the repository whose public API the map lists is added to the script's list and to the fixtures in the same
   change.
5. Every other part of ADR-1007 holds, decision 5's other checks included.

## Options considered

- **The check reads `NCode.Registration`'s files alone.** Rejected: a public member of the testing package ships with
  no entry and no failure.
- **A `package` key on each entry.** Rejected: it adds a key to every entry and checks nothing more, since each
  line's namespace names its package.
- **A second map and a second script for the testing package.** Rejected: the site draws one API map, and two
  scripts hold the same rules twice.
- **One script that reads both packages' files, against one map** (chosen).

## Consequences

- A change that ships a public member of either package adds its entry to the map, or the gate fails.
- A package that ships public API files and that the script's list doesn't name is checked by nothing.
- Smell: a packable project with a `PublicAPI.Shipped.txt` whose folder isn't in the script's list.

## References

- [ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md): the check.
- [ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md):
  the API map.
- [ADR-1027](1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md):
  the testing package.
- [`build/Assert-ApiMap.ps1`](../../build/Assert-ApiMap.ps1),
  [`build/Test-AssertApiMap.ps1`](../../build/Test-AssertApiMap.ps1),
  `docs/site/_components/data/api-map.json`.
- [#89](https://github.com/NCodeGroup/Registration/issues/89): the issue that builds the testing package.
