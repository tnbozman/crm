# S1-11 evidence: telemetry scaffolding and the lock adapter

Date: 2026-12-03 (UTC). Split to keep each change small: S1-11a (the lock, branch `claude/s1-11-telemetry-and-lock`), S1-11b (telemetry conventions and container checks, branch `claude/s1-11b-module-telemetry`), S1-11c (relay span and outbox lag gauge). Design: ADR-016, ADR-018, ADR-020.

## S1-11a: the relay lock behind `IDistributedLock`

- `IDistributedLock` (`Crm.SharedKernel.Locking`): `TryAcquireAsync(resource)` returns a handle, or null at once when another holder has the lock.
- `PostgresDistributedLock` (host): `pg_try_advisory_lock(hashtextextended(resource, 0))` on its own connection, unlocked and closed when the handle is disposed. The host registers it in `AddCrmPersistence`.
- The template relay and the Access relay take the per-module lock through the interface. One relay per module runs at a time across every host instance.

## S1-11b: telemetry conventions and container checks

- **Template `Telemetry/` folder.** `<Module>Telemetry` holds `Name` (`Crm.<Module>`, the ActivitySource and Meter name), the `ActivitySource`, and `FirstEventId`. `make module-new` allocates the next free block of 1000 log event IDs from 4000 (Access 2000 and Audit 3000 keep their catalogued blocks).
- **Relay log events are catalogued.** `<Module>OutboxLog` declares the relay's events with `[LoggerMessage]` at `FirstEventId + 900` to `+ 902`, named `crm.<module>.outbox_*`. They carry message IDs and types only. The outbox drift check now covers this file too.
- **Architecture rules** (`TelemetryConventionTests`, proven on the Sample and Rogue fixtures): every module has the telemetry class, an ActivitySource named after the library, and a distinct event block; every `[LoggerMessage]` has an ID in its module's block, a unique ID and a `crm.<module>.` name.
- **Container checks** (template and Access, helper `ModuleRegistrations` in `Crm.Testing`): every module service is registered by interface, except the DbContext, the relay and (Access) the OIDC events type, and every module service resolves from a fresh container built with `ValidateOnBuild` and `ValidateScopes`.

## S1-11c: relay span and outbox lag

- **Trace link.** `Outbox.Enqueue` stores the W3C traceparent of the current trace on the outbox row (`TraceParent`, new nullable column; Access migration `OutboxTraceParent`).
- **One span per delivery attempt.** The relay starts an `outbox publish` Producer span on the module's ActivitySource, linked to the trace that wrote the message, with `messaging.*` tags (system, operation, message type, message ID, correlation ID). A failed attempt sets the span status to Error with `error.type`. No payload is recorded.
- **`outbox.lag` gauge** (seconds) on the module's Meter, through `IMeterFactory`: after each pass, the age of the oldest message still waiting, or 0. A growing lag means the relay is stuck or a subscriber keeps failing.

## Controls supported

| Control | What this story provides |
| --- | --- |
| NIST 800-171 3.3.1 / 3.3.2 (event logging, traceability) | Every log event is declared, catalogued and named; the rules fail the build on an uncatalogued or out-of-range event. |
| NIST 800-171 3.3.5 (correlate audit and log records) | A relay span links each published message back to the request trace that wrote it. |
| NIST 800-171 3.4.2 (baseline configuration) | Each generated module starts with the same telemetry and composition baseline, and the drift check keeps the relay and its events identical across modules. |

## Tests (first failure, then green)

| Test | First failure |
| --- | --- |
| `PostgresDistributedLockTests` (acquire, second holder refused, released on dispose, distinct resources independent) | `NotImplementedException` from a stub |
| Outbox conformance, including `TwoRelays_ForSameModule_OnlyOneProcesses` | stayed green through the retrofit |
| `TelemetryConventionTests` (shipped modules clean; Rogue flagged once per rule) | Access had no `AccessTelemetry`; the relay's three log events had no ID or name |
| `ModuleRegistrationsTests` | `NotImplementedException` from a stub |
| `AccessModuleTests.Module_RegistersEveryServiceByInterface` | listed `AccessDbContext` and `OidcSignInEvents`; both are concrete by design and are now named in the test |
| `Relay_EmitsASpanPerMessage_LinkedToTheTraceThatWroteIt` (conformance, every module) | no span was emitted |
| `Relay_RecordsOutboxLag_AsTheAgeOfTheOldestWaitingMessage` (conformance) | written with the gauge; checks 30 s after a failed delivery, then 0 |
| Generated module (`make check-module-new`): Zzz gets IDs from 4000 and Yyy from 5000; its own module, conformance and API tests pass | — |
