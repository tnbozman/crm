# S2A-2 evidence: pull request security gates

Status: complete (2026-12-20); throwaway PRs run. Plant branches `s2a-2-plant-1`…`6` await deletion by the developer (the session's token cannot delete branches). Story in [s02a-open-source-devsecops.md](../../sprints/s02a-open-source-devsecops.md#s2a-2-pull-request-security-gates-e39-e49).

## Throwaway-PR test plan

Each gate is proved by a draft PR that plants one violation against `main`, is observed failing, and is then closed
without merging (branch deleted). The run URL and the failing message go in the table below.

| # | Plant (branch `s2a-2-plant-<n>`) | Expected failure | Run / result |
| --- | --- | --- | --- |
| 1 | Add `lodash@4.17.20` to `src/web/package.json` (High advisories GHSA-35jh-r3h4-6jhm, GHSA-p6mc-m468-83gw) | `Dependency review` fails on severity and comments a summary on the PR | [#53](https://github.com/tnbozman/crm/pull/53): `Dependency review` failed, "Dependency review detected vulnerable packages" (GHSA-35jh-r3h4-6jhm and a second high), and commented the summary. `verify` also failed (lockfile not updated). Closed |
| 2 | Add `ffmpeg-static` (GPL-3.0-or-later) to `src/web/package.json` | `Dependency review` fails on a licence outside the allow-list | [#54](https://github.com/tnbozman/crm/pull/54): `Dependency review` failed, "detected incompatible licenses" (`GPL-3.0-or-later`), comment lists it. Closed |
| 3 | Add a workflow step `run: echo "${{ github.event.pull_request.title }}"` | `Workflow lint` fails: zizmor `template-injection` | [#55](https://github.com/tnbozman/crm/pull/55): `Workflow lint` and `verify` failed: `error[template-injection]`, actionlint also flagged it. Closed |
| 4 | Add a workflow without top-level `permissions:` | `Workflow lint` and `CI / verify` fail: `ci-config.sh` "no top-level permissions: contents: read" | [#56](https://github.com/tnbozman/crm/pull/56): `Workflow lint` and `verify` failed: "plant-permissions.yml: top-level permissions must be exactly 'contents: read' (found: '')", zizmor `excessive-permissions`. Closed |
| 5 | Commit a synthetic high-entropy API key in a test fixture (`tests/plant/settings.ini`) | `CI / verify` fails: `make secret-scan` (gitleaks) | [#57](https://github.com/tnbozman/crm/pull/57): `verify` failed at `make secret-scan`: `generic-api-key` in `tests/plant/settings.ini`, "leaks found: 1". Closed |

Run 2026-12-20 against the S2A-2 branch (each plant branched from it, PR base the same branch).

**Push protection (sprint demo 3) did not block a synthetic AWS key pair** pushed to `s2a-2-plant-6`: GitHub's push protection only blocks high-confidence patterns, and a made-up pair apparently did not qualify. The branch was force-reset to the base within a minute (the commit is unreferenced). `make secret-scan` catches the same pair locally (see below), and secret scanning still alerts. For the demo, use GitHub's own push-protection test token instead, if one is documented, or accept gitleaks as the gate.

Locally, each check is also seen failing first against a planted file before it is wired in (table below).

## Checks, each seen failing first

| Check | Seen failing first |
| --- | --- |
| `ci-config.sh` G: every workflow's top-level `permissions` is exactly `contents: read` | Planted a workflow with no `permissions:` and one with `contents: write`: both failed (`found: ''`, `found: 'contents: write'`). Plants removed; `ci.yml` and `codeql.yml` pass |
| `ci-config.sh` H: zizmor 1.33.1 over `.github/` (workflows and Dependabot), offline | Planted a `pull_request` step running `echo "${{ github.event.pull_request.title }}"`: `error[template-injection]` and "zizmor reported problems" (actionlint also flagged it). It also reported `dependabot-cooldown` on the deliberate one-day cooldown (ADR-002); `.github/zizmor.yml` sets the threshold to 1 day rather than changing the policy |
| `install-zizmor.sh` (pinned to the PyPI wheel's SHA-256) | A tampered checksum: `sha256sum: WARNING: 1 computed checksum did NOT match`, exit 1, nothing installed |
| `ci-config.sh` I: `dependency-review.yml` (job `Dependency review`, high and above, runtime and development scopes, ADR-019 licence list exactly, PR comment) and `workflow-lint.yml` (job `Workflow lint` running `make lint-workflows`) | Both files missing: "is missing" twice. Then passed once written |
| `make secret-scan` (gitleaks 8.30.1 over tracked and untracked, not ignored, files) in `make verify` | `docs/environment.md` §3 named `secret-scan` before it existed: `make-targets.sh` failed. `ci-config.sh` A2 failed while `verify` did not depend on it. A planted untracked `plant-credentials.txt` with a synthetic AWS key pair: "leaks found: 1", exit 1. First run on the clean tree found one false positive (below) |
| `install-gitleaks.sh` (pinned to the release's `checksums.txt`) | A tampered checksum: "computed checksum did NOT match", exit 1 |
| Licence report: `make sbom` writes `artifacts/sbom/licences.csv` from both SBOMs (`licence-report.sh`), CI uploads it in `sbom-cyclonedx`; `sbom.sh` checks it | `sbom.sh` failed: "licences.csv missing or empty". The first report then failed on `Npgsql` and `Npgsql.EntityFrameworkCore.PostgreSQL` (licence `PostgreSQL`, not on the list): ADR-019 amended to allow it |
| `ci-config.sh` I: dependency review's `allow-licenses` equals `.github/licence-allow-list.txt` | Failed after `PostgreSQL` joined the file and before the workflow had it |

## Artefacts

- Full-history secret scan: [S2A-2/secret-scan-history-2026-12-20.txt](S2A-2/secret-scan-history-2026-12-20.txt). 146 commits, one finding: the synthetic password in `PasswordEndpointTests` (a test that proves there is no password endpoint). Not a real credential, nothing to rotate. It is marked `gitleaks:allow` inline and its historical fingerprint is in `.gitleaksignore`. With that, the scan is clean.
- Pinned tools: zizmor 1.33.1 (PyPI wheel SHA-256), gitleaks 8.30.1 (release `checksums.txt`), actionlint 1.7.12 (S0-10). Pinned action: `actions/dependency-review-action` v5.0.1 `bbc44d14…` (tag resolved with `git ls-remote`).

## Decisions

- **Dependency review fails on development dependencies too** (`fail-on-scopes: runtime, development`). Test and build tooling runs in CI and on developer machines, so a vulnerable dev package is a supply-chain risk.
- **zizmor runs offline in `make lint`** (deterministic, no token) and **online in the Workflow lint job** with the read-only `GITHUB_TOKEN` (impostor commits, known-vulnerable actions, ref confusion).
- **Dependabot keeps its one-day cooldown** (ADR-002). zizmor's default wants seven days; `.github/zizmor.yml` sets its threshold to one day instead of changing the policy.
- **The secret scan copies the files git would see** (tracked, and untracked but not ignored) into a scratch directory, so build output is never scanned and findings show repository paths. Push protection still guards pushes; the history scan is `scripts/checks/secret-scan.sh --history`.
- **One licence allow-list**, `.github/licence-allow-list.txt`, used by `make sbom` (fails on a shipped component outside it) and checked against dependency review. `PostgreSQL` was added for Npgsql (ADR-019 amendment).
- **Fixed on the way: `main` no longer restored.** NuGet Audit failed on GHSA-47j5-f64q-w7xc (moderate, ASP.NET Core Identity EF Core 10.0.15) and GHSA-jhxf-6qff-p2jg (high, `Microsoft.Bcl.Cryptography` 10.0.2, transitive through `Microsoft.IdentityModel.Tokens`). Bumped the 10.0.x packages and `dotnet-ef` to 10.0.16 and pinned `Microsoft.Bcl.Cryptography` 10.0.16 with central transitive pinning. This supersedes Dependabot #46 and #48.
