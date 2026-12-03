# CLAUDE.md — CRM standing instructions

Read this file first in every session. It overrides default habits. The sprint files in `docs/sprints/` say *what* to build; this file says *how*.

## What we are building

An internal-only CRM for a defence consultancy that also builds products. It must meet **NIST SP 800-171** (map to Rev 2 now, track Rev 3) and **Essential Eight Maturity Level 3**. No broad-market features. The code is **open source on GitHub**; assume every line, test fixture and config file is public. Identity rests on **open standards**: users sign in with OpenID Connect or SAML 2.0 from an allow-listed IdP, users and groups are provisioned with SCIM 2.0, services use OAuth 2.0 client credentials. Keycloak plays the IdP in the devcontainer and CI only. **In production, Entra ID provides SSO (OIDC) and SCIM provisioning**, and is the only configured IdP. The CRM holds no passwords. See `docs/architecture.md` for the design and `docs/compliance-matrix.md` for control mapping.

## Stack (do not substitute without an ADR in `docs/adr/`)

- Backend: .NET 10, ASP.NET Core, ASP.NET Core Identity (external login only), the framework's generic OpenID Connect and JWT bearer handlers (no vendor identity SDK), a SAML 2.0 service-provider library chosen in ADR-017, EF Core code-first with migrations, OpenTelemetry, Microsoft.Extensions.AI and Microsoft Agent Framework (Claude and OpenAI providers).
- Database: PostgreSQL 18 through EF Core (Npgsql provider) only (devcontainer and CI: `db` service, `postgres:18`; production: Azure Database for PostgreSQL flexible server with Microsoft Entra authentication). Provider-specific SQL sits behind interfaces (ADR-016, ADR-020).
- Devcontainer services: `db` (PostgreSQL), `keycloak` (OIDC, SAML and SCIM reference IdP), `otel` (Aspire dashboard for traces, metrics and logs).
- Frontend: Vue 3 + TypeScript + Vite, Pinia, Vue Router, OpenVue (PrimeVue fork, unstyled mode) + Tailwind CSS.
- Tooling: `make` is the only interface; devcontainer; VS Code.
- The .NET build builds the frontend into `src/Crm.Host/wwwroot`; the backend serves it. Never add a second server for the SPA in production.

## Commands (always use make)

```
make help          list targets
make build         backend + frontend
make test          all tests (backend, architecture, frontend)
make test-unit     fast tests only (no database)
make test-int      tests needing PostgreSQL
make test-web      Vitest
make lint          dotnet format check, ESLint, Prettier check, vue-tsc
make format        apply formatting
make dev           backend watch + Vite dev server
make db-reset      drop and recreate the dev database, run all migrations
make migration-add module=<Module> name=<Name>
make module-new name=<Module>
make event-catalogue  regenerate docs/observability/event-catalogue.md from [LoggerMessage] declarations
make scim-sync     push Keycloak users and groups to the CRM over SCIM (S2B)
make keycloak-export  save realm changes back to .devcontainer/keycloak/crm-realm.json
make dast          OWASP ZAP baseline against the local host (S2A)
make check-github  compare live repository settings with .github/rulesets (S2A)
make verify        what CI runs: lint + build + test + api-client and event-catalogue drift checks
```

If a target you need is missing, add it to the `Makefile` first (with a test or a check where sensible), then use it.

## Test-driven development — non-negotiable

1. **Red**: write one failing test that describes the next behaviour. Run it. Show that it fails *for the right reason*.
2. **Green**: write the least production code that passes. Run the test.
3. **Refactor**: clean up with all tests green. Run `make test-unit` at least.
4. Commit after each green step (small commits, imperative messages).

Rules:

- Never write production code without a failing test that requires it. Never edit a test to make it pass unless the requirement changed (say so explicitly).
- One behaviour per test. Name tests `Method_Scenario_ExpectedResult` (C#) or `it('does X when Y')` (TS).
- Do not mock the database. Persistence and API tests use real PostgreSQL through the fixtures in `Crm.Testing`. Mock only true external boundaries (Graph, finance system, AI providers).
- Test pyramid per module: model and mapper unit tests (no I/O) → service tests (real PostgreSQL, own schema) → controller tests through `WebApplicationFactory` with fake auth → a few Playwright journeys. Mock a service only when testing a controller's HTTP behaviour in isolation is clearer; prefer end-to-end HTTP tests.
- Every module has a migrations test: migrations apply to an empty database, and `HasPendingModelChanges()` is false.
- Every permission rule has a negative test (the user who must not see or do it).
- Every story ends with the *Done when* list in its sprint file satisfied and `make verify` green.
- Bug fixes start with a failing test that reproduces the bug. That test stays forever and is named after the defect (`Bug123_...` or the issue number in a trait) so it is part of the regression suite.

## Regression strategy

The test suite *is* the regression strategy: every behaviour that matters is pinned by a test at the lowest layer that can prove it, and the suite runs automatically at each stage. See `docs/testing.md` for the full table.

- **Pyramid**: many unit tests (models, mappers, validators, services with fakes for external boundaries), fewer integration tests (real PostgreSQL, real HTTP through `WebApplicationFactory`), a handful of Playwright journeys. Do not test through the UI what a unit or API test can prove.
- **Contracts are snapshot tests**: OpenAPI document, generated client, SCIM schemas, integration event payloads, the log event catalogue. A changed snapshot is a reviewed contract change, never a quick accept.
- **When tests run**: pre-commit `make lint test-unit`; pre-push and every PR `make verify`; `main` adds DAST and CodeQL; nightly adds `Performance`, full ZAP and the SCIM reference run; release tags rerun everything.
- **No flaky tests**: a flaky test is a bug; fix it in the same sprint. Never retry-until-green, never skip.
- Coverage is reported, not targeted; a drop on changed lines is raised in review.

## Composition and dependency injection

- Favour composition over inheritance. No base service or base controller classes for shared behaviour; use decorators, mediator pipeline behaviours, middleware, filters or `IApplicationModelConvention`. Classes are `sealed` unless designed for extension.
- Depend on interfaces you own, injected through constructors. No service locator (`IServiceProvider` only in composition code and factories), no `static` mutable state, no `new` of services inside services.
- Time, IDs and randomness come from injected abstractions (`TimeProvider`, an ID generator) so tests are deterministic; `DateTime.Now`, `DateTime.UtcNow` and `Guid.NewGuid` in module code are banned by BannedApiAnalyzers.
- Configuration through the options pattern with validation and `ValidateOnStart`. Invalid configuration fails startup, with a test.
- Each module registers its own services in `IModule.AddServices`; the host composes modules and picks implementations (for example the IdP claims mapper, the AI provider, the PostgreSQL advisory lock). Tests build the real container with `ValidateOnBuild` and `ValidateScopes`.
- Variation points are interfaces with more than one implementation in the code or tests (for example `IExternalClaimsMapper` for Keycloak and Entra). Do not add an interface with a single implementation unless it is a boundary you need to fake in tests.

## Observability rules

- Logs, traces and metrics use OpenTelemetry (ADR-018). Every request, mediator call, outbox message and SQL command is a span; the trace ID is the correlation ID and is stored on audit entries.
- Every log event is declared with `[LoggerMessage]` in the module's `Telemetry/` folder, with an event ID in the module's range and a name `crm.<module>.<event>`. No ad-hoc `logger.LogInformation("...")`, no string interpolation in log calls. `make event-catalogue` regenerates `docs/observability/event-catalogue.md`; CI fails on drift.
- Event attributes are a contract: renaming or removing one is a breaking change recorded in the catalogue.
- Security-relevant events (sign-in, authorisation denied, role or group change, SCIM provisioning) carry `crm.category=security`; alerts in S3-6 key on them.
- Audit entries are business records in the Audit module, not logs. Never use logs as the audit trail, and never put personal data or secrets in either beyond IDs.

## Architecture rules (enforced by `Crm.Architecture.Tests`)

- Modular monolith: one deployable, one database, **one schema and one DbContext per module**.
- Projects (ADR-013): `Crm.Host` (web API, composition root) references every module. **A module is one class library, `src/Modules/Crm.<Module>`**, holding its endpoints, services, models, its DbContext in its own schema, its outbox and its mediator handlers. **A module project references only `Crm.SharedKernel` and `Crm.Mediator`, never another module.** `Crm.SharedKernel` holds common features (module composition, current user, roles and policies, errors) and has no endpoints or data stores. `Crm.Mediator` holds the mediator and every cross-module message, under `Crm.Mediator.Contracts.<Module>` (records, enums and constants only; no interfaces).
- No cross-schema foreign keys, joins or raw SQL against another module's tables. Refer to other modules' records by ID only.
- **Cross-module calls go only through `IMediator`** (ADR-009): `Send` a query or command from `Crm.Mediator.Contracts.<Owner>`, or subscribe to an integration event from there. A request in `Crm.Mediator.Contracts.<Owner>` is handled only in `Crm.<Owner>`. Never inject another module's services. Inside a module, call services directly; do not use the mediator.
- Asynchronous changes through integration events and the module's own transactional outbox. Each module owns its outbox, inbox and relay (generated by the scaffolder); only the relay uses `IEventPublisher.Publish`, after the commit. No distributed transactions, and no persistence code shared between modules.
- Reporting and search read projections built from events.
- The runtime identity never runs migrations. `Crm.Migrator` applies them with the deployment identity.
- Each module registers itself through `IModule` (services, controllers assembly, DbContext, migrations, mediator handlers, outbox relay, AI tools and skills).

## Layering rules (enforced by architecture tests)

- **Controller → Service → DbContext/Models.** Controllers accept and return DTOs only; they never reference `DbContext` or Models and hold no business logic.
- **Services** hold business rules and transactions, are registered by interface, never reference `HttpContext` or ASP.NET MVC types, and never return Models to controllers (they return DTOs or Contracts DTOs).
- **Everything in a module implementation is `internal`** except its `IModule` class: controllers, DTOs, services, models, mappers, handlers (ADR-012). The platform discovers internal controllers in module assemblies.
- **Models** (EF entities) are `internal` to the module, enforce invariants through methods with private setters, and are never serialised or exposed.
- **DTOs** are records in `Dtos/`; request DTOs are validated at the boundary; response DTOs never contain masked fields.
- **Mapping** is explicit code in `Mapping/`; no reflection-based mapper unless an ADR approves one.
- **No generic repository or unit-of-work wrapper.** Use the module `DbContext` in services.
- Errors are thrown as typed exceptions (`NotFoundException`, `ForbiddenException`, `RequestValidationException`, all in `Crm.SharedKernel.Errors`) and converted to problem details by the global exception handler (`AddCrmErrorHandling`, an `IExceptionHandler`); nothing else catches to shape responses, and controllers have no try/catch. Use `InvalidOperationException` only for bugs and misconfiguration (a 500). Do not add an exception type without mapping it in the handler and testing it.
- Controllers: `[ApiController]`, attribute routes `api/v1/<module>/<resource>`, `[Authorize(Policy=...)]`, `CancellationToken`, `[ProducesResponseType]`.
- One controller per resource, one service per aggregate or use-case cluster; split a service that grows past ~300 lines.
- Frontend feature folders mirror modules: `src/web/src/features/<module>/`.

## Security rules

- Sign-in only through allow-listed external IdPs over OIDC or SAML 2.0. External logins are keyed by issuer + subject (or NameID), never by email. No password endpoints, no password hashes, no registration UI. A test proves it.
- Users and groups are created, updated and deactivated through SCIM 2.0 in production; manual user creation is off outside Development.
- Development login and the Keycloak IdP configuration exist only when `Environment=Development`. Startup validation fails in any other environment.
- The repository is public: no secrets, internal hostnames, tenant IDs or real personal data in code, tests, fixtures, realm exports or docs. The Keycloak and PostgreSQL development passwords are public by design and never reused.
- GitHub: actions pinned by SHA; workflows start with `permissions: contents: read`; never use `pull_request_target` with a checkout of PR code; no new workflow without `zizmor` and `actionlint` passing. Production deploys only artifacts whose build-provenance attestation verifies (S2A-5, S3-3).
- No secrets in code, config files, tests or logs. Use user-secrets locally, managed identity and Key Vault in Azure. Connection strings contain no passwords in Azure.
- Every endpoint requires authorisation by default (fallback policy). Opening an endpoint needs a named policy and a test.
- Validate all input at the boundary. Return RFC 9457 problem details (SCIM routes return the SCIM error schema). Never leak stack traces.
- Log structured events; never log tokens, personal data beyond IDs, or prompt contents outside the audit pipeline.
- The CRM holds commercial data only. Never put classified or CUI test data in the repo. Use synthetic data (`Bogus`).
- Audit every create, update, delete and permission-relevant read through the Audit module. The runtime identity can only insert audit rows.
- Dependencies: pin in `Directory.Packages.props`; do not guess versions — query the feed (`dotnet package search`, `pnpm view`) and use the latest stable. Critical vulnerabilities are fixed within 48 hours.
- AI: tools are typed C# functions that send `Crm.Mediator.Contracts` queries and commands through the mediator under the **signed-in user's identity**; writes need explicit user approval; no free SQL; script execution in skills is off; skills are code reviewed like any other change.

## Frontend rules

- TypeScript strict. Components use `<script setup lang="ts">`.
- API types come from the generated client (`make api-client`); never hand-write API types. CI fails if the generated client is stale.
- UI uses OpenVue components in unstyled mode with Tailwind passthrough styling; shared wrappers live in `src/web/src/ui/`. No ad-hoc CSS files.
- Test with Vitest + Testing Library + MSW. Accessibility checks with axe in component or e2e tests for each new screen.
- Prettier and ESLint run on save and in `make lint`.

## Working style for Claude

- Work on one story at a time from the current sprint file. State the story ID, then write the first failing test.
- Keep changes small. If a story needs more than ~400 changed lines, split it and say so.
- Do not refactor unrelated code. Do not add features not in the story.
- When requirements are unclear, ask one question; otherwise choose the simplest option and record it in `docs/adr/` if it is architectural.
- After finishing a story: run `make verify`, tick the story in the sprint file, add evidence notes (see *Compliance evidence* in the sprint file), summarise in two sentences.
- Never disable a test, lint rule or architecture test to get green. If one is wrong, fix it and explain.
- Never run destructive commands against anything but the devcontainer database and Keycloak.
- Repository settings (rulesets, security features) are changed by the developer, not by Claude; Claude proposes the `gh api` call and updates the settings check.

## Definition of done (every story)

- [ ] Tests written first; all pass; no skipped tests added
- [ ] `make verify` green
- [ ] Permissions covered by positive and negative tests
- [ ] Audit events emitted where data changes
- [ ] Log events declared in the catalogue; new spans and metrics named `Crm.<Module>`
- [ ] OpenAPI and generated client updated
- [ ] Docs, sprint checklist and ADRs updated
- [ ] Evidence recorded for compliance-relevant stories
