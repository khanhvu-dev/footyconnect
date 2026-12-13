# Player profile — Specification

## Purpose
A signed-in person can view and update their player information and preferences, so other players and teams have the right details when organizing a match.

## Screens

### My profile
- The person sees a "My profile" screen with the heading "Your account" and the message "Manage your player information and preferences."
- The person sees their profile summary, including their name, when they became a member, and their location.
- The person sees fields for their player information and preferences.
- The person can change their information and choose "Save changes".
- After saving, the updated information is shown on the profile.
- If the changes cannot be saved, the person sees a clear message and the information they entered remains available to correct.

## Rules
- A signed-in person can access My profile.
- The person can view and update their own profile.
- Full name is required.
- Email is required and must be a valid email address.
- The email address identifies the person's account and must not be the same as another account's email.
- Preferred position, skill level, location, and phone number are optional.
- Skill level labels shown to the person are Beginner, Intermediate, and Advanced.
- When a saved session is no longer valid, the person must sign in again before continuing.
- Open question: The mockup shows "Save changes" and editable email; whether changing email requires confirmation is not defined.
- Open question: The mockup shows phone number and location as free text; any required format or country-specific validation is not defined.

## Fields
- **Full name** — the person's name shown in the app.
- **Email** — the email address for the person's account.
- **Preferred position** — the position the person prefers to play (for example, Central midfielder, Forward, Defender, Goalkeeper).
- **Skill level** — the person's playing level (Beginner, Intermediate, or Advanced).
- **Location** — the person's area (for example, Hanoi, Vietnam).
- **Phone number** — a phone number the person can be reached at.

## Out of scope
- Creating an account, signing in, and signing out (Accounts).
- Team membership, team management, and manager actions (Teams).
- Publishing availability, finding opponents, and match requests (Matchmaking / Schedule).
- Football pitch selection and booking.
- Notifications and activity.
- Admin management.

## Acceptance
- [ ] A signed-in person can open My profile from the app.
- [ ] My profile shows the person's name, email, preferred position, skill level, location, and phone number.
- [ ] A person can update their profile information and save the changes.
- [ ] After saving, the profile shows the updated information.
- [ ] A person cannot save a profile without a full name.
- [ ] A person cannot save a profile with an invalid or already-used email address.
- [ ] If saving fails, the person sees a clear message and their entered information remains available.
