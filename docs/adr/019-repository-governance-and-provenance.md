# ADR-019: Repository governance and release provenance

- Status: Proposed (S2A).

## Decision

- Rulesets on `main` and `v*` tags, exported to `.github/rulesets/` and checked for drift weekly.
- Code-owner review on security-sensitive paths; one approving review; required checks: CI, CodeQL, dependency review, workflow lint.
- Signed commits on `main` (decision for the developer; recommended yes, SSH signing in the devcontainer).
- Private vulnerability reporting and `SECURITY.md`.
- Releases built only by `release.yml` from a tag on `main`, with GitHub artifact attestations for build provenance and the SBOM. Deploys verify the attestation first (`gh attestation verify`).
- Licence allow-list: MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, MPL-2.0, PostgreSQL. Others need an ADR. The list lives in `.github/licence-allow-list.txt`; `make sbom` fails on a shipped component outside it, and dependency review uses the same list on PRs.

## Amendments

- 2026-12-20 (S2A-2): **PostgreSQL licence added** to the allow-list. Npgsql and its EF Core provider, chosen in ADR-020, use the PostgreSQL Licence (SPDX `PostgreSQL`), a permissive MIT-style licence with no copyleft or patent terms. Without it, every Npgsql update would fail dependency review.

## Consequences

Anyone can verify a release came from this repository. Settings changes become reviewed changes to files in the repo.
