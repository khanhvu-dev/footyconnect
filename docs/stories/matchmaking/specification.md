# Matchmaking — Specification

> **Name:** this story is called **Matchmaking**. "Discover" is the name of the browse screen inside it, not the story.

> **Scope:** behavior and the screens it needs. This story covers the matching backend and frontend. The entity and database refactor lands first and provides the shared model.

> **Status:** planned for a later phase. No plan is written yet.

## Purpose

A team manager can record when the team prefers to play, find opponents whose preferred times overlap, and arrange a match by sending a request for a concrete time. Preferred times are advisory: a manager may request any future time, and an accepted request reserves that time for both teams. The manager does not have to be a squad member.

## Screens

### Manage team — Preferred times

- The manager can open **Preferred times** from the team management screen.
- The manager sees the team's recurring preferred windows. Each window shows the day of the week, start time, end time, and the date range it applies to.
- The manager can add, change, and remove preferred windows.
- The manager can add an exception for a specific date: either **Unavailable** or an **Extra time** window with its own start and end time.
- The manager can remove an exception.
- After saving, the team's preferred times are updated for future discovery and match suggestions.
- Only the manager can edit preferred times. Squad members can view them.
- If the team has no preferred times, the screen shows an empty state explaining that the team can still receive match requests.

### Find matches

- A signed-in person can browse teams looking for a match.
- The person can filter by team name, skill level, match format, and a date or date range.
- Each team card shows the team name, match format, skill level, member count, and preferred times for the selected date range.
- When the person selects a team they manage or belong to, each opponent card shows one of these overlap states:
  - **Both free** — the proposed time is within both teams' preferred times.
  - **They are free** — the opponent is free, but the person's team is not.
  - **You are free** — the person's team is free, but the opponent is not.
  - **Neither free** — neither team is free at that time.
  - **No preferred times** — one or both teams have not set preferred times.
- A team with an accepted match at a time is shown as busy for that time.
- A pending request does not make a team busy.
- A manager can start a match request from an opponent card for a team they manage. A person who is not a manager can browse but cannot send a request.
- If no teams match the filters, the screen shows an empty state.

### Create match request

- The manager chooses the requesting team from the teams they manage, and the opponent team.
- The manager enters the proposed date, start time, end time, match format, and an optional note.
- If the proposed time is outside the opponent's preferred times, the manager sees a warning but can still send the request.
- After sending, the request appears in the manager's outgoing requests and in the opponent manager's incoming requests with the status **Pending**.
- The request cannot be sent when:
  - the proposed start is in the past,
  - the end time is not after the start time,
  - the requesting team and opponent team are the same,
  - the teams do not share the requested match format,
  - the same pending request already exists,
  - either team already has an accepted match at an overlapping time,
  - the person is not the manager of the requesting team.

### Match requests

- A manager can see incoming pending requests, outgoing pending requests, and request history for the teams they manage.
- An incoming request shows the opponent, proposed time, match format, note, and whether the time is within the manager's own preferred times.
- The opponent manager can **Accept** or **Decline** a pending request.
- The requesting manager can **Cancel** a pending request.
- A pending request expires after 3 days, or 24 hours before the proposed start time, whichever is earlier. An expired request shows **Expired** and cannot be accepted.
- Accepting a request reserves the proposed time for both teams and shows the match as **Accepted — time reserved**.
- When a request is accepted, other pending requests for either team at an overlapping time are automatically declined.
- Either manager can cancel an accepted match; the time is released for both teams.
- Declined, expired, and cancelled requests remain in history.
- A team cannot have two accepted matches that overlap in time.

### Match list

- An accepted match appears in both teams' match lists with its proposed time and status.
- Confirming the match and choosing a football pitch belong to the Match schedule story.

## Rules

### Preferred times

- Preferred times are recurring weekly windows, not individual booked matches.
- A team can have more than one window on the same day.
- A preferred window must have an end time after its start time.
- Preferred windows for the same team must not overlap.
- A preferred window may be limited to a date range; without a range it applies indefinitely.
- A date exception overrides the recurring windows for that date.
- An **Unavailable** exception removes all preferred time for that date.
- An **Extra time** exception adds a preferred window for that date.
- Preferred times are advisory and do not block a match request.
- Changing preferred times does not cancel or change accepted matches.
- Only the manager can edit preferred times. Squad members can view them.
- The manager does not have to be a squad member.

### Discovery

- A signed-in person can browse teams without being a manager.
- The overlap state is based on the selected date and time, the selected own team's preferred times, and the opponent's preferred times.
- Accepted matches make a team busy; pending requests do not.
- A team with no preferred times can still be discovered and challenged.

### Match requests

- Only the manager of the requesting team can send a request for that team.
- Only the manager of the opponent team can accept or decline an incoming request.
- A request is for one concrete date, start time, and end time.
- A request must be for a future time.
- A request must use a match format that both teams play.
- A team may send multiple pending requests for the same time to different opponents. Only one can be accepted; accepting one automatically declines the others that overlap for either team.
- A team cannot send a duplicate pending request for the same opponent, team, and proposed time.
- A request cannot be created when either team already has an accepted match overlapping the proposed time.
- A pending request expires automatically; an expired request cannot be accepted.
- Accepting a request reserves the time for both teams.
- Accepting a request is blocked when either team already has an accepted match overlapping the proposed time.
- An accepted match can be cancelled by either manager; cancelling releases the time.
- A match is not **Confirmed** until the Match schedule story confirms it. Pitch selection, pitch availability, and confirmation belong to that story.

### Time display

- Preferred times are local wall-clock times shown in the application's configured timezone.
- Match proposals and accepted matches are shown in the same configured timezone.
- All stored match instants are handled as UTC by the backend; the person always sees local time.

### Status labels

- **Pending** — waiting for the opponent manager.
- **Accepted — time reserved** — the time is reserved for both teams.
- **Confirmed** — the match is confirmed.
- **Declined** — the opponent manager declined.
- **Expired** — the request was not answered in time.
- **Cancelled** — a manager cancelled the request or accepted match.
- **Finished** — the match has been played (later flow).

## Fields

### Preferred time

- **Day** — day of the week.
- **Start time** — when the preferred window starts.
- **End time** — when the preferred window ends.
- **Applies from** — first date the window applies (optional).
- **Applies until** — last date the window applies (optional).

### Availability exception

- **Date** — the date the exception applies to.
- **Type** — Unavailable or Extra time.
- **Start time** and **End time** — required for Extra time, not used for Unavailable.

### Match request

- **Requesting team** — the team sending the request.
- **Opponent team** — the team receiving the request.
- **Proposed date** — the date of the proposed match.
- **Start time** and **End time** — the proposed match window.
- **Match format** — 5-a-side, 7-a-side, or 11-a-side.
- **Note** — an optional message for the opponent manager.
- **Status** — the request or match status.

## Out of scope

- Frontend pages, components, and styling.
- Player-level availability.
- Automatic scheduling, best-time suggestions, recurring match series, and external calendar sync.
- Pitch selection, pitch availability, pitch booking, and match confirmation (Match schedule / Football pitches).
- Team formation and formation slots (Team management); the player's preferred position (Player profile).
- Notification delivery and the notifications screen; the request lists are the source of truth for this phase.
- Match results, ratings, no-show tracking, and reliability scores.
- Chat, payments, and admin management.
- Entity and database model changes (Entity and database refactor).

## Acceptance

- [ ] A manager can add recurring preferred windows and date exceptions for a team.
- [ ] A person who is not the manager can view preferred times but cannot change them.
- [ ] A person can browse teams and filter by name, skill level, match format, and date.
- [ ] When a person selects a team they manage or belong to, opponent cards show the correct overlap state.
- [ ] A team with no preferred times can still be discovered and challenged.
- [ ] An accepted match is shown as busy in discovery.
- [ ] A manager can send a match request for a future time, including a time outside the opponent's preferred times.
- [ ] A manager cannot send a request for the same team, a duplicate request, a past time, an invalid time range, or a format the teams do not share.
- [ ] A manager cannot send a request when either team already has an accepted match at an overlapping time.
- [ ] The opponent manager can accept or decline an incoming request.
- [ ] Accepting a request reserves the time for both teams and shows the match as accepted.
- [ ] Accepting a request automatically declines other pending requests that overlap for either team.
- [ ] A pending request expires after 3 days or 24 hours before the proposed start, whichever is earlier.
- [ ] An expired request cannot be accepted.
- [ ] The requesting manager can cancel a pending request.
- [ ] Either manager can cancel an accepted match and release the time.
- [ ] Changing preferred times does not cancel or change accepted matches.
- [ ] Declined, expired, and cancelled requests remain in history.
- [ ] A team cannot have two accepted matches that overlap in time.
