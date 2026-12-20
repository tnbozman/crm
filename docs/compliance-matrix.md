# Compliance matrix

Working mapping of controls to where this plan addresses them. **Not an assessment.** Essential Eight Maturity Level 3 applies to the whole environment, not only this application, and control wording must be checked against the current official ASD publications and the NIST SP 800-171 revision your contracts reference (Rev 2 today; DFARS/CMMC references have lagged Rev 3). ASD announced the Essential Eight is moving to a successor "Essentials" series; revisit in S30.

Statuses: ☐ planned, ◐ in progress, ● implemented with evidence. Update this file in each sprint and link evidence in `docs/evidence/`.

## Essential Eight (application and platform view)

| Strategy | What applies to the CRM | Sprint | Evidence |
| --- | --- | --- | --- |
| Application control | Only attested release builds deploy (build-provenance attestation verified before deploy); App Service PaaS; pipeline-only deployment; no arbitrary code upload | S0, S2A, S3 | ☐ |
| Patch applications | Dependency updates (NuGet, npm, Actions, devcontainer, runtime stack); dependency review on every PR; critical fixes within the policy window; vulnerability gates | S0, S2A, S3, ongoing | ◐ [S0-2](evidence/s00/S0-2-build-baseline.md), [S0-5](evidence/s00/S0-5-vue-app.md), [S0-6](evidence/s00/S0-6-ui-foundation.md) |
| Configure Microsoft Office macro settings | Not applicable to the CRM; CSV export formula-injection protection | S7 | ☐ |
| User application hardening | Strict CSP and security headers; no unsupported browsers beyond managed devices | S1 | ☐ |
| Restrict administrative privileges | Role grants follow IdP groups via SCIM and are audited; repository rulesets and code-owner review on security paths; PIM just-in-time admin; separate runtime/deployment/audit identities; break-glass; admin role in CRM limited and audited | S1, S2, S2A, S2B, S3, S12 | ☐ |
| Patch operating systems | Inherited from Azure PaaS; track runtime stack versions; devcontainer and runner images refreshed | S3 | ☐ |
| Multi-factor authentication | Enforced by the production IdP: Entra Conditional Access, phishing-resistant authentication strength for all users including admins and data repository access; the CRM accepts sign-in only from allow-listed IdPs over OIDC or SAML and can require `amr`/`acr` values | S1, S2B, S3 | ☐ |
| Regular backups | PostgreSQL flexible server point-in-time restore (35 days) with geo-redundant storage, long-term retention in an immutable vault or locked blob storage (ADR-020), restore drills, break-glass protections on backups | S3, S8, S24, S29 | ☐ |

## NIST SP 800-171 Rev 2 families

| Family | Key CRM and platform measures | Sprint |
| --- | --- | --- |
| 3.1 Access control | Federated sign-in only (OIDC, SAML), SCIM account lifecycle, roles, teams, business-unit filters, least privilege, session limits, private endpoints, permission matrix tests | S1, S2B, S3, S12, S16 |
| 3.2 Awareness and training | Operations runbook, user guidance (organisation-level), AI usage guidance | S8, S28 |
| 3.3 Audit and accountability | Audit module, trace IDs on audit entries, OpenTelemetry traces and catalogued log events, central logs including database audit (pgaudit), retention, hash chain, alerting on security events | S2, S3, S24 |
| 3.4 Configuration management | Infrastructure as code, repository rulesets as code with drift check, baselines, pipeline-only change, SBOM, licence policy, attested releases, config export | S0, S2A, S3, S29 |
| 3.5 Identification and authentication | Production SSO by Entra ID over OIDC with SCIM provisioning from Entra (Keycloak dev/CI only; SAML capability tested but not configured), external logins keyed by issuer and subject, MFA enforced by the IdP, no local passwords (database access by Entra authentication only, ADR-020), services by OAuth 2.0 client credentials (managed identity or app registration in production) | S1, S2B, S3, S18 |
| 3.6 Incident response | Alerts, runbooks, incident procedure, tabletop test | S3, S8, S30 |
| 3.7 Maintenance | PaaS inherited, maintenance windows, patch SLA | S3 |
| 3.8 Media protection | Backups encrypted and immutable, export controls, no removable media use | S3, S7 |
| 3.9 Personnel security | Accounts deactivated on termination through SCIM deprovisioning (session ends on next request), onboarding and offboarding runbook, access reviews | S2B, S8, S29 |
| 3.10 Physical protection | Inherited from Azure; evidence from provider attestations | S3 |
| 3.11 Risk assessment | Vulnerability scanning (CodeQL, dependency review, ZAP DAST), OpenSSF Scorecard, risk register | S0, S2A, S3, S30 |
| 3.12 Security assessment | System security plan, POA&M, pen tests, independent review | S3, S8, S30 |
| 3.13 System and communications protection | TLS 1.2+, WAF, private endpoints, encryption at rest with customer-managed keys where required (PostgreSQL flexible server data encryption), session protection, AI provider data boundary | S1, S3, S25 |
| 3.14 System and information integrity | Flaw remediation with regression tests, malware protection at platform level, monitoring (OpenTelemetry, SLOs), input validation, dependency and secret scanning | S0, S2, S2A, S3, S24 |

## Story-level pointers

| Control theme | Stories |
| --- | --- |
| Module boundaries and layering as executable checks (3.1.1, 3.4.1, 3.13.2) | S1-1 ([evidence](evidence/s01/S1-1-module-contract.md)) |
| Deny by default, role policies, endpoint policy check (3.1.1, 3.1.2, 3.1.5) | S1-2 ([evidence](evidence/s01/S1-2-current-user-and-authorisation.md)) |
| Cross-module calls authorised as the user, correlated, logged without payloads (3.1.1, 3.1.2, 3.3.1) | S1-3 ([evidence](evidence/s01/S1-3-mediator.md)) |
| Standards-based IdP for development without a cloud tenant; realm as code with only synthetic, published values (3.5.1, 3.5.2, 3.13.10) | S1-6a ([evidence](evidence/s01/S1-6a-keycloak.md)) |
| No local passwords; federated sign-in only | S1-6b, S1-7, S2B-2 |
| Account lifecycle by SCIM, deprovisioning ends sessions | S2B-3, S2B-4, S3-5, S8 gate |
| Protocol negative tests (SAML wrapping, replay, audience) | S2B-2, S2B-5, S18-2 |
| PR security gates: dependency vulnerabilities and licence allow-list, workflow lint, read-only workflow tokens, secret scan, licence report (3.4.1–3.4.3, 3.4.8–3.4.9, 3.11.2, 3.14.1) | S2A-2 ([evidence](evidence/s02a/S2A-2-pr-security-gates.md)) |
| Repository governance and supply chain (rulesets, dependency review, workflow lint, Scorecard, attestations) | S2A-1 to S2A-5, S3-3 |
| Dynamic testing: ZAP baseline on every PR, weekly authenticated API scan (3.11.2, 3.14.1) | S2A-3 ([evidence](evidence/s02a/S2A-3-dast.md)), S8-7 |
| Insert-only audit | S2-1, S2-2, S3-2 |
| Log scrubbing, catalogued security events, telemetry | S2-4, S24-6 |
| Phishing-resistant MFA and Conditional Access | S3-5 |
| Central logging and alerts | S3-6 |
| Patch and vulnerability SLA | S0-10, S3-7 |
| Backup immutability and restore | S3-8, S8-1 |
| Penetration testing | S8-3, S12-5, S16-4, S30-1 |
| Business-unit isolation | S16-2, S16-3 |
| AI controls | S25–S28 |
| Evidence and assurance | S3-9, S29-2, S30-1 |

## Epic coverage

Every epic E1–E46 from the roadmap must appear in a sprint. Epics currently mapped: E1 (S0, S3), E2 (S1, S3), E3 (S2), E4 (S0), E5 (S5), E6 (S4), E7 (S6), E8 (S6), E9 (S7), E10 (S9), E11 (S10), E12 (S11), E13 (S12), E14 (S11), E15 (S13), E16 (S14), E17 (S14), E18 (S15), E19 (S15, S16), E20 (S16), E21 (S17), E22 (S18), E23 (S19), E24 (S20), E25 (S20), E26 (S21), E27 (S22), E29 (S23), E30 (S23), E34 (S29), E35 (S3), E36 (S1, S3), E37 (S2, S3), E38 (S3, S8), E39 (S0, S8), E40 (S3, S8, S30), E41 (S29, S30), E42 (S25), E43 (S26), E44 (S27), E45 (S28), E46 (S0, S1, S2), E47 (S1, S2B, S3, S12, S18), E48 (S2, S24, S25), E49 (S0, S2A, S3, S8, S30), E50 (S2, S23). Removed from scope: E28, E31, E32, E33. If your roadmap numbering differs, reconcile before S4.
