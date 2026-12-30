# Entity and database refactor — Implementation plan

## Source
- Specification: [specification.md](specification.md)
- Architecture: [../../architecture.md](../../architecture.md) - Backend Architecture (Projects, Request Flow, Composition and Runtime, HTTP API), Domain Model (Entities, Enums, Lookup Tables, Domain Rules, ERD), Cross-Cutting Concerns (Time handling).

## Immediate scope
This branch is the **entity and database refactor only**. It updates the team, squad, player-position, match-request, and match model so later stories and the KPI work have a stable model to target. Matchmaking behavior (preferred times, discovery, request and match APIs), team formation, invitations, notifications, and the matching frontend belong to separate stories.

## Backend
### Phase 0 — entity and database changes
1. **Domain (`FootyConnect.Domain/Enums`) - align the core enums.** Add `MatchFormat.cs` (`FiveASide`, `SevenASide`, `ElevenASide`) and `MatchRequestStatus.cs` (`Pending`, `Accepted`, `Declined`, `Expired`, `Cancelled`). Replace `MatchStatus.cs` with `Scheduled`, `Confirmed`, `Cancelled`, `Completed`. Update `MemberRole.cs` to `Player`, `Coach`. Do not add the availability enums yet.
2. **Domain (`FootyConnect.Domain/Entities`) - update the team, squad, and match model.** Update `Team.cs`: replace `CaptainId`/`Captain` with `ManagerId`/`Manager`; add `MatchFormat` and `SkillLevel`; remove `TimeSlots`; add `OutgoingMatchRequests`, `IncomingMatchRequests`, `MatchesAsTeamA`, and `MatchesAsTeamB`; add `RowVersion`. Update `User.cs`: replace `CaptainTeams` with `ManagedTeams`. Update `TeamMember.cs`: inherit `Entity<Guid>`, add `Id`, `TeamId`, `UserId`, `MemberRole`, `JoinedAtUtc`, `LeftAtUtc?`, and `IsActive`. Add `PlayerPosition.cs` (`Id` int identity, `Code`, `Name`, `PositionGroup`, `SortOrder`) as the shared position lookup, using `Enums/PositionGroup.cs` (`Goalkeeper`, `Defender`, `Midfielder`, `Forward`). Update `MatchRequest.cs`: remove `TimeSlotId`/`TimeSlot`; add `OpponentTeamId`/`OpponentTeam`, `ProposedStartUtc`, `ProposedEndUtc`, `MatchFormat`, `Message?`, `ExpiresAtUtc`, `RespondedAtUtc?`, `RespondedByUserId?`, `RequestedByUserId?`, and `RowVersion`; use `MatchRequestStatus`. Add `Match.cs` (`MatchRequestId`, `TeamAId`, `TeamBId`, `StartUtc`, `EndUtc`, `MatchFormat`, `Status`, `ConfirmedAtUtc?`, `CancelledAtUtc?`, `CancelledByUserId?`, `CancellationReason?`, `RowVersion`). Delete `TimeSlot.cs`. Do not add an area field, a preferred pitch, a pitch FK, or `TeamFormationSlot`; those belong to later stories.
3. **Persistence (`FootyConnect.Persistence/DbConfigurations`) - EF Core model.** Update `TeamConfiguration.cs` for `ManagerId`, `Name`, `MatchFormat`, `SkillLevel`, and `RowVersion`. Update `TeamMemberConfiguration.cs` for the surrogate key, `MemberRole`, `JoinedAtUtc`, and unique `(TeamId, UserId)`. Add `PlayerPositionConfiguration.cs` with a unique `Code`, an integer identity key, and seed data for the shared positions. Add `MatchConfiguration.cs` (unique `MatchRequestId`, two team FKs, status conversion, overlap indexes, `EndUtc > StartUtc`, `TeamAId <> TeamBId`). Update `MatchRequestConfiguration.cs` for the two team FKs, status conversion, duplicate-pending filtered unique index, and overlap indexes. Do not configure a pitch relationship yet.
4. **Persistence (`FootyConnect.Persistence`) - DbContext and migration.** Update `FootyConnectDbContext.cs` `DbSet`s: remove `TimeSlots`; add `PlayerPositions` and `Matches`. Add one migration under `Migrations/` that renames `Teams.CaptainId` to `ManagerId`, recreates `MatchRequests` with the new proposal shape, adds `PlayerPositions` and `Matches`, and changes `TeamMembers` to the surrogate key plus unique `(TeamId, UserId)` index. `TimeSlots` is dropped and `MatchRequests` is recreated; both have no shipped data, so no backfill is needed. Existing `Teams` rows keep their manager, and `TeamMembers` rows get a generated `Id` during the migration.
5. **Build and verify.** Run `dotnet build` for the backend solution, add the migration, apply it to a clean development database, and verify that existing users, teams, and members still load.

### Deferred
- `TeamAvailabilityRule`, `TeamAvailabilityException`, `AvailabilityExceptionType`, `AvailabilityOverlapState`, and `TeamAvailabilityCalculator`.
- `GetTeamAvailability` / `SetTeamAvailability` handlers and `TeamAvailabilityController`.
- Discovery queries and overlap-state calculation.
- `MatchRequest` create/list/accept/decline/cancel handlers and `MatchRequestsController`.
- `Match` list/get/cancel handlers and `MatchesController`.
- Expiry command and hosted service.
- `TeamFormationSlot`, invitations, and notifications.
- Matchmaking behavior and its frontend (separate Matchmaking story).
- KPI hardening, tests, and the application timezone configuration.

## KPI handoff
The new schema is the target model for the KPI work. The old KPI plan's `TimeSlot` / "Match Availability v2" assumption is replaced by this model.

- **Complex query / raw SQL** — discovery feed over `Teams`, `TeamMembers`, `PlayerPositions`, `MatchRequests`, and `Matches` with format, skill, date, and status filters.
- **Compiled queries** — team detail, match request by id, and overlapping-match lookups.
- **Split queries** — team with members and matches; match with both teams.
- **Connection resiliency** — `EnableRetryOnFailure` in `AddPersistence`.
- **Repository / unit of work** — refactor `Repository<,>` and add transaction support for match acceptance.
- **Keyed DI / decorator / factory** — apply to password hashing, discovery caching, and match-request creation.
- **REST patterns** — v2 match-request and match endpoints for HATEOAS, versioning, rate limiting, idempotency keys, and contract tests.

Because availability is deferred, use the match-request/discovery model as the KPI vehicle, not the Matchmaking story. The KPI work is planned in [Technical KPI hardening](../technical-kpi-hardening/plan.md).

## Done when
- [ ] The backend builds with the new entities and configurations. (Backend 1-3)
- [ ] One migration applies cleanly to a development database. (Backend 4-5)
- [ ] `TimeSlots` is removed and `Matches` exists. (Backend 2-4)
- [ ] `PlayerPositions` exists and is seeded with the shared position list. (Backend 1-4)
- [ ] `Team.ManagerId` replaces `Team.CaptainId`; the manager is not required to be a `TeamMember`. (Backend 2-4)
- [ ] `MatchRequest` has the opponent team, proposed time window, format, expiry, and request status. (Backend 2-4)
- [ ] `TeamMember` has a surrogate key and a unique `(TeamId, UserId)` index. (Backend 2-4)
- [ ] Existing users, teams, and members still load after the migration. (Backend 5)

## Decisions
- **Time-slot data.** `TimeSlots` is empty, so the migration drops it without a backfill.
- **Match-request data.** `MatchRequests` is recreated rather than reshaped in place, because the old rows have no opponent team and cannot be converted. The table has no shipped data, so nothing is lost.
- **Existing squad rows.** `TeamMembers` rows get a generated `Id`, `IsActive = true`, and a `JoinedAtUtc` from the migration so the new key is valid.
- **`Match` in the first migration.** `Match` is included in this change because the KPI work needs the accepted-match model.
- **Manager transfer.** Deferred to the Team management story.
- **Multiple managers.** Out of scope; each team has exactly one manager (`Team.ManagerId`).
- **Player positions.** `PlayerPosition` is included in this refactor and seeded. `TeamFormationSlot` still belongs to the Team management story.

## Notes
- `PlayerPosition` is created and seeded in this refactor. `TeamFormationSlot` is deferred to the Team management story; when it lands it references `PlayerPositionId`, with `X`/`Y` stored separately as normalized percentages. `User.PreferredPosition` keeps its current string field for now; switching it to `PlayerPosition` is deferred to the Player profile story.
- Availability is deferred: do not add `TeamAvailabilityRule`, `TeamAvailabilityException`, or the availability calculator until that story starts.
- Formation slots are deferred to the Team management story. When added, store `X`/`Y` as normalized percentages (`decimal(5,2)`, 0-100) and `TeamMemberId` (nullable) rather than a user id.
- The product covers one area for now. Do not add `Team.Area`, an area filter, or an area lookup.
- Preferred pitch and pitch linking are deferred to the Match schedule and Football pitches stories. Do not add `MatchRequest.PreferredPitchId` or `Match.PitchId` yet.
