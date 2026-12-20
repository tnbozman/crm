# S2A-2 evidence: pull request security gates

Status: in progress. Story in [s02a-open-source-devsecops.md](../../sprints/s02a-open-source-devsecops.md#s2a-2-pull-request-security-gates-e39-e49).

## Throwaway-PR test plan

Each gate is proved by a draft PR that plants one violation against `main`, is observed failing, and is then closed
without merging (branch deleted). The run URL and the failing message go in the table below.

| # | Plant (branch `s2a-2-plant-<n>`) | Expected failure | Run / result |
| --- | --- | --- | --- |
| 1 | Add `lodash@4.17.20` to `src/web/package.json` (High advisories GHSA-35jh-r3h4-6jhm, GHSA-p6mc-m468-83gw) | `Dependency review` fails on severity and comments a summary on the PR | _pending_ |
| 2 | Add `ffmpeg-static` (GPL-3.0-or-later) to `src/web/package.json` | `Dependency review` fails on a licence outside the allow-list | _pending_ |
| 3 | Add a workflow step `run: echo "${{ github.event.pull_request.title }}"` | `Workflow lint` fails: zizmor `template-injection` | _pending_ |
| 4 | Add a workflow without top-level `permissions:` | `Workflow lint` and `CI / verify` fail: `ci-config.sh` "no top-level permissions: contents: read" | _pending_ |
| 5 | Commit a fake AWS key in a test fixture (`AKIA` + 16 synthetic characters) | `CI / verify` fails: `make secret-scan` (gitleaks) | _pending_ |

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
