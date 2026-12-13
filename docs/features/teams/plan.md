# Teams - Implementation plan

## Source
- Specification: [specification.md](specification.md)
- Architecture: [../../architecture.md](../../architecture.md) - Backend Architecture (Architectural Style, Projects, Request Flow, Composition and Runtime), Domain Model (Entities, Enums, ERD, Domain Rules), Frontend Architecture (Application Structure, State and Data Flow), Cross-Cutting Concerns.

## Backend
1. **Domain (`FootyConnect.Domain`) - extend model for teams.** Update `Entities/Team.cs` to add `MatchFormat` and `SkillLevel` (reuse existing `Enums/SkillLevel.cs`; add `Enums/MatchFormat.cs` since it does not exist yet). Update `Entities/User.cs` to remove `SkillLevel` for now. Add `Entities/TeamInvitation.cs`, `Entities/TeamFormationSlot.cs`, and `Entities/Notification.cs`; add enums `Enums/TeamInvitationStatus.cs` and `Enums/NotificationType.cs` per architecture.
2. **Domain (`FootyConnect.Domain/Repositories/`) - repository interfaces.** Add `ITeamRepository.cs` (list my teams, get team details, get by id) following `IUserRepository.cs`/`IRepository.cs`. Add repository interfaces needed for invitations/notifications/formation slots only if they follow existing repository conventions; otherwise use existing generic repository + `IQueryable`/`IUnitOfWork` pattern consistently.
3. **Persistence (`FootyConnect.Persistence`) - EF Core model.** Update `DbConfigurations/TeamConfiguration.cs` and add configurations for `TeamInvitation`, `TeamFormationSlot`, and `Notification` (keys, FKs, required fields, unique pending invitation per team+invited user, unique slot key per team, unique player assignment per team where player is not null). Update `FootyConnectDbContext.cs` `DbSet`s. Add migration under `Migrations/`.
4. **Persistence (`FootyConnect.Persistence`) - repositories/registration.** Add `Repositories/TeamRepository.cs` (pattern: `UserRepository.cs`). Register repositories in `PersistenceExtensions.cs`. Keep `IUnitOfWork` registration as-is.
5. **Application (`FootyConnect.Application/Teams/`) - team use cases.** Add CQRS handlers/validators/DTOs following `Users/` and `FootballPitches/`:
   - `CreateTeam` command (`POST /api/teams`): captain is current user; validate name/format/skill; create team + captain `TeamMember` + default formation slots for format (GK fixed, no players assigned).
   - `GetMyTeams` query (`GET /api/teams/my`): teams where user is captain/member; return name, captain, member count, match format.
   - `GetTeamDetail` query (`GET /api/teams/{teamId}`): team info, accepted members, available members, formation slots; authorize member/captain access.
   - `SaveTeamFormation` command (`PUT /api/teams/{teamId}/formation`): captain only; validate slots belong to team, one GK fixed, no duplicate player assignment, assigned players are accepted members.
6. **Application (`FootyConnect.Application/Teams/Invitations/` or `TeamInvitations/`) - invitation use cases.**
   - `InviteTeamMember` command (`POST /api/teams/{teamId}/invitations`): captain only; lookup existing user by email; reject unknown email/already-member/duplicate pending invite; create `TeamInvitation` (Pending) + `Notification` (`TeamInvitationReceived`) for invited user.
   - `GetMyTeamInvitations` query (`GET /api/team-invitations/mine`): pending invitations for current user.
   - `AcceptTeamInvitation` / `DeclineTeamInvitation` commands (`POST /api/team-invitations/{invitationId}/accept|decline`): invited user only; on accept create `TeamMember` transactionally, mark invitation accepted/responded, create captain `TeamMemberJoined` notification.
7. **Application (`FootyConnect.Application/Notifications/`) - notification use cases.** Add `GetMyNotifications` query (`GET /api/notifications`) and `MarkNotificationRead` command (`POST /api/notifications/{id}/read`) using `Result` pattern and auth-scoped user id.
8. **WebAPI (`FootyConnect.WebAPI/Controllers/`) - controllers.** Add `TeamsController.cs`, `TeamInvitationsController.cs`, and `NotificationsController.cs` following existing controller style (`Dispatcher`, `ToActionResult()`, `[Authorize]`, claim-based current user id). Map routes:
   - `POST /api/teams`, `GET /api/teams/my`, `GET /api/teams/{teamId}`, `PUT /api/teams/{teamId}/formation`
   - `POST /api/teams/{teamId}/invitations`, `GET /api/team-invitations/mine`, `POST /api/team-invitations/{invitationId}/accept`, `POST /api/team-invitations/{invitationId}/decline`
   - `GET /api/notifications`, `POST /api/notifications/{id}/read`

## Frontend
1. **Route (`footyconnect-fe/src/app/router.tsx`, existing)** - Replace `Placeholder` for `/teams` and `/teams/:id` with real pages in `features/teams/pages/` (keep routes under `RequireAuth`).
2. **Feature module (`footyconnect-fe/src/features/teams/`)** - Add `types.ts`, `services/` (Axios calls via `shared/api/client.ts`), and TanStack Query hooks for teams, team detail, create team, invite member, save formation, invitations, and notifications.
3. **My teams page (`features/teams/pages/MyTeamsPage.tsx`, route `/teams`)** - Show team cards (name, captain, player count, match format), empty state, and create-team dialog (name, match format, skill level). On create success navigate to `/teams/{id}`.
4. **Manage team page (`features/teams/pages/TeamManagePage.tsx`, route `/teams/:id`)** - Show team summary, available accepted members (not on field), captain badge, and formation pitch. Support drag member from list to pitch, free drag on pitch, replace/swap behavior, GK fixed position but assignable. Save formation via API; gate captain-only actions by API result/role data.
5. **Notifications UI (`features/` shared shell location / notifications feature as appropriate)** - Add notifications bell/panel using `GET /api/notifications`. Render invitation actions for pending team invitations (accept/decline via team-invitation endpoints). Refresh team detail/member list after accept; show captain "member joined" notifications.
6. **App shell integration** - Wire notifications into existing top bar/layout component (current shell location) without changing unrelated routes; keep auth/401 handling in shared Axios client.

## Done when
- [ ] A signed-in person can open My teams from the app. (Frontend 1, 3)
- [ ] My teams shows the person's teams with name, captain, player count, and match format. (Backend 1,2,4,5,8; Frontend 2,3)
- [ ] A person can create a team from My teams. (Backend 1,3,4,5,8; Frontend 2,3)
- [ ] After creating a team, the person can open that team's management screen. (Frontend 1,3,4)
- [ ] A team captain can open Manage team for a team they captain. (Backend 2,4,5,8; Frontend 1,2,4)
- [ ] A captain can invite a member by email. (Backend 1,3,6,8; Frontend 2,4)
- [ ] An invited member sees the invitation in notifications and can accept it. (Backend 1,3,6,7,8; Frontend 5)
- [ ] After a member accepts an invitation, the captain receives a notification and the member appears in the squad member list. (Backend 1,3,6,7,8; Frontend 4,5)
- [ ] Only accepted members appear in the squad member list. (Backend 1,5,6; Frontend 4)
- [ ] The formation pitch starts with no players assigned. (Backend 1,3,5; Frontend 4)
- [ ] A captain can drag an available member onto the pitch, and that member is removed from the available member list. (Frontend 4; Backend 5,8 for persistence)
- [ ] A captain can move players on the pitch to change the formation; dropping on another player replaces/swaps positions. (Frontend 4; Backend 5,8 for persistence)
- [ ] The GK spot remains in goal and can be assigned to any team member. (Backend 5 validation; Frontend 4)
- [ ] A person who is not the captain cannot change team information, invite members, or change the formation. (Backend 5,6,8; Frontend 4,5)
- [ ] When the person has no teams, My teams shows a clear empty state with a way to create a team. (Frontend 3)

## Notes
- Availability management is deferred (per product decision). The My teams subtitle may mention availability, but no availability implementation is included in this plan.
- `MatchFormat` enum does not currently exist in the codebase; add `Enums/MatchFormat.cs` in Domain (values `FiveASide`, `SevenASide`, `ElevenASide`) and use it on `Team`.
