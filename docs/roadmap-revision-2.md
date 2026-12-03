# Roadmap revision 2 (December 2026)

Why: the repository is open source on GitHub; identity moves from "Entra only" to open standards (OIDC, SAML 2.0, SCIM 2.0) tested locally with Keycloak; the plan now spells out composition and DI, the regression strategy, observability and standards-based data access. Sprint dates are removed; milestone gates with human sign-off replace them.

Built on the S1 branch after S1-5 (S0 and S1-1 to S1-5 complete). No completed story is changed: additions that touch S1-4 and S1-5 are a new follow-up story, S1-11. Existing ADRs (001–003, 009–015) and `docs/evidence/` are untouched; new ADRs are numbered 016–019 to avoid the S1-4 and S1-5 ADRs.

## New files

| File | What |
| --- | --- |
| `docs/sprints/s02a-open-source-devsecops.md` | New sprint: rulesets as code, CODEOWNERS, SECURITY.md, dependency review, zizmor, ZAP DAST, Scorecard, signed and attested releases; gate G0 |
| `docs/sprints/s02b-identity-standards-saml-scim.md` | New sprint: SAML 2.0 sign-in, SCIM 2.0 Users and Groups, SCIM client auth, `make scim-sync` and the Keycloak differential conformance run; gate G1 |
| `docs/adr/004-identity.md` | Proposed: standards-based, IdP-agnostic identity |
| `docs/adr/016-data-access.md` | Proposed: EF Core only, provider-specific SQL behind adapters, ODBC/JDBC via reporting views |
| `docs/adr/018-observability.md` | Proposed: OpenTelemetry and the log event catalogue |
| `docs/adr/019-repository-governance-and-provenance.md` | Proposed: rulesets, signed commits, artifact attestations |
| `docs/observability/event-catalogue.md` | ID ranges and seed security events |

## Changed files

| File | Change |
| --- | --- |
| `CLAUDE.md` | Open-source and standards-based identity framing; stack (generic OIDC handler, SAML library, OpenTelemetry, Keycloak and otel services); new make targets; new sections: Regression strategy, Composition and dependency injection, Observability rules; security rules for federation, SCIM, public repo and GitHub workflows; DoD adds catalogued log events |
| `README.md` | Revision note, contents, flags (Keycloak SCIM direction, ODBC reading), gate prompt, no dates |
| `docs/architecture.md` | §1 tree (Telemetry folder, tools, realm, rulesets); §3 Contracts wording aligned with ADR-009; §6 rewritten (standards table, claims mappers, SCIM, sessions); ADR table rows 004, 014–017; new §11 Observability, §12 Delivery pipeline, §13 Data access |
| `docs/environment.md` | New §2a: `keycloak` and `otel` compose services, realm as code, ports, new make targets; public dev-password note |
| `docs/testing.md` | New sections: Test strategy and regression (layers, shares, when each runs, rules), Observability tests, Identity tests |
| `docs/compliance-matrix.md` | MFA via IdP, SCIM lifecycle, supply-chain controls, telemetry; new story pointers; epics E47–E50 |
| `docs/sprints/00-sprint-plan.md` | Rewritten: no dates, S2A and S2B inserted, epics E47–E50, milestone gates G0–G8, how a sprint runs |
| `s01` | S1-6 split into S1-6a (Keycloak in devcontainer) and S1-6b (Access over generic OIDC, issuer + subject keys, claims mappers); new S1-11 retrofits DI validation and telemetry scaffolding to the template and puts the lock behind `IDistributedLock`; S1-7/S1-9 Playwright through Keycloak; S1-10 session revocation |
| `s02` | S2-4 rewritten as OpenTelemetry + event catalogue; new S2-9 data access portability; S2-5 conventions by `IApplicationModelConvention` instead of a base controller; audit uses mediator messages; AI telemetry |
| `s03` | Deploy only attested releases; Entra as an OIDC configuration plus SCIM provisioning; alerts keyed on catalogued events; gate items |
| `s08` | Go-live gate adds SCIM deprovisioning proof, attested release, ZAP, Scorecard, regression on tag |
| `s12` | Teams and business units from SCIM groups |
| `s18` | Service callers by OAuth 2.0 client credentials from allow-listed issuers (Keycloak locally) |
| `s23` | New S23-5 read-only reporting views for ODBC/JDBC clients |
| `s24` | New S24-6 SLOs and dashboards |
| `s25` | GenAI telemetry test |
| `s30` | New S30-5 open-source maturity review (OpenSSF Best Practices) |
| `r1`–`r6`, all sprint titles | Calendar dates removed |
