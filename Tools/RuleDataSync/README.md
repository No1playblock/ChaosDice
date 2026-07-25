# Rule data synchronization

`sync_rule_data.py` parses the 72-row data table, Scripted Behaviors,
pictogram slugs, `TelKind`, and `VisualMarker`/`HasBoardMarker` authority
tables from the rule GDD. It generates both runtime copies:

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

The generator preserves only runtime fields that do not yet have a GDD
authority (`Domain`, plus `MaxStacks` when no explicit `MaxStacks=N`
declaration exists). `IconId`, `SynergyTag`, `TelKind`, `VisualMarker`, and
`HasBoardMarker` are regenerated from their GDD authority tables.
