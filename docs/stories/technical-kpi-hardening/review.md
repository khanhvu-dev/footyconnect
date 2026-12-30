# Technical KPI hardening - Reviewer guide

Backend-only, 10-day story. Start with the 5-minute path; use the technical map only if you want to inspect the implementation.

## 5-minute review

1. Read [`evidence.md`](evidence.md) - KPI-to-test map, test totals, SQL/plan evidence, and the serializable accept transaction log.
2. Check the verification result:

   ```text
   dotnet build footyconnect-be/FootyConnect.slnx
   dotnet test footyconnect-be/FootyConnect.slnx --no-build

   Build: 0 warnings, 0 errors
   Unit tests: 35 passed
   Integration tests: 59 passed (SQL Server 2022 Testcontainer)
   ```

   To rerun locally, Docker must be available for the SQL Server container.
3. Confirm the committed API contract:

   - Snapshot: [`Contracts/openapi.v2.json`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/Contracts/openapi.v2.json)
   - Test: [`ContractTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/ContractTests.cs)

   `ContractTests` fetches `/openapi/v2.json`, normalizes environment-specific fields, and compares it with the snapshot. Regenerate intentionally with `UPDATE_CONTRACTS=1`; ordinary test runs must not modify the file.

4. Skim [`plan.md`](plan.md) for the agreed cut and deferred items (no frontend, no cleanup hosted service, no per-resource JSON snapshots, availability rules unchanged).

## Technical review map

| KPI | Implementation | Tests / evidence |
|---|---|---|
| Raw SQL / complex discovery query | [`DiscoveryRepository.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/Repositories/DiscoveryRepository.cs) | [`DiscoveryTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/DiscoveryTests.cs), [`evidence.md`](evidence.md) |
| Compiled queries | [`CompiledQueries.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/Queries/CompiledQueries.cs), [`MatchRequestRepository.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/Repositories/MatchRequestRepository.cs), [`TeamRepository.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/Repositories/TeamRepository.cs) | [`PersistenceTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/PersistenceTests.cs) |
| Retry execution strategy / split queries | [`PersistenceExtensions.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/PersistenceExtensions.cs), [`MatchRepository.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/Repositories/MatchRepository.cs) | [`PersistenceTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/PersistenceTests.cs) |
| Unit of work / serializable accept | [`FootyConnectDbContext.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/FootyConnectDbContext.cs), [`AcceptMatchRequestCommandHandler.cs`](../../../footyconnect-be/src/FootyConnect.Application/MatchRequests/Accept/AcceptMatchRequestCommandHandler.cs) | [`AcceptMatchRequestTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/AcceptMatchRequestTests.cs), [`PersistenceTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/PersistenceTests.cs) |
| Keyed DI / cache decorator | [`InfrastructureExtesions.cs`](../../../footyconnect-be/src/FootyConnect.Infrastructure/InfrastructureExtesions.cs), [`DiscoveryCache.cs`](../../../footyconnect-be/src/FootyConnect.Infrastructure/Caching/DiscoveryCache.cs), [`CachedDiscoveryFeedQueryHandler.cs`](../../../footyconnect-be/src/FootyConnect.Application/Discovery/GetDiscoveryFeed/CachedDiscoveryFeedQueryHandler.cs) | [`DiscoveryTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/DiscoveryTests.cs), [`DiscoveryCacheKeyTests.cs`](../../../footyconnect-be/tests/FootyConnect.UnitTests/DiscoveryCacheKeyTests.cs) |
| Factory / lazy expiry | [`MatchRequestFactory.cs`](../../../footyconnect-be/src/FootyConnect.Application/MatchRequests/MatchRequestFactory.cs) | [`MatchRequestFactoryTests.cs`](../../../footyconnect-be/tests/FootyConnect.UnitTests/MatchRequestFactoryTests.cs), [`MatchRequestQueryTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/MatchRequestQueryTests.cs) |
| v2 versioning / links | [`V2 controllers`](../../../footyconnect-be/src/FootyConnect.WebAPI/Controllers/V2), [`ResourceLinkBuilder.cs`](../../../footyconnect-be/src/FootyConnect.Application/Common/Links/ResourceLinkBuilder.cs) | [`VersioningTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/VersioningTests.cs), [`ResourceLinkBuilderTests.cs`](../../../footyconnect-be/tests/FootyConnect.UnitTests/ResourceLinkBuilderTests.cs) |
| Idempotency | [`IdempotencyFilter.cs`](../../../footyconnect-be/src/FootyConnect.WebAPI/Filters/IdempotencyFilter.cs), [`IdempotencyStore.cs`](../../../footyconnect-be/src/FootyConnect.Persistence/Repositories/IdempotencyStore.cs) | [`IdempotencyTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/IdempotencyTests.cs) |
| Rate limiting | [`RateLimitingExtensions.cs`](../../../footyconnect-be/src/FootyConnect.WebAPI/RateLimiting/RateLimitingExtensions.cs) | [`RateLimitingTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/RateLimitingTests.cs) |
| API contract | [`openapi.v2.json`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/Contracts/openapi.v2.json) | [`ContractTests.cs`](../../../footyconnect-be/tests/FootyConnect.IntegrationTests/ContractTests.cs) |

## Out of scope / deferred

See [`plan.md`](plan.md) for the full delivery cut. In short: backend only (no frontend or matchmaking screens), no cleanup hosted service for expired idempotency records, no per-resource JSON snapshots, and no changes to availability rules or unrelated stories.
