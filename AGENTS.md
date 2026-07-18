# ChaosDice Agent Rules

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
