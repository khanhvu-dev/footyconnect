# Technical KPI hardening - Evidence

Captured on 2026-12-30 against branch `feat/technical-kpi-hardening`.

## Test run

Command:

```text
dotnet build footyconnect-be/FootyConnect.slnx
dotnet test footyconnect-be/FootyConnect.slnx --no-build
```

Result:

```text
Build succeeded.
0 Warning(s)
0 Error(s)

FootyConnect.UnitTests:      Passed 35, Failed 0, Skipped 0
FootyConnect.IntegrationTests: Passed 59, Failed 0, Skipped 0
```

Integration tests run against a disposable SQL Server 2022 container supplied by Testcontainers.

## Contract snapshot

- `ContractTests.V2OpenApiContract_MatchesCommittedSnapshot` fetches `/openapi/v2.json`, strips environment-specific `servers`/title data, normalizes JSON, and compares it with `footyconnect-be/tests/FootyConnect.IntegrationTests/Contracts/openapi.v2.json`.
- Regenerate intentionally with `UPDATE_CONTRACTS=1 dotnet test footyconnect-be/tests/FootyConnect.IntegrationTests/FootyConnect.IntegrationTests.csproj --filter "FullyQualifiedName~ContractTests"`.
- `VersioningTests` continues to cover existing `/api/...` routes, v2 routes, and unsupported-version rejection.

## KPI evidence

| KPI | Automated coverage |
|---|---|
| Raw SQL / complex query | `DiscoveryTests` filters, UTC busy window, own-team exclusion, paging, SQL metacharacters, and single parameterized statement. |
| Compiled queries | `PersistenceTests.CompiledTeamAndRequestLookups_MatchEquivalentLinq` and `CompiledOverlappingMatchLookup_MatchesEquivalentLinq`. |
| Split queries | `PersistenceTests.MatchRepository_GetDetailAsync_LoadsGraphWithSplitQueries` asserts the match graph is loaded through separate commands. |
| Connection resiliency | `PersistenceTests.AddPersistence_ConfiguresRetryingExecutionStrategyAndDefaultQuerySplitting`. |
| Repository / unit of work | `PersistenceTests` covers generic repository reads, transaction commit/rollback, and concurrent accept. |
| Keyed DI | `DiscoveryTests.Discovery_CacheServesRepeatedQueryUntilInvalidated` resolves the keyed cache. |
| Decorator | `DiscoveryTests` cache-hit and invalidation tests, including `Discovery_CacheIsInvalidatedByMatchRequestWrite`. |
| Factory | `MatchRequestFactoryTests` covers expiry at 3 days, at 24 hours before start, below 24 hours, and fixed-clock behavior. |
| HATEOAS | Link assertions in match request creation/decision/cancellation tests and `ResourceLinkBuilderTests`. |
| Versioning | `VersioningTests`. |
| Rate limiting | `RateLimitingTests` covers `429`, `Retry-After`, no side effects, and per-user partitioning. |
| Idempotency | `IdempotencyTests` covers replay, conflict, missing/invalid key, concurrency, and expiry reuse. |
| API contract | `ContractTests` compares `/openapi/v2.json` with the committed snapshot. |

## SQL evidence

### Discovery statement execution plan

Captured with `SET STATISTICS IO ON; SET STATISTICS TIME ON; SET STATISTICS XML ON;`; the query returned no rows for the test name filter, but the generated plan and statistics were captured. The statement used:

- `Teams` via `PK_Teams` (clustered index scan, 1 scan, 2 logical reads)
- `Users` via `PK_Users` (clustered index seek)
- `TeamMembers` via `PK_TeamMembers` (aggregate for member count)
- `Matches` via `PK_Matches` (busy-state anti-semi-join)

The fixture is intentionally small (two teams, six users, four memberships, no matches for the empty-name query), so SQL Server chooses clustered index scans/seeks. No new index was added: the existing keys cover the fixture plan, and the discovery integration test also verifies the single-statement parameterized SQL with `COUNT(*) OVER()` and escaped `LIKE`. The full plan XML was inspected during verification and is not committed to keep the repository small.

### Split match-detail query

`IMatchRepository.GetDetailAsync` emits four separate commands:

1. `Matches` by id
2. `Teams` by `TeamAId`
3. `Teams` by `TeamBId`
4. `MatchRequests` by `MatchRequestId`

This is asserted by `PersistenceTests.MatchRepository_GetDetailAsync_LoadsGraphWithSplitQueries` (`commandCount >= 4`).

### Serializable accept transaction

EF Core transaction logs captured during `AcceptMatchRequestCommandHandler`:

```text
[20209] Beginning transaction with isolation level 'Serializable'.
[20200] Began transaction with isolation level 'Serializable'.
[20212] Creating transaction savepoint.
[20213] Created transaction savepoint.
[20210] Committing transaction.
[20202] Committed transaction.
[20204] Disposing transaction.
```

The transaction wraps request reload/validation, overlap checking, declining overlapping pending requests, inserting the scheduled match, and the single save. `PersistenceTests` and `AcceptMatchRequestTests` exercise rollback and concurrent accept.

## Reproduce

```text
dotnet build footyconnect-be/FootyConnect.slnx
dotnet test footyconnect-be/FootyConnect.slnx --no-build
```

Requires Docker for the SQL Server Testcontainers fixture.
