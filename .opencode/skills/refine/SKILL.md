---
name: refine
description: >-
  Write a FootyConnect feature specification from the brief, mockup, and
  architecture. Use when the user says refine, specification, spec, or asks
  to define behavior for a feature under docs/features/.
---

# Refine

Write `docs/features/<feature>/specification.md`. The spec states what the feature does for a person using the app. It does not state how the code is structured, which libraries are used, or which technical choices were made.

## Features

Use one of these folders. Do not invent a new folder.

`accounts` `profile` `teams` `overview` `discover` `schedule` `pitches` `players` `admin` `booking` `notifications`

## Read first

1. `docs/project-brief.md`
2. `docs/footyconnect_mockup.html` — only the screen for this feature
3. `docs/architecture.md` — only to use the same names for screens, fields, and statuses
4. `docs/delivery-plan.md` — only to see which phase this feature belongs to
5. `docs/features/<feature>/specification.md` when it already exists

If the user names a feature that has no folder, stop and say so.

## Write the spec

Replace `docs/features/<feature>/specification.md` with this shape:

```markdown
# <Feature> — Specification

## Purpose
One short paragraph: who this is for and what they can do when it is done.

## Screens
For each screen or dialog: what the person sees, what they can do, and what changes after they do it.

## Rules
Behavioral rules, including empty states and status labels the person sees.

## Fields
Information the person enters or reads. Use the names already used in the architecture and mockup.

## Out of scope
Behaviors that belong to other feature folders.

## Acceptance
Checklist a person can verify in the running app. No code, endpoints, or project paths.
```

## Leave out

- Layers, projects, frameworks, libraries, and request pipelines
- Endpoints, handlers, database tables, and file paths
- New technical choices. If the mockup and architecture disagree, describe the mockup behavior and add one line under Rules: "Open question: …"
- Timeline, estimates, and phase tasks
- Implementation steps
