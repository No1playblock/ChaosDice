# Rule data synchronization

`sync_rule_data.py` parses the 72-row data table, Scripted Behaviors, and
pictogram slug table from the rule GDD. It generates both runtime copies:

- `Assets/StreamingAssets/Balance/rule_database.csv`
- the marked `R(...)` fallback block in `CommanderAndRuleSystems.cs`

Run from the repository root:

```powershell
python Tools/RuleDataSync/sync_rule_data.py `
  --gdd D:\UnityProject\my-game\design\gdd\규칙-데이터베이스.md
```

Validate that committed outputs are synchronized without writing:

```powershell
python Tools/RuleDataSync/sync_rule_data.py `
  --gdd D:\UnityProject\my-game\design\gdd\규칙-데이터베이스.md `
  --check
```

The generator preserves runtime-only columns (`Domain`, `SynergyTag`,
`MaxStacks`, `HasBoardMarker`, and `VisualMarker`) by `RuleId`, except for
explicit `MaxStacks=N` declarations in the GDD. `IconId` is regenerated from
the GDD pictogram slug table.
