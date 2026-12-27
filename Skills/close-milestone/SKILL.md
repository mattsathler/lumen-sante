---
name: close-milestone
description: Close an accepted Dead-Drop milestone by generating a Release package in release/, recording delivery, committing scoped work, and merging into main.
---

# Encerrar milestone

Use this skill only after the user confirms that every acceptance criterion, including all user-only GTA checks, has been accepted. A direct request to close the named milestone is that confirmation unless the message limits acceptance or conflicts with recorded evidence. That invocation authorizes the local branch, commit, and merge steps below. Do not push to a remote.

## Preflight

1. Read `AGENTS.md`, `Docs/README.md`, the target milestone, relevant decisions, and the current milestone indexes.
2. Identify the target by its file and slug. It must be the single accepted milestone in `Docs/milestones/em-andamento/`. If it is already in `concluidas/` with an `ENTREGUE` stamp, report that it is closed and stop without creating another commit.
3. Confirm all implementation and Codex-validation checkboxes are `[x]` and their evidence is recorded. Use the user's closure request as confirmation of the in-game checks and mark those `[x]` only under the rule above. Do not infer missing Codex evidence or fill in results the user did not provide.
4. Review all text included, shown, or logged by the plugin and confirm it is in English. Do not close a milestone while plugin content remains in another language.
5. Review `git status`, the current branch, local and locally known remote refs, and the diff. Identify every changed or new file that implements or documents this milestone. Keep unrelated work out of the commit. If scope is mixed or ambiguous, preserve the work and ask which paths belong to the milestone.
6. Confirm local `main` exists. If the milestone already records its branch base, preserve and verify it; if the branch must be created here, record the exact local `main` commit used as its base. Do not guess another default branch or fetch from a remote.

If implementation or Codex checks remain open, leave the milestone in its current state and report the exact open items. If in-game acceptance was not confirmed, leave its checkboxes open and wait for the user.

## Branch and commit

Use the exact local branch name `milestone/<slug>`, where `<slug>` is the milestone filename without `.md`.

- If that local branch exists, switch to it after confirming the worktree can switch without overwriting changes; verify its history contains the recorded base commit when one is documented.
- If the branch is missing, create it from local `main` with `git switch -c milestone/<slug> main`, then record the current `main` commit as its base. Do this only when no milestone implementation commits need to be copied from another branch and the worktree contains no unrelated changes. If relevant implementation commits exist elsewhere, or the target files cannot switch safely, stop and preserve the work rather than cherry-picking, rebasing, or changing the base.
- Do not create the branch from a remote ref or any base other than local `main`.
- Never reset, force-push, rebase, delete a branch, or stash changes as an automatic recovery step. If switching or branch ancestry could lose or misattribute work, stop and explain the exact state.

Stage only paths identified as belonging to this milestone. First commit its uncommitted implementation files and completed checklist/evidence updates on the milestone branch, reviewing the staged diff and running `git diff --cached --check`. Do not use a blanket add when unrelated changes are present. Use a clear message such as `milestone(<slug>): implementation`. Existing milestone commits stay intact; do not squash or rewrite history. If no implementation changes remain, verify that the accepted implementation is already present in the branch history.

After that implementation commit and before moving the page to `concluidas/`, generate the final Release build in the repository's `release/` folder:

`powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Build-Plugin.ps1 -OutputDir release`

Use the validated `-GameDir` from the milestone when it differs from the script default. Confirm the build succeeds and that both `release/DeadDrop.dll` and `release/DeadDrop.zip` exist. Record the exact command and package path in the milestone page. If the build fails, do not stamp or merge the milestone; fix an in-scope failure and retry, or report the concrete environment blocker.

## Entrega documental

After the release build succeeds, update the milestone document and closure links:

- Keep the readiness stamp as historical evidence when one exists.
- Add or update `**Carimbo de entrega:** ENTREGUE — aceite do usuário em AAAA-MM-DD.` using the actual acceptance date. If the user did not give a date, use the current local date.
- Set the state line to show delivery and the same acceptance date.
- Record build command, validation evidence, artifact path, accepted in-game environment, and known limitations from the existing evidence. Do not invent or upgrade evidence.
- Record the final Release build command and the exact DLL and ZIP paths under `release/`; confirm the artifact exists before applying the delivery stamp.
- Confirm every implementation, Codex, and user-only checklist item has the appropriate checked state.

Move the page from `em-andamento/` to `concluidas/` after the release build succeeds. Search the repository for the old path, filename, and milestone title. Update the overall, in-progress, and completed indexes, roadmap, top-level README, and any other links that point to the old location. Preserve historical details and do not edit unrelated milestone content. Stage and commit these closure-document updates on the milestone branch as a separate commit, including the delivered stamp and release artifact evidence.

## Merge into main

After the implementation and closure-document commits succeed:

1. Confirm the milestone branch worktree is clean and the closing commit is present.
2. Switch to local `main` and merge `milestone/<slug>` with a normal `git merge`; do not force or rewrite history.
3. Resolve a conflict only when both sides' intent is clear and can be preserved. Stop on ambiguous conflicts, unrelated dirty files, merge-hook failures, or unavailable Git identity; report the exact blocker without discarding changes.
4. Run `powershell -NoProfile -ExecutionPolicy RemoteSigned -File scripts/Validate-Docs.ps1` and review `git status` and the merge result. The final build already exists under `release/`; run no duplicate build or new gameplay tests unless a required close-time check fails.
5. Confirm `release/` contains the final DLL and ZIP and leave the branch available for history. Do not push or delete it.

Report the branch, implementation and closure-document commits, merge result, delivered stamp, release DLL and ZIP paths, documentation validation result, and any remaining limitation. A successful merge with incomplete or unverified acceptance is not a completed milestone.
