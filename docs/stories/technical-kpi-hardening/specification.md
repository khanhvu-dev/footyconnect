# Technical KPI hardening — Specification

> **Scope:** backend API behavior. This story adds no screens. It exposes a new API version over the refactored team and match model so a client can browse opponents and arrange matches, and it defines the guarantees that version makes. The technical work that proves the KPI list is in the [plan](plan.md).

> **Dependency:** the [Entity and database refactor](../entity-and-database-refactor/) provides the model: a manager-run team, squad members, `PlayerPosition`, concrete `MatchRequest` proposals, and accepted `Match` records. Preferred times and availability rules remain deferred to the Matchmaking story.

> **Delivery cut:** this is the 10-day version. It keeps one working slice for every KPI concept and defers breadth that does not prove a concept. Deferred work is listed under [Out of scope](#out-of-scope).

## Purpose

A manager can browse opponents and arrange a match through a new, stable version of the API that behaves predictably when a request is repeated, when callers send bursts, and when the contract evolves. Everyone already using the current version sees no change.

This is an engineering story rather than a screen story: it is verified through the API and its published contract, not through a page in the app.

## Surfaces

There are no screens. The story adds four client-facing surfaces.

### Discovery list

- A signed-in person can list teams to play against.
- Results can be filtered by team name, skill level, match format, and an optional UTC busy window.
- Each team shows its name, manager, match format, skill level, squad size, and whether it is busy in that window.
- Teams the caller manages are left out.
- Results are paged and sorted by team name.

### Match requests

- A manager can propose a concrete future window to another team.
- A manager can list incoming and outgoing requests for the teams they manage and filter them by status.
- A manager can open one request and see both teams, the proposed window, format, note, status, expiry, and the actions allowed now.
- The opponent manager can accept or decline a pending request.
- The requesting manager can cancel a pending request.
- An accepted request becomes a match shown as **Accepted — time reserved**.
- Declined, expired, and cancelled requests stay readable in history.

### Matches

- A manager can open one match from its accepted request `match` link and see both teams, the window, format, status, and the request it came from.
- Either manager can cancel a scheduled or confirmed match with an optional reason.
- A completed match cannot be cancelled.

A match list and richer match browsing are deferred.

### API contract

- The new version is published separately from the current version.
- Existing routes and responses keep working unchanged.
- The published contract is the reference for clients: additive changes are allowed inside the version, while removing or renaming anything requires a new version.

## Rules

### Discovery

- The list is available to any signed-in person, whether or not they manage a team.
- The name filter matches part of the team name, case-insensitively.
- Skill level and match format filters accept the values teams already use.
- Busy state is calculated from an optional UTC window supplied as `busyFromUtc` and `busyToUtc`; both bounds are required together. Without the window, no busy state is shown.
- A team is busy when it has a scheduled or confirmed match overlapping that UTC window.
- A pending request does not make a team busy.
- Teams without preferred times still appear; preferred times are not part of this story.
- Paging defaults to the first page of 20 teams and never returns more than 50.
- An empty result is a successful, empty page, not an error.

### Creating a request

- Only the manager of the requesting team can create a request for it.
- The two teams must be different and both must exist.
- The proposed window must end after it starts and must be in the future.
- The proposed start must be more than 24 hours away, because that is the latest possible expiry.
- Both teams must use the proposed match format.
- A request expires at the earlier of 3 days after creation or 24 hours before the proposed start.
- A request cannot be created when either team already has a scheduled or confirmed match overlapping the proposed window.
- A duplicate pending request for the same two teams and the same start is rejected, even when two callers submit it at once.
- A new request starts as **Pending** and has no match.
- A successful create returns the request, its address, and its links.

### Request decisions

- Only the opponent manager can accept or decline a pending request.
- Only the requesting manager can cancel a pending request.
- An expired request is shown as **Expired** and cannot be accepted or declined.
- Accepting is blocked when either team already has a scheduled or confirmed match overlapping the proposed window.
- Accepting a request and creating its match happen as one atomic change.
- Accepting automatically declines other pending requests that overlap the accepted window for either team.
- Accepting a request that is no longer pending is rejected; it never creates a second match.
- Declining or cancelling a request changes only that request and never touches existing matches.
- A request's status never moves backwards.

### Match cancellation

- Either manager of the two teams can cancel a scheduled or confirmed match.
- Cancelling sets the match to **Cancelled**, records when and by whom, and stores the optional reason.
- A cancelled match releases the window, so both teams can accept or create another match at that time.
- Cancelling an already cancelled or completed match is rejected.

### Links

- Every request, match, and discovery item includes links to the allowed operations.
- Link relations are: `self`, `team`, `requesting-team`, `opponent-team`, `accept`, `decline`, `cancel`, `match`, `request`, `team-a`, `team-b`, `next`, and `prev`.
- A discovery item always has `team` and never has request actions.
- A request always has `self`, `requesting-team`, and `opponent-team`.
- `accept` and `decline` appear only for the opponent manager when the request is pending and not expired.
- `cancel` appears only for the requesting manager when the request is pending.
- `match` appears only when the request is accepted and its match exists.
- A match always has `self`, `team-a`, `team-b`, and `request`.
- Match `cancel` appears only for a manager of either team when the match is scheduled or confirmed.
- Collections include `self` and, when present, `next` and `prev`.
- A link address is relative and includes no scheme or host.

### Repeat submissions

- Every write carries a client request key of 1 to 128 characters.
- A key belongs to the signed-in person. The stored request records the method, address, and a hash of the body; a repeat replays only when all three match.
- Repeating a write with the same key and request returns the original response once, marked as a replay. The operation does not run twice.
- Reusing a key for a different request is rejected with a conflict and does not run the operation.
- Keys are retained for 24 hours; after that they may be reused.
- A missing or invalid key is rejected before anything changes.

### Request limits

- Reads are limited to 60 per minute per signed-in person.
- Writes are limited to 10 per minute per signed-in person.
- A limited caller is told how long to wait and the operation does not run.
- The limits are configuration values, not constants.

### Versioning and contract

- The new version is addressed separately; existing routes keep working.
- The version's contract is published and checked in, so clients can rely on it.
- Additive changes are allowed inside the version. Removing or renaming a field, status, link relation, or operation requires a new version.
- A request for an unsupported version is rejected.
- Responses keep the existing success/error envelope.

## Fields

### Discovery filters

- **name** — optional part of a team name.
- **skillLevel** — optional team skill level.
- **matchFormat** — optional 5-a-side, 7-a-side, or 11-a-side.
- **busyFromUtc**, **busyToUtc** — optional UTC window for busy state; both are required together.
- **page**, **pageSize** — paging.
- **teamId** — optional caller's team context; that team is excluded. Without it, every team the caller manages is excluded.

### Discovery team

- **id**, **name**, **managerName**, **matchFormat**, **skillLevel**, **memberCount**, **isBusy**.
- **links**.

### Match request

- **id**, **requestingTeam**, **opponentTeam**, **proposedStartUtc**, **proposedEndUtc**, **matchFormat**, **message**, **status**, **expiresAtUtc**, **respondedAtUtc**, **createdAtUtc**.
- **match** — present when accepted.
- **links**.

### Match

- **id**, **teamA**, **teamB**, **startUtc**, **endUtc**, **matchFormat**, **status**, **confirmedAtUtc**, **cancelledAtUtc**, **cancellationReason**.
- **request** — the origin request.
- **links**.

### Request list filters

- **direction** — incoming or outgoing.
- **status** — optional request status.
- **page**, **pageSize** — paging.

### Link

- **address** — relative address of the operation.
- **method** — operation method.
- Links are grouped by relation name.

### Client protocol

- **request key** — the caller-supplied key for repeat protection.
- **replay marker** — present when the response was replayed instead of executed.
- **retry delay** — seconds until a limited caller may retry.

## Out of scope

- Preferred times, availability rules, exceptions, overlap states, and discovery based on preferred times (Matchmaking).
- The Matchmaking screens and every other frontend screen.
- Team create/update, squad management, invitations, formation, and notifications.
- Pitch selection, pitch availability, match confirmation, and booking (Match schedule / Football pitches).
- A match list, calendar, and schedule views; a match is opened from its accepted request for now.
- Match results, ratings, and reliability scores.
- Admin management.
- Replacing or retiring the current API version.
- Changing the entity model; the only added persistence is the record that makes repeat protection work.

## Acceptance

- [ ] A signed-in person can list teams and filter by name, skill level, match format, and an optional UTC busy window.
- [ ] The discovery list excludes the caller's own teams and marks teams busy from scheduled or confirmed matches.
- [ ] Discovery paging defaults to 20 and refuses a page size above 50.
- [ ] A manager can create a request for a future window, and the response includes its address and links.
- [ ] A request created less than 24 hours before its start, in the past, with an invalid window, with different formats, or against a team with an overlapping match is rejected.
- [ ] A duplicate pending request for the same teams and start is rejected, including when submitted at once.
- [ ] A request expires at the earlier of 3 days after creation or 24 hours before the start.
- [ ] Accepting a request atomically creates a scheduled match and declines overlapping pending requests for either team.
- [ ] Accepting an expired, declined, cancelled, or already accepted request is rejected and does not create a second match.
- [ ] A non-manager cannot create, accept, decline, or cancel a request.
- [ ] Either manager can cancel a scheduled or confirmed match, and the window becomes available again.
- [ ] A completed or already cancelled match cannot be cancelled.
- [ ] Request and match responses contain the links allowed for the current person and status.
- [ ] Repeating a write with the same key and request returns the original response once; reusing the key for a different request returns a conflict.
- [ ] A write without a request key is rejected without changing data.
- [ ] Exceeding the read or write limit tells the caller when to retry and does not run the operation.
- [ ] The published contract matches the implementation, and existing routes and responses are unchanged.
- [ ] An unsupported version is rejected.
