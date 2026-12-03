# ADR-020: PostgreSQL instead of SQL Server

- Status: Accepted (2026-12-03, developer request "let's get rid of SQL Server for postgres").
- Supersedes: the SQL Server parts of ADR-009, ADR-014, ADR-015 and ADR-016, and the SQL Server choices in S0-2, S0-9 and S0-10. The evidence notes for those stories stay as they were recorded.

## Context

The CRM is open source and rests on open standards. SQL Server was the original engine (devcontainer, CI, Azure SQL in production). The developer asked to replace it with PostgreSQL. When the swap was made only the platform existed (S0 and S1-1 to S1-5): no business module had migrations yet, so the cost was the test fixtures, the migrator's reset, the module template and the tooling.

## Decision

- **Engine**: PostgreSQL 18 everywhere. Devcontainer and CI use the official `postgres:18` image; production uses **Azure Database for PostgreSQL flexible server** (PostgreSQL 18 is generally available there).
- **Provider**: `Npgsql.EntityFrameworkCore.PostgreSQL` (EF Core 10 line) and `Npgsql` for ADO.NET in `Crm.Migrator`, `Crm.Testing` and provider adapters only. Versions from the feed (ADR-010).
- **One database, one schema per module** is unchanged. Each module keeps its migrations history in its own schema.
- **Relay lock**: a session-level advisory lock, `pg_try_advisory_lock(hashtextextended('crm:outbox-relay:<schema>', 0))`, taken without waiting and released with `pg_advisory_unlock` (replaces `sp_getapplock`). `TwoRelays_ForSameModule_OnlyOneProcesses` proves it. S1-11 moves it behind `IDistributedLock`.
- **Concurrency**: the `xmin` system column as the optimistic concurrency token (replaces `rowversion`), configured through a SharedKernel helper (S2-9).
- **Time**: `timestamptz` stores microseconds, .NET ticks are 100 ns. The host registers `DatabaseTimeProvider` (UTC truncated to whole microseconds) before the modules, so a timestamp held by an entity equals the one read back.
- **Identifiers**: EF Core quotes every identifier, so PascalCase table and column names are kept. Hand-written SQL quotes them too (`"ProcessedAt"`).
- **Development credentials**: the `postgres` superuser with the public development password, only inside the compose network; CI generates a password per run. Environment variables are `CRM_DB_HOST`, `CRM_DB_USER`, `CRM_DB_PASSWORD`.
- **Tooling**: `psql` (postgresql-client) in the devcontainer for `make doctor`, post-create and the module check; the Microsoft PostgreSQL extension for VS Code (`ms-ossdata.vscode-pgsql`) replaces the MSSQL extension. No connection profile is committed; connect to `db` as `postgres` from the extension.

## Production (S3)

- **Authentication**: Microsoft Entra authentication only (PostgreSQL password authentication disabled). The app's managed identity and the deployment identity are Entra principals mapped to PostgreSQL roles; no password in any connection string. Npgsql obtains the token through `Azure.Identity` (a periodic password provider), behind the host's composition.
- **Network**: private access (VNet integration or private endpoint), public network access disabled; TLS 1.2 or later enforced (`require_secure_transport`).
- **Encryption at rest**: service-managed by default, customer-managed keys in Key Vault where the control requires it (data encryption with CMK).
- **Auditing**: the `pgaudit` extension plus server logs sent to the central Log Analytics workspace through diagnostic settings (replaces SQL auditing).
- **Permissions**: `infra/db/permissions.sql` (was `infra/sql/permissions.sql`) grants each module role `USAGE` on its schema and DML on its tables; the runtime role has `INSERT` and `SELECT` only on `audit`; no role owns objects except the deployment role, which runs migrations.
- **Backups**: automatic backups with point-in-time restore (up to 35 days) and geo-redundant backup storage; long-term retention through Azure Backup's vaulted backups for flexible server with an immutable vault. **Verify at S3 kickoff** the current status of Azure Backup for flexible server (it launched as a preview) and whether the vault immutability lock meets the Essential Eight ML3 backup requirement; otherwise `pg_dump` exports to immutable blob storage with a locked time-based retention policy.

## Reporting (S23-5)

External tools reach versioned, read-only views in `reporting_ext` through standard open-source drivers: psqlODBC (ODBC) and pgJDBC (JDBC). Business-unit scope uses PostgreSQL row-level security policies on the views' base projections. **Verify at S23 kickoff** which reporting clients (Power BI, Excel) can authenticate to flexible server with Entra tokens.

## Consequences

- Fully open-source data tier, no licence cost in development, and a wider choice of client tools.
- The S0 evidence notes describe SQL Server, which was true when they were recorded; they are not rewritten.
- Essential Eight and NIST 800-171 mappings are unchanged in intent; the implementing features change (Entra-only auth, pgaudit, CMK, immutable backups). The compliance matrix names them.
- A second engine would again need adapters and a conformance run (ADR-016).
