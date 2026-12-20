# Security policy

This CRM is built to meet NIST SP 800-171 and Essential Eight Maturity Level 3, so we take reports seriously.

## Reporting a vulnerability

**Please do not open a public issue, discussion or pull request for a vulnerability.**

Report it privately through GitHub: [Report a vulnerability](https://github.com/tnbozman/crm/security/advisories/new)
(the repository's **Security** tab, then **Report a vulnerability**). Include what you found, how to reproduce it, the
affected version or commit, and the impact you expect. Synthetic data only: never send real personal data,
credentials or classified material.

## What to expect

| Step | Target |
| --- | --- |
| Acknowledge your report | 3 business days |
| Triage and severity (CVSS) | 7 days |
| Fix a critical vulnerability | 48 hours after triage |
| Fix a high vulnerability | 14 days after triage |
| Publish an advisory and credit you (if you wish) | With the fixed release |

We will keep you updated in the private advisory and agree a disclosure date with you. We do not offer a bounty.

## Supported versions

Only the latest release, and `main`, receive security fixes. Releases are built by `.github/workflows/release.yml`
and carry build-provenance attestations: verify them with `gh attestation verify` before deploying.

## Scope

In scope: this repository's code, workflows, container and devcontainer configuration. Out of scope: the Keycloak and
PostgreSQL development passwords in the devcontainer (public by design and never reused), findings that need a
compromised developer machine, and third-party services (report those to their owners).
