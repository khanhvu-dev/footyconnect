# Account access — Implementation plan

## Source
- [specification.md](specification.md)
- [architecture.md](../../architecture.md): §2 Backend, §3 Domain (`User`, `UserRole`), §4 HTTP API (`POST /api/users/register`, `POST /api/users/login`, `GET /api/users/me`), §5 Frontend (public auth routes, `RequireAuth`, auth context, axios 401 handling). The folder layout in §5 is replaced by the feature-based structure in F0 below; the behavioral rules still apply.
- [login-mockup.html](../../mockups/login-mockup.html): approved sign-in screen.

## Backend
1. **B1 — Registration command (existing).** Keep `RegisterCommand`, `RegisterCommandValidator`, and `RegisterCommandHandler` in `footyconnect-be/src/FootyConnect.Application/Users/Register/`. The validator requires Email and Password, checks the email format, and enforces an 8-character minimum. The handler rejects an existing email through `IUserRepository.GetByEmailAsync`, hashes the password with `IPasswordHasher`, stores the `User` through `IRepository<User, Guid>` and `IUnitOfWork`, and returns `UserDto`.
2. **B2 — Login command (existing).** Keep `LoginCommand`, `LoginCommandValidator`, and `LoginCommandHandler` in `footyconnect-be/src/FootyConnect.Application/Users/Login/`. The handler loads the user by email, verifies the password, generates the token with `IJwtProvider`, and returns `UserLoginDto`. A wrong password returns `UnauthorizedError` (401) and an unknown email returns `NotFoundError` (404), which `ResultExtensions` maps to the architecture's error responses.
3. **B3 — Current-user query.** Add `GetCurrentUserQuery` and `GetCurrentUserQueryHandler` under `footyconnect-be/src/FootyConnect.Application/Users/GetCurrentUser/`, returning `UserDto` for the authenticated user id and `NotFoundError` when the user no longer exists. Add a by-id read to `footyconnect-be/src/FootyConnect.Domain/Repositories/IUserRepository.cs` and `footyconnect-be/src/FootyConnect.Persistence/Repositories/UserRepository.cs`.
4. **B4 — Users controller.** In `footyconnect-be/src/FootyConnect.WebAPI/Controllers/UsersController.cs`, keep `POST /api/users/register` and `POST /api/users/login`, and add an authorized `GET /api/users/me` that dispatches `GetCurrentUserQuery` with the id from the authenticated principal. Map results through `ResultExtensions`. `Program.cs` already registers JWT authentication and calls `UseAuthentication` before `UseAuthorization`; the existing `JwtProvider`, `PasswordHasher`, and `DbSeeder` stay as they are.

## Frontend
1. **F0 — Feature-based structure.** Restructure `footyconnect-fe/src` before other frontend work:
   - `app/`: move `App.tsx` to `app/App.tsx`; move `routes/index.tsx` to `app/router.tsx`; keep `main.tsx` at `src/` with the providers.
   - `features/auth/`: move the Login page, `components/Login/LoginComponent.tsx`, `context/AuthContext.tsx`, `lib/auth.ts`, `services/api/user.ts`, `services/mutations/useLogin.ts`, `types/user.ts`, and `routes/RequireAuth.tsx` here.
   - `features/dashboard/`: move `pages/Dashboard.tsx` here.
   - `shared/`: move `components/ui/`, `pages/Placeholder.tsx`, `lib/queryClient.ts`, `lib/utils.ts`, `types/api.ts`, `services/api/client.ts`, and `services/api/errors.ts` here.
   - Update every import to the `@/` alias (still `src/*`) and remove the emptied top-level folders. Do not change any behavior while moving files.
2. **F1 — Auth types and API.** In `footyconnect-fe/src/features/auth/types.ts`, add `RegisterRequest` (`email`, `password`). In `src/features/auth/services/user.ts`, add `register` (`POST /users/register`) and `getCurrentUser` (`GET /users/me`), keeping `login`.
3. **F2 — Registration mutation.** Add `src/features/auth/hooks/useRegister.ts` with `useMutation` over `register`, mirroring `useLogin.ts` in the same folder.
4. **F3 — Sign-up screen.** Add `src/features/auth/pages/Register.tsx` and `src/features/auth/components/RegisterComponent.tsx`, reusing the `Card`, `Input`, `Label`, and `Button` primitives from `src/shared/ui/`. Submit Email and Password, show the API message in an alert, and link back to `/login`. On success, sign in through the existing `useLogin`/`AuthContext.login` flow and go to `/dashboard`; if that follow-up sign-in fails, send the person to `/login` to sign in.
5. **F4 — Routes.** In `src/app/router.tsx`, replace the `/register` placeholder with the new `Register` page. Keep `/login` public and keep protected routes under `RequireAuth` from `src/features/auth/routes/RequireAuth.tsx`; it already redirects unauthenticated people to `/login` with the intended location.
6. **F5 — Sign-in screen.** In `src/features/auth/components/LoginComponent.tsx`, match the approved mockup and the spec: brand, "Welcome back", subtitle, Email and Password fields, "Sign in", "Create one" link, demo note, and error alert. Keep `useLogin` and the redirect to `location.state.from` or `/dashboard`.
7. **F6 — Session restore.** In `src/features/auth/context/AuthContext.tsx`, keep the stored session from `src/features/auth/lib/auth.ts`, then call `getCurrentUser` when a token exists. Refresh the stored user on success; clear the session when `/users/me` returns 401 or 404, and keep it on transient network errors. Keep `login`, `logout`, and the sign-out action in `src/features/dashboard/pages/Dashboard.tsx`.
8. **F7 — Invalid-session handling.** In `src/shared/api/client.ts`, when a request that carried the bearer token receives 401, clear the stored session and send the person to sign-in. Leave 401 responses from sign-in and sign-up as form errors so their messages still appear.

## Done when
| Specification acceptance | Tasks |
|---|---|
| Sign-in screen shows Email, Password, and "Sign in" | F5 |
| Valid account signs in and lands on Overview | B2, F5 |
| Person returns to the protected screen they tried to open | F4, F5 |
| Invalid sign-in shows a clear error and stays on sign-in | B2, F5 |
| Sign-up from sign-in creates an account with a valid email and 8+ character password | B1, F2, F3, F4, F5 |
| Duplicate email is rejected with a clear message | B1, F3 |
| Invalid email or short password is rejected with a clear message | B1, F3 |
| Unauthenticated person is sent to sign-in for a protected screen | F4 |
| Signed-in person remains signed in after reload | B3, B4, F1, F6 |
| Signed-in person can sign out and must sign in again | F4, F6 |

F0 is a prerequisite for all frontend tasks (F1–F7). The session rules in the specification are covered by B3, B4, F6, and F7.
