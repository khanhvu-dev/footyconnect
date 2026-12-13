# Entity and database refactor — Specification

> **Scope:** backend model and database only. This story changes the data model so later stories can build on it. It does not add new screens or user-facing behavior.

## Purpose

Replace the old captain/time-slot model with a manager/squad/position/match model that later stories can share. After this story, a team is run by a manager who does not have to play, squad members are players or coaches, positions come from a shared list, match requests are concrete proposals, and an accepted request becomes a match. Existing accounts, users, teams, and members continue to work.

## Problems with the current model

- A team is owned by a `Captain`, and the captain is treated as a squad member. A person can run a team without playing.
- Availability is stored as concrete `TimeSlot` rows, which mixes “when the team prefers to play” with “a specific booked time”.
- A `MatchRequest` points at a `TimeSlot` and a football pitch, so it cannot describe a fresh proposed time.
- `TeamMember` has a composite key and no join/leave fields.
- There is no accepted-match entity; one status field carries the whole lifecycle.
- A player position is a free-text value, and formation positions have no shared list.
- Request status and match status are mixed together.

## What changes

### Teams and managers

- A team has one manager.
- The manager may or may not be a squad member.
- Only the manager can administer the team in later stories.
- A team has a name, match format, and skill level.

### Squad membership

- A team member is an accepted player or coach.
- Squad membership has its own identity, a role, a join time, and an active flag.
- The same person cannot be added to the same team twice.

### Positions

- Player positions come from a shared, seeded position list instead of free text in the new model.
- Each position belongs to a group: Goalkeeper, Defender, Midfielder, or Forward.
- The position list uses a small integer identity key because it is seeded reference data, not user-generated records.
- The shared list is ready for formation slots; formation behavior belongs to the Team management story.
- The profile's preferred position keeps its current free-text value for now and is linked to the shared list in a later Player profile story.

### Availability

- Concrete time slots are removed.
- Preferred times become recurring weekly rules plus date-specific exceptions in a later story.
- This story only removes the old time-slot model; it does not add availability behavior.

### Match requests and matches

- A match request is a proposal for one concrete future window.
- It names the requesting team, the opponent team, the format, an optional note, an expiry, and a request status.
- It does not reference a time slot, an area, or a pitch.
- An accepted request becomes a match.
- A match has its own status and records when it was confirmed or cancelled.
- Pitch selection, pitch availability, and booking belong to later stories.

### Statuses and lookups

- Request statuses are `Pending`, `Accepted`, `Declined`, `Expired`, and `Cancelled`.
- Match statuses are `Scheduled`, `Confirmed`, `Cancelled`, and `Completed`.
- Member roles are `Player` and `Coach`.
- Match formats are 5-a-side, 7-a-side, and 11-a-side.
- User-facing position data uses the shared position list, not an enum.

### Time and concurrency

- Match instants are stored in UTC.
- Recurring preferred times are local wall-clock values in one configured application timezone.
- The product covers one area for now, so teams have no area field and discovery is not filtered by area.
- Teams, requests, and matches carry a concurrency token where the model needs one.
- Database rules prevent duplicate squad members, duplicate pending requests, and overlapping accepted matches.

## What stays the same

- Sign-up, sign-in, and the current user endpoints keep working.
- Existing users, teams, and squad members keep loading after the migration.
- Football pitch data stays available for later stories; it is not linked to match requests yet.
- No screen, navigation, or workflow changes are part of this story.

## Migration

- The existing time-slot table has no data, so it is dropped.
- No time-slot data is backfilled.
- Existing teams keep their manager through the captain-to-manager rename.
- The change ships as one database migration.

## Out of scope

- Preferred-time behavior, discovery, and overlap states (Matchmaking).
- Match-request and match APIs (Matchmaking).
- Formation slots and squad screens (Team management).
- Invitations and notifications (Team management).
- Pitch selection, pitch availability, and booking (Match schedule / Football pitches).
- Profile changes, including linking the preferred position to the shared list (Player profile).
- Frontend work.

## Acceptance

- [ ] The backend builds with the new model and database configuration.
- [ ] One migration applies cleanly to a development database.
- [ ] The old time-slot table is removed and no time-slot data is backfilled.
- [ ] A team is managed by a manager and the manager is not required to be a squad member.
- [ ] Squad membership has its own identity, role, join time, and active flag.
- [ ] The shared position list exists and is seeded.
- [ ] A match request has an opponent, a concrete proposed window, a format, an expiry, and a request status.
- [ ] An accepted request is represented by a match with its own status.
- [ ] Existing users, teams, and squad members still load after the migration.
- [ ] No existing screen changes behavior.
