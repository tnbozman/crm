# Sprint plan

Sprints are **units of work Claude implements incrementally**, not calendar fortnights. A sprint is done when every story is ticked, `make verify` is green on `main` and the demo has been performed. There are no dates in this pack; progress is governed by the **milestone gates** below, which need a person (the developer, the security officer or the business owner) to sign off.

Sprint IDs are stable. Two sprints were inserted after S2 when the project went open source and moved to standards-based identity (December 2026). They carry letter suffixes (S2A, S2B) so that existing story IDs, evidence notes and commits stay valid.

| Sprint | Release | Theme | Epics | File |
| --- | --- | --- | --- | --- |
| S0 ✅ | R0 | Walking skeleton: devcontainer, make, frontend in the .NET build, CI, CodeQL, Dependabot, SBOM, test harness | E1, E4, E39, E46, E49 | `s00-walking-skeleton.md` |
| S1 ◐ | R0 | Platform kernel, mediator, module template, Access module (OIDC with Keycloak in the devcontainer) | E2, E36, E46, E47 | `s01-kernel-and-access.md` |
| S2 | R0 | Audit module, API conventions, OpenTelemetry and the log event catalogue, AI provider seam | E3, E37, E46, E48 | `s02-audit-and-api-baseline.md` |
| S2A | R0 | Open-source DevSecOps: repository governance, PR security gates, DAST, signed and attested releases | E39, E49 | `s02a-open-source-devsecops.md` |
| S2B | R0 | Identity standards: SAML 2.0 sign-in and SCIM 2.0 provisioning, tested against Keycloak | E2, E47 | `s02b-identity-standards-saml-scim.md` |
| S3 | R0 | Azure hosting, deploy from attested artifacts, Entra as production IdP over OIDC and SCIM, compliance gate | E1, E2, E35, E36, E37, E40, E47, E49 | `s03-azure-and-compliance-gate.md` |
| S4 | R1 | Config module, app shell | E6 | `s04-config-and-shell.md` |
| S5 | R1 | Directory: organisations and people | E5 | `s05-directory-organisations-people.md` |
| S6 | R1 | Relationships, notes, tasks, timeline | E7, E8 | `s06-relationships-and-activities.md` |
| S7 | R1 | Search, saved views, CSV import | E9 | `s07-search-views-import.md` |
| S8 | R1 | Hardening, backup and restore, pen test, go-live | E38, E39, E40, E47, E49 | `s08-hardening-and-go-live.md` |
| S9 | R2 | Deals and pipelines | E10 | `s09-deals-and-pipelines.md` |
| S10 | R2 | Deal roles and conflict flags | E11 | `s10-deal-roles-and-conflicts.md` |
| S11 | R2 | Bid management, notifications | E12, E14 | `s11-bids-and-notifications.md` |
| S12 | R2 | Teams (from SCIM groups), permissions, R2 hardening | E13, E47 | `s12-teams-permissions-hardening.md` |
| S13 | R3 | Product catalogue and price books | E15 | `s13-products-and-price-books.md` |
| S14 | R3 | Quotes, market eligibility | E16, E17 | `s14-quotes-and-eligibility.md` |
| S15 | R3 | Programmes and grants, probity register | E18, E19 | `s15-programmes-and-probity-register.md` |
| S16 | R3 | Probity gate, business-unit separation, R3 hardening | E19, E20 | `s16-probity-gate-and-business-units.md` |
| S17 | R4 | Rules engine | E21 | `s17-rules-engine.md` |
| S18 | R4 | Webhooks and service identities (OAuth 2.0 client credentials) | E22, E47 | `s18-webhooks-and-service-identities.md` |
| S19 | R4 | Microsoft 365 integration | E23 | `s19-microsoft-365-integration.md` |
| S20 | R4 | Finance and delivery hand-off, bulk operations | E24, E25 | `s20-handoff-and-bulk-operations.md` |
| S21 | R5 | Dashboards | E26 | `s21-dashboards.md` |
| S22 | R5 | Forecasting and targets | E27 | `s22-forecasting-and-targets.md` |
| S23 | R5 | Data quality, scheduled reports, read-only reporting views for ODBC/JDBC clients | E29, E30, E50 | `s23-data-quality-and-scheduled-reports.md` |
| S24 | R5 | Performance, SLOs and hardening | NFRs, E48 | `s24-performance-and-r5-hardening.md` |
| S25 | R6 | Assistant foundation | E42, E48 | `s25-assistant-foundation.md` |
| S26 | R6 | Query skills | E43 | `s26-query-skills.md` |
| S27 | R6 | Manage skills with approval | E44 | `s27-manage-skills-with-approval.md` |
| S28 | R6 | AI safety and quality | E45 | `s28-ai-safety-and-quality.md` |
| S29 | R6 | Configuration as code, annual assurance | E34, E41 | `s29-config-as-code-and-assurance.md` |
| S30 | R6 | Independent review, Essentials mapping, OpenSSF best-practices review, handover | E40, E41, E49 | `s30-independent-review-and-handover.md` |

Removed from scope (internal-only decision): E28 relationship intelligence, E31 AI assistance as first drafted (replaced by E42–E45), E32 extension points, E33 partner access.

## New epics (December 2026)

| Epic | Name | What it covers |
| --- | --- | --- |
| E47 | Identity federation and provisioning | OIDC and SAML 2.0 sign-in from any approved IdP, SCIM 2.0 user and group provisioning, OAuth 2.0 client credentials for services. Keycloak in the devcontainer and CI only; in production Entra ID provides SSO (OIDC) and SCIM provisioning |
| E48 | Observability | OpenTelemetry traces, metrics and logs; a versioned log event catalogue with schema tests; dashboards and SLOs |
| E49 | Open-source DevSecOps and supply chain | GitHub rulesets, CODEOWNERS, security policy and private vulnerability reporting, dependency review, CodeQL, secret scanning with push protection, workflow linting, OpenSSF Scorecard, DAST, SBOM, artifact attestations, signed releases |
| E50 | Standards-based data access | EF Core as the only data access API inside modules, provider-specific code behind interfaces, read-only reporting views reachable by standard ODBC/JDBC drivers |

E2 (identity and access) keeps its number. Its stories now name protocols (OIDC, SAML, SCIM) rather than a vendor.

## Milestone gates (human sign-off)

Claude cannot pass a gate. Each needs the named person to review the evidence and record approval in `docs/evidence/`.

| Gate | After | Signed off by | Passes when |
| --- | --- | --- | --- |
| G0 Repository public-ready | S2A | Developer | Rulesets, CODEOWNERS, `SECURITY.md`, private vulnerability reporting, secret scanning with push protection, dependency review and Scorecard all active; no secrets in history (scan output saved) |
| G1 Identity standards | S2B | Developer and security officer | OIDC and SAML sign-in and SCIM provisioning pass against Keycloak; negative protocol tests green; IdP-agnostic claim mapping documented |
| G2 R0 compliance gate | S3 | Security officer | No real data until: production IdP (Entra) enforces phishing-resistant MFA through Conditional Access, private endpoints in place, telemetry and logs reach the central workspace and an alert fires in test, restore from immutable backup succeeds, scans clean of critical findings, deployed artifact verified against its attestation, break-glass tested |
| G3 R1 go-live | S8 | Business owner and security officer | Pen-test highs closed, restore exercise recorded, migration rehearsed twice, SCIM deprovisioning proven end to end, release signed and attested |
| G4–G7 Release gates | S12, S16, S20, S24 | Business owner | Permission matrix tests green, evidence exported, no critical vulnerabilities open, regression suite green on the release tag |
| G8 Assurance and handover | S30 | Security officer and CTO | Independent review has no open high findings; control map re-checked against the Essentials series |

## How a sprint runs with Claude

1. **Refresh** the sprint file against the code (README refresh prompt). Approve the diff.
2. **Kickoff**: confirm entry criteria and the story order.
3. **Stories**: one at a time, strict TDD (CLAUDE.md), small commits, `make verify` before each push, PR reviewed by the developer.
4. **Review**: sprint review prompt; fix gaps.
5. **Demo**: the developer performs the demo script; retrospective notes appended to the sprint file.
6. **Gate** (where one follows): the named person signs off.
