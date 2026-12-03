# ADR-016: Standards-based, provider-agnostic data access

- Status: Proposed (S2-9).

## Context

The request asked to "rely on standards like ... OBDC for databases". We read this as ODBC: standards-based database access that does not lock the application to one engine's API. EF Core has no ODBC provider, and `System.Data.Odbc` would bypass EF Core's migrations, query filters and concurrency handling that the module rules depend on.

## Decision

- EF Core is the only data access API inside modules. ADO.NET appears only in `Crm.Migrator` and provider adapters.
- SQL Server provider for dev, CI and Azure SQL.
- Provider-specific features sit behind small interfaces in `Crm.SharedKernel` with SQL Server implementations registered by the host: `IDistributedLock` (`sp_getapplock`), concurrency token configuration (`rowversion`), JSON column helpers, full-text search.
- Raw SQL only through parameterised `FromSql`/`SqlQuery`; `FromSqlRaw` banned.
- External tools use the standard ODBC or JDBC drivers against versioned read-only views in `reporting_ext` (S23-5), never module tables.
- A second provider (for example PostgreSQL) is added only with new adapters and a CI conformance job running the integration suite against it.

## Consequences

Module code stays portable; the cost of a second engine is bounded to adapters. Architecture tests enforce the rules (S2-9).
