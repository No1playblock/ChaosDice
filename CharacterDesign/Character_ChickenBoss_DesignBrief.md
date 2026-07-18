# Character ChickenBoss Design Brief (치킨집 사장 골렘)

## Purpose

This document records the art direction for **Character A — 치킨집 사장 (chicken-shop owner)**,
the high-HP melee bruiser, so the asset can be drawn to match the shared Chaos Dice direction.

> **Race note**: In the current concept, every playable character is a **golem** that lives a
> human-like life with a job. Character A is a golem who runs a fried-chicken shop. The body is a
> golem; the job is read through props and clothing layered on top. See world concept doc below.

## Source References

- Planning document root: `D:\UnityProject\my-game`
- World/race concept: `D:\UnityProject\my-game\design\gdd\golem-world-concept.md`
- Character concept document: `D:\UnityProject\my-game\design\gdd\캐릭터-데이터.md`
- Skill data document: `D:\UnityProject\my-game\design\gdd\스킬-데이터.md`
- HUD/layout document: `D:\UnityProject\my-game\design\ux\ui-layout-prompt-ingame-hud.md`
- Line/shading style reference: `D:\UnityProject\my-game\CharacterReference.png`
- **Golem body references**: `D:\UnityRepository\ChaosDice\CharacterDesign\Golem1.png` … `Golem4.png`
- Unity project asset destination: `D:\UnityRepository\ChaosDice\Assets\Art\Characters`

## Character

- Character ID: `0`
- Data asset: `Assets/Data/Characters/Character_ChickenBoss.asset`
- Display name: `치킨집 사장`
- Fantasy: heavy, satisfying single-hit punch. Slow but certain rhythm.
- Combat identity: melee bruiser. High HP (1400) and high ATK (20) at low attack speed (1.4),
  basic attacks land hard; skills are slow heavy slams that finish in one big burst.
- Passive: **바삭바삭 (Extra Crispy)** — every 5th auto attack becomes a 바삭 강타 (×2.0).
- Key mood: a sturdy, friendly neighborhood fried-chicken shop owner — confident, a little gruff,
  smells of hot oil. Cozy slice-of-life tone, readable as part of a casual dice game. Comedic,
  not menacing, despite being a big rocky golem.

## Visual Style

Match `CharacterReference.png` for line and shading; match `Golem1~4.png` for the golem body.

Style traits:

- Simple indie 2D cartoon game art.
- Thick dark charcoal/black outline.
- Flat muted color blocks.
- Soft, minimal cel shading.
- Low-detail shapes, not painterly.
- Compact, rounded, chibi-like proportions.
- Top-down or top-down 3/4 game perspective.
- Cozy local tone rather than high-detail fantasy illustration.

Golem race traits — a VARIED race, not one repeated shape:

- Clay/stone body, earthy brown base color, thick dark outline, chibi proportions.
- Teal/blue-green gem patches used as eyes and as a few body accents (the golem's "core").
- Short, stubby teal limbs.
- Body plans differ per individual (see `Golem1~4.png`): the body may be a single round blob, a tall
  oval, or a two-part head-over-torso build; feet range from two to four or a row of several tiny ones;
  and the head differs — some golems have **no sprout**, some **one** yellow leaf sprout, some **two**,
  some a small stubby **nose** instead. Do NOT default every golem to a head sprout.
- The job reads through props/clothing layered **on top of** the golem body; the golem silhouette must stay readable.

Body archetype for this character (match `Character_ChickenBoss_Concept.png`):

- A large, heavy, single **round** body (melee-bruiser bulk). Two hexagonal teal gem eyes, **one** small
  yellow leaf sprout on top, two stubby teal arms, short sturdy feet.

Avoid:

- Realistic rendering, glossy anime finish, painterly concept art.
- A scary/monstrous or hulking medieval golem look — keep it cute and friendly.
- Excessive particles or complex effects.
- Text, watermarks, UI frames, or background scenery in source assets.
- Props so large they hide that this is a golem.

## Palette And Motifs

Recommended palette:

- Earthy brown clay body (slightly warmer/redder brown than the neutral reference golems to read as "warm kitchen").
- Teal/blue-green gem eyes and a few small gem patches on the body (core).
- Warm fried-chicken accents: golden-yellow, toasty orange, muted red.
- One small yellow leaf sprout on top.

Motifs:

- Apron (white or muted red/orange, lightly grease-marked).
- Kitchen tongs held in one stubby hand.
- A drumstick or chicken piece as a charm/accent.
- Dice-dot symbol somewhere small (apron pocket or name tag) to tie into the Chaos Dice world.
- Sturdy, heavy stance to sell the high-HP bruiser identity.

## Required Assets

### HUD Portrait

Use:

- HUD portrait button.
- Character info overlay portrait.
- `CharacterData.portrait`.

Composition:

- Bust portrait, front three-quarter view.
- Face and shoulders large, centered in a square canvas.
- Generous transparent padding.
- Readable at small HUD size.

Planned output:

- Source: `Assets/Art/Characters/Character_ChickenBoss_Portrait_Source.png`
- Final transparent Sprite: `Assets/Art/Characters/Character_ChickenBoss_Portrait.png`
- Connected to: `Assets/Data/Characters/Character_ChickenBoss.asset` field `portrait`

### In-Game Standing Sprite

Use:

- InGame battle screen player character (player at bottom, monster at top, facing each other).

Composition:

- Full-body standing idle pose.
- Top-down 3/4 rear view, character faces north/up-screen.
- Back of head/body and apron tie visible; tongs can be held forward/up-screen.
- Feet visible, centered with transparent padding.

Planned output:

- Source: `Assets/Art/Characters/Character_ChickenBoss_Standing_TopView_Source.png`
- Final transparent Sprite: `Assets/Art/Characters/Character_ChickenBoss_Standing_TopView.png`
- Scene placement: `Assets/Scenes/SampleScene.unity`, `UICanvas/UI_InGameHUD/PlayerSlot`

## InGame HUD Placement

- Player slot: `UICanvas/UI_InGameHUD/PlayerSlot` (lower screen, faces up/north).
- Monster slot: `UICanvas/UI_InGameHUD/MobSlot` (upper screen, faces down/south).

The standing sprite is drawn from a top-down 3/4 rear view so it visually faces the monster.

## Generation Workflow

Default workflow (same as Character_TrotSinger):

1. Generate the asset on a flat `#00ff00` chroma-key background.
2. Copy the generated source PNG into `Assets/Art/Characters`.
3. Remove chroma key into a transparent PNG with:

```powershell
python C:\Users\JG_HAN\.codex\skills\.system\imagegen\scripts\remove_chroma_key.py `
  --input <source.png> `
  --out <final.png> `
  --auto-key border `
  --soft-matte `
  --transparent-threshold 12 `
  --opaque-threshold 220 `
  --despill
```

4. Import final PNGs in Unity as Sprite:

- `textureType = Sprite`
- `spriteImportMode = Single`
- `alphaIsTransparency = true`
- `mipmapEnabled = false`
- `filterMode = Bilinear`
- `maxTextureSize = 2048`

## Prompt Template: HUD Portrait

```text
Use case: stylized-concept
Asset type: Unity 2D game HUD character portrait
Reference style: Match CharacterReference.png and Golem1-4.png: simple indie 2D cartoon game art, thick dark outline, low-detail flat colors, soft minimal cel shading, small rounded chibi proportions, charming but not glossy, not realistic, not anime, not painterly.
Primary request: Draw Chaos Dice Character A, a friendly neighborhood fried-chicken shop owner who is a GOLEM (치킨집 사장), as a square HUD portrait.
Subject: a cute clay/stone golem with a large single ROUND earthy warm-brown body (heavy bruiser bulk), two teal/blue-green gem eyes and a few small teal gem patches as its core, ONE small yellow leaf sprout on top of the head, two short stubby teal arms and short sturdy feet. It is a chicken-shop owner: wearing a lightly grease-marked apron, holding kitchen tongs in one stubby hand, with a small drumstick accent. Sturdy heavy build to read as a strong melee bruiser. Keep details readable and sparse like the reference. The golem silhouette must stay clearly visible under the apron.
Composition/framing: bust portrait, centered, front three-quarter view, face and shoulders large, generous padding, suitable for a small in-game portrait button.
Scene/backdrop: perfectly flat solid #00ff00 chroma-key background for background removal.
Constraints: one character only. No text, no watermark, no UI frame. Background must be uniform #00ff00 with no shadow, no gradient, no texture, no floor. Do not use #00ff00 in the character.
```

## Prompt Template: Standing Top-View Sprite

```text
Use case: stylized-concept
Asset type: Unity 2D in-game top-view standing character sprite
Reference style: Match CharacterReference.png and Golem1-4.png: simple indie 2D cartoon game art, thick dark outline, muted flat colors, low-detail flat shapes, soft minimal cel shading, squat rounded chibi proportions, readable top-down 3/4 perspective.
Primary request: Draw Chaos Dice Character A, a fried-chicken shop owner who is a GOLEM (치킨집 사장), as an in-game standing sprite for a top-view battle screen.
Gameplay orientation: This is the player character placed near the bottom of the screen, looking upward toward a monster at the top. Show the character from a top-down 3/4 rear view, facing north/up-screen. The back of the head/body and the apron tie should be visible.
Subject: a cute clay/stone golem with a large single ROUND earthy warm-brown body (heavy bruiser bulk), two teal gem-core eyes, ONE small yellow sprout on top, two short stubby teal arms and short sturdy legs. Chicken-shop owner outfit: apron tied at the back, kitchen tongs held forward/up-screen in one hand. Sturdy heavy stance for a high-HP melee bruiser. Golem body must stay readable.
Composition/framing: full body standing idle pose, centered, feet visible, no ground, generous padding, sprite should work at small scale. Character direction must clearly face upward/north.
Scene/backdrop: perfectly flat solid #00ff00 chroma-key background for background removal.
Constraints: one character only. No text, no watermark, no UI frame. No cast shadow. Background must be uniform #00ff00 with no gradient, texture, floor, or lighting variation. Do not use #00ff00 in the character.
```
