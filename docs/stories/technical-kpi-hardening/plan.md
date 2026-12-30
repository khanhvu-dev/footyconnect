# Technical KPI hardening — Implementation plan

## Source
- Specification: [specification.md](specification.md)
- Architecture: [../../architecture.md](../../architecture.md) - Backend Architecture (Projects, Request Flow, Composition and Runtime, HTTP API), Domain Model (Entities, Enums, Lookup Tables, Domain Rules), Cross-Cutting Concerns.
- Current code: `footyconnect-be/src/FootyConnect.Application` (CQRS, `Dispatcher`, `Result`), `FootyConnect.Persistence` (EF Core, repositories, `IUnitOfWork`), `FootyConnect.WebAPI` (controllers, `ResultExtensions`, `Program.cs`).

The story follows the route groups named in the architecture for teams, match requests, and matches, and leaves the existing Users and FootballPitches controllers version-neutral. The v2 mechanisms added here (versioning, links, idempotency records, rate limits) are new and should be added to `docs/architecture.md` when the story lands.

## Delivery cut (10 days)

This plan is sized for the 10-day deadline. The rule is: **every KPI concept gets one working slice and at least one test; breadth that does not prove a concept is deferred.**

Deferred to later stories or cleanup work:
- Match list, match filtering, calendar, and schedule views. A match is opened from its accepted request.
- Performance seeding and p95 benchmarking. Evidence uses the query plan and a small fixture instead.
- Hosted expiry and idempotency-cleanup jobs. Expiry is evaluated when a request is read, listed, or accepted; expired idempotency records are removed on read.
- Per-resource JSON contract snapshots. The v2 OpenAPI snapshot is the single contract artifact.
- Keyed password-hasher alias. Keyed DI is demonstrated by the discovery cache only.
- Exhaustive validation and authorization permutations. Tests keep representative cases per rule.
- Team detail split query. Split queries are demonstrated by match detail only.

If a day slips, cut breadth from the deferred list, not a KPI concept.

### 10-day order

| Day | Work |
|---|---|
| 1 | Test projects, test auth, SQL Server fixture, composition options, error types. |
| 2 | Retry configuration, repository extensions, compiled lookups. |
| 3 | Raw SQL discovery, discovery query/DTO, keyed cache and decorator. |
| 4 | Unit-of-work transaction API and the accept transaction. |
| 5 | v2 versioning, discovery endpoint, link builder. |
| 6 | Request create/get/list, factory, expiry. |
| 7 | Accept/decline/cancel, match get/cancel, links. |
| 8 | Idempotency record, migration, filter, replay/conflict. |
| 9 | Rate limiting, cache invalidation, integration tests. |
| 10 | Contract snapshot, full test pass, evidence, fixes. |

## KPI coverage

| KPI | 10-day demonstration | Evidence |
|---|---|---|
| Raw SQL / complex query | Discovery feed reads teams, managers, active-member counts, and busy state in one parameterized statement. | Discovery integration test, including a name with SQL metacharacters; execution plan. |
| Compiled queries | Three fixed lookups: team by id, request by id, overlapping match. | Equivalence tests against the same LINQ query. |
| Split queries | Match detail with both teams and the origin request. | Graph-loading test; SQL log shows separate statements. |
| Connection resiliency | `EnableRetryOnFailure` in `AddPersistence`, settings from configuration. | Options test asserts the SQL Server execution strategy is retrying. |
| Repository / unit of work | Generic repository extensions; `IUnitOfWork` transaction API with execution strategy. | Accept rollback and concurrent-accept tests. |
| Keyed DI | Discovery cache registered by key and injected with `[FromKeyedServices]`. | Keyed-resolution test. |
| Decorator | `CachedDiscoveryFeedQueryHandler` decorates the SQL feed handler; write handlers invalidate it. | Cache-hit and invalidation tests. |
| Factory | `MatchRequestFactory` builds a request and computes its expiry. | Expiry boundary unit tests (3 days vs. 24 hours). |
| HATEOAS | Conditional links on discovery items, requests, and matches. | Role/status link tests. |
| Versioning | `/api/v2` routes; existing `/api` controllers stay neutral. | v1-still-works and unsupported-version tests. |
| Rate limiting | Per-user read/write policies. | 429, `Retry-After`, and no-side-effect tests. |
| Idempotency | Required request key on v2 writes; replay and conflict. | Replay/conflict/missing-key tests. |
| API contract | Committed `openapi.v2.json`. | Contract test compares the generated document to the snapshot. |
| Integration tests | `WebApplicationFactory` plus a real SQL Server container. | Representative suite runs with `dotnet test`. |

## Backend

### 1. Test and composition baseline

1. **Tests (`footyconnect-be/tests/`)** - Add `FootyConnect.UnitTests` and `FootyConnect.IntegrationTests` projects, and add both to `FootyConnect.slnx`. Use xUnit, `Microsoft.AspNetCore.Mvc.Testing`, and `Testcontainers.MsSql`. Integration tests run migrations against a disposable SQL Server container.
2. **WebAPI (`FootyConnect.WebAPI/Program.cs`)** - Add `public partial class Program;` so the factory can boot the app. Keep the existing startup migration/seed behavior; the factory replaces the connection string.
3. **Configuration (`FootyConnect.Infrastructure/ConfigurationOptions/`)** - Extend `AppSettings` with `DiscoveryOptions` (cache TTL, page size), `MatchRequestOptions` (expiry windows), `RateLimitingOptions` (read/write limits), and `IdempotencyOptions` (retention, header name). Bind them in `Program.cs` and add defaults to `appsettings.json`.
4. **Test support (`tests/FootyConnect.IntegrationTests/Infrastructure/`)** - Add `ApiFactory` (sets the Development environment, overrides the connection string and authentication, and can lower the rate limits for tests), `TestAuthHandler` (a test scheme that reads user id and role from headers), `SqlServerFixture` (container lifecycle), `DatabaseReset` (migrate and clear between collections), and `TestData` (two managers, two teams, and squad members created through the `DbContext`).
5. **Entity timestamps (`FootyConnect.Domain/Entities/Entity.cs`)** - Rename `CreatedDateTime` and `UpdatedDateTime` to `CreatedAtUtc` and `UpdatedAtUtc`, update their references, and add a rename migration. All timestamps remain UTC and the server does no timezone conversion.
6. **Errors (`FootyConnect.Application/Common/Results/`)** - Add `ErrorType.ConflictError` and `ErrorType.TooManyRequestsError`; map `ConflictError` to `409` in `FootyConnect.WebAPI/ResultExtensions.cs`.

### 2. Persistence performance and resilience

1. **Registration (`FootyConnect.Persistence/PersistenceExtensions.cs`)** - Add `EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)` and `UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery)`; keep the optional command timeout.
2. **Repositories (`FootyConnect.Domain/Repositories/`)** - Extend `IRepository<TEntity, TKey>` with `GetByIdAsync`, `AnyAsync`, `FirstOrDefaultAsync`, and `CountAsync`. Add `ITeamRepository`, `IMatchRequestRepository`, `IMatchRepository`, and `IDiscoveryRepository` following `IUserRepository`.
3. **Compiled queries (`FootyConnect.Persistence/Queries/CompiledQueries.cs`)** - Add three `EF.CompileAsyncQuery` fields: team by id, request by id, and overlapping scheduled/confirmed match for a team. Use them only for these fixed shapes; dynamic filters stay in LINQ.
4. **Implementations (`FootyConnect.Persistence/Repositories/`)** - Add `TeamRepository`, `MatchRequestRepository`, and `MatchRepository`. Use compiled lookups and `.AsSplitQuery()` for match detail (both teams + origin request). Register them in `PersistenceExtensions.AddRepositories`.
5. **Raw SQL discovery (`FootyConnect.Persistence/Repositories/DiscoveryRepository.cs`)** - Implement one parameterized statement that returns the page and total via `COUNT(*) OVER()`, with active-member count and busy state from `EXISTS` subqueries. Use `Database.SqlQuery<DiscoveryTeamRow>` (or a keyless `DiscoveryTeamRow` mapped for raw SQL, depending on the EF 10 shape) with interpolated parameters only. Add `DiscoveryTeamRow` and a `DiscoveryFilter` record carrying optional UTC busy bounds. Apply `OFFSET/FETCH` for paging and `ORDER BY Name`.
6. **Indexes** - Review the discovery plan against the existing `IX_Matches_TeamAId_StartUtc_EndUtc`, `IX_Matches_TeamBId_StartUtc_EndUtc`, and `IX_TeamMembers_TeamId_UserId`. Add an index only if the execution plan shows a scan that matters; keep any index in the story's migration.

### 3. Repository/unit of work and transactions

1. **Abstraction (`FootyConnect.Domain/Repositories/IUnitfOfWork.cs`)** - Add `BeginTransactionAsync`, `CommitAsync`, `RollbackAsync`, and `ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>>, IsolationLevel, CancellationToken)`. Keep `SaveChangesAsync`.
2. **Implementation (`FootyConnect.Persistence/FootyConnectDbContext.cs`)** - Implement the transaction API with `Database.CreateExecutionStrategy().ExecuteAsync(...)`, because retries and explicit transactions must be combined through the execution strategy. Roll back on exception, dispose the transaction, and reset the change tracker on retry. Use `IsolationLevel.Serializable` only for accept.
3. **Accept flow (`FootyConnect.Application/MatchRequests/Accept/AcceptMatchRequestCommandHandler.cs`)** - Inside one serializable transaction: reload the request, verify status/expiry/manager, check overlapping matches for both teams with the compiled query, set `Accepted`, decline overlapping pending requests for either team, insert `Match` (`Scheduled`), and save once. Catch `DbUpdateConcurrencyException` and return `ConflictError`.
4. **Create flow (`.../MatchRequests/Create/CreateMatchRequestCommandHandler.cs`)** - Validate format, future window, more than 24 hours out, and no overlapping accepted match. Rely on the filtered unique index for duplicates and translate the unique violation to `ConflictError`.
5. **Lazy expiry (`FootyConnect.Application/MatchRequests/MatchRequestExpiry.cs`)** - Add a helper that decides whether a pending request is past `ExpiresAtUtc`. Use it in get, list, and accept:
   - A pending request past expiry is returned as `Expired`.
   - The list's `Expired` filter also returns pending requests past expiry.
   - Accept rejects an expired request.
   Do not add a hosted expiry service in this cut.
6. **Cancel match (`.../Matches/Cancel/CancelMatchCommandHandler.cs`)** - Manager of either team, status `Scheduled` or `Confirmed`; set `Cancelled`, `CancelledAtUtc`, `CancelledByUserId`, and optional reason.

### 4. Composition patterns

1. **Keyed DI (`FootyConnect.Infrastructure/InfrastructureExtesions.cs`)** - Register `IDiscoveryCache` keyed `"discovery"` with its TTL from `DiscoveryOptions`, using `IMemoryCache` (add `services.AddMemoryCache()` in `Program.cs`). Inject it with `[FromKeyedServices(DiscoveryCacheKeys.Feed)]`.
2. **Decorator (`FootyConnect.Application/Discovery/GetDiscoveryFeed/`)** - Add `CachedDiscoveryFeedQueryHandler` implementing `IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>`. It caches page rows under a key built from the caller id, filters, and paging, then builds links after reading the cache. Exclude decorator types from the Scrutor handler scan in `ApplicationServicesExtensions.cs`, then register the decoration explicitly with `services.Decorate<...>()`. Keep the decorator in `Application`; the cache implementation lives in `Infrastructure`.
3. **Cache invalidation (`FootyConnect.Application/Abstractions/IDiscoveryCacheInvalidator.cs`)** - Add an invalidator that clears the discovery cache. Call it after create, accept, decline, cancel request, and cancel match.
4. **Factory (`FootyConnect.Application/MatchRequests/IMatchRequestFactory.cs`)** - Add `MatchRequestFactory` that creates a `Pending` request, sets `RequestedByUserId`, and sets `ExpiresAtUtc = Min(now + 3 days, ProposedStartUtc - 24 hours)` using `IDateTimeProvider` and `MatchRequestOptions`. The create handler uses the factory; validation rejects windows whose expiry would already be past.
5. **Unit tests (`tests/FootyConnect.UnitTests/`)** - Cover factory expiry at 3 days, at exactly 24 hours before start, below 24 hours (validator rejects), and with a fixed clock; cover cache keys and link policies.

### 5. API v2 surface

1. **Packages (`FootyConnect.WebAPI/FootyConnect.WebAPI.csproj`)** - Add `Asp.Versioning.Mvc` and `Asp.Versioning.Mvc.ApiExplorer`.
2. **Versioning (`Program.cs`)** - Configure URL-segment versioning with default `2.0`, `ReportApiVersions = true`, and an API explorer. Mark `UsersController` and `FootballPitchesController` with `[ApiVersionNeutral]`. Add `AddOpenApi("v2")` and expose `/openapi/v2.json` with the same bearer transformer; leave the existing v1 document in place.
3. **Application reads (`FootyConnect.Application/Discovery/`)** - Add `GetDiscoveryFeedQuery` (record of filters, UTC busy bounds, and paging), validator, `GetDiscoveryFeedQueryHandler` (SQL repository), `DiscoveryTeamDto`, and `PagedResult<T>` with `total`, `page`, `pageSize`.
4. **Application writes (`FootyConnect.Application/MatchRequests/`)** - Add `Create`, `Get`, `List` (paged), `Accept`, `Decline`, and `Cancel` commands/queries with validators, DTOs, and handlers following `Users/` and `FootballPitches/`. Add `GetMatch` and `CancelMatch` under `FootyConnect.Application/Matches/`.
5. **Links (`FootyConnect.Application/Common/Links/`)** - Add `LinkDto` (`href`, `method`), `LinkRelations` constants, and `IResourceLinkBuilder`/`ResourceLinkBuilder`. The builder emits relative URLs and decides conditional request/match links from status plus the current user's manager relationship. Serialize the property as `_links` with `[JsonPropertyName("_links")]`.
6. **Controllers (`FootyConnect.WebAPI/Controllers/V2/`)** - Add `DiscoveryV2Controller` (`GET /api/v2/discovery/teams`), `MatchRequestsV2Controller` (`POST /api/v2/match-requests`, `GET /api/v2/match-requests`, `GET /{id}`, `POST /{id}/accept|decline|cancel`), and `MatchesV2Controller` (`GET /api/v2/matches/{id}`, `POST /api/v2/matches/{id}/cancel`). Use `[ApiVersion("2.0")]`, `[Route("api/v{version:apiVersion}/...")]`, `[Authorize]`, and the existing `Dispatcher`/`ToActionResult` style. Create returns `201` with a `Location` header.
7. **Mapping** - Map `Team`, `MatchRequest`, and `Match` to DTOs in the application layer; map request/match models to commands/queries in the controllers, not the other way around.

### 6. Idempotency and rate limiting

1. **Entity (`FootyConnect.Domain/Entities/IdempotencyRecord.cs`)** - Add `UserId`, `Key`, `Method`, `Path`, `RequestHash`, `StatusCode`, `ContentType`, `ResponseBody`, and `ExpiresAtUtc` (the base `Entity<Guid>` supplies `Id` and `CreatedAtUtc`). Add the `DbSet` and `Persistence/DbConfigurations/IdempotencyRecordConfiguration.cs` with a unique `(UserId, Key)` index and an `ExpiresAtUtc` index.
2. **Migration (`FootyConnect.Persistence/Migrations/`)** - Add `AddIdempotencyRecords`. Together with the Day 1 timestamp rename migration, these are the only schema changes in this story.
3. **Store (`FootyConnect.Application/Abstractions/IIdempotencyStore.cs` and `FootyConnect.Persistence/Repositories/IdempotencyStore.cs`)** - Add `TryGetAsync` and `SaveAsync`. Treat an expired row as absent and remove it on read so the key can be reused; do not add a cleanup service in this cut.
4. **Filter (`FootyConnect.WebAPI/Filters/IdempotencyFilter.cs`)** - Apply to v2 POST actions. Require the key, hash the body plus method and path, scope by user id, replay the stored status/body/content type with `Idempotent-Replay: true`, and return `409` when the same key is reused with a different request. Serialize concurrent calls with the same key through a singleton in-process lock provider; keep the unique index as a backstop, and on a unique violation re-read and replay. Buffer the response so it can be stored after the handler completes; do not store 5xx responses.
5. **Rate limiting (`FootyConnect.WebAPI/RateLimiting/`)** - Add `AddRateLimiter` policies `"v2-read"` and `"v2-write"` using fixed windows partitioned by user id, limits from `RateLimitingOptions`. Set `OnRejected` to write the standard `Result` error envelope with `429` and `Retry-After` from the lease metadata. Add `app.UseRateLimiter()` after authentication (the partition key needs the user) and apply `[EnableRateLimiting]` per action. Reads use `"v2-read"`; POSTs use `"v2-write"`.

### 7. Tests and contract

1. **Integration suite (`tests/FootyConnect.IntegrationTests/`)** - Add representative coverage:
   - `DiscoveryTests` - filters, UTC busy-window overlap, own-team exclusion, busy state, paging limit, SQL-metacharacter name.
   - `MatchRequestCreationTests` - invalid window, too-soon start, format mismatch, overlap, duplicate.
   - `MatchRequestDecisionTests` - manager authorization, accept creates a match and declines overlaps, expired/declined/cancelled/already-accepted rejection.
   - `MatchCancellationTests` - either manager, release window, completed/cancelled rejection.
   - `IdempotencyTests` - replay, conflicting request, missing key, concurrent same key.
   - `RateLimitingTests` - 429, `Retry-After`, no side effect; configure low limits in the factory.
   - `LinkTests` - link set per role and status; relative hrefs.
   - `VersioningTests` - v1 routes unchanged, v2 works, unsupported version rejected.
   - `PersistenceTests` - retrying execution strategy, compiled-query equivalence, split graph load, a unit-of-work rollback with a throwing delegate, and concurrent accept.
2. **Contract (`tests/FootyConnect.IntegrationTests/Contracts/openapi.v2.json`)** - Fetch the generated document, normalize it, and compare it with the committed file. Support `UPDATE_CONTRACTS=1` to regenerate intentionally. Do not add per-resource JSON snapshots in this cut.
3. **Unit suite (`tests/FootyConnect.UnitTests/`)** - Factory expiry, link policy, idempotency hashing, cache key.
4. **Run** - `dotnet test footyconnect-be/FootyConnect.slnx` runs unit and integration tests; Docker must be available for the SQL Server container.

### 8. Evidence

1. Run `dotnet test` and keep the passing output for the KPI review.
2. Capture the execution plan of the discovery statement with `SET STATISTICS IO, TIME ON` and note the indexes used.
3. Capture one SQL log showing retry configuration, one showing the split match-detail query, and one showing the serializable accept transaction.
4. Confirm the generated v2 contract matches the committed snapshot.

## Frontend

None. This story is backend-only. The later Matchmaking screens consume the v2 routes; no `footyconnect-fe` file changes are part of this plan.

## Done when

- [ ] A signed-in person can list teams and filter by name, skill level, match format, and an optional UTC busy window. (Backend 2.5, 5.3, 5.6)
- [ ] The discovery feed excludes the caller's own teams and marks teams busy from scheduled or confirmed matches. (Backend 2.5, 5.3)
- [ ] Discovery paging defaults to 20 and rejects a page size above 50. (Backend 2.5, 5.3)
- [ ] A manager can create a request for a future window, and the response includes a URL and links. (Backend 3.4, 4.4, 5.4-5.6)
- [ ] An invalid window, wrong format, too-soon start, overlapping match, or duplicate request is rejected. (Backend 3.4, 3.5)
- [ ] A duplicate pending request is rejected under concurrent submission. (Backend 3.4; Integration `MatchRequestCreationTests`)
- [ ] A request expires at the earlier of 3 days after creation or 24 hours before the start. (Backend 3.5, 4.4)
- [ ] Accepting a request atomically creates a `Scheduled` match and declines overlapping pending requests. (Backend 3.3)
- [ ] Accepting an expired, declined, cancelled, or already accepted request does not create a second match. (Backend 3.3, 3.5)
- [ ] A non-manager cannot create, accept, decline, or cancel a request. (Backend 3.3, 3.4, 5.4, 5.6)
- [ ] Either manager can cancel a scheduled or confirmed match, and the window becomes available again. (Backend 3.6)
- [ ] A completed or already cancelled match cannot be cancelled. (Backend 3.6)
- [ ] Request and match responses contain the links allowed for the current person and status. (Backend 5.5, 5.7)
- [ ] Repeating a v2 `POST` with the same key and request returns the original response once; a different request returns a conflict. (Backend 6.1-6.4)
- [ ] A write without a request key is rejected without changing data. (Backend 6.4)
- [ ] Exceeding the read or write limit returns 429 with `Retry-After` and does not run the operation. (Backend 6.5)
- [ ] The `/api/v2` contract matches the committed OpenAPI document and existing `/api/...` routes are unchanged. (Backend 5.1-5.2, 7.2)
- [ ] An unsupported API version is rejected with HTTP 400. (Backend 5.1-5.2)

## Open questions

- `docs/architecture.md` does not yet list the v2 route group, idempotency records, rate limits, or link relations. The plan assumes the implementation PR updates the HTTP API table, the domain entities table, and the cross-cutting concerns table in the same change; confirm that is preferred over documenting v2 only through OpenAPI.
- The idempotency filter stores completed business responses (2xx and 4xx) but not 5xx. If the team wants failed server responses replayable too, the record shape needs a retry/attempt state, which the current spec does not require.
