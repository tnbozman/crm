# Sprint 2 — Audit, API baseline, observability and AI seam

**Release**: R0. **Epics**: E3 (audit and logging), E37 (monitoring, detection), E46 (API and AI foundations), E48 (observability), E50 (standards-based data access). If the sprint runs long, the AI seam (S2-7) and HubSpot spike (S2-8) move first.

## Goal

Every data change in any module is recorded in a tamper-resistant audit log written by a separate database identity. APIs follow one convention (versioning, problem details, validation, concurrency). Every request, mediator call, outbox message and SQL command is traced with OpenTelemetry; every log line is a catalogued event with a stable ID, name and fields, tested like an API contract; the devcontainer shows traces, metrics and logs in a local dashboard. The AI provider seam works against a fake and, with keys, against Claude and OpenAI.

## Demo

1. Change a user's status; see the audit entry (who, what, before/after, correlation ID) in the Audit API as an Auditor.
2. Show that the runtime SQL identity cannot update or delete from `audit` tables (test output).
3. In the local Aspire dashboard, open one request's trace: HTTP span → mediator span → SQL spans → outbox relay span → audit handler span, with the logs attached to the same trace ID that is in the audit entry.
4. `make ai-smoke` returns a one-line reply from each configured provider (skipped without keys).

## Entry criteria

- S1 merged. Module scaffolder and outbox working.

## Stories

### S2-1 Audit module (E3)

Tests first (persistence, real PostgreSQL):
- `Audit_Append_StoresEntryWithActorTimeCorrelationAndModule`.
- `AuditTable_RejectsUpdateAndDelete_ForRuntimeLogin` (create a restricted PostgreSQL role in the fixture mirroring production grants).
- `AuditEntries_CannotBeReadByNonAuditorRole` (API).
- `Audit_IsIdempotent_ForDuplicateEvents` (inbox).
- Migrations tests as standard.

Implement: `Crm.Audit` (scaffolded) with `audit.audit_entries` (ID, occurred-at, actor ID, actor name snapshot, module, entity type, entity ID, action, changes JSON, correlation ID (= W3C trace ID), source IP, result), insert-only grants documented in `infra/db/permissions.sql`, hash chaining column (`prev_hash`, `hash`) so tampering is detectable, an `AuditEntryRecorded` event and `GetAuditEntries` query in `Crm.Mediator.Contracts.Audit` (messages only, ADR-009), query API for Auditor role with paging and filters.

### S2-2 Automatic change auditing for modules (E3)

Tests first:
- `SaveChanges_InAnyModuleContext_EmitsAuditEvent_WithBeforeAndAfter` (use a test entity in the sample module).
- `SensitiveFields_AreMaskedInAuditPayload` (attribute `[AuditMask]`).
- `ReadOfProtectedRecord_EmitsAccessAudit` (opt-in attribute for later probity and finance records).
- `AuditFailure_DoesNotFailTheBusinessTransaction_ButRaisesAlert` or the opposite; choose, write the ADR, test the choice (default: audit via outbox in the same transaction so both succeed or both fail).

Implement: an audit `SaveChanges` hook in each module (from the scaffolder template, not the platform kernel; ADR-009) writing an audit integration event to the module's own outbox; Audit module consumes it through the mediator.

### S2-3 Authentication and administrative event audit (E3, E36)

Tests first: sign-in success, sign-in failure, sign-out, user disabled, role change each produce an audit entry with the correct action name.

### S2-4 OpenTelemetry, structured logging and the log event catalogue (E3, E37, E48)

Design: ADR-018. Audit entries are business records (Audit module); logs and traces are operational telemetry. They share the trace ID but never replace each other.

Tests first (in-memory OpenTelemetry exporters and the `Crm.Testing` log capture):
- `EveryRequest_StartsOrContinuesAW3CTrace_AndReturnsTraceparentAndCorrelationIdHeaders` (correlation ID = trace ID; incoming `traceparent` honoured only from trusted proxies).
- `MediatorSend_CreatesChildSpan_WithRequestTypeAndOutcome` and `OutboxRelay_Span_LinksToOriginatingTrace`.
- `SqlCommands_AreTraced_WithoutParameterValues` (statement text only in Development).
- `EveryLogEvent_IsDeclaredWithLoggerMessage` (architecture test: no `LogInformation("...")` calls with string templates outside `[LoggerMessage]` partials; no string interpolation in log calls; BannedApiAnalyzers enforces it at build time).
- `EventIds_AreUniqueAndInsideTheModulesRange` and `EventCatalogue_MatchesCode` (the generated `docs/observability/event-catalogue.md` is up to date; CI fails on drift, like the API client).
- `LogEvent_SchemaSnapshot` (approval test per event: name, ID, level, required attributes, types). Removing or renaming an attribute is a breaking change that needs a version bump in the catalogue.
- `LogOutput_DoesNotContain_TokensCookiesSecretsOrPersonalData` (scrubber test with seeded secrets, emails and a JWT; personal data appears only as IDs).
- `SecurityEvents_CarryCategorySecurity` (sign-in success and failure, authorisation denied, role change, SCIM deprovision) so S3-6 alerts can key on them.
- `Telemetry_IsOff_WhenNoExporterConfigured_AndStartupDoesNotFail`.

Implement:
- OpenTelemetry SDK in the host (`OpenTelemetry.Extensions.Hosting`; ASP.NET Core, HttpClient, SQL client and EF Core instrumentation; runtime metrics) exporting OTLP; Azure Monitor exporter behind config for S3 (verify the current Azure Monitor OpenTelemetry package). Built-in `ILogger` with the OpenTelemetry logging provider; no Serilog unless an ADR shows a need.
- Per module: `ActivitySource` and `Meter` named `Crm.<Module>` (from the S1-4 template); platform meters for HTTP, mediator duration, outbox lag and dead letters, sign-ins by result.
- Event naming: `crm.<module>.<event>` in snake case, OpenTelemetry semantic conventions for standard attributes (`http.*`, `db.*`, `user.id`, `enduser.*` avoided for personal data), CRM attributes under `crm.*`. Ranges: Host 0–999, then 1,000 per module in creation order, recorded in the catalogue.
- `make event-catalogue` generates the catalogue from the `[LoggerMessage]` declarations; `make verify` checks drift.
- Devcontainer: an `otel` service running the standalone Aspire dashboard (OTLP gRPC on 18889 and HTTP on 18890, UI on 18888 forwarded to localhost only; verify ports and the current image tag); `OTEL_EXPORTER_OTLP_ENDPOINT` set for the app container.
- Retention and sampling settings documented for S3 (100% of errors and security events, head sampling for the rest).

### S2-9 Data access portability (E50, ADR-016)

*As the CTO I want data access to rest on standards, so that the database engine is a decision we can revisit.*

Tests first (architecture):
- `Modules_UseOnlyEfCore_ForDataAccess` (no `System.Data.Odbc`, `Dapper` or raw `NpgsqlConnection`/`DbConnection` in module code; ADO.NET only in `Crm.Migrator` and provider adapters).
- `ProviderSpecificSql_IsConfinedToAdapters` (advisory locks, `jsonb` operators, the `xmin` concurrency helper and full-text calls appear only in `*.Postgres` adapter classes behind interfaces).
- `RawSql_IsParameterised` (only `FromSql`/`SqlQuery` with interpolated parameters; `FromSqlRaw` banned).

Implement: ADR-016 (EF Core is the data access standard; PostgreSQL provider (Npgsql) for dev, CI and Azure Database for PostgreSQL flexible server, ADR-020; ODBC is not used inside the application because EF Core has no ODBC provider; external tools reach the database through standard ODBC/JDBC drivers only via read-only reporting views, S23-6; a second provider is added only with a conformance job). Move the S1-5 lock and concurrency helpers behind adapters if not already done.

### S2-5 API conventions (E46)

Tests first:
- `Validation_Failure_ReturnsProblemDetails400_WithFieldErrors`.
- `ConcurrentUpdate_WithStaleETag_Returns412or409`.
- `List_Endpoint_PagesWithCursor_AndCapsPageSize`.
- `Unhandled_Exception_ReturnsProblemDetails500_WithoutStackTrace`.
- `Rate_Limit_Returns429` (per-user limiter).
- OpenAPI snapshot test: contract changes show up in review.

Implement: add `ConflictException` (409) to the global exception handler from S1 (`CrmExceptionHandler`; `NotFoundException`, `ForbiddenException` and `RequestValidationException` are already mapped), validation filter, paging contract (`PagedResult<T>` DTO), ETag handling, rate limiter, OpenAPI polish, regenerate TS client. Apply route and policy conventions through an `IApplicationModelConvention` registered by `AddModules` (composition, not a shared controller base class), with an architecture test that every module controller is covered by the convention.

### S2-6 Health, readiness and alerts hook (E37)

Tests first: `/api/v1/health` anonymous returns minimal status; `/api/v1/health/ready` requires an authenticated admin or a platform probe identity and reports database and outbox lag; outbox lag above threshold turns readiness degraded.

### S2-7 AI provider seam spike (E46, ADR-008)

Tests first:
- `AiOptions_Provider_IsValidatedAtStartup` (unknown provider, missing endpoint, external provider in Production without approval flag → startup fails).
- `ChatClientFactory_ReturnsAzureOpenAi_ByDefaultInProduction`.
- `FakeChatClient_ReturnsScriptedReplies_ForAgentTests` (used by all later AI tests).
- `AiSmoke_Claude_ReturnsText` and `AiSmoke_OpenAi_ReturnsText` (category `AiSmoke`; skipped when the API key env var is absent).
- `NoApiKeys_InRepoOrConfigFiles` (scan).

Implement: AI abstractions in `Crm.SharedKernel` (no provider packages) and provider registrations in the host: `IChatClient` for Azure OpenAI, OpenAI and Anthropic, chosen by DI from `Ai:Provider` and wrapped with the `Microsoft.Extensions.AI` OpenTelemetry middleware (GenAI semantic conventions; prompt and completion content off by default); one spike endpoint available in Development only; `make ai-smoke`; document the packages actually installed and their versions in ADR-008.

### S2-8 HubSpot API reference spike (E46) — optional

Time-box one day. Produce `docs/hubspot-mapping.md`: the fields and association model you want to be import-compatible with (objects, standard properties, association labels, pipeline and stage concepts), based on the current API reference. No code.

## Compliance evidence

`docs/evidence/s02/`: audit immutability test output, a trace export showing one request end to end, the event catalogue, the permissions script, ADR on audit failure behaviour, ADR-016 and ADR-018.
Matrix rows: NIST 3.3.1–3.3.9 (audit and accountability), 3.1.7, E8 restrict admin privileges (separation of audit writer), centralised logging prerequisites.

## Definition of done

Stories ticked (S2-8 optional); `make verify` green; audit trail and trace visible in the demo; event catalogue committed; retrospective appended.

## Claude kickoff prompt

```
Read CLAUDE.md, docs/architecture.md and docs/sprints/s02-audit-and-api-baseline.md.
Verify S1 is complete. Plan the order (S2-4 first so every later story emits catalogued events, then S2-9, S2-1, S2-2, S2-3, S2-5, S2-6, S2-7, S2-8).
For S2-1, write the database-permission test first: it must fail because the restricted role does not exist yet.
```

## Retrospective

_(append notes here)_
