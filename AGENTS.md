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

### UI Value Ownership (Scene Wins)

**Once a UI object exists in the saved scene, its serialized values are owned by the
user, not by code.** Position, size, color, text, sprite reference, anchors — the
user sets these in the Hierarchy/Inspector and expects them to survive. Code may
read them. Code may not re-author them.

This is not a style preference. Values hand-edited in the Inspector were repeatedly
reverted because generated code re-applied its own values on top of them.

**Rule 1 — Write only the field the request names.**

| Change | Do exactly this | Never do this |
|---|---|---|
| Displayed text | Set `.text` on the existing `TMP_Text` | Recreate the label, its RectTransform, font, or parent layout |
| Icon / image asset | Assign `.sprite` on the existing `Image` | Destroy and re-add the Image, or re-run the panel builder |
| Color / tint | Set `.color` on the target Graphic | Re-apply a palette pass across the subtree |
| Show / hide | `SetActive` on the target | Instantiate a fresh copy, or delete the hidden one |
| Size / position | Write only the changed RectTransform fields | Re-layout siblings that did not move |

Touching one field of an object does not license rewriting its other fields. If a
sprite swap needs a different 9-slice border, change `.type` /
`pixelsPerUnitMultiplier` and nothing else — the RectTransform stays as authored.

**Two kinds of writes — only one of them is restricted.**

Ask where the value comes from:

| | Source | Runs | Example |
|---|---|---|---|
| **Data write** ✅ | Game state at runtime | Automatically, every frame or event — as it must | `waveText.text = wave`, gold amount, HP fill, gauge color by charge state |
| **Spec write** 🔴 | A design doc, mockup, or spec constant | Only when a human runs the editor command | Anchored position, size, font size, palette color, default sprite, layout |

Data writes are normal and expected. Rules 3–5 restrict **spec writes only**.
A `Update` that pushes the current wave number into a label is correct code.
A `Update` that re-stamps that label's font size and position is the bug.

**Rule 2 — Every serialized field has exactly one owner: code or the scene, never both.**

If code writes a field from game state, that field is code-owned: editing it in the
Inspector will not stick, and that is correct behavior. Change the code constant
instead. If the scene owns it, code never writes it.

A field written by both is the defect. When you add a data write, check the field is
not one the user is expected to author — and when in doubt, say which owner you
assumed in your report rather than writing it silently.

**Rule 3 — Spec-application code must never run by itself.**

Functions that write authored values onto existing objects (`Retrofit*`,
`Apply*Sizing`, `Ensure*Ui`, any "make the scene match the spec" pass) are
**human-triggered tools**, not lifecycle code. They must not be reachable from:

- `Awake`, `OnEnable`, `Start`, `Update`, `LateUpdate`, `OnValidate`
- any caching or lookup path (see Rule 4)
- overlay open/close handlers, or any per-frame or per-interaction event

They run only from an explicit editor menu command (`Tools/ChaosDice/...`) that a
person invokes deliberately. Such a command must register `Undo` and must not save
the scene itself — the user decides whether to keep the result.

`ChaosDiceRuntimeUI` is `[ExecuteAlways]`, so Edit Mode is **not** automatically
safe: Edit-Mode lifecycle callbacks fire too, and have overwritten user edits before.

**Rule 4 — A function named `Cache*` / `Get*` / `Find*` must not write.**

The worst regressions came from a value-writing call hidden inside a function whose
name promised pure lookup. If you need a reference, resolve the reference and stop.
Do not "fix up" what you find along the way. Keep the write in a separately named
function that only a human-triggered path calls.

**Rule 5 — Runtime construction is create-only.**

Runtime code may create UI that does not exist yet (cold start, no canvas). It must
guard on `if (x == null)` and, for anything already present, leave every serialized
value untouched. Existing object = nothing to do.

- Do not delete or regenerate children because a version/spec marker mismatches.
- Do not bump a version marker to force a change to take effect. If a value change
  needs a marker bump, the write is in the wrong place — fix the write path.

**Rule 6 — Never write placeholder values into live UI.**

If a data source is missing (unassigned manager, null model), log an error and
return. Do not write sample/fallback text or numbers into real UI objects — it is
indistinguishable from real data and silently replaces authored content.

**Rule 7 — Verification, and what "it rolled back" usually means.**

After UI work: sibling count and order under the parent unchanged, scene diff shows
only the intended property, then save and confirm `scene.isDirty == false`.

Automated drift checks report only — they must never auto-correct. Assert on
existence and color; **do not assert coordinates**, which are user-owned.

When the user reports that their edits reverted, check in this order before touching
code: (1) were the edits made during Play Mode? Unity discards those on exit and no
code can prevent it. (2) was the scene saved before Play? An unsaved edit is not a
retrofit bug. Only after both are ruled out, look for an automatic write path.

## Unity MCP Workflow

- Before changing Unity objects, inspect the current hierarchy or target object state, including inactive GameObjects when needed.
- After script changes, wait for Unity compilation and check the console for errors.
- Verify the exact target hierarchy paths and key sprite/text references after applying UI changes.
