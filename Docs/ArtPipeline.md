# [E]MET AI-Assisted Art Pipeline

Based on: the *[E]MET Technical Design Document* (project setup, pixel rendering, mirror, shaders, 3D wheat field) and the "Art asset list" and "AI generation + cleanup workflow" sections of the *Story Outline*.
Full copy-paste prompts are in `Docs/ArtPrompts.md`.

This document answers one question: **for every art asset, which tool generates it, at what spec, how it is cleaned up afterwards, and where it goes**.

> Tool prices and license terms change quickly. This document was written on 2026-11-27. Wherever it says "verify", check the vendor's current terms before paying, and record the result in `Docs/ArtProvenance.csv`.

---

## 0. One-page summary

| Asset category | Primary tool | Fallback | Cleanup |
|---|---|---|---|
| 2D characters (Adam, Dr. Loew sprites + animation) | **PixelLab** (character consistency, skeleton/text-driven animation drafts) | Retro Diffusion web app | Every frame hand-fixed in Aseprite |
| Six mirror close-up states, doctor portraits | **General image model for reference** (ChatGPT images / Midjourney / Gemini, any one) → pixelized with **Retro Diffusion** or `pixelize.py` | PixelLab | Hand-fixed in Aseprite + hand-made blink/tentacle frames |
| Main study, bookshelf/window/floor tiles, standing mirror, glass wall | **Retro Diffusion** (pixel backgrounds, seamless tiles, palette constraint) | PixelLab tileset feature | Aligned to the 16 px grid in Aseprite |
| Letter paper textures, stamps, letter icon | Retro Diffusion (textures) / hand-drawn | — | Aseprite |
| Starfield, cracks, glass shatter, all shaders / post-processing | **Written as code by Claude** (procedural + URP HLSL) | — | Tuned in Unity |
| Fonts (monospaced, handwritten feel) | **No AI**: OFL open-source pixel fonts | Hand-drawn glyph sheet, converted to a font by script | — |
| 3D wheat stalks, ground tiles, sky, debris | **Blender Python written by Claude** | — | Quick check in Blender |
| 6–10 3D ruin modules | **Tripo** (image-to-3D, low poly), fed concept art from a general image model | Meshy; Kenney / Quaternius CC0 packs | Blender: decimate, vertex colors, FBX export (batch script by Claude) |
| Steam store art (capsules, screenshots) | Screenshots straight from the game; capsules composed from pixel assets | General image model (counts as "marketing material" and must be disclosed) | Aseprite / any image editor |

**Tools to buy/install**: Aseprite (one-time purchase on Steam, about US$20; the repo already includes Unity's `com.unity.2d.aseprite` importer, so `.aseprite` files can be dropped straight into Unity to generate sprites and animation clips, which is the main reason to choose Aseprite over LibreSprite), a PixelLab subscription (monthly; only needed for the month or two of character work), Retro Diffusion (credits on the website, or a one-time US$65 Aseprite plugin), and Tripo (credits; subscribe for one month while making the ruins). Any general image model you already use is fine.

---

## 1. Shared standards (set the rules first, then generate)

The risk table in the technical design says "inconsistent AI art style → fixed palette, every asset quantized and hand-cleaned". These are those rules, and every asset goes through them.

### 1.1 Sizes and pixel settings (matching `PixelArtImporter.cs`)

- Pixel base resolution **320×180**, output 1920×1080 (6×).
- **PPU = 16**, Filter = Point, Compression = None, no mipmaps. PNGs under `Assets/Art/` get these settings automatically on import (except `Assets/Art/Models/`).
- Grid unit: **1 Unity unit = 16 art pixels**. Tile and prop sizes should be multiples of 16 wherever possible, and placement coordinates aligned to 1/16.
- At the 1× zoom level the screen shows **1920×1080 art pixels**. The study is only the central 320×180; everything else is filled with tiles and the procedural starfield (section 3).
- Characters are **native 2× size** (locked 2026-11-28, replacing the 36/32 px version): Adam's canvas is 80×80 with the figure **77 px** tall; Loew's canvas is 72×72 with the figure **70 px** tall, so Adam is slightly taller than Loew. Standing next to the S01 standing mirror, the top of his head sits just below the top of the frame. Canvases are square (`EMET > Import Art` slices square frames by frame height), feet on the bottom row, horizontally centered, pivot at the bottom center. At 1× that is 70–77 physical screen pixels, so silhouettes must read at a glance: the protagonist and the doctor must differ clearly in outline and color value.

### 1.2 Palette: EMET 24

Files: `Tools/ArtPipeline/palettes/emet24.hex` (one color per line; works with Retro Diffusion, PixelLab and `pixelize.py`) and `emet24.gpl` (Aseprite: Palette → Load Palette).

| # | Name | Hex | Use |
|---|---|---|---|
| 1 | Void | `#07060d` | Space, black screens, deepest shadows |
| 2 | Deep Navy | `#14132a` | Night sky, room shadows |
| 3 | Space Blue | `#262b4a` | Distant nebulae, dark glass reflections |
| 4 | Steel Blue | `#3e4a72` | Window frame metal, cool midtones |
| 5 | Starlight | `#6f86b0` | Starlight, glass highlights |
| 6 | Pale Star | `#c9d6ea` | Bright stars, mirror reflections |
| 7 | Paper White | `#f4f1e6` | Letter paper, brightest highlights |
| 8 | Dark Wood | `#2a1b17` | Bookshelf shadows, floor gaps |
| 9 | Wood | `#4d2f24` | Bookshelves, floor |
| 10 | Warm Wood | `#7a4a32` | Lit wood |
| 11 | Amber | `#b07848` | Lamp glow, book spines |
| 12 | Lamp Gold | `#e3b46a` | Brightest lamplight, brass |
| 13 | Skin Shadow | `#8a5a4a` | Skin shadows |
| 14 | Skin | `#c9907a` | Skin |
| 15 | Skin Light | `#e8c2a8` | Skin highlights |
| 16 | Robe Dark | `#3a2d3f` | Doctor's robe shadows |
| 17 | Robe | `#6b5070` | Doctor's robe |
| 18 | Wheat Dark | `#8f7a3a` | Wheat field shadows (3D vertex colors) |
| 19 | Wheat | `#d8c27a` | Wheat field (3D vertex colors) |
| 20 | Concrete | `#5b5d63` | Ruins, protagonist's uniform shadows |
| 21 | Dust | `#9a9a96` | Ruin highlights, dust |
| 22 | Terminal Green | `#4fd18b` | System log text, [E] prompt |
| 23 | Seal Red | `#c8324b` | Archive stamps, warnings |
| 24 | Glitch Magenta | `#b23a8a` | Tentacles, glitch color shifts |

Idea: cool colors (space, the future, on the right) against warm colors (the study, the past, on the left), matching the composition of "bookshelves on the left = memory, glass on the right = the universe". The protagonist wears a navy uniform, has fair skin and visible eyes; the doctor wears a white lab coat with white hair and beard (locked 2026-11-28, replacing the original "grey-blue uniform / dark purple robe" design). At 70–77 px they are told apart by value and hue. This is a first draft and can be adjusted after the vertical slice, but **colors are only ever changed in this one file**, followed by re-quantizing every asset.

### 1.3 Shared style prompt (every 2D generation starts with this)

```
pixel art, limited 24-color palette, hard pixel edges, no anti-aliasing, no dithering gradients,
side view, 2D platformer camera, quiet melancholic sci-fi, a wooden study inside a generation starship,
warm lamp light on the left, cold starlight through a glass wall on the right,
muted colors, deep navy shadows, soft amber highlights
```

Negative prompt (in tools that support it):

```
blurry, anti-aliased edges, gradient shading, 3D render, photorealistic, text, watermark, signature,
isometric, top-down, high detail noise, jpeg artifacts
```

Whenever a tool has a palette option, upload `emet24.hex`. Otherwise force-quantize the output with `pixelize.py`.

### 1.4 Fixed post-generation workflow (every 2D asset)

1. **Generate**: produce 4–8 images with the prompts in section 2, pick one, and keep the raw output outside the repo (for example a local `ArtSource/raw/`, not in Git).
2. **Restore the pixel grid**:
   `python Tools/ArtPipeline/pixelize.py raw.png out.png --size 32x32 --preview 6`
   The script takes the most common color in each cell (robust against noisy AI edges), binarizes alpha and maps to EMET 24. Use `--palette-only` when the tool already outputs the correct size.
3. **Hand-fix in Aseprite**: fix outlines (the 1 px outer outline must be continuous with no double-pixel steps), remove stray pixels, unify the light direction (warm from top left, cool from the right), and confirm the silhouette reads at 32 px.
4. **Animate**: AI only provides the base pose or an animation draft. Frames are edited one by one in Aseprite (Story Outline: "animation has to be made by hand").
5. **Save**: put `.aseprite` source files straight into `Assets/Art/...` (Unity's Aseprite Importer slices sprites and generates animation clips automatically; tag names are `Idle` / `Walk` / `Interact` / `Read`, matching the Animator states). Exported PNGs are fine for static images.
> **Exception: semi-transparent window glass.** The only exception to binary alpha is the window glass (the glass wall cells in `S01_Study.png` and every pane tile in `Tiles/Window/`). The procedural starfield sits behind it, so no stars are painted into the glass; it keeps only a few quantized alpha levels: the whole cell Space Blue `#262b4a` at 15%, 2 px along the frame at 30%, 45° reflection streaks in Pale Star `#c9d6ea` at 30%/45%, and corner highlights in Paper White `#f4f1e6` at 60%. Frames/mullions, the mirror and the floor stay fully opaque. Alpha must be preserved on import: `Alpha Is Transparency` on, no compression (already the `PixelArtImporter` default). Do not run `pixelize.py` alpha binarization on these images again.

6. **Log it**: add a row to `Docs/ArtProvenance.csv`: asset, tool and version, date, prompt, degree of manual editing, and license basis. This is what the Steam questionnaire and any copyright question will rely on.

---

## 2. Asset-by-asset list

Columns: **ID** · Asset · Spec · Generation · Cleanup · Location. Frame counts come from the Story Outline's art asset list.

### 2.1 Characters (2D)

| ID | Asset | Spec | Generation | Cleanup | Location |
|---|---|---|---|---|---|
| C01 | Protagonist Adam sprite | 80×80 canvas, figure 77 px tall (slightly taller than Loew, head just below the top of the mirror frame), facing right; navy uniform, fair skin, visible eyes; Idle 4, Walk 8, Interact (reach) 4, Read 4 frames (Read = a remembering gesture, no paper in hand) | **PixelLab**: generate the base pose (side view, facing right), lock the character, then use its animation feature for walk / idle drafts | Frame-by-frame fixes in Aseprite; check the 8 walk frames for foot sliding (speed 2 units/s = 32 px/s, an 8-frame loop is about 0.5 s per step); the out-of-control walk reuses Walk at a slower speed | `Art/Sprites/Characters/Adam.aseprite` |
| C02 | Dr. Loew sprite | 72×72 canvas, figure 70 px tall, facing right; white lab coat, white hair and beard; Idle 4, follow Walk 8, Talk gesture 4 frames | PixelLab, using the approved C01 as a style reference to keep proportions and outlines consistent | Same as above; flicker/transparency/vanish are done with shaders, **no frames drawn** | `Art/Sprites/Characters/Loew.aseprite` |
| C03 | Doctor dialogue portraits (optional) | **160×160** bust × 4 expressions (done: neutral / smile / worried / grave, sharing one body) | General image model bust reference → pixelized with Retro Diffusion or `pixelize.py --size 64x64` | Aseprite; all four share one base, only brows, eyes, mouth and lighting change | `Art/Sprites/Characters/Portraits/Portrait_Loew_*.png` |

**C01 prompt (PixelLab)**

```
32x32 pixel art character, side view facing right, full body, young man, starship captain,
simple grey-blue uniform, short dark hair, face almost featureless (no detailed eyes),
readable silhouette, 1px dark outline, limited palette
```

The story calls for "blurred features, close to a silhouette", so the prompt deliberately avoids detailed facial features.

> The design locked on 2026-11-28 differs from the first-draft prompt above: Adam uses an 80×80 canvas (figure 77 px, base image `raw/C01_Adam_big/…s5102-4`), Loew a 72×72 canvas (figure 70 px, base image `raw/C02_Loew_big/…s5202-0`). Adam has a navy uniform, white chest badge, fair skin and **visible eyes**; Loew has a white lab coat, white hair and a white beard. The old 36×36 / 32×32 versions have been replaced. The prompts actually used and the cleanup notes are in `Docs/ArtProvenance.csv` and `Docs/Art/REPORT.md`.

**C02 prompt (PixelLab)**

```
32x32 pixel art character, side view facing right, full body, old priest-like scientist,
long dark purple robe, slightly hunched, white beard, gentle posture, hands clasped,
1px dark outline, limited palette, same proportions as reference
```

### 2.2 Mirror close-ups (the core visual of the story; most worth the time)

A UI-layer panel with a **240×320 half-length portrait** (head to waist, both hands visible) and a **272×360** frame overlay with the content placed at (16,24); displayed at an integer scale (locked 2026-11-28; the old 96×128 head-only version is retired). The protagonist's sprite never changes; aging, madness and tentacles only appear here.

| ID | State | Frames | Generation | Cleanup |
|---|---|---|---|---|
| M00 | Young | Base + 2 blink frames | General image model, a series of portraits of "the same person" | `pixelize.py --size 240x320` → Aseprite |
| M01 | Middle-aged (grey hair) | Base + 2 blink frames | Same, using M00 as a reference image to keep the face shape | Same |
| M02 | Old | Base + 2 blink frames | Same | Same |
| M03 | Decaying | Base + 2 blink frames | Same | Same |
| M04 | Metal skull (1-frame flash, about 80 ms) | 1 frame | Image-to-image from M03: "the same face, half the skin peeled away to reveal a robotic skull" | Hand-fixed so it aligns pixel for pixel with M03 (it must not jump during the flash) |
| M05 | Tentacles | Base + 6-frame writhing loop | AI base reference; **the 6 writhing frames are hand-drawn** (AI cannot produce a coherent loop) | Frame by frame in Aseprite with onion skin |
| M05b | `EMET` overlay on the forehead | 240×320 transparent image, separate layer | No AI: write `EMET` in a monospaced pixel font and bend it along the forehead in Aseprite | The breathing brightness is driven by code through opacity |

Key points:

- **Consistency matters more than beauty.** All six must be the same face aging, so first ask a general image model for one "four-panel, same person from young to decaying" reference and pixelize each panel separately, or lock M00 and use it as the image-to-image reference for every later state.
- Generate portraits first as roughly 768×1024 **non-pixel** realistic/illustrated references, then pixelize. That controls the face shape much better than asking for "pixel art" directly. Pixelize with Retro Diffusion image-to-image (upload the reference + the EMET 24 palette) or with this repo's `pixelize.py`; try both and keep whichever is easier to clean up.
- The mirror frame (the wooden frame of the standing mirror) is drawn on the panel and shared by every state.

**M00 reference prompt (general image model)**

```
bust portrait of a young man looking straight into a mirror, neutral expression,
dim study lit by a warm lamp from the left and cold blue starlight from the right,
painterly, simple shapes, strong value contrast, plain dark background, 3:4 portrait
```

For later states replace `young man` with `the same man in his fifties with grey hair` / `the same man, very old, deep wrinkles` / `the same man, decaying, sunken eyes, skin like dry paper`; M04 adds `half of the face torn away revealing a metal robotic skull underneath`; M05 adds `dark tentacles growing from the face and neck, unsettling but not gory`.

### 2.3 Scenes (2D study)

The background is "painted for the widest view, with only the center visible at the start". At 1× the screen shows 1920×1080 art pixels and the Confiner bounds are a bit larger, so **the whole wall is about 2048×1152 pixels**. Only the central 320×180 is a single hand-painted image; everything else is tiles.

Layers (Sorting Layers, far to near): starfield → glass wall → room wall → props → characters → foreground.

| ID | Asset | Spec | Generation | Cleanup | Location |
|---|---|---|---|---|---|
| S01 | Main study | One 320×180 image, exported as 3 layers: wall/floor, furniture/props, foreground | **Retro Diffusion** (background mode, EMET 24 uploaded), 4–8 images, pick one | Aseprite: align the bookshelf, mirror and glass to the 16 px grid; edges must join the S02–S04 tiles seamlessly. **Locked**: top-left corner on the 16 px grid; mullions 5 px wide, verticals every 48 px and horizontals every 96 px (S01 coordinates x≡32 mod 48, y≡48 mod 96), all on tile edges, so no offset is needed | `Art/Sprites/Props/S01_Study.png` |
| S02 | Bookshelf modules ×3–4 + a "worn" set | 48×64 each (3×4 cells), seamless in all directions | Retro Diffusion **seamless/tiling** option, or PixelLab tileset; prompt below | Check all four seams in Aseprite Tile mode; the worn set is hand-edited from the normal one (fallen books, cobwebs, gaps) | `Art/Tiles/Bookshelf/` |
| S03 | Glass wall / window frame modules | 16×16 cells: 8 glass panes, 2 vertical mullions, 2 horizontal, 1 cross; mullions on the tile's left/top edge (aligned with the 48/96 px mullion period in S01) | Retro Diffusion tiling | Same | `Art/Tiles/Window/` |
| S04 | Floor / wall tiles | 2–3 variants of 16×16 floor, 2 of 16×16 wall | Retro Diffusion tiling, or hand-drawn (16×16 is quick to draw) | Same | `Art/Tiles/Floor/` `Art/Tiles/Wall/` |
| S05 | Standing mirror (scene prop) | About 32×64; the surface is just a blurry color patch and does not reflect the protagonist | Cut out of S01 as its own layer | Aseprite | `Art/Sprites/Props/Mirror.aseprite` |
| S06 | Books (interactable, highlighted on the shelf) | About 8×16, 3–4 kinds | Hand-drawn | — | `Art/Sprites/Props/Books.aseprite` |
| S07 | Large stars / nebula accents | 5–8 at 8×8 and 16×16 | Hand-drawn or a Retro Diffusion sprite sheet | Quantize | `Art/Sprites/Starfield/` |

**S01 prompt (Retro Diffusion)**

```
pixel art background, 320x180, side view interior of a small wooden study inside a starship,
tall bookshelves on the left, a standing mirror in the middle, a huge glass wall on the right
showing deep space and stars, warm desk lamp, wooden floor, quiet and lonely atmosphere,
limited palette
```

**S02 prompt**

```
seamless tileable pixel art tile, wooden bookshelf section full of old books, side view,
48x64, warm lamp lighting from the left, limited palette
```

For the worn set add `abandoned, dusty, some books fallen, empty gaps, cobwebs`.

### 2.4 Effects and frame sequences (mostly written as code by Claude)

| ID | Asset | Approach | Owner |
|---|---|---|---|
| V01 | 2–3 parallax starfield layers | Procedural: seeded points, pixel-aligned, speed driven by the "observation" value; large stars use S07 sprites | **Claude**: C# generator + particle/sprite layers |
| V02 | Doctor flicker / transparency / pixel-block dissolve | Sprite shader: opacity + noise flicker + horizontal offset; dissolve clips by pixel blocks | **Claude**: URP HLSL sprite shader |
| V03 | Distortion when pressing A (chromatic aberration + horizontal ripple) | Full-screen effect applied **before** the RenderTexture is upscaled, so it stays pixel-sized | **Claude**: URP Renderer Feature |
| V04 | Mirror glitch (row offsets + RGB split) | UI shader | **Claude** |
| V05 | Chromatic aberration + vignette during zoom-out transitions | Same full-screen pass as V03 | **Claude** |
| V06 | Frame cracks (5th zoom-out) | Crack shapes: Claude scripts seeded, branching crack mask PNGs (pixel-level, 1–2 px wide); pick one and fix it in Aseprite; the starfield shows through the cracks via a shader mask | **Claude drafts** + hand cleanup |
| V07 | 6-frame glass shatter | Also script-generated: radial + ring cracks spreading from the impact point, expanding over 6 frames (frame 6 shatters), each frame pixel-aligned; then fixed in Aseprite. Shard particles use 3–4 shard sprites at 4×4 / 6×6 | **Claude drafts** + hand cleanup |
| V08 | Screen shatter shader | Uses the last frame of V07 as a mask and offsets the image by shard | **Claude** |
| V09 | EMET → MET text fade | Per-character TextMeshPro alpha; not an art asset | **Claude** (the code already has the hook) |

Cracks and shattering are procedural rather than AI because they advance frame by frame ("one frame per pixel walked") and the frames must be strictly continuous, which AI image generation cannot deliver.

### 2.5 UI and text

| ID | Asset | Spec | Generation | Location |
|---|---|---|---|---|
| U01 | Title logo: `[E]` keycap + `MET` | Keycap about 24×24, MET in a monospaced pixel font; two separate sprites | Keycap hand-drawn (PixelLab can produce a reference: `pixel art keyboard keycap with letter E, front view`); MET rendered from the font, then fixed | `Art/Sprites/UI/Logo_KeyE.aseprite` `Logo_MET.aseprite` |
| U02 | BEGIN button | Text button + selected state | No AI needed: font + 1 px border | `Art/Sprites/UI/` |
| U03 | Top-left letter icon | 16×16, 3-frame blink + count badge | Hand-drawn (too small; AI output would be harder to fix) | `Art/Sprites/UI/LetterIcon.aseprite` |
| U04 | `[E]` interaction prompt | About 12×12, Terminal Green | Hand-drawn; must fade on its own (separate sprite) | `Art/Sprites/UI/PromptE.aseprite` |
| U05 | Dialogue bubbles ×2 styles (protagonist / doctor) | 9-slice, 4×4 corners | Hand-drawn | `Art/Sprites/UI/Bubble_*.aseprite` |
| U06 | Letter panel: system log (1–3) | Black background, green or white text, scanlines | No AI needed: flat color + a scanline shader by Claude | `Prefabs/Letters/` |
| U07 | Letter panel: archive report (4–6) | Paper texture + reference-number box + stamp | **Retro Diffusion** seamless paper texture (`seamless pixel art old paper texture, subtle fibers, limited palette`); 32×32 stamp hand-drawn in Seal Red | `Art/Sprites/UI/Letters/` |
| U08 | Letter panel: handwritten manuscript (7–9) | Older paper + ink blots, scratches | Retro Diffusion texture + hand-drawn blots; strikethrough via TMP rich text | Same |
| U09 | Letter panel: garbled (10) | Torn, two papers mixed | Collage of U07/U08 + the V04 glitch shader | Same |
| U10 | Playtime and content warning screen | Plain text | No art needed | — |

### 2.6 Fonts (no AI)

Fonts require a license that allows commercial use. AI-generated fonts are unreliable in both licensing and quality, so use open-source fonts:

- **Monospaced pixel font** (the principle, system logs, letter headers, `mov`): pick an OFL-licensed pixel font from Google Fonts, for example *VT323*, *Silkscreen* or *Press Start 2P* (all OFL, commercial use and redistribution with the game allowed). When creating the TMP font asset in Unity, set Atlas Render Mode to **RASTER** (not SDF) and use the font's native pixel size or an integer multiple.
- **Handwritten font** (the doctor's manuscripts, letters 7–9): pixel handwriting fonts are rare. Two options: (a) find a small OFL handwriting font and render it with Point sampling; (b) draw a glyph sheet in Aseprite (upper and lower case plus punctuation, about 8×12 per cell) and have Claude script it into a TMP bitmap font. (b) is recommended, since the manuscripts should look "written by one person".
- Font files go in `Art/Fonts/` with a `LICENSE.txt` beside them (OFL requires the license text to ship with the font).

### 2.7 3D wheat field section

The 3D camera renders at 480×270 and is Point-upscaled, so the simpler the models, the better they look: low poly + vertex colors (straight from EMET 24) or small 16×16 textures.

| ID | Asset | Approach | Owner |
|---|---|---|---|
| F01 | Wheat stalk mesh | A cross quad or triangle strip with a dozen or so vertices, vertex colors grading from Wheat Dark to Wheat; drawn in bulk with `RenderMeshInstanced` | **Claude**: generated and exported as FBX by Blender Python |
| F02 | Wind sway | Vertex shader, sine sway weighted by vertex height | **Claude**: URP HLSL |
| F03 | 40 m ground chunks (wheat field, field with ruins, ruined street) | Plane mesh + reserved wheat scatter data; one straight path kept clear | **Claude**: Blender Python or procedural in Unity |
| F04 | 6–10 ruin modules: broken wall, half-collapsed building, empty window frames, broken road, rubble pile, utility pole, fallen street sign, broken bridge pier | ① General image model concept art per module (white background, 3/4 view) → ② **Tripo** image-to-3D (low poly, game-ready output; its low-poly mode caps around 20k faces, more than enough here) → ③ Blender: decimate to 300–1500 faces, replace textures with vertex colors, unify scale, origin at the bottom, export FBX | You: ①②; **Claude**: Blender batch script for ③ (Decimate, bake vertex colors to EMET 24, batch export) |
| F04′ | Fallback ruin modules | If Tripo results are too "rounded": Claude models them procedurally in Blender Python (broken wall = extruded box with boolean gaps, building = stacked boxes with random missing pieces), or recolors and breaks up Kenney / Quaternius CC0 city packs | **Claude** |
| F05 | Floating debris | Break F04 modules with Cell Fracture in Blender and export 10–20 pieces | **Claude**: Blender Python |
| F06 | Skybox + fog | Gradient sky shader (no textures), URP fog hides chunk edges | **Claude** |
| F07 | Geometry dissolve / texture → flat color / desaturation | Dissolve shader (noise clip + edge glow), global `_TextureFade` parameter, Color Adjustments post-processing | **Claude** |
| F08 | Wind-line particles, sense of speed | Stretched particles + radial blur | **Claude** |

**F04 concept art prompt (general image model)**

```
single isolated game asset on plain white background, low poly 3D model concept,
ruined concrete wall segment with an empty window frame, broken edges, flat colors,
no characters, 3/4 view, simple chunky shapes, suitable for image-to-3D
```

Swap the subject per module: `half-collapsed small apartment building` / `cracked asphalt road segment` / `pile of rubble and bricks` / `leaning wooden utility pole with snapped wires`, and so on. The cleaner the image-to-3D input ("single object, white background"), the better the model.

### 2.7.1 3D field style (locked: B "Pixel Dusk", 2026-11-28)

![Field3D style B](Art/Field_StyleB.png)

Comparison of the five directions: `Docs/Art/Field_StyleContact.png` (A PSX retro / **B Pixel Dusk** / C overcast cartoon / D dreamy dusk / E hybrid). The test scene and scripts live locally in `ArtSource/work/3D_Style/` (`build_scene.py`, `style.py`, `post.py`, not in the repo). The values below are the exact render settings of image B; the URP version is matched against them.

**Exact parameters for B** (Blender colors are linear values; the hex in parentheses is the sRGB equivalent to enter in Unity's Color picker)

| Item | Value |
|---|---|
| Render resolution | **480×270**: each frame renders at this size, then is **upscaled ×4 nearest-neighbour (Point) to 1920×1080** |
| Camera | Horizontal FOV 70°, eye height 1.7 m, near plane 0.1 m, far plane 2000 m |
| Shading | Flat shading (one normal per face), no smoothing; materials are base color only, roughness 0.9–1, no metal, no textures |
| Sun | Elevation **7°**; azimuth **25°** (rotated 25° right from "straight ahead along the road", so the sun is ahead and to the right, backlit); color linear (1.0, 0.62, 0.32) (`#ffce99`); strength 4.5 (Blender W/m²; in Unity start with Intensity 1.6–2 and match the image); angular diameter 1.5° (very narrow soft shadows) |
| Sky | Two-color gradient by view elevation: horizon color linear (1.0, 0.62, 0.34) (`#ffce9e`) at sin(elevation) = 0, zenith color linear (0.20, 0.26, 0.48) (`#7c8bb8`) at sin(elevation) = 0.45 (about 27°), linearly interpolated in between (linear color space); zenith color above 27°, horizon color below the horizon; ambient strength 0.7 (the sky is also the ambient light source) |
| Fog | Color linear (0.98, 0.66, 0.40) (`#fdd4aa`); start **30 m**, depth **800 m**, quadratic falloff: `m = saturate((d − 30) / 800)²`, **fog amount = 0.6 × m** (60% max), **geometry only, no fog on the sky** |
| Palette | **EMET 24** (`Tools/ArtPipeline/palettes/emet24.hex`), nearest color in sRGB 0–255 space with channel-weighted distance: weights = √(0.30, 0.59, 0.11), i.e. `d² = Σ ((c − p) · w)²` |
| Dithering | **4×4 Bayer**, matrix `[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]`, taking `v/16 − 0.5` (−0.5…+0.44), scaled by amplitude **22** (0–255 units), added to the color, then nearest color; dithering is aligned to the 480×270 pixel grid (not 1920 screen pixels) |
| Anti-aliasing | 16× TAA at render time, 1 px pixel filter; in URP MSAA can be off at 480×270, since palette + dithering eat the edges anyway |
| Motion blur | Off in B. If enabled later it must come before the palette pass (see below) |

**URP implementation** (the Field3D scene uses Renderer3D)

1. **Low resolution**: the camera renders into a **480×270 RenderTexture** (`filterMode = Point`, no mipmaps, 24-bit depth), which a full-screen Blit/RawImage upscales to the screen with Point filtering. Do not use the URP Asset's Render Scale; its upscale is bilinear.
2. **Flat shading**: models are exported with face normals (each face has its own normals in the FBX). In Unity set the model import Normals = Import; the shader is Lit (Simple) or a custom Lambert + vertex color, with a single shadow cascade (the distance is fogged).
3. **Fog**: do not use Unity's built-in Fog (it fogs the skybox too and has no "start + quadratic" mode). Write a **custom depth fog** full-screen pass: read `_CameraDepthTexture`, reconstruct linear distance and apply the formula above; skip pixels at far-plane depth (the sky) so the sky keeps its gradient. The sky itself is a gradient-shader skybox (sampling the two colors above by `normalize(viewDir).y`).
4. **Palette + dithering**: a **Full Screen Pass Renderer Feature** injected after all post-processing (After Rendering Post Processing), running on the 480×270 target: convert to sRGB, add the Bayer offset, then look up the **EMET 24 nearest-color LUT**. LUT: offline, map a 32×32×32 (or 64³) sRGB cube to EMET 24 using the weighted distance above, and store it as a 3D texture or a 1024×32 2D strip with Point sampling. Looping over all 24 colors in the shader also works, but the LUT is cheaper and gives identical results.
5. **Order**: geometry → depth fog → (optional) motion blur / other post-processing → **palette + Bayer always last** → Point ×4 upscale. If motion blur ran after the palette pass it would smear the dither dots into new colors, and the image would no longer be "24 colors only".
6. **Wheat**: the count is huge, so it must be instanced. One Mesh and one material per clump type (`Field_Wheat`, with Enable GPU Instancing on), drawn with `Graphics.RenderMeshInstanced`; at tens of thousands use `Graphics.RenderMeshIndirect` + a compute shader for frustum culling and distance LOD: LOD0 at 0–25 m, LOD1 at 25–80 m, nothing beyond 80 m (fog and the Wheat Dark ground color stand in for the wheat). Wheat clumps must not be separate GameObjects and must not have colliders.
7. **Wind**: the wheat UV0 is already set up: `u` = a random value per stalk (used as phase), `v` = height 0…1 (sway weight, the root stays still). In the vertex shader: `offset = sin(_Time.y * speed + worldPos.x * k + u * 6.28) * amp * v²`. The wheat shader needs **Cull Off** (LOD1 stalks and ears are single-sided quads).

> **Warning: never enable Freestyle (Blender line rendering) on the wheat field.** Freestyle builds a view map of all geometry in the scene (about 17 million instanced wheat triangles), and during the style test it exhausted Blender's memory. When outlines are needed, use inverted hulls only (Solidify + flipped normals + backface culling) on large pieces like ruins and utility poles; never outline wheat, ground or road. The same applies in URP.

**Modular assets** (`Assets/Art/Models/Field/`, generated by `Tools/ArtPipeline/blender/field_assets.py`; the Blender source file `ArtSource/blender/Field_Assets.blend` is local and not in the repo)

All modeled procedurally in Blender Python, in meters, exported with Apply Scalings = FBX All, Forward −Z, Up Y, Apply Transform (in Unity: rotation 0, scale 1, Y up), no animation, triangulated. Axis conversion: Unity (x, y, z) = Blender (−x, z, −y); every model's "front" faces Unity +Z. Origin at the bottom center (exceptions in the notes). Every vertex carries an sRGB vertex color (= the material base color; wheat is a gradient), and UVs are box-projected at 1 unit = 1 m (ground tiles and road tile 0–1). Each material has a single base color from EMET 24:

| Material | EMET 24 | Used on |
|---|---|---|
| Field_Wheat | Wheat `#d8c27a` (vertex colors: root Wheat Dark `#8f7a3a` → stalk Wheat → ear Lamp Gold `#e3b46a`) | Wheat clumps |
| Field_Ground | Wheat Dark `#8f7a3a` | Ground tiles |
| Field_RoadDirt / RoadRut / RoadVerge | Dust `#9a9a96` / Skin Shadow `#8a5a4a` / Wheat Dark `#8f7a3a` | Road surface / ruts / verge |
| Field_Concrete / ConcreteDark | Dust `#9a9a96` / Concrete `#5b5d63` | Buildings, bridge, debris |
| Field_PoleWood / Wire | Wood `#4d2f24` / Dark Wood `#2a1b17` | Utility poles / wires |
| Field_Rust / CarWindow / Tyre | Warm Wood `#7a4a32` / Space Blue `#262b4a` / Dark Wood `#2a1b17` | Rusted car |
| Field_Rebar | Amber `#b07848` | Rebar on debris |

| Asset (FBX) | Triangles | Size W×H×D (m) | Notes |
|---|---|---|---|
| Wheat_Clump_A | LOD0 108 / LOD1 20 | 0.46×1.10×0.40 | 9 stalks; LOD1 keeps every other stalk of the same set, so switching does not pop |
| Wheat_Clump_B | LOD0 132 / LOD1 24 | 0.46×1.19×0.50 | 11 stalks |
| Wheat_Clump_C | LOD0 156 / LOD1 28 | 0.52×1.18×0.54 | 13 stalks |
| Road_Segment | 80 | 6.0×0.07×10.0 | Tiles seamlessly every 10 m along Z; 4.4 m surface + 0.8 m verge on each side, verge outer edge at height 0 so it sits on the ground tile; ruts are part of the same mesh (no overlapping faces, no Z-fighting) |
| Pole_Utility | 68 | 2.4×9.0×0.32 | Three wire attachment points at local (−1, 8.5, 0), (0, 8.5, 0), (1, 8.5, 0); poles 32 m apart |
| Pole_WireSpan | 144 | 2.0×1.1×32.0 | Three wires with 1.1 m sag; origin = base of the starting pole, runs 32 m along +Z; place it on a pole and `LookAt` the next pole; scale along Z when the span is not 32 m |
| Car_Rusted | 160 | 1.94×1.52×4.3 | Front faces +Z |
| Ruin_Tower_A | 510 | 17×102×14 | Tall and thin, exposed floor slabs and columns at the top, one corner bitten off |
| Ruin_Tower_B | 742 | 30×61×24 | Wide and short, two gaps |
| Ruin_Tower_C | 978 | 15×114×13 | Tallest, large missing section at the top |
| Overpass_Broken | 240 | 78×12.7×14.1 | Spans the X direction, origin = ground at the center of the road beneath; the middle span has collapsed and some debris is partly buried |
| Debris_Chunk_A | 60 | 3.1×0.5×3.9 | Floor slab with rebar |
| Debris_Chunk_B / C | 80 / 80 | 1.9×2.2×2.5 / 3.8×1.3×2.0 | Irregular rubble (C is flattened) |
| Debris_Chunk_D | 16 | 2.4×1.8×0.36 | Diagonally broken wall piece |
| Ground_Tile | 200 | 40×0.12×40 | 10×10 grid, edges at height 0 for tiling, interior only dips downward (at most −0.12 m) so it never pokes through the road |

Notes: debris (Debris_Chunk_*) has its origin at the **bounding box center** rather than the bottom, because the pieces mostly float and spin ("gravity is optional") and rotating around the center keeps them steady; raise them by half their height when placing them on the ground. Buildings and the bridge are modeled upright; tilt is applied at placement (in the test scene buildings get a random ±0.08 rad tilt).

To regenerate: `blender -b --factory-startup --python Tools/ArtPipeline/blender/field_assets.py` (overwrites `Assets/Art/Models/Field/*.fbx`; `.meta` files are untouched, so references stay intact).

**Ending card E01-v2** (`Assets/Art/Sprites/Ending/Ending_RobotField.png`, 320×180, 16 PPU, replaced E01 on 2026-11-28): the 2D still that fades in after the Field3D whiteout. **Concept**: this wheat field is a graveyard of robots. Every one of them was once "the captain"; one after another they went mad, the next inherited the same memories and was worn down by time in the same way, and all of them were buried here. Adam is the only prominent one, posed after Michelangelo's *The Creation of Adam*: half reclining, one elbow on the ground, one knee raised, the other arm reaching limply toward a cold high-tech city in the distance, fingers almost touching but never reaching. The composition borrows from Bruegel's *Landscape with the Fall of Icarus*: Adam is not centered but placed in the lower-left foreground; a small wooden cabin nearby carries on, oblivious; the city sits far off on the horizon in low warm golden light, and the whole image is still and indifferent. Countless robot remains around him are almost entirely buried in soil and wheat, showing only a hand, the top of a head, a shoulder plate, an antenna, a glint of a badge, a knee joint, receding into the distance: present, but never competing with Adam.

Production: PixelLab `create_image_pro` at 320×180, style image S01_Study (for outline/detail/shading only), reference images Adam idle frame 1 + the old E01 (seed 7104, for color and mood only); 8 candidates, seeds 7201–7208 (lower left / lower right × sparse / dense remains × text only / plus a hand-posed composition sketch as a third reference). Raw images and sketch are in `ArtSource/raw/E01_Ending_v2/`, with the numbering in `ArtSource/work/Ending/contact_v2.png`. Seed 7205 was chosen (with sketch, lower left, sparse): the only one where the arm is a genuinely "limp" reach rather than a pointing gesture, and the remains are mostly exposed hands, heads and antennas receding in layers. Used as is (1:1 pixels, 52 colors, not snapped to the palette). The old E01 (seed 7104, Adam lying down) is kept in `ArtSource/raw/E01_Ending/`. In the scene it is a full-screen RawImage at an integer scale (×6 at 1920×1080) with black letterboxing (`StyleBEndCard`).

### 2.8 Steam store assets (marketing; also within the AI disclosure scope)

- Screenshots: taken straight from the game, showing only the 2D study (technical design: do not reveal the tentacle mirror, the shattering or the 3D section).
- Capsule images (sizes per Steamworks' current requirements): compose them from existing pixel assets: the study + the tiny protagonist + the starfield beyond the glass + the `[E]MET` logo, upscaled by integer factors. No extra AI images needed.
- If a high-resolution key art is painted and then AI-upscaled: upscalers are only for such **non-pixel** marketing images. Pixel assets are only ever upscaled nearest-neighbour by integer factors, **never** with an AI upscaler (it blurs pixel edges).

---

## 3. Assembling the 2048×1152 wall for zoom-out

1. S01 (320×180) sits in the center, with the coordinate origin at its center.
2. Left and top: a bookshelf Tilemap alternating 3–4 S02 modules at random (Tilemap Extras Random Tile / Rule Tile); each zoom-out reveals more shelves.
3. Right and top: a window frame Tilemap (S03), with the V01 starfield layer behind the glass.
4. Floor: a floor Tilemap (S04).
5. Everything is laid out in advance for every zoom level, and visibility is controlled by Cinemachine Confiner 2D (technical design, "Scene construction").

As long as tiles are multiples of 16 px and seamless on all sides, the wall needs no other large painted image. **This is the key to keeping the art workload under control**, so tile seam quality must be signed off during the vertical slice.

---

## 4. What Claude can build directly as code

None of the following needs an AI image tool. It is written as code and committed to the repo, then run and tuned in Unity / Blender:

1. **`Tools/ArtPipeline/pixelize.py`** (included in this PR): AI image → grid-aligned and quantized to EMET 24.
2. **Crack / glass shatter generators** (V06, V07): Python scripts that output seeded, pixel-level PNG sequences.
3. **Starfield** (V01): procedural Unity C#, 2–3 parallax layers, speed bound to the "observation" value.
4. **All shaders and post-processing** (V02–V05, V08, F02, F06, F07): URP HLSL `.shader` files and Renderer Features. Note: Shader Graph `.shadergraph` files are long JSON and easy to break by hand, so they are written as HLSL instead, with the same result and parameters still adjustable in the material inspector.
5. **Blender Python scripts** (F01, F03, F04′, F05, and the F04 batch processing): generate wheat stalks, ground chunks, procedural ruins and fractured debris; batch decimate, convert to vertex colors and export FBX to `Assets/Art/Models/`. Run them in Blender 5.3's Scripting workspace or from the command line with `blender -b -P script.py`.
6. **Bitmap font conversion** (2.6 (b)): turn a hand-drawn glyph sheet into a TMP bitmap font.
7. **Aseprite batch export script** (Lua), plus a Unity editor check that scans `Assets/Art/` and reports textures with colors outside EMET 24, sizes that are not multiples of 16, or semi-transparent pixels.

### 4.1 Code assets already committed

| File | Contents | Usage |
|---|---|---|
| `Tools/ArtPipeline/generators/glass_shatter.py` | V07 6-frame glass shatter + 4 shard sprites | Run once from the project root to generate into `Assets/Art/VFX/GlassShatter/`, then drag into `GlassWall`'s `crackFrames`. For a different shape, rerun with another `--seed`, `--impact` or `--size` |
| `Tools/ArtPipeline/generators/frame_crack.py` | V06 frame cracks: masks + bright edges for 3 growth stages (1920×1080) | Run once to generate into `Assets/Art/VFX/FrameCrack/`. The mask becomes a Sprite Mask, the starfield layer is set to Visible Inside Mask, and the bright-edge sprite sits on top; no extra shader needed |
| `Assets/Scripts/Effects/StarfieldLayer.cs` | V01 procedural starfield, one component per layer | Create 2–3 objects with one each, `parallax` 0.3 / 0.6 / 1, distinct `seed` values, on the "Starfield" Sorting Layer |
| `Assets/Art/Shaders/DoctorSprite.shader` | V02 doctor flicker, transparency, horizontal offset, pixel-block dissolve | The doctor's SpriteRenderer uses a material with this shader; `DoctorFollower` already writes `_Opacity` and `_Flicker`; in Phase 5 `_Dissolve` is pushed to 1 |
| `Assets/Art/Shaders/PixelFX.shader` + `Assets/Scripts/Effects/PixelFXController.cs` | V03 A-key distortion, V05 zoom chromatic aberration and vignette, desaturation | Add a Full Screen Pass Renderer Feature to Renderer2D (material PixelFX, injection point Before Rendering Post Processing); add `PixelFXController` to the scene and assign the protagonist and the `PixelZoomController` |

> These shaders and scripts were written without access to the Unity editor; check the Console for compile errors the first time the project is opened. Code assets not done yet: V04 mirror glitch (UI shader), V08 screen shatter, and F01–F08 for the 3D section.

---

## 5. Licensing and Steam disclosure

### 5.1 Tools (verify again before paying)

| Tool | Commercial use of output | Notes |
|---|---|---|
| PixelLab | Yes, output can be used commercially | Terms forbid using output to train other models without written permission |
| Retro Diffusion | Yes, output belongs to the user (per the developer; the license text is in the plugin files, **verify**) | The plugin's code and models may not be resold commercially; the developer says training data comes from its own and consenting pixel artists' work. The Windows plugin needs an NVIDIA GPU; otherwise use the web version |
| ChatGPT images / Midjourney / Gemini | Paid accounts generally allow commercial use | Midjourney requires a paid subscription for commercial rights (companies above a revenue threshold need a higher tier, **verify**); go by the current terms of the account you use |
| Tripo / Meshy | Paid tiers usually allow commercial use | Free tiers often restrict use (e.g. non-commercial only or attribution required); **verify** your tier |
| Hunyuan3D (Tencent open weights) | **Not recommended** | Its community license has historically excluded the EU, UK and South Korea from the licensed territory (**verify the current version**); Steam sells worldwide, so avoid it |
| OFL fonts | Yes | Ship the license text with the game; the font may not be sold on its own |
| Kenney / Quaternius assets | CC0, yes | Just record the source |

Also: in the US, purely AI-generated images without human authorship are generally not protected by copyright. In this pipeline every asset is manually quantized, edge-fixed and hand-animated, and those edits must be written down in `ArtProvenance.csv` as the record of human authorship.

### 5.2 Steam content survey

Valve rewrote the disclosure form in January 2026: it focuses on **AI-generated content that ships with the game and is seen by players**, and on **store page / marketing assets**. Using AI as a development productivity tool (for example, writing code) is not what this section is about. This game falls under "pre-generated content" (nothing is generated at runtime); fill it in accordingly.

Draft answer (can be used as is):

> Some 2D pixel art (character base poses, background and tile drafts, mirror portraits, paper textures) and some 3D ruin models were initially generated with AI tools, then reduced to a fixed 24-color palette and hand-edited pixel by pixel; all animation frames were drawn by hand. No AI-generated content is created while the game is running. Fonts, music and sound are not AI-generated.

(If AI is later used for music or sound effects, change the last sentence.)

---

## 6. Production order (aligned with milestones 4–5 of the technical design)

**Batch 1 · Vertical slice (what the first 10 minutes need)**
1. Lock the palette: generate the S01 study with Retro Diffusion first, confirm EMET 24 works on screen, and adjust if needed.
2. C01 Adam and C02 Dr. Loew sprites + all animations.
3. S02–S04 tiles (at least enough for zoom level 2).
4. M00 young mirror portrait.
5. U01–U06: logo, letter icon, [E] prompt, bubbles, system log panel; monospaced font.
6. Claude: starfield, doctor flicker shader, A-key distortion, zoom chromatic aberration.

**Batch 2 · Content complete**
7. M01–M05, all mirror states + 6 tentacle frames + EMET overlay.
8. U07–U09, the other three letter styles; handwriting font.
9. S02 worn set, V06 cracks, V07 glass shatter.
10. 3D: F01–F08 (graybox first, then swap in the final F04 ruin models).
11. C03 doctor portraits (optional, time permitting).

**Batch 3 · Release**
12. Store screenshots, capsule images, survey.

---

## 7. Directory conventions

```
Assets/Art/
  Sprites/Characters/   Adam.aseprite, Loew.aseprite, Loew_Portraits.aseprite
  Sprites/Props/        Study_Main.aseprite, Mirror.aseprite, Books.aseprite
  Sprites/UI/           Logo_*, LetterIcon, PromptE, Bubble_*, Letters/, Mirror/M00–M05
  Sprites/Starfield/    Large stars, nebula accents
  Tiles/                Bookshelf/, Window/, Floor/, Wall/ (+ Tile Palette assets)
  VFX/                  Crack/, GlassShatter/, Shards/
  Shaders/ Materials/   Shaders and materials written by Claude
  Sprites/Ending/       Ending_RobotField.png (Field3D ending card, see the end of 2.7.1)
  Models/Field/         Field3D: Wheat_Clump_*, Road_Segment, Pole_*, Car_Rusted, Ruin_Tower_*, Overpass_Broken, Debris_Chunk_*, Ground_Tile (see 2.7.1)
  Fonts/                Fonts + LICENSE.txt
Tools/ArtPipeline/      pixelize.py, palettes/, blender/, generators/
Docs/ArtProvenance.csv  Provenance record for every asset
```

Raw AI output (dozens to hundreds of candidates) **stays out of the repo** in a local `ArtSource/` (already ignored in `.gitignore`); only cleaned-up finals and `.aseprite` sources are committed.
