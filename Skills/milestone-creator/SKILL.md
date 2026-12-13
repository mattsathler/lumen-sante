---
name: milestone-creator
description: Define or revise Lumen Santé milestones with complete implementation scope, agent-verifiable checklists, and a separate in-game validation checklist for the user.
---

# Lumen Santé milestone creator

For implementation, follow `../milestone-implementer/SKILL.md`: finish every implementation and agent-validation item before handing off in-game checks. Never mark an unchecked behavior done without evidence.

Use this skill when creating, refining, or preparing implementation of a Lumen Santé milestone. Read `Docs/README.md`, the relevant product and architecture decisions, and the current milestone before editing. Treat accepted user decisions as authoritative; identify proposals and open questions without silently promoting them to requirements.

## Required milestone structure

Every milestone document must include:

- objective, scope, dependencies, and explicit exclusions;
- observable behavior and acceptance criteria covering every user-proposed flow;
- an implementation checklist with individually verifiable actions;
- an agent validation checklist for all checks that can be performed without launching or operating the game;
- an in-game checklist containing only observations and interactions that require the user's GTA installation;
- completion criteria and a short record of build and validation evidence.

Use Markdown checkboxes. Keep each item atomic: one action or one concrete outcome per checkbox. Map each acceptance criterion to at least one checklist item so no proposed behavior falls through planning. Include error paths, persistence, cleanup, and safe fallbacks when they are part of the scope.

## Work ownership

Codex owns the milestone implementation and all validation that can be run from the repository or development environment: code and data changes, project integration, builds, static inspection, serialization checks, and relevant automated checks when requested or required by project instructions. Continue until the implementation and these checks are complete; do not ask the user to implement project work.

The user owns only in-game validation that requires their installed GTA V Enhanced environment or direct observation of gameplay. Make these checks specific and reproducible, with setup, action, and expected result. Keep them distinct from agent-verifiable checks. If the game is unavailable to Codex, report the exact in-game checks still awaiting the user; do not mark the milestone fully validated until results are returned.

## Planning and implementation

1. Inspect existing code, assets, decisions, and available APIs before deciding what to reuse. Record old-project code as a reference when runtime or API compatibility is uncertain.
2. Resolve blocking product questions from existing session decisions where possible. If a material choice remains open, define a concrete proposal and continue independent work; do not encode an unapproved proposal as a confirmed requirement.
3. Break the complete scope into implementation and validation checkboxes. Cover primary flows, alternate entry points, persistence, failure handling, cleanup, and build/package integration when relevant.
4. During implementation, update checkboxes as work is completed. Run the applicable build and checks. A clean build alone does not establish gameplay behavior.
5. Report completed implementation and agent validation separately from the user-only in-game checklist. Give the user the exact steps needed for that final validation.

## Checklist language

Prefer concrete checks such as:

- `[ ] The last selected profile ID and its last valid position persist independently.`
- `[ ] Release build succeeds with the configured Enhanced API reference.`
- `[ ] In-game: with two profiles, restart after selecting each one and confirm the matching position is restored.`

Avoid vague items such as “finish feature”, “test everything”, or “works correctly”. Do not add milestones or expand scope beyond the user's direction.
