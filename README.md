# FootyConnect

FootyConnect is a web application for organizing amateur football matches. Teams can publish when they want to play, discover suitable opponents, request matches, and coordinate match details with less manual communication.

Core flow:

```text
Publish availability -> Find opponent -> Request match -> Choose pitch -> Confirm match -> Play
```

## Project structure

| Path | Description |
|---|---|
| `footyconnect-be/` | .NET backend using Clean Architecture with ASP.NET Core Web API, EF Core, and SQL Server |
| `footyconnect-fe/` | React frontend built with Vite and TypeScript |
| `docs/` | Product, architecture, and delivery documentation |

The backend is split into `Domain`, `Application`, `CrossCuttingConcerns`, `Infrastructure`, `Persistence`, and `WebAPI` projects. See [docs/architecture.md](docs/architecture.md) for system boundaries, domain model, API routes, and runtime behavior.

## Development plan review guide

Backend-only development plan work. Start with the 5-minute path; use the technical map only if you want to inspect the implementation.

## 5-minute review

1. Review the verification result and the technical review map below for the development plan work.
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

   - Snapshot: [`Contracts/openapi.v2.json`](footyconnect-be/tests/FootyConnect.IntegrationTests/Contracts/openapi.v2.json)
   - Test: [`ContractTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/ContractTests.cs)

   `ContractTests` fetches `/openapi/v2.json`, normalizes environment-specific fields, and compares it with the snapshot. Regenerate intentionally with `UPDATE_CONTRACTS=1`; ordinary test runs must not modify the file.
4. Confirm the scope is backend-only: no frontend, no cleanup hosted service for expired idempotency records, no per-resource JSON snapshots, and no changes to availability rules or unrelated work.

## Technical review map

| Area | Implementation | Tests / evidence |
|---|---|---|
| Raw SQL / complex discovery query | [`DiscoveryRepository.cs`](footyconnect-be/src/FootyConnect.Persistence/Repositories/DiscoveryRepository.cs) | [`DiscoveryTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/DiscoveryTests.cs) |
| Compiled queries | [`CompiledQueries.cs`](footyconnect-be/src/FootyConnect.Persistence/Queries/CompiledQueries.cs), [`MatchRequestRepository.cs`](footyconnect-be/src/FootyConnect.Persistence/Repositories/MatchRequestRepository.cs), [`TeamRepository.cs`](footyconnect-be/src/FootyConnect.Persistence/Repositories/TeamRepository.cs) | [`PersistenceTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/PersistenceTests.cs) |
| Retry execution strategy / split queries | [`PersistenceExtensions.cs`](footyconnect-be/src/FootyConnect.Persistence/PersistenceExtensions.cs), [`MatchRepository.cs`](footyconnect-be/src/FootyConnect.Persistence/Repositories/MatchRepository.cs) | [`PersistenceTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/PersistenceTests.cs) |
| Unit of work / serializable accept | [`FootyConnectDbContext.cs`](footyconnect-be/src/FootyConnect.Persistence/FootyConnectDbContext.cs), [`AcceptMatchRequestCommandHandler.cs`](footyconnect-be/src/FootyConnect.Application/MatchRequests/Accept/AcceptMatchRequestCommandHandler.cs) | [`AcceptMatchRequestTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/AcceptMatchRequestTests.cs), [`PersistenceTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/PersistenceTests.cs) |
| Keyed DI / cache decorator | [`InfrastructureExtesions.cs`](footyconnect-be/src/FootyConnect.Infrastructure/InfrastructureExtesions.cs), [`DiscoveryCache.cs`](footyconnect-be/src/FootyConnect.Infrastructure/Caching/DiscoveryCache.cs), [`CachedDiscoveryFeedQueryHandler.cs`](footyconnect-be/src/FootyConnect.Application/Discovery/GetDiscoveryFeed/CachedDiscoveryFeedQueryHandler.cs) | [`DiscoveryTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/DiscoveryTests.cs), [`DiscoveryCacheKeyTests.cs`](footyconnect-be/tests/FootyConnect.UnitTests/DiscoveryCacheKeyTests.cs) |
| Factory / lazy expiry | [`MatchRequestFactory.cs`](footyconnect-be/src/FootyConnect.Application/MatchRequests/MatchRequestFactory.cs) | [`MatchRequestFactoryTests.cs`](footyconnect-be/tests/FootyConnect.UnitTests/MatchRequestFactoryTests.cs), [`MatchRequestQueryTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/MatchRequestQueryTests.cs) |
| v2 versioning / links | [`Controllers/V2`](footyconnect-be/src/FootyConnect.WebAPI/Controllers/V2), [`ResourceLinkBuilder.cs`](footyconnect-be/src/FootyConnect.Application/Common/Links/ResourceLinkBuilder.cs) | [`VersioningTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/VersioningTests.cs), [`ResourceLinkBuilderTests.cs`](footyconnect-be/tests/FootyConnect.UnitTests/ResourceLinkBuilderTests.cs) |
| Idempotency | [`IdempotencyFilter.cs`](footyconnect-be/src/FootyConnect.WebAPI/Filters/IdempotencyFilter.cs), [`IdempotencyStore.cs`](footyconnect-be/src/FootyConnect.Persistence/Repositories/IdempotencyStore.cs) | [`IdempotencyTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/IdempotencyTests.cs) |
| Rate limiting | [`RateLimitingExtensions.cs`](footyconnect-be/src/FootyConnect.WebAPI/RateLimiting/RateLimitingExtensions.cs) | [`RateLimitingTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/RateLimitingTests.cs) |
| API contract | [`openapi.v2.json`](footyconnect-be/tests/FootyConnect.IntegrationTests/Contracts/openapi.v2.json) | [`ContractTests.cs`](footyconnect-be/tests/FootyConnect.IntegrationTests/ContractTests.cs) |

## Architecture

The [architecture document](docs/architecture.md) documents v2 route groups, `IdempotencyRecord`, middleware order, and the rate limiting, idempotency, versioning, links, and cache behavior.

## Out of scope / deferred

- Backend only; no frontend or matchmaking screens.
- No cleanup hosted service for expired idempotency records.
- No per-resource JSON snapshots.
- No changes to availability rules or unrelated work.
