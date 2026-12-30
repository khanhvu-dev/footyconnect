# Architecture

## Purpose

This document describes the current structure of FootyConnect: system boundaries, backend/frontend composition, core domain model, and key runtime flows. It is a structural reference, not an API specification or screen-by-screen UI spec.

Product context: [project-brief.md](project-brief.md). UI reference: [footyconnect_mockup.html](footyconnect_mockup.html).

## System Context

FootyConnect is a web application for organizing amateur football matches. It consists of a React SPA, an ASP.NET Core Web API, and a SQL Server database.

```text
+----------------------+      HTTPS / JSON / JWT      +-------------------------+
| footyconnect-fe      | ---------------------------> | footyconnect-be         |
| React SPA (Vite)     |                              | FootyConnect.WebAPI     |
+----------------------+                              +------------+------------+
                                                                   |
                                                                   | EF Core
                                                                   v
                                                      +-------------------------+
                                                      | SQL Server              |
                                                      | FootyConnectDb          |
                                                      +-------------------------+
```

Core domain flow:

```text
Set preferred times -> Find opponent -> Request match -> Accept -> Play
```

## Repository Structure

```text
footyconnect/
├── docs/                  Product and engineering documentation
├── footyconnect-be/       .NET backend
│   ├── FootyConnect.slnx
│   └── src/
│       ├── FootyConnect.Domain/
│       ├── FootyConnect.Application/
│       ├── FootyConnect.CrossCuttingConcerns/
│       ├── FootyConnect.Infrastructure/
│       ├── FootyConnect.Persistence/
│       └── FootyConnect.WebAPI/
└── footyconnect-fe/       React frontend
    └── src/
        ├── app/
        ├── features/
        ├── shared/
        ├── hooks/
        └── assets/
```

## Backend Architecture

### Architectural Style

The backend uses a Clean Architecture / layered structure. Source dependencies point inward.

```text
Presentations
  FootyConnect.WebAPI
        |
        v
Core
  FootyConnect.Application  ->  FootyConnect.Domain
        ^                         ^
        |                         |
Infrastructure
  FootyConnect.Infrastructure
  FootyConnect.Persistence

Cross-cutting
  FootyConnect.CrossCuttingConcerns (shared abstractions)
```

### Projects

| Project | Responsibility |
|---|---|
| `FootyConnect.Domain` | Core business model: entities, enums, repository interfaces. |
| `FootyConnect.Application` | Use cases and application pipeline: commands/queries, handlers, DTOs, validation, dispatcher, `Result` types. |
| `FootyConnect.CrossCuttingConcerns` | Shared abstractions used across layers (e.g. `IDateTimeProvider`). |
| `FootyConnect.Infrastructure` | Technical services: JWT, password hashing, options, date/time provider. |
| `FootyConnect.Persistence` | EF Core `DbContext`, entity configurations, migrations, repository implementations. |
| `FootyConnect.WebAPI` | HTTP entry point: controllers, auth configuration, OpenAPI/Scalar, seeding, composition root. |

### Request Flow

```text
HTTP Request
  -> Controller
  -> Dispatcher
  -> ValidationBehavior (FluentValidation)
  -> Command/Query Handler
  -> Repository / IUnitOfWork
  -> Result / Result<T>
  -> Controller -> HTTP Response
```

Notes:
- Controllers map transport models to commands/queries and map `Result` failures to HTTP responses.
- Handlers contain use-case orchestration and depend on domain/application abstractions.
- Persistence and infrastructure implement abstractions; they do not own domain rules.

### Composition and Runtime

`FootyConnect.WebAPI/Program.cs` is the composition root.

- Registers controllers, CORS, JSON result converters, API versioning, rate limiting, and versioned OpenAPI.
- Registers persistence (`AddPersistence`), infrastructure (`AddInfrastructure`), application handlers (`AddHandlers`), the scoped idempotency filter, and the keyed discovery cache.
- Configures JWT bearer authentication.
- Applies EF Core migrations on startup.
- Seeds the initial admin user on startup.
- Expires pending match requests lazily when they are read, listed, or accepted; there is no hosted expiry service.
- Exposes OpenAPI/Scalar in development, including `/openapi/v2.json`.
- Enforces middleware order: CORS -> authentication -> rate limiting -> authorization.

### HTTP API

Controllers are thin and delegate to the dispatcher. Route groups:

| Area | Route prefix | Controller |
|---|---|---|
| Users | `/api/users` | `UsersController` |
| Football pitches | `/api/football-pitches` | `FootballPitchesController` |
| Teams | `/api/teams` | `TeamsController` |
| Team availability | `/api/teams/{teamId}/availability` | `TeamAvailabilityController` |
| Team invitations | `/api/team-invitations` | `TeamInvitationsController` |
| Matchmaking | `/api/matchmaking` | `MatchmakingController` |
| Match requests | `/api/match-requests` | `MatchRequestsController` |
| Matches | `/api/matches` | `MatchesController` |
| Notifications | `/api/notifications` | `NotificationsController` |

Version 2 route groups:

| Area | Route prefix | Controller |
|---|---|---|
| Discovery | `/api/v2/discovery` | `DiscoveryV2Controller` |
| Match requests | `/api/v2/match-requests` | `MatchRequestsV2Controller` |
| Matches | `/api/v2/matches` | `MatchesV2Controller` |

The v2 routes are authorized, return relative HATEOAS links, rate-limit reads and writes per signed-in user, and require an `Idempotency-Key` on writes. The v2 OpenAPI contract is committed at `footyconnect-be/tests/FootyConnect.IntegrationTests/Contracts/openapi.v2.json` and checked by `ContractTests`. `UsersController` and `FootballPitchesController` remain version-neutral.

Detailed request and response contracts belong in the story specifications and OpenAPI.

## Domain Model

### Entities

`Entity<TKey>` provides `Id`, `CreatedAtUtc`, and `UpdatedAtUtc`. `TeamMember` is a join entity with a surrogate key and a unique `(TeamId, UserId)` pair.

| Entity | Key fields (planned/current) | Relationships |
|---|---|---|
| `User` | Email, PasswordHash, UserRole, Name, PreferredPosition, SkillLevel, PhoneNumber, Location | Manages teams; team memberships; receives notifications; invitations |
| `Team` | ManagerId, Name, MatchFormat, SkillLevel | Manager, members, invitations, formation slots, availability rules/exceptions, outgoing/incoming match requests, matches |
| `TeamMember` | Id, TeamId, UserId, MemberRole, JoinedAtUtc, IsActive | Links `User` and `Team` (accepted squad membership) |
| `TeamInvitation` | TeamId, InvitedUserId, InvitedByUserId, Status, ExpiresAtUtc, RespondedAtUtc? | Belongs to team; invited user; invited by manager |
| `TeamFormationSlot` | TeamId, PlayerPositionId, TeamMemberId?, X, Y | Belongs to team; references a `PlayerPosition`; optionally assigned to an accepted team member |
| `PlayerPosition` | Id (int identity), Code, Name, PositionGroup, SortOrder | Lookup of formation positions; referenced by formation slots |
| `Notification` | UserId, Type, Title, Message, IsRead, ReadAtUtc?, RelatedEntityType?, RelatedEntityId? | Belongs to recipient user; may reference invitation/team |
| `TeamAvailabilityRule` | TeamId, DayOfWeek, StartTime, EndTime, ValidFrom?, ValidUntil? | Recurring preferred window for a team |
| `TeamAvailabilityException` | TeamId, Date, Type, StartTime?, EndTime?, Note? | Date override for a team's preferred times |
| `MatchRequest` | RequestingTeamId, OpponentTeamId, ProposedStartUtc, ProposedEndUtc, MatchFormat, Message?, Status, ExpiresAtUtc, RespondedAtUtc?, RespondedByUserId? | Requesting team, opponent team; becomes a match |
| `Match` | MatchRequestId, TeamAId, TeamBId, StartUtc, EndUtc, MatchFormat, Status, ConfirmedAtUtc?, CancelledAtUtc?, CancelledByUserId? | Origin request; two teams |
| `FootballPitch` | Name | Exists for the later pitch stories; not linked to match requests yet |
| `IdempotencyRecord` | UserId, Key, Method, Path, RequestHash, StatusCode, ContentType?, ResponseBody, ExpiresAtUtc | Scoped to the signed-in user and request key; unique `(UserId, Key)` index |

`TimeSlot` is removed. Preferred times are recurring rules, not concrete published slots.

Availability is **deferred**: `TeamAvailabilityRule`, `TeamAvailabilityException`, `AvailabilityExceptionType`, `AvailabilityOverlapState`, and `TeamAvailabilityCalculator` are documented here for the later phase and are not part of the current migration.

### Enums

- `UserRole`: `NormalUser`, `Admin`
- `MemberRole`: `Player`, `Coach`
- `PositionGroup`: `Goalkeeper`, `Defender`, `Midfielder`, `Forward`
- `SkillLevel`: `Beginner`, `Intermediate`, `Advanced`
- `MatchFormat`: `FiveASide`, `SevenASide`, `ElevenASide`
- `MatchRequestStatus`: `Pending`, `Accepted`, `Declined`, `Expired`, `Cancelled`
- `MatchStatus`: `Scheduled`, `Confirmed`, `Cancelled`, `Completed`
- `TeamInvitationStatus`: `Pending`, `Accepted`, `Declined`, `Cancelled`, `Expired`
- `AvailabilityExceptionType`: `Unavailable`, `ExtraTime`
- `AvailabilityOverlapState`: `BothFree`, `TheyAreFree`, `YouAreFree`, `NeitherFree`, `NoPreferredTimes`
- `NotificationType`: `TeamInvitationReceived`, `TeamMemberJoined` (extensible)

### Lookup Tables

Lookup tables are seeded, user-facing lists. They are not enums because the values can grow or be managed without code changes.

- `PlayerPosition`: `Id` (int identity), `Code`, `Name`, `PositionGroup`, `SortOrder`. `PositionGroup` is `Goalkeeper`, `Defender`, `Midfielder`, or `Forward`; the goalkeeper rule checks the `Goalkeeper` group instead of a magic code. It is a small seeded lookup, so it uses an integer identity key instead of a Guid. Seeded with the entity and database refactor; `TeamFormationSlot` will reference it when the Team management story adds formation slots.

### Domain Services

`TeamAvailabilityCalculator` (planned) expands recurring rules and date exceptions into preferred windows for a date range and evaluates overlap against a proposed time or another team's preferred windows.

### Domain Rules

- A team has one manager (`Team.ManagerId`). The manager may or may not be a squad member. Only the manager can update the team, invite members, manage the formation, set preferred times, and send, accept, decline, or cancel match requests.
- `TeamMember` represents accepted squad membership. A user can be a member of many teams; a team can have many members. `MemberRole` is `Player` or `Coach`.
- Preferred times are recurring weekly windows (`TeamAvailabilityRule`) plus date overrides (`TeamAvailabilityException`). They are advisory: they do not block a match request.
- Preferred windows for the same team must not overlap. A date exception overrides the recurring windows for that date.
- `MatchRequest` is a proposal for a concrete future window. It references a requesting team and an opponent team. It does not reference a `TimeSlot`, a pitch, or an area; pitch selection belongs to the later match schedule and pitch stories.
- A pending request expires after 3 days or 24 hours before the proposed start, whichever is earlier. Expired requests cannot be accepted.
- Accepting a request creates a `Match` with status `Scheduled` (time reserved) and automatically declines other pending requests that overlap for either team.
- A team cannot have two accepted or confirmed matches that overlap in time. The accept operation runs in a serializable transaction and checks overlaps for both teams.
- A match becomes `Confirmed` only after the match schedule story confirms it. Pitch selection, pitch availability, and booking belong to the Match schedule and Football pitches stories.
- The product covers one area for now, so teams have no area field and discovery is not filtered by area. Adding areas later is a separate story.
- A match request must use a match format supported by both teams.
- A team invitation is created for an existing user. A pending invitation must be accepted before creating a `TeamMember`. Only one pending invitation may exist for the same team and invited user.
- `TeamFormationSlot` stores the formation layout and references a `PlayerPosition` row. Slots are created for the team format with no player assigned by default. A formation always contains a slot whose position is the goalkeeper; the assigned player may change. A `TeamMember` can occupy at most one slot per team.
- `PlayerPosition` is a seeded lookup table created with the entity and database refactor. Formation slots will reference it when the Team management story adds them; moving `User.PreferredPosition` from its current string field to a `PlayerPosition` foreign key is deferred to the Player profile story.
- Match instants are stored in UTC. Recurring preferred times are local wall-clock values interpreted in one configured application timezone (`Asia/Ho_Chi_Minh` by default) for the current single-region scope.

### ERD

```mermaid
erDiagram
    USER ||--o{ TEAM : manages
    USER ||--o{ TEAM_MEMBER : joins
    TEAM ||--o{ TEAM_MEMBER : has
    TEAM ||--o{ TEAM_INVITATION : has
    USER ||--o{ TEAM_INVITATION : invited
    USER ||--o{ TEAM_INVITATION : invited_by
    TEAM ||--o{ TEAM_FORMATION_SLOT : has
    TEAM_MEMBER o|--o| TEAM_FORMATION_SLOT : assigned_to
    PLAYER_POSITION ||--o{ TEAM_FORMATION_SLOT : labels
    USER ||--o{ NOTIFICATION : receives

    TEAM ||--o{ TEAM_AVAILABILITY_RULE : defines
    TEAM ||--o{ TEAM_AVAILABILITY_EXCEPTION : overrides
    TEAM ||--o{ MATCH_REQUEST : sends
    TEAM ||--o{ MATCH_REQUEST : receives
    MATCH_REQUEST ||--o| MATCH : becomes
    TEAM ||--o{ MATCH : plays_as_a
    TEAM ||--o{ MATCH : plays_as_b

    USER {
        guid Id PK
        string Email
        string PasswordHash
        enum UserRole
        string Name
        string PreferredPosition
        enum SkillLevel
        string PhoneNumber
        string Location
    }

    TEAM {
        guid Id PK
        guid ManagerId FK
        string Name
        enum MatchFormat
        enum SkillLevel
    }

    TEAM_MEMBER {
        guid Id PK
        guid TeamId FK
        guid UserId FK
        enum MemberRole
        datetime JoinedAtUtc
        bool IsActive
    }

    TEAM_INVITATION {
        guid Id PK
        guid TeamId FK
        guid InvitedUserId FK
        guid InvitedByUserId FK
        enum Status
        datetime ExpiresAtUtc
        datetime RespondedAtUtc
    }

    TEAM_FORMATION_SLOT {
        guid Id PK
        guid TeamId FK
        guid PlayerPositionId FK
        guid TeamMemberId FK
        decimal X
        decimal Y
    }

    PLAYER_POSITION {
        int Id PK
        string Code
        string Name
        enum PositionGroup
        int SortOrder
    }

    NOTIFICATION {
        guid Id PK
        guid UserId FK
        enum Type
        string Title
        string Message
        bool IsRead
        datetime ReadAtUtc
        string RelatedEntityType
        guid RelatedEntityId
    }

    TEAM_AVAILABILITY_RULE {
        guid Id PK
        guid TeamId FK
        string DayOfWeek
        time StartTime
        time EndTime
        date ValidFrom
        date ValidUntil
    }

    TEAM_AVAILABILITY_EXCEPTION {
        guid Id PK
        guid TeamId FK
        date Date
        enum Type
        time StartTime
        time EndTime
        string Note
    }

    MATCH_REQUEST {
        guid Id PK
        guid RequestingTeamId FK
        guid OpponentTeamId FK
        datetime ProposedStartUtc
        datetime ProposedEndUtc
        enum MatchFormat
        enum Status
        datetime ExpiresAtUtc
        datetime RespondedAtUtc
    }

    MATCH {
        guid Id PK
        guid MatchRequestId FK
        guid TeamAId FK
        guid TeamBId FK
        datetime StartUtc
        datetime EndUtc
        enum MatchFormat
        enum Status
        datetime ConfirmedAtUtc
        datetime CancelledAtUtc
    }

    FOOTBALL_PITCH {
        guid Id PK
        string Name
    }
```

## Frontend Architecture

### Architectural Style

The frontend is a React 19 + TypeScript SPA built with Vite. It uses a feature-oriented structure with shared modules for cross-cutting UI and infrastructure code.

### Main Technologies

- React Router for routing
- TanStack Query for server state
- Axios for HTTP requests
- Tailwind CSS and shadcn/ui for UI

### Application Structure

```text
src/
├── app/                 App composition and router
├── features/            Feature modules
│   └── auth/            Example: pages, routes, context, services, types
├── shared/              Cross-feature code
│   ├── api/             Axios client and API error handling
│   ├── lib/             Shared utilities (e.g. query client)
│   ├── ui/              Reusable UI primitives
│   ├── pages/           Shared pages (e.g. placeholder)
│   └── types/           Shared API/types
├── hooks/               Shared hooks
└── assets/              Static assets
```

### State and Data Flow

- `main.tsx` composes global providers: `QueryClientProvider` and `AuthProvider`.
- Server state is managed by TanStack Query.
- Authentication state is managed by React context and persisted in local storage.
- The shared Axios client attaches the bearer token to requests.
- On unauthorized API responses (`401`) for authenticated requests, local auth state is cleared and the user is redirected to login.
- Route access is controlled by feature routing guards (`RequireAuth`).

## Cross-Cutting Concerns

| Concern | Approach |
|---|---|
| Authentication | JWT bearer tokens; frontend stores session and sends `Authorization: Bearer <token>`. |
| Authorization | Role/ownership rules are enforced by backend policies/handlers (admin and team-manager-specific actions). |
| Validation | FluentValidation via application validation behavior before handler execution. |
| Error handling | Application returns `Result`/`Result<T>`; API maps failures to HTTP responses. |
| Idempotency | v2 writes require an `Idempotency-Key`; matching repeats replay the stored response with `Idempotent-Replay: true`, conflicting reuse returns `409`, and records expire on read after 24 hours. |
| Rate limiting | Fixed-window `v2-read` (60/min) and `v2-write` (10/min) policies partitioned by user id, with `429` and `Retry-After` from `RateLimitingOptions`. |
| API versioning and links | URL-segment versioning with `2.0` as default; v2 responses include relative HATEOAS links derived from role and status. |
| Discovery cache | Keyed `IDiscoveryCache` decorates the discovery feed handler; write handlers invalidate it. |
| Persistence | EF Core with SQL Server; retrying execution strategy, single-query default splitting with split match detail, compiled lookups, and migrations applied at startup. |
| Time handling | Match instants are stored in UTC. Recurring preferred times are local wall-clock values evaluated in one configured application timezone (`Asia/Ho_Chi_Minh` by default). |
| Configuration | Options bound from configuration (connection strings, CORS, JWT, admin seed settings, discovery cache/paging, match-request expiry, rate limits, idempotency, application timezone). |
| API documentation | OpenAPI + Scalar enabled in development, with a committed v2 contract snapshot verified by integration tests. |

## Design Constraints

- Keep controllers thin; business/use-case logic belongs in application handlers and domain model.
- Keep dependencies pointing inward toward Domain/Application.
- Keep infrastructure concerns (DB, auth plumbing, external services) behind interfaces where appropriate.
- Organize frontend code by feature; keep reusable code in `shared/`.
- Keep this document focused on architecture and structure; detailed endpoint contracts and UI behavior belong in dedicated docs.
