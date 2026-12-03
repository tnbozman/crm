# ADR-016: Standards-based, provider-agnostic data access

- Status: Proposed (S2-9).

## Context

The request asked to "rely on standards like ... OBDC for databases". We read this as ODBC: standards-based database access that does not lock the application to one engine's API. EF Core has no ODBC provider, and `System.Data.Odbc` would bypass EF Core's migrations, query filters and concurrency handling that the module rules depend on.

## Decision

- EF Core is the only data access API inside modules. ADO.NET appears only in `Crm.Migrator` and provider adapters.
- PostgreSQL provider (Npgsql) for dev, CI and Azure Database for PostgreSQL flexible server (ADR-020, which replaced SQL Server).
- Provider-specific features sit behind small interfaces in `Crm.SharedKernel` with PostgreSQL implementations registered by the host: `IDistributedLock` (advisory locks), concurrency token configuration (`xmin`), `jsonb` helpers, full-text search (`tsvector`).
- Raw SQL only through parameterised `FromSql`/`SqlQuery`; `FromSqlRaw` banned.
- External tools use the standard ODBC or JDBC drivers against versioned read-only views in `reporting_ext` (S23-5), never module tables.
- Another provider is added only with new adapters and a CI conformance job running the integration suite against it.
- External tools use the PostgreSQL ODBC driver (psqlODBC) or the PostgreSQL JDBC driver, both open source.

## Consequences

Module code stays portable; the cost of a second engine is bounded to adapters. Architecture tests enforce the rules (S2-9).
