### Added

- A `Code review pin` check, `.github/workflows/code-review-pin.yml`, loads the NCode Review release that `code-review.yml` pins before a pull request that moves the pin merges, so a release whose action file doesn't load can't merge itself ([ADR-0944](docs/decisions/project-template/0944-a-pin-update-of-ncode-review-loads-the-release-before-it-merges.md)).

### Changed

- The workflow commands, skills, scripts and the template's decision records come from project-template v0.238.0. A plan can hold its pull request for a person's check with a `Hold:` line, which `AGENTS.md` now describes ([ADR-0943](docs/decisions/project-template/0943-a-plan-can-hold-its-pull-request-for-a-persons-check.md)).
