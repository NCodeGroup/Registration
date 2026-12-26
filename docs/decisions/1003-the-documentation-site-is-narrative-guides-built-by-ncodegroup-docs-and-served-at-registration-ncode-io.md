# 1003. The documentation site is narrative guides built by NCodeGroup/docs and served at registration.ncode.io

- **Status:** Accepted (amended by 1008 and 1031)
- **Date:** 2026-12-05
- **Deciders:** NCode Group

## Context

NCode.Disposables' site is narrative guides built by NCodeGroup/docs' shared Astro Starlight toolchain, published to
GitHub Pages from the default branch and served at `disposables.ncode.io`
([NCodeGroup/NCode.Disposables ADR-1009](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1009-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md),
[ADR-1012](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1012-the-documentation-site-is-published-to-github-pages-from-the-default-branch.md),
[ADR-1013](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1013-the-documentation-site-is-served-at-disposables-ncode-io.md)).
DocFX 2.81.0 lists no members of C# 14 extension blocks
([NCodeGroup/NCode.Disposables ADR-1009](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1009-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md),
read 2026-11-15), and `ServiceCollectionExtensions` and `StrictConfigurationBindingExtensions` are extension blocks.
NCodeGroup/docs serves each site at `https://<name>.ncode.io/`, `<name>` the library's name in lower case, `ncode.io`'s
DNS is on Cloudflare and the organization has verified the domain for GitHub Pages
([NCodeGroup/docs README](https://github.com/NCodeGroup/docs/blob/v0.18.1/README.md#one-time-setup), v0.18.1).

## Decision

**The site is narrative guides written by hand in `docs/site/`, built by NCodeGroup/docs' toolchain, published to GitHub
Pages from every run on the default branch, and served at https://registration.ncode.io/, as NCode.Disposables' site
is.**

1. A landing page, quick start, guides, concept pages and a hand-written API map at `/reference/api-map/` that a check
   holds to the package's public API files; no generated API reference.
2. This repository holds `docs/site/` (`.mdx` pages, `site.config.json`, the API map's data in
   `_components/data/api-map.json`, and drawings and images only this site has in `_components/` and `_assets/`)
   and samples that compile as tests, and no `package.json`, lockfile, Node.js code or Astro configuration. The site
   is laid out on the toolchain's library master page: the site bar, the navigation, the landing page's hero and
   sections, the badges and the `ApiMap`, `Badges`, `Pitfalls` and `Situations` components are the toolchain's
   ([NCodeGroup/docs CONTRACT.md](https://github.com/NCodeGroup/docs/blob/v0.23.0/CONTRACT.md), v0.23.0).
3. `.github/workflows/docs.yml` calls the toolchain's reusable workflow at a pinned commit with `deploy` true only on
   the default branch: a pull request builds, a push to `main` deploys.
4. `registration.ncode.io` is a DNS-only CNAME to `ncodegroup.github.io`; the Pages settings name it, with HTTPS
   enforced; `site.url` is `https://registration.ncode.io`; no `CNAME` file.
5. The `docs_url` answer is `https://registration.ncode.io/`, and the package's project page is the site
   ([project-template ADR-0152](project-template/0152-a-packages-project-page-is-its-documentation-site.md)).

## Options considered

- **DocFX.** Rejected: no members for extension blocks.
- **Starlight in this repository.** Rejected: its lockfile puts the toolchain's packages in each release's SBOM and
  their advisories in Scorecard.
- **Publishing only from a release tag.** Rejected: the `github-pages` environment takes `main` only.
- **`https://ncodegroup.github.io/Registration/`.** Rejected: NCode Group's documentation lives under `ncode.io`.
- **A path under `ncode.io`.** Rejected: shares one origin and one repository with every site.
- The shared toolchain and a subdomain (chosen).

## Consequences

- A repository administrator sets the Pages source to GitHub Actions, limits `github-pages` to `main` and names the
  domain, and someone who can edit the zone adds the CNAME, before the first deploy succeeds.
- [#6](https://github.com/NCodeGroup/Registration/issues/6) builds the site.
- Smell: a `package.json` or `CNAME` here, or the site at another host.

## References

- [NCodeGroup/NCode.Disposables ADR-1009](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1009-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md),
  [ADR-1012](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1012-the-documentation-site-is-published-to-github-pages-from-the-default-branch.md),
  [ADR-1013](https://github.com/NCodeGroup/NCode.Disposables/blob/v9.1.0/docs/decisions/1013-the-documentation-site-is-served-at-disposables-ncode-io.md).
- [NCodeGroup/docs README](https://github.com/NCodeGroup/docs/blob/v0.18.1/README.md#one-time-setup).
- [NCodeGroup/docs CONTRACT.md](https://github.com/NCodeGroup/docs/blob/v0.23.0/CONTRACT.md), v0.23.0.
- [project-template ADR-0152](project-template/0152-a-packages-project-page-is-its-documentation-site.md).
- [#4](https://github.com/NCodeGroup/Registration/issues/4),
  [#6](https://github.com/NCodeGroup/Registration/issues/6),
  [#22](https://github.com/NCodeGroup/Registration/issues/22).
