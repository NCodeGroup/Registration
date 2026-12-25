# Architecture Decision Records

How NCode.Registration records its decisions: one short Markdown file per decision, kept in this folder and changed in
the same pull request as the code it explains.

## When to Write One

Write a record for a non-obvious choice that someone would otherwise question again: a design with real alternatives,
a trade-off that looks wrong without its reasons, or a departure from the project template. The conventions themselves
go in `AGENTS.md` or the instruction files it lists; a record explains why a convention is what it is.
`/analyze-decision` compares the options and writes one, in a worktree of its own, where it lands with the plan that
builds it. Work bigger than one plan starts as a design document in `docs/designs/`, from
[its template](../designs/_template.md), and each of its decisions becomes a record here when its phase lands.

## How to Write One

- Copy [0000-template.md](0000-template.md) to `NNNN-kebab-case-title.md`, starting from `1000`. Numbers below 1000
  are the project template's, in [project-template/](project-template/README.md), so an ADR number names one record
  across both folders. `.template/Test-AdrIndex.ps1` fails a new record numbered below 1000; records the project
  already had keep their numbers.
- Take a number no one else holds. Fetch first, then take the next number above both the highest record numbered 1000
  or more on `origin/<default branch>` and any record an open branch, pull request or worktree is writing. Check again
  after rebasing or merging the default branch, and when the number was taken meanwhile, renumber the file, its title,
  its index row and every link to it. Two records never share a number; `.template/Test-AdrIndex.ps1` fails when they
  do.
- Add the record to the index below, in the same change.

## Statuses

- `Proposed`: the decision is open.
- `Accepted`: the decision holds.
- `Deprecated`: the decision no longer applies, and nothing replaces it.
- `Superseded by NNNN`: a later record replaces it whole.

Never rewrite the decision of an accepted record; fixing a typo or a broken link is fine. A changed decision is a new
record, and the old record's status and index row say so. When the new record changes only part of the old one, the old
one stays `Accepted` with a note, "Accepted (amended by NNNN)", and the new one's index row says "(amends NNNN)". A
record amended again keeps each number in its note, in ascending order, such as "Accepted (amended by 0012 and 0015)",
and an index row whose record both amends one and is amended holds both notes, the amends first. The old record's text
is not edited beyond its status line. A record that one record replaces while another changes the rules it held, in the
same change, names both on its status line and index row, "Superseded by NNNN and MMMM", and drops its "(amended by
NNNN)" note: an earlier amendment stays recorded in the amending record's `Amends:` line and its index row.

A record that several later records amend names them all in one note, in ascending order, separated by commas, with
"and" and no comma before the last: "Accepted (amended by 1010 and 1012)" or "Accepted (amended by 1016, 1017, 1022
and 1023)". A later amendment adds its number to the note and keeps every number already there. An amending record
names each record it amends the same way, on its `**Amends:**` line, such as "1016 and 1017", and in its index row,
such as "(amends 1016 and 1017)". The index row of a record that both amends and is amended joins the two, amends
first, such as "Accepted (amends 1005; amended by 1016, 1017, 1022 and 1023)", while its status line holds only the
amended-by note. A superseded record keeps the amended-by note it held, such as "Superseded by 1024 (amended by
1015)", and the superseding record's index row says "(supersedes 1000)". Apart from the amends part, a record's
status line and the status in its index row are the same text.

## What a Record Is

A record is a decision the project made, not an authority. Where an external standard or current security practice
governs, it wins: a record that conflicts with one is superseded to align with it, never cited to justify the
deviation.

## Writing Rules

- Write every section in the present tense, so it reads the same a year later: what is, and why. Avoid words that
  date it, such as "now", "new", "currently", "previously", "originally", "we decided to change" or "the first
  version"; the history belongs in the commit log and in the records a record supersedes.
- Give a volatile fact (a price, a quota, a limit, a supported version) its source and the date it was read, and mark
  an estimate as an estimate.
- Name a pinned tool, package, action or template version by the file that pins it, such as a workflow or
  `.copier-answers.yml`, never by its version number, so a routine pin bump leaves the record true.
- Keep a record short, and link to the code, issues and records it depends on rather than restating them.

## The Template's Decisions

The project template's own decisions are in [project-template/](project-template/README.md). Template updates replace
that folder. To decide otherwise, write a record here that says "Supersedes: project-template ADR-NNNN" and list the
override in `AGENTS.md`.

## Index

One row per record of NCode.Registration's own, numbered from 1000; an empty table means it has none. The template's
records are indexed in [project-template/](project-template/README.md).

| ADR | Decision | Status |
| --- | --- | --- |
| [1000](1000-the-packages-versions-start-at-0-1-0-and-stay-below-1-0-0-until-a-stable-release.md) | The package's versions start at 0.1.0 and stay below 1.0.0 until a stable release | Superseded by 1024 (amended by 1015) |
| [1001](1001-the-code-arrives-as-a-copy-at-an-ncodegroup-identity-release-tag-without-its-history.md) | The code arrives as a copy at an NCodeGroup/identity release tag, without its history | Accepted |
| [1002](1002-the-package-is-published-by-publish-yml-through-nuget-org-trusted-publishing.md) | The package is published by publish.yml through nuget.org trusted publishing | Accepted |
| [1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md) | The documentation site is narrative guides built by NCodeGroup/docs and served at registration.ncode.io | Accepted (amended by 1008) |
| [1004](1004-every-library-registration-returns-a-marker-builder-so-a-missing-prerequisite-fails-to-compile.md) | Every library registration returns a marker builder, so a missing prerequisite fails to compile | Accepted |
| [1005](1005-bindstrictly-fails-on-a-configuration-key-that-no-property-takes.md) | BindStrictly fails on a configuration key that no property takes | Accepted (amended by 1013) |
| [1006](1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md) | The package holds only the builder and strict binding, and each library's marker stays in that library's package | Accepted (amended by 1010 and 1012) |
| [1007](1007-every-csharp-sample-in-the-readmes-and-on-the-site-is-a-compiled-test.md) | Every C# sample in the READMEs and on the site is a compiled test | Accepted (amended by 1025 and 1029) |
| [1008](1008-the-repository-holds-a-copy-of-the-docs-toolchains-launcher-as-build-site-mjs.md) | The repository holds a copy of the docs toolchain's launcher as build/site.mjs | Accepted (amends 1003) |
| [1009](1009-one-more-implementation-of-a-service-is-registered-in-one-call-for-each-lifetime-and-key.md) | One more implementation of a service is registered in one call, for each lifetime and key | Accepted |
| [1010](1010-the-package-references-microsoft-extensions-options-and-holds-the-options-registration-helpers.md) | The package references Microsoft.Extensions.Options and holds the options registration helpers | Accepted (amends 1006) |
| [1011](1011-servicebuilder-is-unsealed-and-iservicebuilder-newbuilder-has-a-default-implementation.md) | ServiceBuilder is unsealed, and IServiceBuilder.NewBuilder has a default implementation | Accepted |
| [1012](1012-a-registered-library-is-queried-listed-and-its-builder-recovered-at-run-time-outside-a-librarys-registration.md) | A registered library is queried, listed and its builder recovered at run time, outside a library's registration | Accepted (amends 1006) |
| [1013](1013-bindstrictly-reports-every-mismatch-at-once-by-full-key-path-and-a-failed-reload-keeps-the-previous-options.md) | BindStrictly reports every mismatch at once by full key path, and a failed reload keeps the previous options | Accepted (amends 1005; amended by 1016, 1017, 1022 and 1023) |
| [1014](1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md) | The package is AOT compatible, and only its strict binding members require unreferenced and dynamic code | Accepted |
| [1015](1015-v1-0-0-freezes-the-api-these-records-decide-once-jose-secrets-and-identity-build-against-its-candidate.md) | v1.0.0 freezes the API these records decide, once Jose, Secrets and identity build against its candidate | Accepted (amends 1000) |
| [1016](1016-bindstrictly-binds-each-collection-element-alone-so-no-key-of-a-bound-section-is-dropped-silently.md) | BindStrictly binds each collection element alone, so no key of a bound section is dropped silently | Accepted (amends 1013; amended by 1018 and 1021) |
| [1017](1017-no-exception-that-strict-binding-throws-holds-a-configuration-value-so-each-is-safe-to-log-whole.md) | No exception that strict binding throws holds a configuration value, so each is safe to log whole | Accepted (amends 1013; amended by 1018) |
| [1018](1018-bindstrictly-reports-a-property-whose-type-the-binder-cant-create-by-its-key-path-as-it-reports-an-element.md) | BindStrictly reports a property whose type the binder can't create by its key path, as it reports an element | Accepted (amends 1016 and 1017; amended by 1019, 1020 and 1023) |
| [1019](1019-bindstrictly-reports-each-key-under-a-held-collection-that-cant-be-added-to.md) | BindStrictly reports each key under a held collection that can't be added to | Accepted (amends 1018; amended by 1020 and 1021) |
| [1020](1020-bindstrictly-compares-the-keys-under-an-object-a-property-holds-with-that-objects-own-properties.md) | BindStrictly compares the keys under an object a property holds with that object's own properties | Accepted (amends 1018 and 1019; amended by 1021 and 1023) |
| [1021](1021-bindstrictly-reads-the-value-a-dictionary-holds-under-each-key-as-the-binder-does.md) | BindStrictly reads the value a dictionary holds under each key as the binder does | Accepted (amends 1016, 1019 and 1020; amended by 1022 and 1023) |
| [1022](1022-bindstrictly-checks-the-keys-under-a-value-a-dictionary-holds-on-a-copy-and-reports-a-value-it-cant-copy.md) | BindStrictly checks the keys under a value a dictionary holds on a copy, and reports a value it can't copy | Accepted (amends 1013 and 1021) |
| [1023](1023-bindstrictly-binds-a-keys-child-keys-by-its-objects-properties-and-its-value-by-conversion-whatever-its-type.md) | BindStrictly binds a key's child keys by its object's properties and its value by conversion, whatever its type | Accepted (amends 1013, 1018, 1020 and 1021) |
| [1024](1024-v1-0-0-is-the-first-stable-release-and-every-compatibility-rule-binds-from-its-tag.md) | v1.0.0 is the first stable release, and every compatibility rule binds from its tag | Accepted (supersedes 1000) |
| [1025](1025-a-sample-file-declares-the-types-its-snippets-show-and-every-other-type-has-a-file-of-its-own.md) | A sample file declares the types its snippets show, and every other type has a file of its own | Accepted (amends 1007) |
| [1026](1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md) | NCode.Registration.Analyzers reports the registration smells a compiler can see, and ships with each release | Accepted (amended by 1030) |
| [1027](1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md) | NCode.Registration.Testing holds a validated provider, a startup check and a reader of rejected keys, for any test framework | Accepted |
| [1028](1028-the-gate-fails-when-a-package-lists-a-dependency-that-build-packagedependencies-json-doesnt-give-it.md) | The gate fails when a package lists a dependency that build/PackageDependencies.json doesn't give it | Accepted |
| [1029](1029-the-api-map-lists-every-public-api-line-of-ncode-registration-and-ncode-registration-testing.md) | The API map lists every public API line of NCode.Registration and NCode.Registration.Testing | Superseded by 1031 (amends 1007) |
| [1030](1030-each-analyzer-rule-is-listed-under-the-release-that-shipped-it-and-the-gate-checks-it-against-the-tag.md) | Each analyzer rule is listed under the release that shipped it, and the gate checks it against the tag | Accepted (amends 1026) |
| [1031](1031-the-site-s-api-reference-is-generated-from-the-two-packages-xml-documentation-and-the-api-map-is-removed.md) | The site's API reference is generated from the two packages' XML documentation, and the API map is removed | Accepted (supersedes 1029; amends 1003 and 1007) |
