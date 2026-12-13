# Account access — Specification

## Purpose
A person who wants to use FootyConnect can create an account and sign in, so they can reach the parts of the app that require a signed-in person.

## Screens

### Sign in
- The person sees the FootyConnect brand and a card titled "Welcome back" with the message "Sign in to organize your next match".
- The person can enter their email and password and choose "Sign in".
- The person can choose "Create one" to go to sign up.
- A demo note below the form explains that the seeded admin credentials configured for the backend can be used to sign in.
- After a successful sign-in, the person is taken to Overview. If they were sent to sign-in while trying to open another screen, they are taken to that screen after signing in instead.
- If sign-in cannot be completed, the person sees a clear message and remains on the sign-in screen with the form available to try again.

### Sign up
- The person sees a way to create an account by providing the information needed for a new account (Email and Password).
- The person can submit the form to create their account.
- The person can return to sign in if they already have an account.
- After a successful sign-up, the person can continue into the app as a signed-in person (by signing in, or by being signed in as part of the same flow).
- If sign-up cannot be completed (for example, the email is already used or the information is not valid), the person sees a clear message and remains on the sign-up screen.

### Signed-in access
- When a person who is not signed in tries to open a screen that requires a signed-in person, they are sent to sign in.
- After signing in, the person can sign out. Signing out ends their access to screens that require a signed-in person until they sign in again.

## Rules
- Email and Password are required to sign in.
- Email and Password are required to create an account.
- An email address must be in a valid email format.
- A password for a new account must be at least 8 characters long.
- Each account is identified by a unique email address; the same email cannot be used for more than one account.
- A person stays signed in across page reloads until they sign out or their session is no longer valid.
- When a saved session is no longer valid, the person is treated as signed out and must sign in again to continue.
- Sign-in and sign-up are available without being signed in and are shown outside the main app shell.
- Open question: The mockup covers sign in only; the sign-up screen layout and wording are not defined.

## Fields
- **Email** — the email address the person uses to sign in and that identifies their account.
- **Password** — the secret the person uses to prove who they are (entered when signing in or creating an account).

## Out of scope
- Editing profile details such as name, position, skill, location, or phone (Profile).
- Managing teams, members, or roles (Teams).
- Admin management of users (Admin).
- Password reset, email verification, or sign-in with third-party accounts.

## Acceptance
- [ ] A person can open the sign-in screen and see fields for Email and Password and a "Sign in" action.
- [ ] A person with a valid account can sign in and is taken to Overview.
- [ ] A person who tried to open a protected screen before signing in is taken to that screen after signing in.
- [ ] A person who enters invalid sign-in details sees a clear error message and stays on the sign-in screen.
- [ ] A person can open the sign-up screen from sign-in, enter a valid email and password (at least 8 characters), and create an account.
- [ ] A person cannot create an account with an email that is already used, and sees a clear message.
- [ ] A person cannot create an account with an invalid email or a password shorter than 8 characters, and sees a clear message.
- [ ] A person who is not signed in is sent to sign-in when trying to open a screen that requires sign-in.
- [ ] A signed-in person remains signed in after reloading the page.
- [ ] A signed-in person can sign out and must sign in again to access protected screens.
