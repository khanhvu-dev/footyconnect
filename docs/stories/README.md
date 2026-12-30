# Stories

Each folder is a **story**: one change, with a descriptive name and a short idea. Most stories change what a person can do; a refactor story changes the model or database underneath. A story holds its specification and plan once they are written.

| Story | Idea | Documents |
|---|---|---|
| [Entity and database refactor](entity-and-database-refactor/) | Replace the captain/time-slot model with the manager/squad/position/match model. | [Specification](entity-and-database-refactor/specification.md) · [Plan](entity-and-database-refactor/plan.md) |
| [Account access](account-access/) | A person can sign up, sign in, and stay signed in. | [Specification](account-access/specification.md) · [Plan](account-access/plan.md) |
| [Player profile](player-profile/) | A signed-in person keeps their player details and preferences up to date. | [Specification](player-profile/specification.md) |
| [Team management](team-management/) | A manager creates a team, invites squad members, and sets a formation from the shared position list. | [Specification](team-management/specification.md) · [Plan](team-management/plan.md) |
| [Matchmaking](matchmaking/) | A manager says when the team prefers to play, finds opponents, and arranges matches, with the matching frontend. | [Specification](matchmaking/specification.md) · Plan not written yet |
| [Dashboard overview](dashboard-overview/) | A signed-in person sees upcoming matches and activity at a glance. | Not written yet |
| [Football pitches](football-pitches/) | A signed-in person browses football pitches. | Not written yet |
| [Match schedule](match-schedule/) | A manager chooses a pitch, confirms a match, and sees it on a calendar. | Not written yet |
| [Independent players](independent-players/) | A player finds and joins a match without already being on a team, then records a result. | Not written yet |
| [Pitch booking](pitch-booking/) | A person books a football pitch. | Not written yet |
| [Administration](administration/) | An admin manages the platform. | Not written yet |
| [Notifications](notifications/) | A person receives notifications and activity updates. | Not written yet |
| [Technical KPI hardening](technical-kpi-hardening/) | Prove the refactored model under production concerns: raw SQL discovery, compiled and split queries, transactions, patterns, and a versioned, contract-tested v2 API. | [Specification](technical-kpi-hardening/specification.md) · [Plan](technical-kpi-hardening/plan.md) |
