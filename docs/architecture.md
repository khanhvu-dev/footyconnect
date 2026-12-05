# FootyConnect — Architecture

Structure of the app described in [project-brief.md](project-brief.md) and [footyconnect_mockup.html](footyconnect_mockup.html).

**Core flow:** Publish availability → Find opponent → Request match → Choose pitch → Confirm match → Play

Publishing creates a time slot. Challenging creates a match request from another team against that slot. The pitch is set when the match is confirmed.

## 1. System

Monorepo, two deployable apps, one SQL Server database.

```
Browser (React)
    │  HTTPS, JSON, Bearer JWT
    ▼
FootyConnect.WebAPI          controllers, auth, OpenAPI
    │
    ▼
FootyConnect.Application     commands, queries, validation, DTOs
    │
    ▼
FootyConnect.Domain          entities, enums, repository interfaces
    ▲
FootyConnect.Persistence     EF Core, SQL Server, repositories
FootyConnect.Infrastructure  JWT, password hashing, clock, options
```

`FootyConnect.CrossCuttingConcerns` holds shared abstractions used by more than one layer, including the clock.

## 2. Backend

Clean Architecture. Dependencies point inward: WebAPI → Application → Domain. Persistence and Infrastructure implement Domain interfaces and are composed in `Program.cs`.

```
FootyConnect.Domain               entities, enums, repository interfaces
FootyConnect.CrossCuttingConcerns shared abstractions
FootyConnect.Application          CQRS commands/queries, handlers, DTOs, validation
FootyConnect.Infrastructure       JWT, password hashing, options, clock
FootyConnect.Persistence          EF Core, configurations, migrations, repositories
FootyConnect.WebAPI               controllers, middleware, seeding, Program.cs
```

Request path:

1. A controller maps the HTTP body to a command or query.
2. `Dispatcher` runs FluentValidation, then the matching handler.
3. Handlers return `Result` / `Result<T>`. Controllers map failures to HTTP status codes.
4. Handlers use repositories and `IUnitOfWork`.

Startup applies EF migrations and seeds the admin user. Passwords are PBKDF2 hashes. Authentication is JWT bearer, and `UseAuthentication` runs before `UseAuthorization`.

Authorization:

- Authenticated user: own profile, own teams, publishing slots, challenging, browsing pitches and open slots.
- Captain of a team: update that team, manage its members, accept or reject challenges on its slots, confirm the pitch.
- Admin: manage users, teams, pitches, and reports. Pitch creation is admin-only. Pitch listing is public.

## 3. Domain

`Entity<T>` supplies the id and created timestamp. `TeamMember` is the join entity and is not an `Entity`.

| Entity | Fields | Relations |
|---|---|---|
| User | Email, PasswordHash, UserRole, Name, PreferredPosition, SkillLevel, Location, Phone | Captains teams; memberships |
| Team | CaptainId, Name, Area, MatchFormat, SkillLevel, Rating | Members, time slots, outgoing match requests |
| TeamMember | UserId + TeamId (composite key), MemberRole | User, Team |
| TimeSlot | TeamId, StartTime, EndTime, MatchFormat, Area, Note | Team, match requests |
| MatchRequest | TimeSlotId, RequestingTeamId, FootballPitchId (optional), Status, Note | Slot, requesting team, pitch |
| FootballPitch | Name, Area, MatchFormats, PricePerHour (VND) | Match requests |

Enums: `UserRole` (NormalUser, Admin), `MemberRole` (Player, Captain), `SkillLevel` (Beginner, Intermediate, Advanced), `MatchFormat` (FiveASide, SevenASide, ElevenASide), `MatchStatus` (Pending, Accepted, Rejected, Cancelled, Finished).

The publish dialog’s date and time window are `StartTime` and `EndTime`. Its team is `TeamId`. UI labels for format are 5-a-side, 7-a-side, and 11-a-side.

Status:

```
Pending  → Accepted      challenger or slot owner agrees
Pending  → Rejected      slot owner declines
Pending | Accepted → Cancelled
Accepted, pitch set → shown as Confirmed
Accepted → Finished      after the match, with a result
```

One slot has at most one accepted request. A published slot has no opponent and no pitch. `FootballPitchId` is null until confirmation.

A player who is not on a team has a player-to-match membership, separate from `TeamMember`. Notifications and the Overview activity feed are a feed of domain events. An external booking stores a provider reference on the confirmed match. The pitch map is a view of `FootballPitch`, not a separate entity.

## 4. HTTP API

```
POST   /api/users/register
POST   /api/users/login
GET    /api/users/me
PUT    /api/users/me

GET    /api/football-pitches
POST   /api/football-pitches

POST   /api/teams
PUT    /api/teams/{id}
GET    /api/teams/my
GET    /api/teams/{id}
GET    /api/teams/{id}/members
POST   /api/teams/{id}/members
PUT    /api/teams/{id}/members/{userId}

POST   /api/time-slots
GET    /api/time-slots/search          text, skill, format, day, area
PUT    /api/time-slots/{id}
DELETE /api/time-slots/{id}

POST   /api/match-requests
POST   /api/match-requests/{id}/accept
POST   /api/match-requests/{id}/reject
POST   /api/match-requests/{id}/cancel
POST   /api/match-requests/{id}/confirm    body: footballPitchId
GET    /api/match-requests/mine
```

Search with no matches is an empty list. Errors use the `Result` payload: validation is 400, missing entities are 404, unauthenticated calls are 401, and forbidden captain or admin actions are 403.

## 5. Frontend

React 19, TypeScript, Vite, Tailwind 4, shadcn/ui, React Router, TanStack Query, axios.

```
src/
├── components/          feature components
│   └── ui/              shadcn primitives
├── context/             auth context (user, token, login, logout)
├── hooks/
├── lib/                 utils, token storage, query client
├── pages/               one page per route
├── routes/              router, RequireAuth
├── services/
│   ├── api/             axios calls
│   ├── mutations/
│   └── queries/
└── types/
```

The shell is a fixed sidebar, a top bar (area, notifications, avatar), and a page content region. On a narrow viewport the sidebar becomes a bottom nav.

| Route | Screen | Contents |
|---|---|---|
| `/login`, `/register` | Sign-in, sign-up | Public, outside the shell |
| `/`, `/dashboard` | Overview | Stats, upcoming matches, activity, publish and discover actions |
| `/discover` | Find matches | Search, skill, format, day; opponent cards; Challenge |
| `/teams`, `/teams/:id` | My teams | Squad list, create team, members, availability |
| `/schedule` | Schedule | Month calendar and the Overview upcoming list |
| `/pitches` | Football pitches | Search, format, price band, details, map |
| `/profile` | My profile | Name, email, position, skill, location, phone |

Publish is a dialog on Overview, Discover, and Schedule and creates a time slot. Challenge creates a match request. Routes under `RequireAuth` require a session. The axios client sends the bearer token and clears the session on 401.

Server state is React Query. Auth state is React context plus local storage. Accepted requests with a pitch render as Confirmed. Pending stays Pending. Rejected and Cancelled are omitted from the upcoming list.
