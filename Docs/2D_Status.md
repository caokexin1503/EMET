# 2D Section Status (Boot + Ship2D, Phases 1–5)

Based on: the *[E]MET Story Outline and Dialogue Framework* and the *[E]MET Technical Design Document*. The 3D wheat field section is out of scope for this document.
Updated: 2026-12-04

## Against the design docs: implemented

| Design item | Implementation |
|---|---|
| Title screen + BEGIN, notice screen, black-screen principle | `TitleScreen`, `PrincipleSequence`; notice text now read from Ink `screen_notice` |
| Master clock, timeline, phase state machine, event queue (≤60 s) | `GameDirector`, `TimelineConfig.asset` |
| Computer sleeps and wakes | At most 1 s counted per frame: resume from before sleep without skipping story (the design doc's recommended approach) |
| A / D walking, pixel snapping, bounds widen with zoom-out | `PlayerController2D`, `PixelZoomController` |
| 6-level integer zoom-out + chromatic aberration / vignette on transition | `PixelZoomController`, `PixelFXController` |
| Distortion when pressing A; "don't look back" line pool (always fires the first time each phase, then a 90 s cooldown) | `PixelFXController`, **new** `AmbientLines` |
| Long idle: starfield slows, doctor fades; a pool line when moving again | `Observation`, `StarfieldLayer`, **new** `AmbientLines` |
| Doctor follows, opacity tied to the observation value, flicker tied to mood | `DoctorFollower` |
| **New** Talk to the doctor with E | `DoctorFollower` implements `IInteractable`, Ink `doctor_talk` (6 tiers by mirror state) |
| **New** Doctor `#flicker` burst, `#doctor_vanish` pixel-block dissolve after which he never returns | `DoctorFollower` listens to `DialogueRunner.TagRaised` |
| E interaction: nearest first, letters first, protagonist reach animation | `Interactor` (adds the Interact animation trigger) |
| **New** 4 letter styles: system log (green typewriter on black) / archive report (paper texture, reference number, stamp) / handwritten manuscript (italic, more slant with each letter, strikethrough) / garbled (character substitution + jitter, unreadable year) | `LetterView` × 4 panels (generated into the scene), `LetterSystem` |
| Header `UNIT: EMET`; when control is lost the E fades to `UNIT: MET` | `LetterView` (TMP `<alpha>` controls the E on its own) |
| Closing a letter triggers `letter_NN_reaction`; unread letters wait, the icon shows the count; the game can be finished without reading any | `LetterSystem` |
| **New** Protagonist plays the Read pose while reading | `PlayerController2D` listens to `LetterSystem.Opened/Closed` |
| **New** Dialogue bubbles follow the speaker's head (UI layer, snapped to a 6 px grid, kept on screen); protagonist / doctor styles; `#thought` italic, bracketed, dimmer; `#voice:player` doctor uses the protagonist style with no portrait; `#shake`; `#mood` swaps the doctor portrait | `DialogueRunner` |
| Six mirror close-up states, blinking, metal skull glitch flash, tentacles + EMET on the forehead | `Mirror`, `MirrorCloseup` |
| **New** Zooming out reveals more bookshelves on the left (5 extra browsable shelf spots) | Scene generation |
| **New** Frame cracks: appear on the 5th zoom-out, grow twice more during the doubt phase and the walk to the glass | `FrameCrackOverlay` |
| Walking into the glass: AutoWalk, E fades, cracks advance pixel by pixel; **new** shards fly apart before the black screen, then `Field3D_StyleB` loads (chosen 2026-12-03, added to Build Settings) | `GlassWall`, `GlassShard` |
| **New** Esc only shows a "Quit?" confirmation and the game keeps running; Esc again within 4 s quits | `QuitPrompt` (added to every scene automatically) |
| **New** Sound: music crossfades, ship hum gets quieter and duller with the observation value, wooden footsteps, letter chime, key "click" when control is lost, system log typing, glass cracking/shattering, doctor vanishing, breathing in the tentacle mirror | `AudioDirector` |
| Top-left timer and "how many years have passed" hint | `PlaytimeHUD` (now wired into the scene) |
| Debug panel (F1) | `DebugPanel` |

## 2026-12-04 round 1 changes (PhilC)

| Request | Current approach |
|---|---|
| Camera zoom-out is too abrupt | `PixelZoomController` continuous mode (on by default): the 6 ZoomStep events in the timeline are keyframes (1:00 6x → 5:00 5x → 25:00 4x → 45:00 3x → 1:05:00 2x → 1:25:00 1x). Between keyframes the visible height is interpolated linearly and the RenderTexture grows 1 pixel at a time, so it zooms out gradually; walking bounds and Confiner bounds are interpolated too; the transition aberration/vignette is gone. Turning off `continuous` restores the old stepped zoom |
| Doctor should not follow and should stand on the left | `DoctorFollower`: appears at minute 5 at a fixed x = -7.5 (in front of the bookshelf, left of the protagonist) and only turns to face the protagonist; mood, opacity, flicker, dissolve and talking with E are unchanged |
| Dialogue pops up beside the characters, no doctor portrait | `DialogueRunner`: bubbles sit just above the speaker's head (18 reference pixels up) with a stepped little tail pointing at the speaker, popping from 70% to 100% on appearance; the doctor portrait is removed entirely |
| Starfield needs depth, glowing stars and a milky way | `StarfieldLayer` has three kinds: Stars / Glow / MilkyWay. Five layers from far to near: milky way band (haze + dark dust lane + dense dim stars, seamless left-right, almost static) → far layer of small dim dense stars → middle layer + hand-drawn accents → bright stars at 5 per chunk (core + cross flare + 3 halo rings) → near layer of large 2×2 bright stars (most parallax, fastest drift). All colors from EMET 24 |
| F key for testing | Dev builds / editor: F fast-forwards 1 minute; holding repeats every 0.25 s after 0.4 s. Skipped dialogue and year hints count as played (not queued for later, and any playing line stops), while state events and letters still take effect (`GameDirector.skipDialogueOnFastForward`). Fast-forwarding past the 2D end (the last event, doubt_final at 1:48:00) starts the ending directly: the protagonist auto-walks into the glass → shatter → lights out → black → 3D (`endOnFastForwardPastEnd`) |
| 2D → 3D | `GlassWall`: shards finish flying → the room lights flicker twice and go out (only starlight left, brightness 0.3) → 4.5 s slow fade to very dark (0.05) → 1.5 s fade to full black → **10 s of black** → load Field3D_StyleB (the 3D scene wakes up from black on its own, so the black hold happens before loading: `SceneLoader.Load(..., blackBeforeLoad)`). The frame cracks darken along with it |
| Fixed along the way | For events in the same second, state events (phase, mirror, zoom, mood, input gate, music) no longer wait for dialogue to finish. Previously the minute-5 "doctor appears" event was blocked by the doctor's opening dialogue, so he spoke before he appeared |

## 2026-12-04 mirror (PhilC)

| Request | Current approach |
|---|---|
| The mirror in the room should have a reflection | `MirrorReflection`: the protagonist's current frame mirrored horizontally, scaled to 85%, darkened and tinted blue, 55% transparent, clipped to the mirror surface by a SpriteMask (S01 x 143–171, y 74–133). The mirror is treated as slightly angled: with the protagonist on the left, the reflection appears on the right of the glass and is not blocked by him. From mirror state 2 the reflection lags behind (0.18 / 0.35 / 0.5 s) |
| Looking in the mirror with E should not feel like a popup | `Mirror`: the protagonist turns to the mirror (using the reach animation for now; a lean-in pose will be drawn later) → the world view pushes in on the mirror surface over 0.6 s with the surroundings dimmed to 55%, until the surface lines up with the face in the close-up → the close-up appears at 70% of the push. Closing reverses it (the close-up blurs and fades → 0.45 s pull back). Any movement closes it. While the close-up is open the monologue bubble sits to the right of the mirror |
| Close-up "focus" | `MirrorCloseup` + the `EMET/UIMosaic` shader: the face starts as an 8-texel mosaic and sharpens step by step over 0.4 s; closing blurs it over 0.3 s. Also: a breath every 3.6 s (moves up 1 art pixel), a faint diagonal glint every 9 s, and 5 slowly drifting dust motes |
| No mutations for now | `MirrorCloseup.showMutations = false`: states 4 (skull flash) and 5 (tentacles + EMET on the forehead) both show the decaying state 3 face, blinking only; the mirror breathing sound is off too. `FrameCrackOverlay.show = false`: the tentacle-like white cracks on screen late in the game no longer appear. Code and art are kept; flip the flags to bring them back |
| Dialogue to watch | `objects.ink` mirror_4 lines refer to the skull flash ("What was that?" "Something under my face is glowing"); `doubt.ink` line 44 "The thing in the mirror has tentacles." None of this is on screen now; the dialogue has not been changed yet |

## Dialogue

- All 53 knots are wired: awakening 2, doctor intro 1, letters 10 + reactions 10, interludes 9, doubt 5, mirror 6, bookshelf, glass, **doctor talk (newly written)**, two line pools, the notice screen, the year hint, and 3 black-screen texts (matching the principle / mov in code).
- `main.json` was recompiled with inkjs 2.3.2 (the previous `main.json` was still the skeleton version, so the new dialogue was not in the game).
- The bilingual Chinese/English script was re-exported with `Tools/ink_to_script.py`.

## Placeholders, waiting for final assets

| Missing | Used now | Drop it here and it is picked up automatically |
|---|---|---|
| All music and sound effects | Sine chords and noise synthesized at runtime by `AudioDirector` (clip names start with `PLACEHOLDER_`) | `Assets/Audio/Music/{ambient_gentle,ambient_sermon,ambient_fanatic,ambient_gloomy,doubt}`, `Ambience/ship_hum`, `UI/{letter_chime,click,type}`, `SFX/{glass_crack,glass_shatter,doctor_vanish,breathing}`, `Footsteps/wood_01…06` (wav/ogg/mp3), then **EMET → Rebuild Scenes** |
| Handwritten pixel font (letters 7–10) | TMP default font in italics | Needs a font asset |
| Pixel font for dialogue bubbles and letter body text | TMP default font (LiberationSans) | Same; the title / principle already use the custom EMET Mono |
| Dialogue bubble background | Semi-transparent flat block | Can be swapped for a 9-slice sprite |
| System log paper | Plain black | — |
| Screen shatter shader | Crack frame sequence + flying shards only | — |
| AudioMixer groups | Each group is a separate AudioSource | Build a Mixer when the 3D section needs group muting |
| Uneven head bob in Adam's walk | Current animation | Art thread |

## Needs one pass in Unity

This change only touched code and Ink (the cloud cannot push LFS images and has no Unity). After opening the project on the Mac: **EMET → Rebuild Scenes**, so the scenes get the new letter panels, bubble backgrounds, doctor trigger, sounds and crack layer. Then run the EditMode / PlayMode tests (new: `Ship2DContentTests`, `Ship2DPlayTests`).

## Open decisions

1. The doctor is always nearby, so when nothing else is interactable the [E] prompt stays over his head (hidden while dialogue is playing). If that is too noisy, it can show only when standing still.
2. 2D music as stems or as four separate tracks (open in the technical design): the code supports both, wired by track name.
