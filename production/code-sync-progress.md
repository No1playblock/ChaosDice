# Code Sync Progress

## 2026-07-21 - RuleEffectDispatch behavior split

### Applied files

- `Assets/Scripts/ChaosDice/Core/RuleEffectDispatch.cs`
- `Assets/Scripts/ChaosDice/Core/RuleBehaviors.Tower.cs`
- `Assets/Scripts/ChaosDice/Core/RuleBehaviors.Board.cs`
- `Assets/Scripts/ChaosDice/Core/RuleBehaviors.Economy.cs`
- `Assets/Scripts/ChaosDice/Core/RuleBehaviors.Yacht.cs`
- `Assets/Tests/EditMode/RuleEffectDispatchTests.cs` (S3T8 and S3T11 source-file lookup only)

Unity generated the corresponding `.meta` files for the four new behavior files.

### Mechanical verification

- Types before: 77
- Types after: 77
- Sorted types diff: empty
- Moved behavior body lines: 1,006 deleted / 1,006 added, exact text match
- Remaining behavior class definitions in `RuleEffectDispatch.cs`: `RuleBehaviorBase`, `NotImplementedBehavior`
- `RuleBehaviorRegistry.BuildRegistry()`, its 66 registrations, and `GddBehaviorCount` validation remain in `RuleEffectDispatch.cs`

### Final line counts

- `RuleEffectDispatch.cs`: 1,261
- `RuleBehaviors.Tower.cs`: 380
- `RuleBehaviors.Board.cs`: 134
- `RuleBehaviors.Economy.cs`: 227
- `RuleBehaviors.Yacht.cs`: 293

### Unity verification

- StreamingAssets baseline rerun: 1/1 passed (`EditorPreloadGatesQueriesThenLoadsAllFourCsvFiles`)
- S3T8 and S3T11 targeted rerun: 2/2 passed
- EditMode full suite: 57/57 passed
- PlayMode full suite: 2/2 passed
- Unity compilation errors: 0
- Active scene: `SampleScene`, `isDirty == false`
