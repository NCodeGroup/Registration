# 1008. The repository holds a copy of the docs toolchain's launcher as build/site.mjs

- **Status:** Accepted
- **Date:** 2026-12-06
- **Deciders:** NCode Group
- **Amends:** 1003

## Context

[ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md)
decision 2 keeps every `package.json`, lockfile, Node.js file and Astro configuration out of this repository, because
a lockfile puts the toolchain's packages in each release's SBOM and their advisories in Scorecard. NCodeGroup/docs'
README lists copying its launcher, `fixture/build/site.mjs`, into a library's `build/` folder as a step of adopting
the toolchain ([NCodeGroup/docs README](https://github.com/NCodeGroup/docs/blob/v0.23.0/README.md#local-preview),
v0.23.0, read 2026-12-07). Run as `node build/site.mjs <dev|build|check>`, the launcher builds the checkout it is in,
the main checkout or any worktree of it, and finds the toolchain in the `docs` folder beside the main checkout
through Git. It imports only Node.js's built-in modules and runs `node`, never a package manager.

## Decision

**`build/site.mjs` is a byte-for-byte copy of the toolchain's `fixture/build/site.mjs` at the release
`.github/workflows/docs.yml` pins, and it is the only Node.js file in this repository.**

1. ADR-1003 decision 2 holds for everything else: no `package.json`, lockfile, other Node.js code or Astro
   configuration.
2. A change that moves the pin to a release whose launcher differs copies the launcher again.
3. `CONTRIBUTING.md` gives the launcher's commands for serving, building and checking the site.

## Options considered

- **Commands run from the toolchain's folder**, `pnpm run site build <checkout> --out <folder>`. Rejected: each
  command names the checkout it builds, and the toolchain's README gives the launcher as a library's way.
- **A copy of the launcher in `build/`** (chosen): one file with no dependencies, so the SBOM and Scorecard see
  nothing new.

## Consequences

- A contributor serves, builds and checks the site from the main checkout or any worktree with the same command.
- Dependabot moves the pin in `.github/workflows/docs.yml` without copying the launcher; the workflow's `launcher`
  job compares `build/site.mjs` with the pinned commit's launcher and fails until it is copied again.
- Smell: `build/site.mjs` differs from `fixture/build/site.mjs` at the pinned release, or another Node.js file here.

## References

- [ADR-1003](1003-the-documentation-site-is-narrative-guides-built-by-ncodegroup-docs-and-served-at-registration-ncode-io.md): The documentation site is narrative guides built by NCodeGroup/docs and served at registration.ncode.io.
- [NCodeGroup/docs README](https://github.com/NCodeGroup/docs/blob/v0.23.0/README.md#local-preview), v0.23.0.
- [#19](https://github.com/NCodeGroup/Registration/issues/19).
