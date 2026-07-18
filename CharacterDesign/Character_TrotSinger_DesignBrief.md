# Character TrotSinger Design Brief (트로트 가수 골렘)

## Purpose

This document records the art direction for **Character B — 트로트 가수 (neighborhood trot singer)**,
the ranged SP-skill caster, so the asset can be drawn to match the shared Chaos Dice direction.

> **Race note**: In the current concept, every playable character is a **golem** that lives a
> human-like life with a job. Character B is a golem who performs as a neighborhood trot singer; its
> sound is its ranged "spell" output. The body is a golem; the job reads through stage outfit and a
> microphone. See world concept doc below.
>
> **Supersedes**: this file previously described 동네 무당 (Korean shaman). The persona was renamed to
> 트로트 가수 and the race set to golem. The combat role (ranged SP caster) is unchanged.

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

- Character ID: `1`
- Data asset: `Assets/Data/Characters/Character_TrotSinger.asset`
- Display name: `트로트 가수`
- Fantasy: skill timing and rotation — build "흥" with a light skill, then unload the boosted big one.
- Combat identity: ranged caster. Low basic-attack damage (ATK 15, slow AS 0.7) but high SP-skill
  output (SP 50, HP 900). Combat is driven by spell rotation, not auto attacks.
- Passive: **앵콜 (Encore)** — after casting a skill, the next skill within 3s deals +25%.
- Key mood: a flashy, charming neighborhood trot singer — showy, confident, a little over-the-top.
  Cozy slice-of-life tone, comedic, readable as part of a casual dice game.

## Visual Style

Match `CharacterReference.png` for line and shading; match `Golem1~4.png` for the golem body.

Style traits:

- Simple indie 2D cartoon game art.
- Thick dark charcoal/black outline.
- Flat muted color blocks, soft minimal cel shading.
- Low-detail shapes, not painterly.
- Compact, rounded, chibi-like proportions.
- Top-down or top-down 3/4 game perspective.

Golem race traits — a VARIED race, not one repeated shape:

- Clay/stone body, earthy brown base color, thick dark outline, chibi proportions.
- Teal/blue-green gem patches used as eyes and as a few body accents (the core). For this singer, the
  gems can read as catching stage light (small sparkle accents).
- Short, stubby teal limbs.
- Body plans differ per individual (see `Golem1~4.png`): the body may be a single round blob, a tall
  oval, or a two-part head-over-torso build; feet range from two to four or a row of several tiny ones;
  and the head differs — some golems have **no sprout**, some **one** yellow leaf sprout, some **two**,
  some a small stubby **nose** instead. Do NOT default every golem to a head sprout.
- The job reads through props/clothing layered **on top of** the golem body; the golem silhouette must stay readable.

Body archetype for this character (match `Character_TrotSinger_Concept.png`):

- A **tall, slim egg/oval** upright body (sleek showman silhouette). Two gem eyes, **no head sprout**,
  two stubby teal arms, two small feet.

Avoid:

- Realistic rendering, glossy anime finish, painterly concept art.
- A scary/monstrous golem look — keep it cute and friendly.
- Excessive particles or complex magic effects.
- Text, watermarks, UI frames, or background scenery in source assets.

## Palette And Motifs

Recommended palette:

- Earthy brown clay body.
- Teal/blue-green gem eyes and a few gem accents (core), with a hint of sparkle.
- Showy stage colors: muted magenta/pink or gold sequins, deep navy or wine jacket.
- No head sprout (sleek head).

Motifs:

- Sparkly stage jacket/outfit.
- Handheld microphone held forward/up-screen.
- Optional tinted glasses or a small bow tie.
- Dice-dot symbol as a small charm (mic strap or lapel pin) to tie into the Chaos Dice world.
- Light, performative pose rather than a heavy combat stance.

## Required Assets

### HUD Portrait

Use: HUD portrait button, character info overlay portrait, `CharacterData.portrait`.

Composition: bust portrait, front three-quarter view, face and shoulders large, centered in a square
canvas, generous transparent padding, readable at small HUD size.

Planned output:

- Source: `Assets/Art/Characters/Character_TrotSinger_Portrait_Source.png`
- Final transparent Sprite: `Assets/Art/Characters/Character_TrotSinger_Portrait.png`
- Connected to: `Assets/Data/Characters/Character_TrotSinger.asset` field `portrait`

### In-Game Standing Sprite

Use: InGame battle screen player character (player at bottom, monster at top, facing each other).

Composition: full-body standing idle pose, top-down 3/4 rear view facing north/up-screen, back of
head/body and stage outfit visible, microphone held forward/up-screen, feet visible, centered with
transparent padding.

Planned output:

- Source: `Assets/Art/Characters/Character_TrotSinger_Standing_TopView_Source.png`
- Final transparent Sprite: `Assets/Art/Characters/Character_TrotSinger_Standing_TopView.png`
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
Primary request: Draw Chaos Dice Character B, a flashy neighborhood trot singer who is a GOLEM (트로트 가수), as a square HUD portrait.
Subject: a cute clay/stone golem with a tall slim EGG/OVAL upright body (sleek showman silhouette), two teal/blue-green gem eyes and a few small teal gem accents as its core (with a hint of stage sparkle), NO head sprout, two short stubby teal arms and two small feet. It is a trot singer: wearing a showy sparkly stage jacket (muted magenta/gold/navy), holding a handheld microphone, optional tinted glasses. Performative, charming expression. Keep details readable and sparse like the reference. The golem silhouette must stay clearly visible under the outfit.
Composition/framing: bust portrait, centered, front three-quarter view, face and shoulders large, generous padding, suitable for a small in-game portrait button.
Scene/backdrop: perfectly flat solid #00ff00 chroma-key background for background removal.
Constraints: one character only. No text, no watermark, no UI frame. Background must be uniform #00ff00 with no shadow, no gradient, no texture, no floor. Do not use #00ff00 in the character.
```

## Prompt Template: Standing Top-View Sprite

```text
Use case: stylized-concept
Asset type: Unity 2D in-game top-view standing character sprite
Reference style: Match CharacterReference.png and Golem1-4.png: simple indie 2D cartoon game art, thick dark outline, muted flat colors, low-detail flat shapes, soft minimal cel shading, squat rounded chibi proportions, readable top-down 3/4 perspective.
Primary request: Draw Chaos Dice Character B, a neighborhood trot singer who is a GOLEM (트로트 가수), as an in-game standing sprite for a top-view battle screen.
Gameplay orientation: This is the player character placed near the bottom of the screen, looking upward toward a monster at the top. Show the character from a top-down 3/4 rear view, facing north/up-screen. The back of the head/body and stage jacket should be visible.
Subject: a cute clay/stone golem with a tall slim EGG/OVAL upright body (sleek showman silhouette), two teal gem-core eyes with a hint of sparkle, NO head sprout, two short stubby teal arms and two small feet. Trot singer outfit: sparkly stage jacket, one stubby hand holding a microphone forward/up-screen. Light performative pose (ranged caster, not a heavy bruiser). Golem body must stay readable.
Composition/framing: full body standing idle pose, centered, feet visible, no ground, generous padding, sprite should work at small scale. Character direction must clearly face upward/north.
Scene/backdrop: perfectly flat solid #00ff00 chroma-key background for background removal.
Constraints: one character only. No text, no watermark, no UI frame. No cast shadow. Background must be uniform #00ff00 with no gradient, texture, floor, or lighting variation. Do not use #00ff00 in the character.
```
