---
name: implement
description: >-
  Implement FootyConnect work on a new branch with a review gate before
  committing. Use when the user asks to implement, build, code, or execute a
  feature/plan/task and wants changes prepared for review before any commit.
---

# Implement

Implement the requested work in this repository. This skill controls the git workflow around the work.

## Workflow

1. **Start on a new branch**
   - Before making code changes, check `git status` and the current branch.
   - If already on a dedicated branch for this task, confirm it is the right one; otherwise create and switch to a new branch.
   - Use a short, descriptive branch name (for example `feat/accounts-login-screen`, `fix/auth-redirect`, `chore/move-github-workflows`).
   - Do not commit on `main`/`master` unless the user explicitly asks.

2. **Do the work**
   - Follow the user's request and any relevant spec/plan/architecture docs.
   - Keep changes focused on the task.
   - Run the smallest relevant verification (build/tests/lint) when practical and report the result.

3. **Stop for review before committing**
   - When the implementation is ready, do **not** commit yet.
   - Show the user what changed: `git status`, a concise diff summary (`git diff --stat` and key hunks as needed), and verification results.
   - Ask the user to review. Wait for explicit confirmation to commit (for example "commit", "go ahead", "looks good").
   - If the user asks for changes, make them and repeat the review step.

4. **Commit only after approval**
   - After explicit approval, stage only the intended files (avoid unrelated files).
   - Use a **Conventional Commit** message.
   - Preferred formats:
     - `feat: <summary>`
     - `fix: <summary>`
     - `chore: <summary>`
     - `docs: <summary>`
     - `refactor: <summary>`
     - `test: <summary>`
   - Use a scope when helpful: `feat(auth): add sign-in screen`.
   - Keep the subject imperative and specific. Add a body only when it adds useful context.
   - Do not push unless the user asks.

## Conventional commit examples

- `feat(auth): implement sign-in screen`
- `fix(api): return 401 for invalid credentials`
- `chore: add implement skill workflow`

## Notes

- Never include secrets in commits.
- If there is no safe verification command, say what was not verified.
- If the work is blocked or requirements are unclear, stop and ask before guessing.
