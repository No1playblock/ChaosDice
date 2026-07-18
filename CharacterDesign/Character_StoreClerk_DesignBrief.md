# Character StoreClerk Design Brief (편의점 알바 골렘)

## Purpose

This document records the art direction for **Character C — 편의점 알바 (convenience-store part-timer)**,
the fast, fragile crit-gamble melee, so the asset can be drawn to match the shared Chaos Dice direction.

> **Race note**: In the current concept, every playable character is a **golem** that lives a
> human-like life with a job. Character C is a golem working a convenience-store shift. The body is a
> golem; the job reads through a store vest, name tag, and a barcode scanner. See world concept doc below.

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

- Character ID: `2`
- Data asset: `Assets/Data/Characters/Character_StoreClerk.asset`
- Display name: `편의점 알바`
- Fantasy: crit-gamble. Ordinary hits suddenly jackpot into big crits; chains snowball late.
- Combat identity: fast fragile melee. Low HP (750) and low ATK (10) but high attack speed (2.0) and
  the only character with base crit (CritChance 0.25, CritMult 3.0).
- Passive: **럭키드로우 (Lucky Draw)** — on crit, the next 1 hit gains +50%; can chain.
- Key mood: a plucky, slightly worn-out convenience-store part-timer — quick, scrappy, "lucky draw"
  energy. Cozy slice-of-life tone, comedic, readable as part of a casual dice game.

## Visual Style

Match `CharacterReference.png` for line and shading; match `Golem1~4.png` for the golem body.

Style traits: simple indie 2D cartoon game art; thick dark outline; flat muted colors; soft minimal
cel shading; low-detail shapes; compact rounded chibi proportions; top-down 3/4 perspective.

Golem race traits — a VARIED race, not one repeated shape:

- Clay/stone body, earthy brown base color, thick dark outline, chibi proportions; this one a softer,
  lighter, more nimble build.
- Teal/blue-green gem eyes and a few small gem accents (the core).
- Short, stubby teal limbs.
- Body plans differ per individual (see `Golem1~4.png`): the body may be a single round blob, a tall
  oval, or a two-part head-over-torso build; feet range from two to four or a row of several tiny ones;
  and the head differs — some golems have **no sprout**, some **one** yellow leaf sprout, some **two**,
  some a small stubby **nose** instead. Do NOT default every golem to a head sprout.
- The job reads through props/clothing layered **on top of** the golem body; golem silhouette stays readable.

Body archetype for this character (match `Character_StoreClerk_Concept.png`):

- A **two-part body** — a wide rounded head over a boxy lower torso. Two gem eyes, **two** small yellow
  leaf sprouts on top, a row of **several tiny quick feet** (4–5), two stubby teal arms.

Avoid: realistic rendering, glossy anime finish, painterly art; scary/monstrous golem; excessive
particles; text/watermarks/UI frames/background scenery in source assets.

## Palette And Motifs

Recommended palette:

- Earthy brown clay body.
- Teal gem eyes/accents (core).
- Convenience-store vest colors: muted blue/green or red-and-white striped apron-vest.
- Two small yellow leaf sprouts on top.

Motifs:

- Store vest with a small name tag.
- Handheld barcode scanner gun (held forward).
- Optional snack prop (a small rice-ball/hotbar) as a charm.
- Dice-dot symbol on the name tag to tie into the Chaos Dice world.
- Light, quick stance to sell the fast fragile crit identity.

## Required Assets

### HUD Portrait

Use: HUD portrait button, character info overlay portrait, `CharacterData.portrait`.

Composition: bust portrait, front three-quarter view, face and shoulders large, centered square
canvas, generous transparent padding, readable at small HUD size.

Planned output:

- Source: `Assets/Art/Characters/Character_StoreClerk_Portrait_Source.png`
- Final transparent Sprite: `Assets/Art/Characters/Character_StoreClerk_Portrait.png`
- Connected to: `Assets/Data/Characters/Character_StoreClerk.asset` field `portrait`

### In-Game Standing Sprite

Use: InGame battle screen player character (player at bottom, monster at top, facing each other).

Composition: full-body standing idle pose, top-down 3/4 rear view facing north/up-screen, back of
head/body and vest visible, scanner held forward/up-screen, feet visible, centered with transparent
padding.

Planned output:

- Source: `Assets/Art/Characters/Character_StoreClerk_Standing_TopView_Source.png`
- Final transparent Sprite: `Assets/Art/Characters/Character_StoreClerk_Standing_TopView.png`
- Scene placement: `Assets/Scenes/SampleScene.unity`, `UICanvas/UI_InGameHUD/PlayerSlot`

## InGame HUD Placement

- Player slot: `UICanvas/UI_InGameHUD/PlayerSlot` (lower screen, faces up/north).
- Monster slot: `UICanvas/UI_InGameHUD/MobSlot` (upper screen, faces down/south).

The standing sprite is drawn from a top-down 3/4 rear view so it visually faces the monster.

## Generation Workflow

Default workflow (same as Character_ChickenBoss):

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

- `textureType = Sprite`, `spriteImportMode = Single`, `alphaIsTransparency = true`,
  `mipmapEnabled = false`, `filterMode = Bilinear`, `maxTextureSize = 2048`

## Prompt Template: HUD Portrait

```text
Use case: stylized-concept
Asset type: Unity 2D game HUD character portrait
Reference style: Match CharacterReference.png and Golem1-4.png: simple indie 2D cartoon game art, thick dark outline, low-detail flat colors, soft minimal cel shading, small rounded chibi proportions, charming but not glossy, not realistic, not anime, not painterly.
Primary request: Draw Chaos Dice Character C, a plucky convenience-store part-timer who is a GOLEM (편의점 알바), as a square HUD portrait.
Subject: a cute clay/stone golem with a TWO-PART body — a wide rounded head over a boxy lower torso (softer lighter nimble build), two teal/blue-green gem eyes and small teal gem accents as its core, TWO small yellow leaf sprouts on top, a row of several tiny quick feet (4–5), two short stubby teal arms. It is a convenience-store worker: wearing a store vest with a small name tag, holding a handheld barcode scanner, optional small snack prop. Quick, scrappy, slightly tired but cheerful expression. Keep details readable and sparse like the reference. The golem silhouette must stay clearly visible under the vest.
Composition/framing: bust portrait, centered, front three-quarter view, face and shoulders large, generous padding, suitable for a small in-game portrait button.
Scene/backdrop: perfectly flat solid #00ff00 chroma-key background for background removal.
Constraints: one character only. No text, no watermark, no UI frame. Background must be uniform #00ff00 with no shadow, no gradient, no texture, no floor. Do not use #00ff00 in the character.
```

## Prompt Template: Standing Top-View Sprite

```text
Use case: stylized-concept
Asset type: Unity 2D in-game top-view standing character sprite
Reference style: Match CharacterReference.png and Golem1-4.png: simple indie 2D cartoon game art, thick dark outline, muted flat colors, low-detail flat shapes, soft minimal cel shading, squat rounded chibi proportions, readable top-down 3/4 perspective.
Primary request: Draw Chaos Dice Character C, a convenience-store part-timer who is a GOLEM (편의점 알바), as an in-game standing sprite for a top-view battle screen.
Gameplay orientation: This is the player character placed near the bottom of the screen, looking upward toward a monster at the top. Show the character from a top-down 3/4 rear view, facing north/up-screen. The back of the head/body and vest should be visible.
Subject: a cute clay/stone golem with a TWO-PART body — a wide rounded head over a boxy lower torso (lighter nimble build), two teal gem-core eyes, TWO small yellow sprouts on top, a row of several tiny quick feet (4–5), two short stubby teal arms. Convenience-store outfit: store vest, one stubby hand holding a barcode scanner forward/up-screen. Light quick stance (fast fragile crit attacker). Golem body must stay readable.
Composition/framing: full body standing idle pose, centered, feet visible, no ground, generous padding, sprite should work at small scale. Character direction must clearly face upward/north.
Scene/backdrop: perfectly flat solid #00ff00 chroma-key background for background removal.
Constraints: one character only. No text, no watermark, no UI frame. No cast shadow. Background must be uniform #00ff00 with no gradient, texture, floor, or lighting variation. Do not use #00ff00 in the character.
```
