# Sprint 1 — Platform kernel and Access module

**Release**: R0. **Epics**: E2 (identity and access foundation), E36 (access control hardening), E46 (module template), E47 (identity federation: OIDC).

## Goal

The module system exists and is enforced by tests. A user signs in through standard OpenID Connect against Keycloak running in the devcontainer (Entra ID is configured the same way in S3), is created in the Access module on first sign-in, and receives application roles mapped from IdP claims. Passwords do not exist anywhere in the CRM.

## Demo

1. `make module-new name=Sample` creates a compliant module; architecture tests pass; delete it.
2. Sign in through Keycloak as the `admin` and `readonly` personas (authorization code flow with PKCE); the SPA shows the user's name and roles from `/api/v1/access/me`. Repeat with dev login for the fast offline loop.
3. A Viewer calling an admin endpoint gets 403; an anonymous caller gets 401.
4. Show that no password endpoints exist and the Identity tables hold no password hashes.
5. Publish an integration event in module A and see module B's handler run exactly once after a restart replay.

## Entry criteria

- S0 done; `make verify` green on `main`.
- Docker can run one more service in the devcontainer compose file (Keycloak, S1-6a). No Entra tenant is needed until S3.

## Stories

**Agreed order (kickoff, 2026-11-19; revised and renumbered the same day after ADR-009).** Stories are numbered and listed in the order they are built: S1-1 → S1-2 → … → S1-10.
- S1-2 (current user) comes before S1-3 (mediator) because the mediator pipeline authorises as the current user (`ICurrentUser`).
- S1-3 (mediator) comes before S1-4 (scaffolder) because the mediator needs no modules or database, and the scaffolder's templates then generate handlers and their registration from the start.
- S1-4 (scaffolder) comes before S1-5 (module outbox) because each module's outbox, inbox and relay are template code, and their tests need two scaffolded modules with DbContexts and migrations (with the Migrator and the SQL fixture migrations step).
- S1-8 (security headers) comes before S1-9 (frontend session) because the frontend's antiforgery header, cookie session and Playwright journeys depend on the server-side headers, cookies and antiforgery.
- S1-4 and S1-6 are expected to be split (~400-line guideline). S1-10, and possibly S1-9's Playwright work, are the candidates to move to S2 if the sprint runs long.
- Decided at kickoff: cross-module communication only through an in-house `IMediator`; Contracts hold only messages; each module owns its outbox, inbox and relay, so `Crm.Platform` stays free of EF Core and the S0-9 rule is unchanged (ADR-009). S1-1, S1-3 and S1-5 below reflect it.
- Decided 2026-12-03: the idle session limit is 15 minutes (S1-9b, confirmed by the business owner).
- **Revised 2026-12-03 (open source, standards-based identity).** S1-6 is split into S1-6a (Keycloak in the devcontainer, realm as code) and S1-6b (Access module over generic OIDC). Microsoft.Identity.Web is no longer used; Entra becomes one OIDC configuration in S3. S1-4 and S1-5 were already done, so their additions (template telemetry scaffolding, ADR-018; the database lock behind an interface, ADR-016) are a new follow-up story, S1-11. Order: S1-6a → S1-6b → S1-7 → S1-8 → S1-9 → S1-10 → S1-11.

**Renumbering.** Sprint 0 evidence notes and commits made before the renumbering use the old IDs:

| New | Old | Story |
| --- | --- | --- |
| S1-1 | S1-1 | Module contract and architecture tests |
| S1-2 | S1-4 | Current user and authorisation primitives |
| S1-3 | S1-3 (first half) | Mediator |
| S1-4 | S1-2 | Module scaffolder |
| S1-5 | S1-3 (second half) | Module outbox, inbox and relay |
| S1-6 | S1-5 | Access module |
| S1-7 | S1-6 | Dev login |
| S1-8 | S1-8 | Security headers and session hardening |
| S1-9 | S1-7 | Frontend session, route guards and shell |
| S1-10 | S1-9 | Role administration API |

### ✅ S1-1 Module contract and architecture tests (E46)

Tests first (`Crm.Architecture.Tests`):
- `ModuleImplementations_DoNotReference_OtherModuleImplementations`.
- `Contracts_Assemblies_DoNotReference_EfCore`.
- `Contracts_Assemblies_ContainOnlyMessagesDtosAndConstants` (query, command and event records, response DTOs, constants; no interfaces; ADR-009).
- `Modules_DoNotResolve_OtherModulesServices` (a module's service implementations and interfaces are internal; only Contracts types cross the boundary).
- `EachModule_HasOneDbContext_WithDefaultSchemaEqualToModuleSchema` (scans compiled model).
- `Module_Types_AreInternalUnlessInContracts`.
- Layering: `Controllers_DoNotReference_DbContextOrModels`, `Controllers_OnlyDependOnServiceInterfacesAndDtos`, `Services_DoNotReference_HttpContextOrMvcTypes`, `Models_AreInternalAndNotUsedInDtosOrControllerSignatures`, `Dtos_DoNotReference_Models`, `Controllers_HaveNoTryCatch` (IL or source scan), `ModuleFolders_Follow_ControllersServicesDtosModelsPersistenceHandlers`.
- `Host_ModulesList_MatchesModuleProjects`.

Implement: `IModule` (with `ControllersAssembly`, and a hook for registering mediator handlers and the outbox relay, used from S1-3), `ModuleRegistry`, host composition with `AddApplicationPart`, test helpers to load compiled models.

Done when: tests fail before any module exists, pass with the Access module and the sample module.

Evidence: [docs/evidence/s01/S1-1-module-contract.md](../evidence/s01/S1-1-module-contract.md); ADR-012. Split into S1-1a (module kernel), S1-1b (boundary rules) and S1-1c (layering rules). No shipped module exists yet, so every rule is also run against test-only fixture modules (`tests/Fixtures/Modules`: Sample obeys every rule, Rogue breaks each once). Module controllers and DTOs are internal and the platform discovers them (ADR-012). "Pass with the Access module" is confirmed in S1-6.

### ✅ S1-2 Current user and authorisation primitives (E2, E36)

Tests first:
- `CurrentUser_FromClaims_ExposesIdRolesTeamsAndBusinessUnits`.
- `FallbackPolicy_RequiresAuthenticatedUser`.
- `RequireRole_Policy_ForbidsOtherRoles`.
- Architecture: `All_Endpoints_HaveAuthorisation_OrAreInAnonymousAllowList` (allow-list: health).

Implement: `ICurrentUser`, `IUserContext` accessor, role constants (`Admin`, `Sales`, `Delivery`, `Finance`, `Auditor`, `ReadOnly`; refine in R1), policy registration helpers.

Evidence: [docs/evidence/s01/S1-2-current-user-and-authorisation.md](../evidence/s01/S1-2-current-user-and-authorisation.md). User IDs are GUIDs; teams and business units are `crm:` claims added by Access. The allow-list also holds the SPA shell and the `/api` catch-all, by ADR-011's design.

### ✅ S1-3 Mediator (E46)

Design: ADR-009. No I/O. Needs `ICurrentUser` from S1-2.

Tests first (unit, `Crm.Platform`):
- `Send_Query_InvokesTheSingleHandler_AndReturnsItsResponse`.
- `Send_WithNoHandler_Throws` and `Startup_RequestWithNoOrTwoHandlers_FailsValidation`.
- `Publish_Event_InvokesEveryHandler`.
- `Pipeline_RunsInOrder_CorrelationLoggingValidationAuthorisation`.
- `Send_RunsInCallersScope_CurrentUserIsTheSignedInUser`.
- Architecture: `EachRequest_HasExactlyOneHandler_InOwningModule`, `Services_DoNotCall_MediatorPublish` (the S0-9 EF Core rule already keeps `Crm.Platform` free of EF Core).

Implement: in `Crm.Platform` (no EF Core): `IMediator`, `IQuery<T>`, `ICommand<T>`, `IIntegrationEvent`, `IRequestHandler<,>`, `IEventHandler<T>`, pipeline behaviours, handler registration through `IModule`, startup validation of handlers, message envelope (ID, type, occurred-at, payload JSON, correlation ID, causation ID, originating user ID).

Done when: test-assembly handlers answer a query and receive an event through the mediator; pipeline order and the authorisation negative test pass; S1-4's templates can register handlers.

Evidence: [docs/evidence/s01/S1-3-mediator.md](../evidence/s01/S1-3-mediator.md); ADR-009 updated. Split into S1-3a (core), S1-3b (pipeline and host) and S1-3c (architecture rules). `Publish` is on a separate `IEventPublisher`; subscribers are `IEventSubscriber<T>`; requests name policies with `[RequiresPolicy]`; `IModule` gained `ContractsAssembly`. Modules register handlers in `AddServices` with `AddRequestHandler<T>()` and `AddEventSubscriber<T>()`.

**Added scope (2026-11-19, at the developer's direction): global exception handler.** Typed exceptions were mapped only by an MVC filter, so the same exception thrown outside a controller action became a 500. Replaced by one `IExceptionHandler` (`CrmExceptionHandler`, `AddCrmErrorHandling`) covering every request; the filter is removed; expected 4xx are not logged as faults. Exception use across the code base reviewed; no further changes needed. Evidence: [docs/evidence/s01/S1-3-global-exception-handler.md](../evidence/s01/S1-3-global-exception-handler.md).

**Added scope (2026-11-19, at the developer's direction): project structure (ADR-013).** `Crm.Platform` split into `Crm.SharedKernel` (common features, no endpoints or data stores) and `Crm.Mediator` (the mediator plus every cross-module message under `Crm.Mediator.Contracts.<Module>`); `Crm.Platform.Testing` renamed `Crm.Testing`. A module is one library that references only `Crm.SharedKernel` and `Crm.Mediator`; the host references every module. No per-module Contracts projects; `IModule.ContractsAssembly` removed; startup handler validation moved to `AddMediator(registry)`. Named `SharedKernel` because CA1716 rejects `Shared` (a VB keyword) in namespaces. Evidence: [docs/evidence/s01/S1-3-project-structure.md](../evidence/s01/S1-3-project-structure.md).

### ✅ S1-4 Module scaffolder (E46)

Tests first: `scripts/checks/new-module.sh` runs `make module-new name=Zzz` in a temp copy, then `dotnet build` and `make test-arch` succeed; the generated module is one library `src/Modules/Crm.Zzz` (referencing only `Crm.SharedKernel` and `Crm.Mediator`) with a test project, DbContext, initial migration, endpoints stub, `Skills/` folder, a messages folder `src/Crm.Mediator/Contracts/Zzz/` and a web feature folder (ADR-013).

Implement: `scripts/new-module.sh` with templates (Controllers, Services, Dtos, Models, Persistence, Mapping, Validation, Handlers folders each with one example class and tests; handler registration from S1-3; S1-5 adds the outbox, inbox and relay to Persistence) under `scripts/templates/module/`; adds the module to the solution, the host's project references and module list, and the Migrator.

Done when: the scaffolder is used to create Access in S1-6 (dog-food).

Evidence: [docs/evidence/s01/S1-4-module-scaffolder.md](../evidence/s01/S1-4-module-scaffolder.md); ADR-014. Split into S1-4a (scaffolder and generated module) and S1-4b (Migrator, `make migrate`, `make db-reset`), because ticking S1-4 requires its `TODO(S1-4)` make stubs to be gone. Generated test project at `tests/Modules/<Module>/Crm.<Module>.Tests` (docs/architecture.md §1). The Migrator keeps its own module list, kept in step by architecture tests; it migrates the DbContexts each module registers in `AddServices`. `make check-module-new` (in `make verify`) scaffolds Zzz in a temporary copy and proves the build, architecture rules, formatting, the generated tests and the migrations. Each module has one example (`Item`) to replace. "Used to create Access" is confirmed in S1-6.

### ✅ S1-5 Module outbox, inbox and relay (E46)

Design: ADR-009. Each module owns this code, generated from the scaffolder templates (S1-4). Needs two scaffolded modules with migrations.

Tests first (persistence, real SQL; written once as a conformance suite in `Crm.Testing` and run by each module's test project against its own `DbContext`):
- `Outbox_Message_IsWrittenInSameTransactionAsEntityChange` (roll back → no message).
- `Relay_PublishesPendingMessages_ThroughMediator_AndMarksProcessed`.
- `Relay_Retries_FailedHandler_WithBackoff_ThenDeadLetters`.
- `Handler_ReceivingSameMessageTwice_RunsOnce` (inbox in the subscriber's schema).
- `TwoRelays_ForSameModule_OnlyOneProcesses` (`sp_getapplock`, per-module resource; a PostgreSQL advisory lock since ADR-020).
- `Relay_ResumesAfterRestart_WithoutLosingMessages`.
- `scripts/checks/module-outbox-drift.sh` (in `make verify`) fails on a planted change to one module's outbox code.

Implement: in `scripts/templates/module/Persistence/`: outbox and inbox entities and configuration, `SaveChanges` hook, `IOutbox` (module-internal), inbox guard, hosted relay publishing through `IMediator`. The conformance suite in `Crm.Testing`. Regenerate the sample modules from the template.

Done when: two sample modules exchange a query and an event through the mediator in an API-level test, with neither referencing the other (ADR-013).

Evidence: [docs/evidence/s01/S1-5-module-outbox.md](../evidence/s01/S1-5-module-outbox.md); ADR-015. Split into S1-5a (outbox and relay), S1-5b (inbox) and S1-5c (drift check and module exchange). The conformance suite is in `Crm.Testing` without EF Core: each module's test project supplies a harness. The two sample modules (Zzz, Yyy) exist only in `make check-module-new`'s temporary copy, with the fixture in `scripts/checks/module-exchange`, because committed sample messages would sit in the production `Crm.Mediator`. Code lives in each module's `Persistence/Messaging`; tables are `OutboxMessages` and `InboxMessages`. Module API tests use a database with every module migrated. Open: retention of processed rows, and a system identity for subscribers that need to send queries.

### ✅ S1-6a Keycloak identity provider in the devcontainer (E47)

*As a developer I sign in through a real standards-based IdP locally, with no cloud tenant.*

Tests first (`scripts/checks/keycloak-config.sh` in `make lint`; `make doctor` for the running service):
- The compose file defines a `keycloak` service pinned to an exact version (query the registry; Keycloak 26.8 was current in December 2026), with **no published ports** (same rule as `db`) and a health check.
- `.devcontainer/keycloak/crm-realm.json` is valid JSON and is imported at start (`--import-realm`); it contains the `crm` realm, an OIDC client `crm-web` (confidential, authorization code + PKCE only, exact redirect URIs, no implicit or password grants), realm roles matching `Crm.SharedKernel.Security.Roles`, and one synthetic user per persona (`admin`, `sales`, `delivery`, `finance`, `auditor`, `readonly`).
- `make doctor` fails if `/realms/crm/.well-known/openid-configuration` is not reachable from the app container.
- The realm export contains no real names, emails or secrets other than the published development-only client secret and persona passwords (scan in the check).

Implement: the `keycloak` service (`start-dev`, H2 or a `keycloak` database on the `db` service), realm-as-code import, VS Code port forwarding for 8080 (localhost only), `make keycloak-export` to save realm changes back to the file. **Verify, do not assume:** the issuer URL must be the same for the browser (`http://localhost:8080`) and for the host's back-channel calls from the app container; set the Keycloak hostname options so the front-channel URL is `localhost` and the back channel resolves `keycloak`, and record the working settings in `docs/environment.md`.

Done when: `make doctor` green; the discovery document is reachable; personas can sign in to the Keycloak account console.

Evidence: [docs/evidence/s01/S1-6a-keycloak.md](../evidence/s01/S1-6a-keycloak.md). The realm needs no database: `start-dev` keeps it in its dev file store and re-imports `crm-realm.json` at start.

### ✅ S1-6b Access module with ASP.NET Core Identity, external OIDC login only (E2, E47)

Tests first:
- `FirstExternalSignIn_CreatesUser_WithIssuerAndSubjectAndNoPasswordHash` (the external key is the pair issuer + `sub`, never the email).
- `SecondSignIn_UpdatesDisplayNameAndEmail_DoesNotDuplicate`.
- `SameSubject_FromDifferentIssuer_IsADifferentLogin` (no account takeover across IdPs).
- `DisabledUser_IsRejected_OnSignIn`.
- `RolesClaim_IsMappedByTheIssuersClaimMapper` (Keycloak `realm_access.roles` and Entra `roles` both map to CRM roles through `IExternalClaimsMapper` implementations selected by issuer; unknown roles are dropped and logged).
- `UnknownIssuer_IsRejected` and `IdTokenWithWrongAudienceOrNonce_IsRejected`.
- `PasswordEndpoints_DoNotExist` (call `/Account/Login`, `/register`, `/forgotPassword`, `/manage`, Identity API routes → 404).
- `IdentityOptions_AllowNoPasswordSignIn` and `Schema_HasNoUsableCredentialColumns` (PasswordHash always null across the table after any test run).
- `IdentityProviderOptions_AreValidatedAtStartup` (missing authority, HTTP authority outside Development, missing client secret reference → startup fails).
- One integration test signs in against the running Keycloak (category `Integration`, skipped with a clear message when Keycloak is not reachable, never silently).
- Migrations: `AccessMigrations_ApplyToEmptyDatabase` and `NoPendingModelChanges`.

Implement: `User` model and `AccessDbContext : IdentityDbContext` in schema `access`; `UsersController`, `IUserService`, DTOs and mappers; `SignInManager` external login only; the framework's generic OpenID Connect handler (`Microsoft.AspNetCore.Authentication.OpenIdConnect`), **not** a vendor SDK, registered per entry in `Auth:IdentityProviders` (name, protocol `Oidc`, authority, client ID, secret reference, claim mapper); `IExternalClaimsMapper` with Keycloak and Entra implementations (composition by DI, keyed by provider name); cookie session; `/api/v1/access/me`; user disable and enable by admin (stub UI later). Allowed issuers are an explicit list; for Entra, the tenant check moves into the Entra mapper (S3).

Done when: tests green; ADR-004 updated (Identity features intentionally unused; IdP-agnostic external login; external key = issuer + subject).

Evidence: [docs/evidence/s01/S1-6b-access-oidc.md](../evidence/s01/S1-6b-access-oidc.md); ADR-004 "As built". User disable and enable by an admin, and the security-stamp check that ends a disabled user's live session, are already in S1-10, so they are built there. RP-initiated logout at the IdP comes with the frontend session (S1-9).

Split (~400-line guideline): **S1-6b-1** Access module, users keyed by issuer + subject, claims mappers, no passwords (`ExternalSignInService` and its tests, the migration, `AccessUserCreated`); **S1-6b-2** the OIDC handler per configured provider, startup validation, cookie session, `/api/v1/access/me`, password endpoints absent, the Keycloak integration test and Keycloak in CI.

### ✅ S1-7 Dev login (E2)

Tests first:
- `DevLogin_InDevelopmentWithFlag_SignsInSelectedPersona`.
- `DevLogin_InAnyOtherEnvironment_FailsStartupValidation` (Production, Staging, Test-Prod).
- `DevLogin_Endpoint_NotMapped_WhenDisabled`.

Implement: personas (Admin, Sales, Delivery, Finance, Auditor, ReadOnly) seeded in dev, with the same names and roles as the Keycloak realm. API tests keep `FakeAuthHandler`; dev login is the fast offline loop; Playwright journeys sign in through Keycloak (S1-9) so the real OIDC flow is under regression test.

Evidence: [docs/evidence/s01/S1-7-dev-login.md](../evidence/s01/S1-7-dev-login.md); ADR-004 "Dev login". Personas are created on their first dev sign-in rather than by a seed step, through the same user store as OIDC sign-ins.

### ✅ S1-8 Security headers and session hardening (E36)

Tests first (API):
- `Responses_IncludeSecurityHeaders` (CSP with nonce or hashes, HSTS, X-Content-Type-Options, Referrer-Policy, frame-ancestors none, Permissions-Policy).
- `Cookies_AreSecureHttpOnlySameSiteStrict`.
- `StateChangingRequest_WithoutAntiforgeryToken_Returns400or403`.
- `Cors_IsDisabled_ForUnknownOrigins`.

Implement: middleware and Vite-compatible CSP for dev.

Evidence: [docs/evidence/s01/S1-8-security-headers.md](../evidence/s01/S1-8-security-headers.md). S1-9's API client must send `X-XSRF-TOKEN` from the `__Host-XSRF-TOKEN` cookie on POST, PUT, PATCH and DELETE.

### ✅ S1-9 Frontend session, route guards and shell (E2, E46)

Tests first (Vitest):
- `SessionStore_LoadsMe_AndExposesRoles`.
- `RouterGuard_RedirectsUnauthenticated_ToSignIn`.
- `Nav_HidesItems_WhenRoleMissing`.
- `Antiforgery_Header_IsSentOnMutations`.
- Playwright (through Keycloak, real OIDC redirect): sign in as `admin`, see the shell; as `readonly`, admin menu absent; sign-out ends the Keycloak session too (RP-initiated logout).

Implement: session Pinia store, guards, app shell with user menu, sign-out, session-expiry handling (idle 15 minutes with warning; confirm limit with business owner).

Split (~400-line guideline): **S1-9a** sign-in page (`GET /api/v1/access/sign-in-options`: allow-listed providers, and personas when dev login is on), the antiforgery header on mutations, the session store, route guards by session and role, role-aware navigation, the user menu and sign-out; **S1-9b** session expiry (server idle timeout renewed on each request, SPA warning before it, any 401 returns to sign-in); **S1-9c** RP-initiated logout at the IdP and the Playwright journeys through Keycloak.

- ✅ S1-9a. Evidence: [docs/evidence/s01/S1-9a-frontend-session.md](../evidence/s01/S1-9a-frontend-session.md).
- ✅ S1-9b. Evidence: [docs/evidence/s01/S1-9b-session-expiry.md](../evidence/s01/S1-9b-session-expiry.md). The business owner confirmed the 15-minute limit on 2026-12-03.
- ✅ S1-9c. Evidence: [docs/evidence/s01/S1-9c-idp-sign-out-and-journeys.md](../evidence/s01/S1-9c-idp-sign-out-and-journeys.md).

### ✅ S1-10 Role administration API (E2)

Tests first: admin can list users and disable a user; non-admin cannot; every change emits an integration event `UserDisabled` (consumed by Audit in S2); optimistic concurrency conflict returns 409; a disabled user's existing cookie session is rejected on the next request (security stamp check). Roles that come from the IdP are shown read-only; SCIM (S2B) becomes the normal way users are created and disabled.

Evidence: [docs/evidence/s01/S1-10-user-administration.md](../evidence/s01/S1-10-user-administration.md). Roles are not stored: they come from the IdP with each sign-in, so the user list shows none (SCIM groups in S2B). The SPA's Users page stays a placeholder until the user screens; this story is the API.

### ✅ S1-11 Retrofit telemetry scaffolding and the lock adapter (E48, E50)

Added in revision 2 (December 2026), after S1-4 and S1-5 were done. Do it with S2-4 and S2-9 if S1 is already closed.

Tests first:
- `GeneratedModule_RegistersEveryServiceByInterface_AndResolvesFromAFreshContainer` (`ValidateOnBuild`, `ValidateScopes`).
- `GeneratedModule_HasActivitySourceAndMeter_NamedCrmDotModule` and `GeneratedModule_LogEvents_UseLoggerMessage_WithEventIdsInTheModuleRange` (ADR-018).
- `TwoRelays_ForSameModule_OnlyOneProcesses` still green after the relay takes the lock through `IDistributedLock` (PostgreSQL adapter uses `pg_try_advisory_lock`, ADR-016, ADR-020).
- The relay emits a span per message linked to the originating trace, and an `outbox.lag` gauge.

Implement: a `Telemetry/` folder in the module template (`ActivitySource`, `Meter`, `[LoggerMessage]` partial); `IDistributedLock` in `Crm.SharedKernel` with the PostgreSQL implementation registered by the host; regenerate scaffolded modules and keep the outbox drift check green.

## Compliance evidence

`docs/evidence/s01/`: architecture test output, password-endpoint negative test results, security header scan (`curl -I` output), role matrix draft.
Matrix rows: NIST 3.1.1, 3.1.2, 3.1.5 (least privilege), 3.5.1–3.5.3 (identification and authentication through a federated IdP; MFA enforced by the IdP), 3.13.15 (session authenticity), E8 MFA and restrict admin privileges (application part).

## Definition of done

Stories ticked; `make verify` green; module scaffolder used for Access; architecture tests active in CI; no passwords possible; sign-in works against Keycloak; retrospective appended.

## Claude kickoff prompt

```
Read CLAUDE.md, docs/architecture.md and docs/sprints/s01-kernel-and-access.md.
Check entry criteria (is S0 merged and make verify green?). Follow the agreed story order in the Stories section (S1-1, S1-2, S1-3, S1-4, S1-5, S1-6a, S1-6b, S1-7, S1-8, S1-9, S1-10, S1-11).
Start with S1-1: restate it, list the first three tests, write the first failing test, run it, then proceed with TDD.
```

## Retrospective

2026-12-03. Every story is merged (S1-11 in three PRs: the lock, the telemetry conventions, the relay span and lag gauge). Definition of done: stories ticked; `make verify` green in CI on each PR; Access was scaffolded with `make module-new` and stays in step with the template (outbox drift check); architecture tests run in CI; no password endpoint exists (negative tests); sign-in through Keycloak passes in CI, including the Playwright journeys.

**Went well**
- Proving each architecture rule on the Sample and Rogue fixtures kept the rules honest: every new rule had to flag Rogue exactly once.
- The shared outbox conformance suite made the lock retrofit and the relay telemetry safe to change once, in the template, for every module.
- Splitting large stories (S1-6, S1-9, S1-11) kept PRs reviewable and CI fast to diagnose.

**Changed during the sprint**
- PostgreSQL replaced SQL Server everywhere (ADR-016, ADR-020); the lock moved behind `IDistributedLock`.
- Identity moved to open standards with Keycloak locally and Entra ID in production; the idle session limit was set to 15 minutes.

**Carry forward**
- `make verify` locally needs `dotnet tool restore` before `check-module-new`; CI does it. Consider making `make verify` restore tools itself.
- The relay span and lag gauge are emitted but not exported until OpenTelemetry is wired in the host (S2-4).
- Dependabot PRs superseded by the dependency catch-up (#7, #8, #12, #13) still need closing.
