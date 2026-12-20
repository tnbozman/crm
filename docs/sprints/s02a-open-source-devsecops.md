# Sprint 2A — Open-source DevSecOps

**Release**: R0. **Epics**: E39 (supply chain), E49 (open-source DevSecOps). Inserted after S2 when the repository went public. S0-10 already delivered CI running `make verify`, CodeQL, Dependabot (NuGet, npm, Actions, devcontainer), secret scanning with push protection, SHA-pinned actions, a CycloneDX SBOM and branch protection. This sprint finishes the job for a public repository: governance, PR security gates, dynamic testing, and releases that anyone can verify.

## Goal

A stranger can read how to report a vulnerability, cannot push or merge without review and green checks, and can verify that a release was built from this repository by this workflow. Every pull request is checked for vulnerable or badly licensed dependencies, workflow injection risks, leaked secrets and common web vulnerabilities, before a human reviews it.

## Demo

1. Open a PR that adds a package with a known critical vulnerability: dependency review blocks it with a comment.
2. Open a PR that adds `${{ github.event.pull_request.title }}` inside a `run:` step: the workflow linter fails it.
3. Try to push a fake cloud key: push protection blocks it.
4. Show the OpenSSF Scorecard result on the Security tab and the badge in the README.
5. Cut a release tag: the release workflow builds once, attaches the SBOM and publish zip, and creates build-provenance and SBOM attestations; `gh attestation verify` succeeds for the zip and fails for a tampered copy.
6. Show the ZAP baseline report from the PR run against the host started by `make run`.

## Entry criteria

- S2 merged; `make verify` green on `main`.
- Repository admin access to configure rulesets, security features and environments.

## Stories

Common rules: tests first. For repository settings that cannot be unit-tested, the "test" is a script in `scripts/checks/` that reads the live setting through the GitHub REST API (`gh api`) and fails when it drifts, run on a schedule by `repo-settings.yml` and by `make check-github` locally.

### S2A-1 Repository governance as code (E49)

*As a maintainer I know the protections on `main` are what the docs say they are.*

Tests first (`scripts/checks/github-settings.sh`):
- A ruleset on `main` requires: pull request, one approving review, review from code owners, dismissal of stale approvals, resolved conversations, required status checks (`CI / verify`, `CodeQL`, `Dependency review`, `Workflow lint`), linear history, no force pushes or deletions. Bypass list is empty or names only the break-glass maintainer.
- Secret scanning, push protection, private vulnerability reporting, Dependabot alerts and security updates are enabled.
- Actions: default `GITHUB_TOKEN` permission is read-only; workflows from forks need approval; only SHA-pinned actions allowed (Actions policy).
- Tag ruleset protects `v*` tags (only the release workflow and maintainers create them).

Implement: `.github/rulesets/main.json` and `tags.json` (exported and kept in the repo; branch protection from S0-10 replaced by the ruleset), `CODEOWNERS` (security-sensitive paths: `.github/`, `infra/`, `src/Modules/Crm.Access/`, `src/Crm.SharedKernel/Security/`, `docs/compliance-matrix.md`), `SECURITY.md` (private reporting, supported versions, response times), `CONTRIBUTING.md` (TDD, `make verify`, DCO sign-off), issue and PR templates with a security checklist, `repo-settings.yml` (weekly drift check).

Decision for the developer (record in ADR-019): require signed commits on `main`. Recommended yes, with SSH commit signing configured in the devcontainer for Claude-authored commits; squash merges are signed by GitHub.

Done when: the script passes against the live repository; a planted drift (temporarily lower review count) makes it fail.

### ✅ S2A-2 Pull request security gates (E39, E49)

*As a reviewer I see supply-chain and workflow risks before I read the diff.*

Tests first (each verified with a throwaway PR, then reverted, as in S0-10):
- `dependency-review.yml` (GitHub dependency review action) fails on critical or high vulnerabilities and on licences outside the allow-list (MIT, Apache-2.0, BSD-2/3-Clause, ISC, MPL-2.0; others need an ADR), and comments a summary on the PR.
- Workflow lint: `actionlint` (S0-10) plus `zizmor` for template injection, excessive permissions, unpinned actions and `pull_request_target` misuse; both in `make lint` and a `Workflow lint` job.
- Every workflow declares top-level `permissions: contents: read` and widens per job only (checked by `scripts/checks/ci-config.sh`).
- `make verify` runs the secret scanner over the working tree (gitleaks or the equivalent; pinned and checksum-verified like actionlint), and a one-off full-history scan is saved as evidence.
- Licence report for NuGet and npm generated per build and attached to the SBOM artifact.

Implement: the workflows and checks above; Dependabot groups unchanged; no auto-merge (a human reviews every dependency PR).

### ✅ S2A-3 Dynamic application security testing (E39)

*As the security officer I want the running app probed on every PR, not only at pen-test time.*

Tests first:
- The `dast` job starts the host built by `make publish` with dev login off and Keycloak off (anonymous surface only), runs the OWASP ZAP baseline scan (pinned image), and fails on any High alert or on a Medium not listed in `.zap/rules.tsv` with a reason.
- A planted regression (remove one security header) makes the job fail.
- A scheduled full scan runs weekly against the same host with an authenticated `readonly` session (dev login in a CI-only Development configuration) and opens an issue on new findings.

Implement: `.github/workflows/dast.yml`, `.zap/rules.tsv`, `make dast` for local runs.

### S2A-4 OpenSSF Scorecard and hardening (E49)

Tests first: Scorecard runs weekly and on `main` pushes, uploads SARIF to code scanning, publishes results; `scripts/checks/scorecard-threshold.sh` fails if the aggregate score drops below the agreed floor (start at the first measured score, ratchet upwards, never down without an ADR).

Implement: `scorecard.yml` (pinned), README badge, fixes for any check below 10 that is in our control (token permissions, pinned dependencies, fuzzing is out of scope and noted).

### S2A-5 Signed and attested releases (E39, E49)

*As anyone deploying the CRM I can prove an artifact came from this repository's release workflow.*

Tests first:
- `release.yml` runs only on `v*` tags created on `main`, rebuilds from the tag with `make verify` and `make publish`, and produces exactly: the publish zip, the CycloneDX SBOM, the licence report, `SHA256SUMS`.
- It creates a build-provenance attestation for the zip (`actions/attest-build-provenance`) and an SBOM attestation (`actions/attest-sbom`), with `id-token: write` and `attestations: write` on that job only.
- `scripts/checks/verify-release.sh <tag>` downloads the assets and runs `gh attestation verify` with `--repo` and the signer workflow pinned; it fails for a modified zip (test with a flipped byte).
- Release notes are generated from conventional-commit PR titles; a PR-title check enforces the format.
- Versioning: SemVer tags; the build stamps the version and commit SHA into the assembly and `/api/v1/health` (version only, no SHA when anonymous).

Implement: `release.yml`, the verify script, PR-title check, ADR-019 (release signing and provenance: GitHub artifact attestations backed by Sigstore; signed tags by maintainers). S3-3 deploys only artifacts that pass `verify-release.sh`.

## Compliance evidence

`docs/evidence/s02a/`: ruleset exports, settings-check output, full-history secret scan, a blocked dependency PR, a blocked workflow PR, ZAP baseline report, Scorecard result, attestation verification output (pass and tampered fail).
Matrix rows: NIST 3.4.1–3.4.3 (baseline and change control), 3.4.8–3.4.9 (software allow-listing via licence and dependency policy), 3.11.2 (vulnerability scanning), 3.14.1 (flaw remediation); Essential Eight patch applications and application control (only attested builds deploy, S3-3).

## Gate G0: repository public-ready

- [ ] Rulesets active and matching `.github/rulesets/`
- [ ] `SECURITY.md` and private vulnerability reporting live
- [ ] Secret scanning, push protection, dependency review, CodeQL, workflow lint, DAST all required or scheduled
- [ ] Full-history secret scan clean (or every finding rotated and documented)
- [ ] Scorecard floor recorded
- [ ] A release has been verified with `gh attestation verify`
- [ ] Developer sign-off recorded in `docs/evidence/s02a/gate-g0.md`

## Definition of done

Stories ticked; demo performed; gate G0 signed off; `make verify` green on `main`; retrospective appended.

## Claude kickoff prompt

```
Read CLAUDE.md, docs/architecture.md (§12 delivery pipeline) and docs/sprints/s02a-open-source-devsecops.md.
Check entry criteria. List every repository setting you cannot change yourself and give me the exact gh api calls or UI steps.
Query the current release and commit SHA of every action you add (do not guess), pin by SHA with a version comment.
Order: S2A-2, S2A-1, S2A-4, S2A-3, S2A-5. Start S2A-2 by writing the throwaway-PR test plan, then the first failing check.
```

## Retrospective

_(append notes here)_
