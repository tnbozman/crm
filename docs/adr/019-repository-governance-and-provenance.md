# ADR-019: Repository governance and release provenance

- Status: Proposed (S2A).

## Decision

- Rulesets on `main` and `v*` tags, exported to `.github/rulesets/` and checked for drift weekly.
- Code-owner review on security-sensitive paths; one approving review; required checks: CI, CodeQL, dependency review, workflow lint.
- Signed commits on `main` (decision for the developer; recommended yes, SSH signing in the devcontainer).
- Private vulnerability reporting and `SECURITY.md`.
- Releases built only by `release.yml` from a tag on `main`, with GitHub artifact attestations for build provenance and the SBOM. Deploys verify the attestation first (`gh attestation verify`).
- Licence allow-list: MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, MPL-2.0. Others need an ADR.

## Consequences

Anyone can verify a release came from this repository. Settings changes become reviewed changes to files in the repo.
