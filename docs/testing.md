# Testing

How tests are organised and run. Rules (TDD, no database mocks, one behaviour per test) are in `CLAUDE.md`; the test pyramid is in `docs/architecture.md` §9.

## Running

| Command | Runs | Needs |
| --- | --- | --- |
| `make test-unit` | everything not tagged `Integration` or `Architecture` | nothing |
| `make test-int` | `Category=Integration` | SQL Server, and a frontend build for the SPA hosting tests (`make build`) |
| `make test-arch` | `Category=Architecture` | nothing |
| `make test-web` | Vitest | nothing |
| `make test` | all of the above | |
| `make coverage` | backend tests with coverage, report in `artifacts/coverage/report` | as `make test-int` |

Tests run on Microsoft.Testing.Platform (ADR-003). Filter by trait with `dotnet test --solution Crm.slnx --filter-trait "Category=Integration"`. VS Code Test Explorer (C# Dev Kit, Vitest Explorer) runs and debugs them too.

Tag a test class with a category from `Crm.Testing.TestCategories`: `Integration`, `Architecture` or `AiSmoke`.

## SQL Server: `SqlFixture`

`Crm.Testing.SqlFixture` gives each test class its own database:

```csharp
[Trait("Category", TestCategories.Integration)]
public sealed class OrganisationServiceTests(SqlFixture sql) : IClassFixture<SqlFixture>
{
    [Fact]
    public async Task Create_ValidOrganisation_IsStored()
    {
        await sql.ResetAsync();            // empty every table (Respawn), keep the schema
        // ... use sql.ConnectionString
    }
}
```

- It creates `crm_test_<guid>` on initialise and drops it on dispose. Use **one fixture per test class** (`IClassFixture<SqlFixture>`). Classes then run in parallel without colliding. Respawn would wipe a database shared between parallel classes, so the fixture is per class rather than per assembly.
- `ResetAsync()` deletes all rows (Respawn), ignores `__EFMigrationsHistory`, and picks up tables created after the fixture started.
- Module tests wrap it: the scaffolded `tests/Modules/<Module>/Crm.<Module>.Tests/<Module>Database.cs` creates the database and applies that module's migrations (`MigrateAsync`) once per test class. Each module also has `Model_HasNoPendingChanges_AgainstTheMigrations` (unit) and `Migrations_ApplyToEmptyDatabase_InTheModuleSchemaOnly` (integration). `Crm.Migrator.Tests` covers applying every module's migrations and the Development-only reset.
- Module API tests (controllers, the hosted relay) use `<Module>HostDatabase` instead: every module's migrations applied by `Crm.Migrator`, because the real host composes every module.
- Outbox, inbox and relay: every module test project runs `Crm.Testing.Outbox.OutboxConformanceTests` through its `<Module>OutboxConformanceTests` and `<Module>OutboxHarness` (ADR-015). Change the suite in `Crm.Testing`, not in a module.
- The connection comes from the environment, never from code:

| Variable | Devcontainer | CI (S0-10) |
| --- | --- | --- |
| `CRM_SQL_SERVER` | `db` (`devcontainer.json`) | the service container |
| `CRM_SQL_USER` | `sa` (`docker-compose.yml`) | `sa` |
| `CRM_SQL_PASSWORD` | the development-only password, defined once in `docker-compose.yml` | a CI secret or generated value |

  If `CRM_SQL_PASSWORD` is missing (for example, a container created before S0-9), the fixture fails with `CRM_SQL_PASSWORD is not set`. Rebuild the devcontainer.

### Troubleshooting: "Could not obtain exclusive lock on database 'model'"

`CREATE DATABASE` copies `model`, so it waits for any session that is using `model`. The usual culprit is the VS Code **MSSQL extension's Object Explorer** after browsing the system databases (`program_name = sqltools-ObjectExplorer`). Disconnect it, or run **Developer: Reload Window**. To see who holds it:

```sql
SELECT session_id, program_name FROM sys.dm_exec_sessions WHERE database_id = DB_ID('model');
```

## API tests: `TestWebAppFactory` and fake auth

- `TestWebAppFactory<Program>` is the real host. A plain `CreateClient()` keeps the host's deny-by-default authentication, so use it for negative (anonymous) tests.
- `CreateClientFor(user, environment = "Development")` signs every request in as `user` through `FakeAuthHandler` (claims: name identifier as a GUID, name, email, roles, and the CRM's `crm:team` and `crm:business_unit` claims).
- `TestUserBuilder` makes synthetic users with Bogus: `new TestUserBuilder().WithRoles(Roles.Sales).WithTeams(teamId).WithBusinessUnits(unitId).Build()`. Never use real people or classified or CUI data (CLAUDE.md).
- Test-only endpoints are controllers in the test assembly, added with `AddApplicationPart` (see `tests/Crm.Host.Tests/TestOnlyController.cs`).
- Code reads the user through `ICurrentUser` (S1-2), never claims or `HttpContext`. Fake auth stays the way tests sign in.
- Every permission rule needs a negative test: sign in as a user without the role and assert 403 (see `ApiAuthorisationTests`).

## Architecture tests

`tests/Crm.Architecture.Tests` scans every production `Crm.*` assembly it references (module libraries arrive through its `Crm.Host` reference): solution layout, build gates, central package management, layering (controllers, services, models, DTOs), EF Core only in modules and the Migrator, and no `Migrate` calls in the host.

Module rules (S1-1, ADR-013) run on two sets: the shipped modules (`Crm.Host` `HostModules.All`, messages in `Crm.Mediator.Contracts`, projects in `src/Modules`), which must be clean, and two test-only fixture modules in `tests/Fixtures/Modules` (messages in the stand-in `tests/Fixtures/Fixture.Contracts`). **Sample** obeys every rule; **Rogue** breaks each rule once. Each rule has a `_FlagsRogueOnly` test asserting it reports exactly Rogue's violation, so every rule is proven to fail as well as pass. When you add a module rule, add its violation to Rogue (see `tests/Fixtures/README.md`). The rules live in `ModuleRules` (module project references, message content, visibility, DbContext and schema, handler ownership) and `LayeringRules` (controllers, services, models, DTOs, try/catch, folders). `DbContextModels.Load` builds a module's EF model without a database. `tests/Crm.Host.Tests/EndpointPolicyTests` checks the anonymous allow-list (ADR-011) against the live endpoint table.

## Test strategy and regression

The suite is the regression safety net. Each behaviour is pinned once, at the lowest layer that can prove it, and the right subset runs at every stage.

| Layer (category) | Proves | Typical share | Runs |
| --- | --- | --- | --- |
| Unit (no category) | Model invariants, mappers, validators, services with fakes for external boundaries, claims mappers, SCIM filter parser | ~70% | Pre-commit, PR, main, release |
| Architecture (`Architecture`) | Module boundaries, layering, DI composition, banned APIs, logging rules, endpoint policies | small, fixed set | Pre-commit (via `make lint`), PR |
| Integration (`Integration`) | Persistence, migrations, query filters, outbox, HTTP behaviour through `WebApplicationFactory`, sign-in against Keycloak, SCIM conformance | ~25% | PR, main, release |
| Contract snapshots (inside Unit and Integration) | OpenAPI document, generated client, SCIM schemas, integration event payloads, log event schemas | one per contract | PR |
| Frontend (`make test-web`) | Components, stores, guards, axe checks | per screen | Pre-commit, PR |
| End to end (Playwright) | The few journeys that cross SPA, host and IdP: sign-in via Keycloak (OIDC and SAML), one CRUD journey per release | under 20 journeys | PR (smoke set), nightly (all) |
| Security (`Security`) | Negative protocol tests (SAML wrapping, replay, wrong audience), SSRF, scrubber; ZAP baseline in CI | grows with findings | PR, nightly |
| Performance (`Performance`) | p95 thresholds at 100k records | per journey | Nightly, release |
| Reference (`ScimReference`, `AiSmoke`) | Our SCIM suite against Keycloak; AI providers with real keys | small | Nightly, manual |

Rules that keep it a regression suite:
- **Bugs**: reproduce with a failing test first; keep it forever, tagged with the issue number (`[Trait("Issue", "123")]`).
- **Pen-test and DAST findings**: each high or medium gets a test or a check before the fix (S8-3, S30-1).
- **Contracts**: snapshot changes are reviewed as API changes. Do not bulk-accept.
- **Determinism**: inject `TimeProvider` and ID generators; no sleeps (poll with a timeout helper); each test class owns its database.
- **Flakiness**: a flaky test is a defect fixed in the same sprint. No retries, no skips, no quarantine.
- **Mutation testing**: run Stryker.NET on `Crm.Mediator`, `Crm.SharedKernel` and the Access module once per release; surviving mutants in security code become tests.
- **Coverage**: reported on every PR (`make coverage`); a drop on changed lines is raised in review, not gated by a number.

## Observability tests

`Crm.Testing` provides in-memory OpenTelemetry exporters (`TelemetryCapture`) and a log capture. Use them to assert spans, metrics and log events by catalogue name and attributes, never by message text. Every new log event gets a schema snapshot (S2-4).

## Identity tests

- API tests sign in with `FakeAuthHandler` (fast, no IdP).
- Claims-mapper unit tests use captured token fixtures for Keycloak and Entra (synthetic values only; the repository is public).
- A small `Integration` set signs in against the devcontainer Keycloak; Playwright journeys use the real redirect flow.
- SCIM: the conformance suite in `Crm.Testing.Scim` runs against the CRM in CI and against Keycloak's SCIM API nightly (`ScimReference`).

## Frontend

Vitest, Testing Library and MSW in `src/web` (`make test-web`). Every new screen gets an axe check (`src/web/src/test/axe.ts`). Unmocked requests fail the test (`onUnhandledFrame: 'error'`).
