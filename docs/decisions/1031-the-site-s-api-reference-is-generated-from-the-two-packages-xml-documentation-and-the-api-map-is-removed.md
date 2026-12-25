# 1031. The site's API reference is generated from the two packages' XML documentation, and the API map is removed

- **Status:** Accepted
- **Date:** 2026-12-25
- **Deciders:** NCode Group
- **Supersedes:** 1029
- **Amends:** 1003 and 1007

## Context

[ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md)
chose a hand-written API map at `/reference/api-map/`, held to the `PublicAPI` files by `build/Assert-ApiMap.ps1`
([ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md),
[ADR-1029](1029-the-api-map-lists-every-public-api-line-of-ncode-registration-and-ncode-registration-testing.md)),
because the toolchain had no generated reference. NCodeGroup/docs now generates an API reference from the projects
`apiReference` names and their XML documentation, and its ADR-1044 removes the hand-written map.

## Decision

**`docs/site/site.config.json` lists the projects of `NCode.Registration` and `NCode.Registration.Testing` in
`apiReference`, the site draws the generated reference at `/reference/api/`, and the API map, its data, its page and
its check are removed.**

1. `NCode.Registration.Analyzers` is not listed: [ADR-1026](1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md)
   makes its analyzers and descriptors internal, so it has no public type to document. What a user reads of it is
   the rules, which `reference/analyzers` lists.
2. Every public type and member has a `<summary>` and a `cref` that resolves; a type of another package is named in
   `<c>`, not `<see cref>`. Each public type's comment ends with `<seealso href="/<folder>/<page>/"/>` for the guide
   that explains it.
3. `build/Assert-ApiMap.ps1`, `build/Test-AssertApiMap.ps1` and their gate steps are removed. The `PublicAPI` files and
   the PublicAPI analyzer stay, and the toolchain fails the site build on a public type they declare that the
   reference lacks.

## Consequences

- A public member without a summary fails the site build instead of the gate.
- The site's build, not `build/gate.ps1`, is what checks the public API's documentation.

## References

- [ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md),
  [ADR-1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md),
  [ADR-1029](1029-the-api-map-lists-every-public-api-line-of-ncode-registration-and-ncode-registration-testing.md).
