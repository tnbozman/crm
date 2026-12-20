# Contributing

Thanks for helping. This is an internal CRM for a defence consultancy, developed in the open. Read `CLAUDE.md` first:
it is the standing instruction set for people and for Claude, and it wins over habit.

## Ground rules

- **Test first.** Write one failing test, run it and see it fail for the right reason, write the least code that
  passes, then refactor with the suite green. Bug fixes start with a test that reproduces the bug and stays forever.
- **`make` is the only interface.** Before you push, run `make verify` (lint, secret scan, build, all tests, API client
  drift, dependency audit). The git hooks (`make hooks`) run `make lint test-unit` before each commit and
  `make verify` before each push.
- **Small pull requests**, one story or fix each, under about 400 changed lines.
- **No secrets, no real data.** The repository is public. Use synthetic data (`Bogus`). Never commit credentials,
  tokens, internal hostnames, tenant IDs, personal data, or classified or CUI material. `make secret-scan` and GitHub
  push protection check for secrets.
- **Dependencies** are pinned in `Directory.Packages.props` and `pnpm-lock.yaml`. Use the latest stable from the
  feed. Licences must be on `.github/licence-allow-list.txt` (ADR-019); others need an ADR.
- **Workflows**: actions pinned by commit SHA, `permissions: contents: read` at the top, no `pull_request_target`
  with a checkout of PR code. `make lint-workflows` runs actionlint and zizmor.

## Developer Certificate of Origin

Every commit must be signed off, certifying the [Developer Certificate of Origin](https://developercertificate.org/):

```
git commit -s -m "Add the organisation list endpoint (S5-2)"
```

This adds a trailer such as `Signed-off-by: Your Name <you@example.com>`, using your git name and email. Use your
GitHub `noreply` address if you prefer not to publish your own.

## Pull requests

- Title in [Conventional Commits](https://www.conventionalcommits.org/) form, such as `feat(directory): add
  organisation search` or `fix(access): reject an expired session`. Release notes are generated from them.
- Fill in the template, including the security checklist.
- Required before merge: one approving review (a code owner's for security-sensitive paths), resolved conversations,
  and green checks: `verify`, CodeQL, `Dependency review` and `Workflow lint`. Merges are squash merges.

## Reporting a vulnerability

Never in a public issue. See [SECURITY.md](SECURITY.md).
