# ChaosDice Agent Rules

## Documentation And Progress Records

- The design/docs repository `D:/UnityProject/my-game` is the single source of truth for
  progress, verification, and completion records. Skills such as `/balance-check`,
  `/story-done`, `/gate-check`, and `/architecture-review` read **only** that repository.
  Work recorded only in this repository is invisible to them and cannot be marked Done.
- **Do not create or maintain a progress log in this repository.** A duplicate
  `production/code-sync-progress.md` existed here, diverged from the docs repo for three
  weeks, and was merged back and deleted on 2026-07-24. Do not recreate it.
- After finishing a directive or story, write the record into `D:/UnityProject/my-game`:

  | What | Where (docs repo) |
  |---|---|
  | AC checkoff, Status, Test Evidence path, commit hash — canonical per-story record | `production/epics/<epic>/story-XXX.md` |
  | One dated section per work unit: scope, decisions made, verification results, commit hash | `production/code-sync-progress.md` |
  | Manual QA walkthroughs and screenshots | `production/qa/evidence/` |
  | Design contradictions found, disproved assumptions, follow-up work | the relevant GDD, or the directive's follow-up section |

- Match the language of the file you are appending to. The docs-repo progress log and
  story files are written in Korean; do not append English sections to them.
- This repository keeps only what a code reader needs: test code under `Assets/Tests/`,
  and implementation notes next to the code (e.g. `DiceOverlay-UGUI-Image-Sizing.md`).
- Commit messages must reference the story path, e.g.
  `Story: production/epics/gamble-hardcap/story-002-round-gamble-hardcap.md`.
- If a record cannot be written because the docs repo is unavailable, say so explicitly
  in the final report instead of writing the record here as a fallback.

## Unity UI Work

- Game UI must be authored with UGUI. Do not use UI Toolkit unless the user explicitly changes this rule.
- When asked to modify a specific UI area, modify only that requested root or subtree.
- Do not delete or regenerate the whole `ChaosDiceCanvas` for a local UI change.
- Do not change `CanvasVersionMarkerName` to force a full canvas rebuild.
- Do not call or add logic that removes `ChaosDiceCanvas` unless the user explicitly asks for a full UI rebuild.
- If another UI area may be edited by the user at the same time, treat it as user-owned state. Read it only when necessary and do not rewrite, recreate, or revert it.
- For hierarchy edits, preserve existing sibling UI roots and only replace children under the requested root when replacement is necessary.
- Prefer additive or targeted changes: add missing objects, update named objects, or replace a known child group instead of rebuilding unrelated screens.
- After UI work, save the active Unity scene and verify it is clean with `scene.isDirty == false`.

## Unity MCP Workflow

- Before changing Unity objects, inspect the current hierarchy or target object state, including inactive GameObjects when needed.
- After script changes, wait for Unity compilation and check the console for errors.
- Verify the exact target hierarchy paths and key sprite/text references after applying UI changes.
