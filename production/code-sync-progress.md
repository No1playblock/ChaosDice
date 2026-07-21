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

## 2026-07-21 - Augment S4 payout, risk, and defense

### Applied scope

- Added `RuleBehaviors.Payout.cs`, `RuleBehaviors.Risk.cs`, and `RuleBehaviors.Defense.cs`.
- Implemented the 15 S4 effects for rules 46-53, 62, 64-66, 69-70, and 72.
- Kept 68 `SpikeField` and 71 `LastRoar` deferred; 34 `ColdSnap` remains deferred.
- Migrated rule 49 `WinStreak` from inline settlement code to `RuleRuntimeState`.
- Kept rule 50 `Interest` on the existing `InterestRate` data path, with a no-op registry behavior to avoid duplicate payout logic.
- Synced rule 51 to `OpeningJackpot` and rule 64 to `MaxStacks=3` from the GDD.

### Runtime decisions

- Deterministic payout effects compose in `DeterministicMultiplier` and are capped once at 1.56 during final settlement.
- Chance jackpots compose in `SpikeMultiplier` and bypass that deterministic cap.
- Legacy S3 payout multiplier and additive payout bonus channels remain unchanged.
- Rule 47 is now `BossBet`; it applies its payout multiplier only on boss-wave settlements.
- Rule 49 remains an additive percentage-point bonus to preserve its existing EV and activation feedback.
- Rule 51 records the last five-wave round and triggers only on that round's first settlement.
- Rule 64 applies the previous loss count, then updates the count after the resolved profit/refund.
- Rule 69 tracks actual wave leak damage; zero damage yields the full x2 clear reward and leakage reduces the bonus continuously.
- Rule 70 marks enemies after 80% lane progress and reuses enemy `DamageTakenMultiplier`.
- Rule 72 stacks permanent x1.03 tower damage and prevents lethal base damage once per run.
- Rule 72 repair reads `EffectParam=0.10` and scales from base maximum HP; no repair percentage is hard-coded in runtime code.

### Data and verification

- `sync_rule_data.py`: 72 CSV rows, 72 C# rows, tiers 19/28/25.
- `sync_rule_data.py --check`: passed.
- S4 targeted EditMode tests: 10/10 passed.
- `RuleEffectDispatchTests`: 51/51 passed.
- EditMode full suite: 65/67 passed; two pre-existing `StreamingAssetsTextLoader` tests fail on an unexpected `UnityWebRequest InProgress` error log.
- Unity compilation errors: 0.
- Active scene: `SampleScene`, `isDirty == false`.

## 2026-07-21 - S4 follow-up: BossBet, SynergyTag, and tel kinds

### Applied scope

- Regenerated `rule_database.csv` and the generated C# fallback from the GDD.
- Added `BossBetBehavior` and passed the current boss-wave flag into payout-settlement trigger arguments.
- Removed the dead gamble stake-limit modifier path and restored the stake slider ceiling to available gold.
- Confirmed `UndyingCore` repair derives from rule 72 `EffectParam=0.10` and base maximum HP.
- Updated the S4 regression coverage for boss/non-boss payout settlement, generated data, and tel emission.

### SynergyTag comparison

- Before regeneration, exactly three stored values differed from the GDD mapping table: rule 50 `Economy -> Payout`, rule 51 `Risk -> Payout`, and rule 63 `Base -> Risk`.
- After regeneration, all 72 CSV rows and all 72 generated C# fallback rows match the GDD primary SynergyTag mapping; cross-tag metadata is not imported.
- Rule 51 is `Payout`; rule 50 is `Payout`; rule 63 is `Risk`.
- Generator validation passed with 72 rows and unchanged tier counts 19/28/25.

### Tel and regression verification

- Assigned S4 tel kinds emit for rules 46, 47, 48, 51, 52, 64 (`Payout`), 66, 69 (`Gold`), 70 (`Status`), and 72 (`Guard`).
- Rules 49, 50, 53, 62, and 65 remain `None`; 1,000 invocations emitted nothing and allocated 0 B.
- CSV behavior keys are all registered; no `Unregistered BehaviorKey` log was produced.
- Boss-wave settlement applied x1.50 and non-boss settlement remained x1.00, including the integration path that carries `isBossWave`.
- `RuleEffectDispatchTests`: 51/51 passed.
- EditMode full suite: 67/67 passed.
- PlayMode full suite: 2/2 passed.
- Unity compilation errors: 0.
- Active scene: `SampleScene`, `isDirty == false`; no scene edit was made by this patch.
- Excluded from this commit as unrelated/user-owned work: `SampleScene.unity`, `ObjectPoolManager.cs`, and `Assets/Resources/Towers/Alley_Anim2*`.
