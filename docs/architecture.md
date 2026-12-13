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
Publish availability -> Find opponent -> Request match -> Choose pitch -> Confirm match -> Play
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

- Registers controllers, CORS, JSON result converters, and OpenAPI.
- Registers persistence (`AddPersistence`), infrastructure (`AddInfrastructure`), and application handlers (`AddHandlers`).
- Configures JWT bearer authentication.
- Applies EF Core migrations on startup.
- Seeds the initial admin user on startup.
- Exposes OpenAPI/Scalar in development.
- Enforces middleware order: CORS -> authentication -> authorization.

## Domain Model

### Entities

`Entity<TKey>` provides `Id`, `CreatedDateTime`, and `UpdatedDateTime`. `TeamMember` is a join entity with a composite key.

| Entity | Key fields (planned/current) | Relationships |
|---|---|---|
| `User` | Email, PasswordHash, UserRole, Name, PreferredPosition | Captains teams; team memberships; receives notifications; invitations |
| `Team` | CaptainId, Name, MatchFormat, SkillLevel | Captain, members, invitations, formation slots, time slots, outgoing match requests |
| `TeamMember` | UserId, TeamId, MemberRole | Links `User` and `Team` (accepted membership) |
| `TeamInvitation` | TeamId, InvitedUserId, InvitedByUserId, Status, RespondedDateTime? | Belongs to team; invited user; invited by captain |
| `TeamFormationSlot` | TeamId, SlotKey, PlayerId?, X, Y, IsGoalkeeper | Belongs to team; optionally assigned to an accepted team member's user |
| `Notification` | UserId, Type, Title, Message, IsRead, RelatedEntityType?, RelatedEntityId? | Belongs to recipient user; may reference invitation/team |
| `TimeSlot` | TeamId, StartTime, EndTime | Belongs to team; has match requests |
| `MatchRequest` | TimeSlotId, RequestingTeamId, FootballPitchId, Status | Belongs to slot, requesting team, and pitch |
| `FootballPitch` | Name | Referenced by match requests |

### Enums

- `UserRole`: `NormalUser`, `Admin`
- `MemberRole`: `Player`, `Captain`
- `SkillLevel`: `Beginner`, `Intermediate`, `Advanced`
- `MatchFormat`: `FiveASide`, `SevenASide`, `ElevenASide`
- `MatchStatus`: `Pending`, `Accepted`, `Rejected`, `Cancelled`, `Finished`
- `TeamInvitationStatus`: `Pending`, `Accepted`, `Declined`, `Cancelled`
- `NotificationType`: `TeamInvitationReceived`, `TeamMemberJoined` (extensible)

### Domain Rules

- A `TimeSlot` represents published team availability.
- A `MatchRequest` represents a challenge from a requesting team against a time slot.
- `MatchRequest.Status` tracks the match lifecycle (`Pending` -> `Accepted`/`Rejected`/`Cancelled`, then `Finished`).
- A match request references a football pitch (`FootballPitchId`).
- A team has one captain and accepted members through `TeamMember`.
- Team invitations are created for existing users (lookup by email). A pending invitation must be accepted before creating a `TeamMember`.
- Only one pending invitation should exist for the same team and invited user.
- `TeamFormationSlot` stores the team formation layout. Slots are created for the team format (5/7/11-a-side) with no player assigned by default.
- A team formation always contains one goalkeeper slot (`IsGoalkeeper=true`) in a fixed goal position; the assigned player may change.
- A player can be assigned to at most one formation slot per team, and only accepted team members can be assigned.

### ERD

```mermaid
erDiagram
    USER ||--o{ TEAM : captains
    USER ||--o{ TEAM_MEMBER : joins
    TEAM ||--o{ TEAM_MEMBER : has
    TEAM ||--o{ TEAM_INVITATION : has
    USER ||--o{ TEAM_INVITATION : invited
    USER ||--o{ TEAM_INVITATION : invited_by
    TEAM ||--o{ TEAM_FORMATION_SLOT : has
    USER o|--o{ TEAM_FORMATION_SLOT : assigned_to
    USER ||--o{ NOTIFICATION : receives

    TEAM ||--o{ TIME_SLOT : publishes
    TIME_SLOT ||--o{ MATCH_REQUEST : receives
    TEAM ||--o{ MATCH_REQUEST : requests
    FOOTBALL_PITCH ||--o{ MATCH_REQUEST : hosts

    USER {
        guid Id PK
        string Email
        string PasswordHash
        enum UserRole
        string Name
        string PreferredPosition
    }

    TEAM {
        guid Id PK
        guid CaptainId FK
        string Name
        enum MatchFormat
        enum SkillLevel
    }

    TEAM_MEMBER {
        guid UserId PK,FK
        guid TeamId PK,FK
        enum MemberRole
    }

    TEAM_INVITATION {
        guid Id PK
        guid TeamId FK
        guid InvitedUserId FK
        guid InvitedByUserId FK
        enum Status
        datetime RespondedDateTime
    }

    TEAM_FORMATION_SLOT {
        guid Id PK
        guid TeamId FK
        string SlotKey
        guid PlayerId FK
        decimal X
        decimal Y
        bool IsGoalkeeper
    }

    NOTIFICATION {
        guid Id PK
        guid UserId FK
        enum Type
        string Title
        string Message
        bool IsRead
        string RelatedEntityType
        guid RelatedEntityId
    }

    TIME_SLOT {
        guid Id PK
        guid TeamId FK
        datetime StartTime
        datetime EndTime
    }

    MATCH_REQUEST {
        guid Id PK
        guid TimeSlotId FK
        guid RequestingTeamId FK
        guid FootballPitchId FK
        enum Status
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
| Authorization | Role/ownership rules are enforced by backend policies/handlers (admin and captain-specific actions). |
| Validation | FluentValidation via application validation behavior before handler execution. |
| Error handling | Application returns `Result`/`Result<T>`; API maps failures to HTTP responses. |
| Persistence | EF Core with SQL Server; migrations applied at startup. |
| Configuration | Options bound from configuration (connection strings, CORS, JWT, admin seed settings). |
| API documentation | OpenAPI + Scalar enabled in development. |

## Design Constraints

- Keep controllers thin; business/use-case logic belongs in application handlers and domain model.
- Keep dependencies pointing inward toward Domain/Application.
- Keep infrastructure concerns (DB, auth plumbing, external services) behind interfaces where appropriate.
- Organize frontend code by feature; keep reusable code in `shared/`.
- Keep this document focused on architecture and structure; detailed endpoint contracts and UI behavior belong in dedicated docs.
