---
name: plan
description: >-
  Write a FootyConnect implementation plan as docs/stories/<story>/plan.md
  from that story's specification and the architecture. Use when the user
  says plan or asks how to build a story under docs/stories/.
---

# Plan

Write `docs/stories/<story>/plan.md`. This is an implementation plan: ordered work to build the behavior in `specification.md` using the structure already in `docs/architecture.md`. It does not add technical decisions and it does not restate the spec.

## Stories

`entity-and-database-refactor` `technical-kpi-hardening` `account-access` `player-profile` `team-management` `matchmaking` `dashboard-overview` `football-pitches` `match-schedule` `independent-players` `pitch-booking` `administration` `notifications`

## Read first

1. `docs/stories/<story>/specification.md`
2. `docs/architecture.md`
3. The matching code in `footyconnect-be` and `footyconnect-fe` so the tasks name files that already exist

If `specification.md` is missing, stop. Tell the user to refine that story first. Do not write the spec yourself in this skill.

If the spec needs a screen, field, status, or endpoint the architecture does not contain, do not invent one. Add it under Open questions and leave the related task out.

## Write the plan

Replace `docs/stories/<story>/plan.md` with this shape:

```markdown
# <Story> — Implementation plan

## Source
Link to the specification and the architecture sections this work uses.

## Backend
Ordered tasks. For each task name the layer, type, and endpoint from the architecture. Say what to add to an existing file when one already covers this behavior.

## Frontend
Ordered tasks. For each task name the route, page, and service folder from the architecture.

## Done when
The specification acceptance checklist, mapped to the tasks above. Do not add new behavior.

## Open questions
Only gaps where the specification asks for something the architecture does not describe. Leave this section out when there are none.
```

## Leave out

- A copy of the specification (purpose, screens, field lists, acceptance prose)
- New frameworks, patterns, or structural choices
- Changes to `docs/architecture.md` or `docs/delivery-plan.md`
- Timeline and phase estimates
- Tasks for other stories
- Any file other than `docs/stories/<story>/plan.md`
