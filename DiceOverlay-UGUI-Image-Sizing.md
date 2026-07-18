# DiceOverlay UGUI Image Sizing

기준 코드:

- `Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SizedScreens.cs`
  - `CreateDiceOverlayPanel`
  - `CreateDiceStakeSlider`
- `Assets/Scripts/ChaosDice/UI/ChaosDiceUiSkin.cs`
  - `AutoAssign`

작성 기준:

- `UGUI Size`는 코드에서 `AddPixelPanel`, `AddPixelImage`, `MakePixelButton`, `Place`에 넣은 `width x height` 값이다.
- `AddPixelPanel`과 `MakePixelButton`은 내부에서 `ApplySprite`를 사용하며 `Image.preserveAspect = false`로 설정된다.
- `AddPixelImage`는 호출부의 마지막 인자에 따라 `preserveAspect`가 결정된다.
- 텍스트 전용 오브젝트와 `sprite = null`인 구조용 패널은 제외했다.

## Static Images

| Hierarchy object | UGUI Size | Sprite field | Asset path | Native Size | Preserve Aspect | Note |
|---|---:|---|---|---:|---|---|
| `DiceOverlaySheet` | `920 x 1510` | `DiceOverlayBase` | `Assets/Art/UIAssets/diceOverlay/panel_base_yacht_time.png` | `860 x 1412` | `false` | Main cream overlay panel |
| `DICE_CLOSE` | `96 x 96` | `ButtonClose` | `Assets/Art/UIAssets/diceOverlay/button_close_x.png` | `96 x 96` | `false` | Close button image |
| `BettingTitlePanel` | `760 x 121` | `DiceBettingTitlePanel` | `Assets/Art/UIAssets/diceOverlay/panel_title_betting_select.png` | `477 x 76` | `false` | Betting section title background |
| `BettingSection/GoldIcon` | `42 x 43` | `IconCurrencyChip` | `Assets/Art/UIAssets/Main/Final/icon_currency_chip.png` | `1082 x 1117` | `true` | "보유 골드" icon |
| `DICE_PRESET_0` | `180 x 72` | `ButtonMin` | `Assets/Art/UIAssets/diceOverlay/button_min_blank.png` | `179 x 72` | `false` | "최소" preset |
| `DICE_PRESET_1` | `180 x 72` | `ButtonMin` | `Assets/Art/UIAssets/diceOverlay/button_min_blank.png` | `179 x 72` | `false` | "1/2" preset |
| `DICE_PRESET_2` | `190 x 61` | `ButtonAllIn` | `Assets/Art/UIAssets/diceOverlay/button_all_in_blank.png` | `190 x 61` | `false` | "올인" preset |
| `DICE_STAKE_MINUS` | `70 x 74` | `ButtonStakeMinus` | `Assets/Art/UIAssets/diceOverlay/button_minus.png` | `70 x 74` | `false` | Stake minus |
| `DICE_STAKE_PLUS` | `70 x 74` | `ButtonStakePlus` | `Assets/Art/UIAssets/diceOverlay/button_plus.png` | `70 x 74` | `false` | Stake plus |
| `DiceStakeAmountPanel` | `290 x 78` | `DiceExpectedPayoutPanel` | `Assets/Art/UIAssets/diceOverlay/panel_expected_payout_blank.png` | `290 x 78` | `false` | Contains `DiceStakeLabel`, `StakeGoldIcon`, `DiceStakeAmount` |
| `DiceStakeAmountPanel/StakeGoldIcon` | `44 x 46` | `IconCurrencyChip` | `Assets/Art/UIAssets/Main/Final/icon_currency_chip.png` | `1082 x 1117` | `true` | Current stake icon |
| `RollTitlePanel` | `760 x 74` | `DiceBettingTitlePanel` | `Assets/Art/UIAssets/diceOverlay/panel_title_betting_select.png` | `477 x 76` | `false` | Dice roll section title background |
| `DICE_FACE_0..4` | `122 x 128` | `DiceWhite[0]` initially | `Assets/Art/UIAssets/diceOverlay/dice_white_1.png` | `122 x 128` | `true` | Runtime swaps to other dice sprites |
| `DICE_HOLD_0..4` | `128 x 128` | `DiceBorder` | `Assets/Art/UIAssets/diceOverlay/dice_border.png` | `128 x 128` | `true` | Hidden until held dice is selected |
| `MultiplierSection` | `760 x 442` | `DiceMultiplierTableOuter` | `Assets/Art/UIAssets/diceOverlay/panel_multiplier_table_outer.png` | `760 x 442` | `false` | Multiplier table panel |
| `DICE_PAYOUT_ROW_0..7` | `430 x 44` | `DiceMultiplierTableRow` | `Assets/Art/UIAssets/diceOverlay/panel_multiplier_table_row.png` | `271 x 52` | `false` | Runtime can swap selected row to green |
| `ExpectedPayoutSection` | `760 x 78` | `DiceExpectedPayoutPanel` | `Assets/Art/UIAssets/diceOverlay/panel_expected_payout_blank.png` | `290 x 78` | `false` | Contains fixed label, formula, result labels |
| `DICE_ROLL` | `340 x 132` | `ButtonRoll` | `Assets/Art/UIAssets/diceOverlay/button_roll_blank.png` | `249 x 132` | `false` | Roll action button |
| `DICE_ROLL/RollIcon` | `75 x 84` | `DiceRollIcon` | `Assets/Art/UIAssets/diceOverlay/icon_roll_dice.png` | `75 x 84` | `true` | Roll button icon |
| `DICE_CONFIRM` | `340 x 132` | `ButtonConfirm` | `Assets/Art/UIAssets/diceOverlay/button_confirm_blank.png` | `239 x 132` | `false` | Confirm action button |
| `DICE_CONFIRM/ConfirmIcon` | `82 x 84` | `DiceConfirmIcon` | `Assets/Art/UIAssets/diceOverlay/icon_confirm_check.png` | `82 x 84` | `true` | Confirm button icon |
| `DiceStakeSlider/Background` | `575 x 34` | `DiceSliderEmpty` fallback `ProgressEmpty` | `Assets/Art/UIAssets/diceOverlay/progress_empty.png` | `640 x 70` | `false` | `slider_empty.png` is referenced but currently missing |
| `DiceStakeSlider/DiceStakeSliderFill` | `575 x 34` | `DiceSliderFull` fallback `ProgressFull` | `Assets/Art/UIAssets/diceOverlay/progress_full.png` | `640 x 70` | `false` | `slider_full.png` is referenced but currently missing |
| `DiceStakeSlider/Handle` | `72 x 72` | `IconCurrencyChip` | `Assets/Art/UIAssets/Main/Final/icon_currency_chip.png` | `1082 x 1117` | `true` | Slider handle |

## Runtime-swapped Images

| Target object | UGUI Size | Runtime sprite candidates | Asset path pattern | Native Size |
|---|---:|---|---|---:|
| `DICE_FACE_0..4` | `122 x 128` | `DiceWhite[0..5]` | `Assets/Art/UIAssets/diceOverlay/dice_white_1..6.png` | `122 x 128` |
| `DICE_FACE_0..4` | `122 x 128` | `DiceYellow[0..5]` | `Assets/Art/UIAssets/diceOverlay/dice_yellow_1..6.png` | `124 x 128` for `dice_yellow_1.png` |
| `DICE_FACE_0..4` | `122 x 128` | `DiceBlue[0..5]` | `Assets/Art/UIAssets/diceOverlay/dice_blue_1..6.png` | `128 x 128` for `dice_blue_1.png` |
| `DICE_PAYOUT_ROW_0..7` | `430 x 44` | `DiceMultiplierTableRowGreen` | `Assets/Art/UIAssets/diceOverlay/panel_multiplier_table_row_green.png` | `271 x 52` |

## Notes

- `DiceStakeAmountPanel` currently uses `panel_expected_payout_blank.png` because the same blank rounded panel is reused for stake amount and expected payout sections.
- `DiceStakeAmountPanel` text structure is:
  - `DiceStakeLabel`: fixed text, "베팅"
  - `StakeGoldIcon`: currency icon
  - `DiceStakeAmount`: runtime-updated stake value only
- `ExpectedPayoutSection` text structure is:
  - `DicePayoutLabel`: fixed text, "예상 정산:"
  - `DicePayoutFormula`: stake and multiplier formula text
  - `DicePayoutResult`: result text after `=`, with separate color handling
- `DiceSliderEmpty` and `DiceSliderFull` fields point to `slider_empty.png` and `slider_full.png`, but those files are not present in the current `diceOverlay` folder. Because of the null-coalescing fallback in `CreateDiceStakeSlider`, the actual images used are `progress_empty.png` and `progress_full.png`.
