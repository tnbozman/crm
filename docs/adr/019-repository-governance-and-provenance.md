# ADR-019: Repository governance and release provenance

- Status: Proposed (S2A).

## Decision

- Rulesets on `main` and `v*` tags, exported to `.github/rulesets/` and checked for drift weekly.
- Code-owner review on security-sensitive paths; one approving review; required checks: CI, CodeQL, dependency review, workflow lint.
- Signed commits on `main` (decision for the developer; recommended yes, SSH signing in the devcontainer). Proposed in S2A-1: the ruleset requires signatures and allows **squash merges only** (with linear history), so every commit on `main` is a squash commit that GitHub signs. Branch commits need not be signed.
- One maintainer (S2A-1): GitHub does not let an author approve their own pull request, and Claude's PRs are opened under the maintainer's account. The only bypass is the repository **admin role in `pull_request` mode**: the maintainer can merge a PR whose checks are green without a second person, but nobody can push to `main` directly. When a second maintainer joins, remove the bypass.
- Private vulnerability reporting and `SECURITY.md`.
- Releases built only by `release.yml` from a tag on `main`, with GitHub artifact attestations for build provenance and the SBOM. Deploys verify the attestation first (`gh attestation verify`).
- Licence allow-list: MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, MPL-2.0, PostgreSQL. Others need an ADR. The list lives in `.github/licence-allow-list.txt`; `make sbom` fails on a shipped component outside it, and dependency review uses the same list on PRs.

## Amendments

- 2026-12-20 (S2A-2): **PostgreSQL licence added** to the allow-list. Npgsql and its EF Core provider, chosen in ADR-020, use the PostgreSQL Licence (SPDX `PostgreSQL`), a permissive MIT-style licence with no copyleft or patent terms. Without it, every Npgsql update would fail dependency review.

- 2026-12-20 (S2A-5): **Releases.** `release.yml` runs only on `vX.Y.Z` tags on a commit of `main`. A read-only build job runs `make verify`, `make publish VERSION=X.Y.Z` (the version and commit are stamped into the assembly) and `make sbom`, and packages exactly the zip, the backend and frontend CycloneDX SBOMs, the licence report and `SHA256SUMS`. A second job, the only one with `id-token: write` and `attestations: write`, attests the zip with `actions/attest-build-provenance` and attests both SBOMs against it with `actions/attest` (`sbom-path`). It uses `actions/attest` rather than `actions/attest-sbom`, which GitHub has deprecated in its favour. `scripts/checks/verify-release.sh <tag>` checks the asset set, the checksums and both attestations, with the signer workflow and tag ref pinned, and requires a copy with one flipped byte to fail. Release notes come from the Conventional Commits PR titles (squash merges), enforced by the `PR title` check. `/api/v1/health` reports the version to anyone and the commit only to a signed-in user.

## Consequences

Anyone can verify a release came from this repository. Settings changes become reviewed changes to files in the repo.
