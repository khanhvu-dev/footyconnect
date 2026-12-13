# Team management — Specification

## Purpose
A signed-in person can create and manage their football teams, invite squad members, and set up a formation so the squad is ready to organize matches. The person who creates and runs a team is its manager; the manager does not have to be a squad member.

## Screens

### My teams
- The person sees a "My teams" screen with the heading "Your football community" and the message "Manage your squads, players and availability."
- The person sees a "Create a team" action.
- The person sees their teams as cards. Each card shows the team name, that the person is the Manager, the number of players, and the match format.
- The person can choose "Manage team" on a team card to open that team's management screen.
- The person sees a "Build another squad" card that lets them create another team.
- After creating a team, the new team appears in the list and the person is taken to that team's management screen.
- After changes made while managing a team, the team card reflects the updated information (for example, the number of players).

### Create a team
- The person can open a "Create a team" dialog from My teams.
- The person enters the team details and confirms "Create team".
- After the team is created, the person can add members and set up the formation on the team management screen.
- If the team cannot be created, the person sees a clear message and the information they entered remains available to correct.

### Manage team
- The person sees the team name, manager, match format, and member count.
- The person sees a "Squad members" list showing accepted team members who are not currently placed on the field. Each member shows their name and preferred position.
- The manager is shown in the team summary and is not shown in the squad list unless they also have a squad membership.
- The person sees a "Formation" field showing the pitch and the current formation.
- The person can drag an available member from the member list onto the pitch to place them in the formation.
- When a member is placed on the pitch, they no longer appear in the available member list.
- The person can drag a player on the pitch to another position to change the formation.
- If a player is dropped onto another player, the players swap positions (or the placed player replaces that spot's player, and the replaced player returns to the available member list).
- The goalkeeper (GK) spot stays in goal. The GK spot must exist, but the manager can assign any team member to GK.
- The person can use "Add member" to invite a member by email.

### Add member
- The manager can open an "Add member" dialog.
- The manager enters the member's email and sends the invitation.
- The invited person receives the invitation in notifications.
- When the invited person accepts the invitation, they join the team and the manager receives a notification.
- Only members who have accepted the invitation appear in the team member list.

## Rules
- A signed-in person can access My teams.
- The My teams list shows teams the person manages or belongs to.
- Each team has one manager. The manager may or may not be a squad member.
- Only the manager can update that team, invite members, and manage the formation.
- Squad members can view team information but cannot change it.
- A team member can be added by inviting their email address.
- An invitation must be accepted before the person becomes a team member.
- Pending invitations are not shown in the squad member list; accepted members are shown.
- The available member list shows accepted members who are not currently placed on the pitch.
- The pitch starts with no players assigned.
- The goalkeeper (GK) position stays in goal and the team always has a GK spot. Any team member can be assigned to GK.
- Formation slots use the shared position list (`PlayerPosition`); each slot references one position from it, and the slot's on-pitch location is stored separately as X/Y.
- The profile's preferred position stays a free-text field for now and is not yet linked to the shared position list; that belongs to the Player profile story.
- Match format labels shown to the person are 5-a-side, 7-a-side, and 11-a-side.
- Skill level labels shown to the person are Beginner, Intermediate, and Advanced.
- When the person has no teams, the screen shows an empty state with a way to create a team.
- Preferred times are covered by the Matchmaking story; this story does not edit them.
- A member invitation uses an email address that must belong to an existing FootyConnect account.
- Formation slots are created for the selected match format; the GK slot is fixed in goal and players can be placed/moved freely among valid slots.

## Fields
- **Name** - the team name.
- **Match format** - the format the team usually plays (5-a-side, 7-a-side, or 11-a-side).
- **Skill level** - the team's playing level (Beginner, Intermediate, or Advanced).
- **Manager** - the person responsible for managing the team.
- **Players** - the accepted people who belong to the squad.
- **Email** - the email address used to invite a member to the team.
- **Preferred position** - the member's preferred playing position shown in the member list. This stays free text for now; linking it to the shared position list belongs to the Player profile story.
- **Formation** - the arrangement of players on the pitch. Each slot references a position from the shared position list.

### Formation slot
- **Position** - one position from the shared `PlayerPosition` list.
- **Team member** - the squad member assigned to the slot (optional).
- **X** and **Y** - where the slot sits on the pitch, stored as normalized values.

## Out of scope
- Preferred times and finding opponents (Matchmaking).
- Match requests, match confirmation, and match results.
- Football pitch selection and booking.
- Player profiles and account settings (Profile / Accounts).
- Admin management.
- The full notifications screen behavior beyond what is needed to understand team invitations.

## Acceptance
- [ ] A signed-in person can open My teams from the app.
- [ ] My teams shows the person's teams with name, manager, player count, and match format.
- [ ] A person can create a team from My teams.
- [ ] After creating a team, the person can open that team's management screen.
- [ ] A team manager can open Manage team for a team they manage.
- [ ] A manager can invite a member by email.
- [ ] An invited member sees the invitation in notifications and can accept it.
- [ ] After a member accepts an invitation, the manager receives a notification and the member appears in the squad member list.
- [ ] Only accepted members appear in the squad member list.
- [ ] The formation pitch starts with no players assigned.
- [ ] A manager can drag an available member onto the pitch, and that member is removed from the available member list.
- [ ] A manager can move players on the pitch to change the formation; dropping on another player replaces/swaps positions.
- [ ] The GK spot remains in goal and can be assigned to any team member.
- [ ] Each formation slot shows and saves a position from the shared `PlayerPosition` list.
- [ ] A person who is not the manager cannot change team information, invite members, or change the formation.
- [ ] When the person has no teams, My teams shows a clear empty state with a way to create a team.
