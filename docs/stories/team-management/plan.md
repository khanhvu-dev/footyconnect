# Team management — Implementation plan

## Source
- Specification: [specification.md](specification.md)
- Architecture: [../../architecture.md](../../architecture.md) - Backend Architecture (Architectural Style, Projects, Request Flow, Composition and Runtime, HTTP API), Domain Model (Entities, Enums, Domain Rules, ERD), Frontend Architecture (Application Structure, State and Data Flow), Cross-Cutting Concerns.

## Backend
1. **Domain (`FootyConnect.Domain`) - extend model for teams.** Update `Entities/Team.cs` to replace `CaptainId`/`Captain` with `ManagerId`/`Manager`, add `MatchFormat` and `SkillLevel`, remove `TimeSlots`, and add `AvailabilityRules`, `AvailabilityExceptions`, `OutgoingMatchRequests`, `IncomingMatchRequests`, `MatchesAsTeamA`, and `MatchesAsTeamB`. Do not add an area field. Update `Entities/User.cs` to replace `CaptainTeams` with `ManagedTeams`. Update `Entities/TeamMember.cs` to inherit `Entity<Guid>`, add `Id`, `TeamId`, `UserId`, `MemberRole`, `JoinedAtUtc`, `LeftAtUtc?`, and `IsActive`, and remove the captain value from `Enums/MemberRole.cs` so it contains `Player` and `Coach`. Add `Entities/TeamInvitation.cs`, `Entities/TeamFormationSlot.cs`, and `Entities/Notification.cs`; reuse `Entities/PlayerPosition.cs` from the Entity and database refactor story (add it here only if that story has not been implemented). Add `Enums/MatchFormat.cs`, `Enums/TeamInvitationStatus.cs`, and `Enums/NotificationType.cs` per architecture. `TeamFormationSlot` references `TeamMemberId` (not `PlayerId`) and `PlayerPositionId`; `User.PreferredPosition` stays a string for now.
2. **Domain (`FootyConnect.Domain/Repositories/`) - repository interfaces.** Add `ITeamRepository.cs` with list-my-teams (managed or member), get-by-id, `IsManagerAsync`, and `IsMemberAsync`, following `IUserRepository.cs`/`IRepository.cs`. Add repository interfaces for invitations/notifications/formation slots only if they follow existing repository conventions; otherwise use the generic repository + `IQueryable`/`IUnitOfWork` pattern consistently.
3. **Persistence (`FootyConnect.Persistence`) - EF Core model.** Update `DbConfigurations/TeamConfiguration.cs` for `ManagerId`, `Name`, `MatchFormat`, and `SkillLevel`. Update `DbConfigurations/TeamMemberConfiguration.cs` for the surrogate key, `MemberRole`, `JoinedAtUtc`, and the unique `(TeamId, UserId)` pair. Add configurations for `TeamInvitation`, `TeamFormationSlot`, and `Notification` (keys, FKs, required fields, unique pending invitation per team+invited user, unique position per team, unique `TeamMemberId` assignment per team where not null). `PlayerPositionConfiguration` and its seed already come from the Entity and database refactor story; add them here only if that story has not been implemented. Update `FootyConnectDbContext.cs` `DbSet`s. Add migration under `Migrations/`.
4. **Persistence (`FootyConnect.Persistence`) - repositories/registration.** Add `Repositories/TeamRepository.cs` (pattern: `UserRepository.cs`) and register it in `PersistenceExtensions.cs`. Keep `IUnitOfWork` registration as-is.
5. **Application (`FootyConnect.Application/Teams/`) - team use cases.** Add CQRS handlers/validators/DTOs following `Users/` and `FootballPitches/`:
   - `CreateTeam` command (`POST /api/teams`): manager is the current user; validate name/format/skill; create the team only, with no `TeamMember` row for the manager unless the manager also joins the squad; create default formation slots for the format using `PlayerPosition` rows (GK position fixed, no players assigned).
   - `GetMyTeams` query (`GET /api/teams/my`): teams where the user is manager or member; return name, manager, member count, and match format.
   - `GetTeamDetail` query (`GET /api/teams/{teamId}`): team info, manager, accepted members, available members, and formation slots; authorize manager or member access.
   - `SaveTeamFormation` command (`PUT /api/teams/{teamId}/formation`): manager only; validate each slot has a `PlayerPositionId`, slots belong to the team, one GK position fixed, no duplicate `TeamMember` assignment, and assigned members are accepted squad members.
6. **Application (`FootyConnect.Application/Teams/Invitations/` or `TeamInvitations/`) - invitation use cases.**
   - `InviteTeamMember` command (`POST /api/teams/{teamId}/invitations`): manager only; look up an existing user by email; reject unknown email/already-member/duplicate pending invite; create `TeamInvitation` (Pending) + `Notification` (`TeamInvitationReceived`) for the invited user.
   - `GetMyTeamInvitations` query (`GET /api/team-invitations/mine`): pending invitations for the current user.
   - `AcceptTeamInvitation` / `DeclineTeamInvitation` commands (`POST /api/team-invitations/{invitationId}/accept|decline`): invited user only; on accept create a `TeamMember` transactionally, mark the invitation accepted/responded, and create a manager `TeamMemberJoined` notification.
7. **Application (`FootyConnect.Application/Notifications/`) - notification use cases.** Add `GetMyNotifications` query (`GET /api/notifications`) and `MarkNotificationRead` command (`POST /api/notifications/{id}/read`) using the `Result` pattern and auth-scoped user id.
8. **WebAPI (`FootyConnect.WebAPI/Controllers/`) - controllers.** Add `TeamsController.cs`, `TeamInvitationsController.cs`, and `NotificationsController.cs` following the existing controller style (`Dispatcher`, `ToActionResult()`, `[Authorize]`, claim-based current user id). Map routes:
   - `POST /api/teams`, `GET /api/teams/my`, `GET /api/teams/{teamId}`, `PUT /api/teams/{teamId}/formation`
   - `POST /api/teams/{teamId}/invitations`, `GET /api/team-invitations/mine`, `POST /api/team-invitations/{invitationId}/accept`, `POST /api/team-invitations/{invitationId}/decline`
   - `GET /api/notifications`, `POST /api/notifications/{id}/read`

## Frontend
1. **Route (`footyconnect-fe/src/app/router.tsx`, existing)** - Replace `Placeholder` for `/teams` and `/teams/:id` with real pages in `features/teams/pages/` (keep routes under `RequireAuth`).
2. **Feature module (`footyconnect-fe/src/features/teams/`)** - Add `types.ts`, `services/` (Axios calls via `shared/api/client.ts`), and TanStack Query hooks for teams, team detail, create team, invite member, save formation, invitations, and notifications.
3. **My teams page (`features/teams/pages/MyTeamsPage.tsx`, route `/teams`)** - Show team cards (name, manager, player count, match format), empty state, and create-team dialog (name, match format, skill level). On create success navigate to `/teams/{id}`.
4. **Manage team page (`features/teams/pages/TeamManagePage.tsx`, route `/teams/:id`)** - Show the team summary with the manager, available accepted members (not on field), and the formation pitch. Support drag member from list to pitch, free drag on pitch, replace/swap behavior, and a fixed but assignable GK position. Save formation via API; gate manager-only actions by API result/role data. Do not show the manager in the squad list unless the manager also has a squad membership.
5. **Notifications UI (`features/` shared shell location / notifications feature as appropriate)** - Add a notifications bell/panel using `GET /api/notifications`. Render invitation actions for pending team invitations (accept/decline via team-invitation endpoints). Refresh team detail/member list after accept; show manager "member joined" notifications.
6. **App shell integration** - Wire notifications into the existing top bar/layout component without changing unrelated routes; keep auth/401 handling in the shared Axios client.

## Done when
- [ ] A signed-in person can open My teams from the app. (Frontend 1, 3)
- [ ] My teams shows the person's teams with name, manager, player count, and match format. (Backend 1,2,4,5,8; Frontend 2,3)
- [ ] A person can create a team from My teams. (Backend 1,3,4,5,8; Frontend 2,3)
- [ ] After creating a team, the person can open that team's management screen. (Frontend 1,3,4)
- [ ] A team manager can open Manage team for a team they manage. (Backend 2,4,5,8; Frontend 1,2,4)
- [ ] A manager can invite a member by email. (Backend 1,3,6,8; Frontend 2,4)
- [ ] An invited member sees the invitation in notifications and can accept it. (Backend 1,3,6,7,8; Frontend 5)
- [ ] After a member accepts an invitation, the manager receives a notification and the member appears in the squad member list. (Backend 1,3,6,7,8; Frontend 4,5)
- [ ] Only accepted members appear in the squad member list. (Backend 1,5,6; Frontend 4)
- [ ] The formation pitch starts with no players assigned. (Backend 1,3,5; Frontend 4)
- [ ] A manager can drag an available member onto the pitch, and that member is removed from the available member list. (Frontend 4; Backend 5,8 for persistence)
- [ ] A manager can move players on the pitch to change the formation; dropping on another player replaces/swaps positions. (Frontend 4; Backend 5,8 for persistence)
- [ ] The GK spot remains in goal and can be assigned to any team member. (Backend 5 validation; Frontend 4)
- [ ] Each formation slot shows and saves a position from the shared `PlayerPosition` list. (Backend 1,3,5; Frontend 4)
- [ ] A person who is not the manager cannot change team information, invite members, or change the formation. (Backend 5,6,8; Frontend 4,5)
- [ ] When the person has no teams, My teams shows a clear empty state with a way to create a team. (Frontend 3)

## Notes
- Preferred times are implemented by the Matchmaking story. The My teams subtitle may mention availability, but this plan does not include availability management.
- The manager is not required to be a squad member. Do not create a `TeamMember` row for the manager automatically.
- The Entity and database refactor plan introduces the base `Team`, `TeamMember`, manager, `PlayerPosition`, and match model. If the refactor lands first, treat Backend task 1 as verification, reuse `PlayerPosition`, and add only `TeamInvitation`, `TeamFormationSlot`, and `Notification` here.
- `MatchFormat` enum does not currently exist in the codebase; add `Enums/MatchFormat.cs` in Domain (values `FiveASide`, `SevenASide`, `ElevenASide`) and use it on `Team`.
