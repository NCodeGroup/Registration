# Roadmap

What NCode.Registration intends to do over the next year. Open issues hold the detail and the current state; this page
is the direction. It is reviewed at least once a year and when a release changes it.

[//]: # "Maintainers: replace the prompts with the project's own plans, and review this page at least once a year."

## Scope

NCode.Registration covers what [README.md](README.md) describes. A feature outside that starts as an issue, where the
maintainers say whether it fits.

## Next Twelve Months

[//]: # "Maintainers: list what the project plans to do in the next twelve months, one bullet each, linking its epic rather than listing its stories."

- **1.x releases.** Add to the API in minor releases, each decided in a record of its own, and keep every 1.x release
  compatible with 1.0.0
  ([ADR-1024](docs/decisions/1024-v1-0-0-is-the-first-stable-release-and-every-compatibility-rule-binds-from-its-tag.md),
  [docs/api-compatibility.md](docs/api-compatibility.md)).
- **The next .NET LTS.** Target it and its Microsoft.Extensions release band once it is generally available
  ([#12](https://github.com/NCodeGroup/Registration/issues/12)).
- **The consumers.** NCode.Jose, NCode.Secrets and NCode.Identity take 1.0.0 and replace their own registration
  helpers with the package's, each in its own repository.
- **Companion packages.** A Roslyn analyzer package for the registration smells that a compiler can see
  ([ADR-1026](docs/decisions/1026-ncode-registration-analyzers-reports-the-registration-smells-a-compiler-can-see-and-ships-with-each-release.md),
  [#88](https://github.com/NCodeGroup/Registration/issues/88)), and a testing package for a library's registration
  ([ADR-1027](docs/decisions/1027-ncode-registration-testing-holds-a-validated-provider-a-startup-check-and-a-reader-of-rejected-keys-for-any-test-framework.md),
  [#89](https://github.com/NCodeGroup/Registration/issues/89)).
- **Supply chain.** Keep external inputs pinned and current
  ([ADR-0008](docs/decisions/project-template/0008-external-inputs-are-pinned-and-kept-current.md)),
  and raise the OpenSSF Scorecard score where the repository controls it
  ([ADR-0020](docs/decisions/project-template/0020-github-projects-are-scored-by-openssf-scorecard.md)).
- **OpenSSF Best Practices.** Reach the silver level, which needs a second owner for continuity
  ([GOVERNANCE.md](GOVERNANCE.md#continuity), [docs/best-practices-badge.md](docs/best-practices-badge.md)).

## Not Planned

[//]: # "Maintainers: list what the project rules out, and why."

- Markers for other libraries: each library declares its marker in its own package, next to its registration
  ([ADR-1006](docs/decisions/1006-the-package-holds-only-the-builder-and-strict-binding-and-each-librarys-marker-stays-in-that-librarys-package.md)).
- Strict binding without reflection: finding a key that no property takes needs the bound type's members at run time,
  so an app that must avoid reflection binds with the configuration binding source generator in its own code
  ([ADR-1014](docs/decisions/1014-the-package-is-aot-compatible-and-only-its-strict-binding-members-require-unreferenced-and-dynamic-code.md)).
- A .NET release other than an LTS: the package targets LTS releases only
  ([project-template ADR-0155](docs/decisions/project-template/0155-dotnet-code-targets-only-lts-releases-and-prose-names-no-dotnet-version.md)).
