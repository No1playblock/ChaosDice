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

## 2026-07-21 - Dice roll spin animation and staggered landing cues (#24 F6)

### Applied scope

- Imported the 12 padded _01 through _12 dice-spin sprites as 256x256 single sprites and created a looping 24 fps DiceSpin3DLoop clip plus a one-state DiceSpin Animator Controller.
- Added five inactive 128x128 DICE_SPIN_{i} sibling layers to the dice overlay. Face objects have no Animator, and no DiceCueNotifyRelay or Animation Event was added.
- Added roll/reroll presentation sequencing without changing RefreshDiceOverlay() face assignment or the gameplay DiceRoll cue path.
- Unheld dice spin and emit one staggered DiceLand cue each; held dice neither spin nor emit a landing cue. Close, confirm, reroll, and disable paths cancel residual presentation state.
- Scene changed: SampleScene.unity now serializes the five spin layers and the skin's 12 frame/controller references. The scene was saved and reread with isDirty == false.

### V1-V9 measured verification

- V1: animation asset reread found 12 object-reference keys, 24 fps, 0.5 s length, loop enabled, and 0 Animation Events.
- V2: controller reread found one Spin state as default, 0 parameters, and 0 transitions.
- V3: all 12 source/imported sprites were present as 256x256 Sprite/Single assets; the skin resolved 12/12 frames and the controller.
- V4: AC11 production-coroutine test with slots 0-2 held emitted exactly two DiceLand cues for slot variants 3 and 4; first landing was 0.603 s and the measured gap was 0.082 s.
- V5: automated hierarchy/runtime-state verification confirmed slots 0-2 remained inactive while slots 3-4 spun; literal human visual inspection was not performed through the automated test runner.
- V6: the measured 0.082 s landing-cue gap proves the cues were not frame-bunched; literal speaker/headphone listening was not performed.
- V7: source/behavior regression checks confirmed exactly one existing DiceRoll cue per initial-roll and reroll request path.
- V8: cancellation regression left 0 active spin layers and covered close, confirm, reroll, and disable cancellation paths without modifying face-refresh assignment.
- V9: EditMode full suite 71/71 passed; PlayMode full suite 3/3 passed; Unity C# compilation errors 0.

### Final Unity state

- Active scene: SampleScene, isDirty == false.
- Five DICE_SPIN_{i} layers reread as inactive, 128x128, non-raycast Images with the generated controller; face siblings have no Animator.
- Unrelated/user-owned ObjectPoolManager.cs, Alley animation assets, and the pre-existing Alley/payout/rules scene hunks were excluded from this commit.
