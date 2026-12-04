# [E]MET Art Prompt Handbook

Use together with `Docs/ArtPipeline.md`. Every entry can be copied and pasted as is. Asset IDs (C01, M00, …) match the main plan.

**Rules**
- Prompts are always written in English; every tool understands English best.
- Paste the "character card" or "setting card" first, then the asset-specific block. If a tool has a length limit, keep only the asset block plus the first sentence of the card.
- Generate 4–8 images per entry and pick one. Do not keep re-rolling the rest; fix details with Inpaint instead.
- Record prompts and seeds that worked in `Docs/ArtProvenance.csv`.
- Every result goes through `pixelize.py` to quantize it to the EMET 24 palette, then gets cleaned up in Aseprite.

---

## 0. General settings

### 0.1 PixelLab options (set these where the UI offers them)

| Option | Characters / small objects | Backgrounds / tiles |
|---|---|---|
| View / Camera | `side` / Sidescroller | `side` / Sidescroller |
| Direction | `east` (facing right) | — |
| Outline | `single color black outline` | `lineless` or `selective outline` |
| Shading | `basic shading` | `medium shading` |
| Detail | `low detail` | `medium detail` |
| Size | 32×32 (characters), 16×16 / 48×64 (objects, tiles) | See each entry |
| Colors / Palette | Load or select the current palette `emet24` | Same |
| Background | transparent / Remove background | Opaque |

### 0.2 Shared style suffix (append to every 2D prompt)

```
pixel art, limited 24-color palette, hard pixel edges, no anti-aliasing, quiet melancholic sci-fi,
warm amber lamp light from the left, cold blue starlight from the right, muted colors, deep navy shadows
```

### 0.3 Shared negative prompt (where the tool supports it)

```
blurry, anti-aliasing, soft gradient, 3D render, photorealistic, text, letters, watermark, signature,
isometric, top-down view, front view, noisy details, jpeg artifacts, extra limbs, cropped
```

---

## 1. Character cards (paste first every time you generate a character)

### 1.1 Adam (protagonist)

```
CHARACTER: Adam, a young starship captain in his mid twenties. Slim, upright, calm posture.
Short neat dark brown hair. Face is almost featureless: no mouth, eyes are at most two dark pixels.
Wears a grey-blue high-collar captain's jacket that reaches the hips, a single small amber badge on the left chest,
dark navy trousers, simple black boots. No hat, no cape, no weapon. Silhouette must be readable at 32 pixels tall.
```

### 1.2 Dr. Loew (the doctor)

```
CHARACTER: Dr. Loew, a very old scientist who looks like a priest. Taller than Adam but slightly hunched.
Bald on top with white hair on the sides and a long white beard reaching the chest.
Wears a long dark plum-purple robe that reaches the floor and hides the feet, wide sleeves,
hands usually clasped in front of the body. Gentle, solemn expression. No staff, no glasses, no hat.
His silhouette is wider at the bottom (robe) so it reads clearly different from Adam.
```

How to tell them apart: Adam is narrow, upright and cold grey-blue; the doctor is wide at the bottom, hunched and warm purple, with the beard as one big bright shape. At 32 px these three cues identify each character.

---

## 2. Characters (PixelLab)

### C01 Adam base pose (32×32, facing right)

```
[paste 1.1 Adam card]
32x32 pixel art sprite, full body, side view facing right, standing idle, arms relaxed at the sides,
feet together on the ground, transparent background, single black outline, basic shading, low detail.
[paste 0.2 style suffix]
```

Selection criteria: head about 8 px, body about 22 px tall, feet on the bottom edge. At 6× zoom the outline must have no breaks.

**Animations (Animate with text / skeleton, always using the approved C01 as input)**

| Animation | Frames | Prompt |
|---|---|---|
| Idle | 4 | `idle breathing loop, very subtle chest movement, standing still, side view facing right` |
| Walk | 8 | `slow calm walk cycle, side view facing right, arms swinging gently, steady pace, loop` |
| Interact (reach) | 4 | `reaching one hand forward to touch something at chest height, then lowering it, side view facing right` |
| Read (letter) | 4 | `holding a sheet of paper in both hands at chest height and reading it, head tilted down slightly, small paper movement, loop` |

The out-of-control walk in Phase 5 reuses Walk at a slower speed; no new generation needed.

### C02 Dr. Loew base pose (32×32, facing right)

Upload the approved C01 as a style reference or reference image first, then generate:

```
[paste 1.2 Dr. Loew card]
32x32 pixel art sprite, full body, side view facing right, standing, hands clasped in front,
same pixel scale, outline style and shading style as the reference character, transparent background,
single black outline, basic shading, low detail.
[paste 0.2 style suffix]
```

**Animations**

| Animation | Frames | Prompt |
|---|---|---|
| Idle | 4 | `idle loop, robe sways very slightly, beard moves slightly, hands clasped, side view facing right` |
| Walk (follow) | 8 | `slow gliding walk, long robe hides the feet, hem of the robe sways with each step, side view facing right, loop` |
| Talk (gesture) | 4 | `talking gesture, one hand opens outward from the chest like a priest giving a blessing, then returns, side view facing right` |

Flickering, transparency and vanishing are done with shaders, not generated frames.

### C03 Doctor dialogue portrait (64×64, optional)

Make a reference in a general image model (ChatGPT / Midjourney / Gemini), then pixelize it.

```
[paste 1.2 Dr. Loew card]
bust portrait, head and shoulders, three-quarter view facing left, plain very dark navy background,
lit by warm lamp light from the left, painterly, simple shapes, strong value contrast, square 1:1
```

For the four moods, only change the final sentence:

| Mood | Append |
|---|---|
| Gentle | `soft kind eyes, faint smile, like a gentle father` |
| Sermon | `eyes half closed, mouth open mid-sentence, preaching calmly, one hand raised` |
| Fanatic | `wide intense eyes, leaning forward, fervent, shadows deeper on the face` |
| Gloomy | `looking down, eyes in shadow, mouth a thin line, face partly fading into darkness` |

Method: lock "Gentle" first, then make the other three with image-to-image (image prompt / reference image) from it, changing only the expression so the composition stays identical.

---

## 3. Mirror close-ups M00–M05 (96×128)

Generate a **3:4 portrait reference** in a general image model, then pixelize it with Retro Diffusion image-to-image or `pixelize.py --size 96x128`.

### 3.1 Mirror subject card (paste first for every image)

```
MIRROR SUBJECT: the same man in every image, Adam, wearing a grey-blue high-collar captain's jacket
with a small amber badge, short dark hair. He looks straight into a mirror, so we see his face front-on,
head and upper chest, centered. Dim wooden study behind him, warm lamp light from the left,
cold blue starlight from the right. Painterly, simple shapes, strong value contrast,
plain dark background, 3:4 vertical portrait, no text, no frame.
```

### 3.2 States

| ID | State | Append |
|---|---|---|
| M00 | Young | `age about 25, smooth skin, calm neutral expression, clear eyes` |
| M01 | Middle-aged | `the same man at age 50, grey streaks at the temples, faint lines around the eyes, tired but composed` |
| M02 | Old | `the same man at age 80, white thinning hair, deep wrinkles, sagging skin, eyes still steady` |
| M03 | Decaying | `the same man beyond old age, decaying, sunken eyes, skin like dry cracked paper, grey-green pallor, hollow cheeks` |
| M04 | Metal skull flash | `the same decaying face, but the left half of the face is missing, revealing a metal robotic skull with dull steel plates and a single dim amber optical eye, mechanical jaw, no blood` |
| M05 | Tentacles | `the same decaying man, dark glossy tentacles growing out of the face, neck and collar, curling upward, eyes still visible between them, unsettling and dreamlike, not gory, magenta and deep navy tones` |

**Keeping them consistent**
1. Generate M00 first and lock it.
2. For each of M01–M05, upload M00 (or the previous image) as a reference and append `keep the exact same face shape, pose, framing and lighting as the reference`.
3. Or generate one four-panel comparison and crop each panel:

```
[paste 3.1 mirror subject card]
a 2x2 grid showing the same man aging: top left age 25, top right age 50,
bottom left age 80, bottom right decaying beyond old age. Identical pose, framing and lighting in all four.
```

**Hand-made in Aseprite after pixelizing**: 2 blink frames per state, the 6-frame tentacle writhe for M05, and the `EMET` overlay on the forehead (written in a monospaced pixel font, not AI). M04 must align pixel for pixel with M03.

**Mirror frame** (separate layer shared by all states; Retro Diffusion or PixelLab):

```
pixel art ornate dark wooden mirror frame, front view, 96x128, empty transparent center,
slightly worn carved edges, warm amber highlights on the left side
[paste 0.2 style suffix]
```

---

## 4. Study scene (Retro Diffusion first, PixelLab as fallback)

### 4.1 Setting card

```
SETTING: a small, quiet wooden study inside the last human generation starship, the "Nod".
Left side: tall dark wooden bookshelves full of old books (the past, memory).
Middle: a tall standing mirror with a wooden frame.
Right side: a huge floor-to-ceiling glass wall with thin steel-blue frames, showing deep space and stars (the future, the universe).
Wooden plank floor. One warm desk lamp. No people. Lonely, still, slightly holy atmosphere.
```

### S01 Main study (320×180)

```
[paste 4.1 setting card]
pixel art background, 320x180, 2D side view like a platformer level, camera straight on,
floor line at the bottom fifth of the image, the bookshelf, mirror and glass wall all standing on the same floor line,
empty floor space in front of them for a 32-pixel-tall character to walk,
medium shading, medium detail.
[paste 0.2 style suffix]
```

Selection criteria: level horizon, the three objects laid out left to right, and empty floor where the character walks. It will later be split into three layers: wall/floor, furniture, foreground.

### S02 Bookshelf tile (48×64, seamless; turn on Tiling / Seamless)

```
seamless tileable pixel art tile, 48x64, side view, section of a tall dark wooden bookshelf,
three shelves full of old books with varied spine heights and colors (dark wood, amber, plum, steel blue),
tiles seamlessly left-right and top-bottom, no top or bottom edge of the shelf visible.
[paste 0.2 style suffix]
```

Variants (one tile each, 3–4 total): append one of
- `some books leaning diagonally`
- `a small brass globe and a candle among the books`
- `a stack of loose papers and a closed notebook on one shelf`

**Worn version** (also 3–4 tiles), append:

```
abandoned for centuries, thick dust, several books fallen over, empty gaps on the shelves,
cobwebs in the corners, paper pages scattered, colors faded
```

### S03 Glass wall / window frame tiles (32×32)

```
seamless tileable pixel art tile, 32x32, side view, a section of a giant glass wall on a starship,
thin steel-blue metal frame along the [EDGE], glass is dark transparent navy with a faint diagonal reflection,
tiles seamlessly.
[paste 0.2 style suffix]
```

Replace `[EDGE]` in turn with: `left edge only` (vertical frame) / `top edge only` (horizontal frame) / `top-left corner` (frame corner) / `no frame, glass only` (glass pane).

### S04 Floor / wall (16×16)

Floor:

```
seamless tileable pixel art tile, 16x16, side view, dark wooden floor planks seen from the front edge,
horizontal planks, subtle wood grain, warm wood colors, tiles seamlessly.
```

Wall:

```
seamless tileable pixel art tile, 16x16, dark wood paneled wall, subtle vertical grain, very low contrast,
background element that must not distract, tiles seamlessly.
```

Make 2–3 variants of each (append `variation with a small knot in the wood` / `variation with a faint scratch`).

### S05 Standing mirror (scene object, 32×64)

```
pixel art object, 32x64, side view, tall standing mirror with a dark carved wooden frame on two short legs,
the mirror surface is a blurry soft patch of navy and pale blue, no clear reflection, transparent background.
[paste 0.2 style suffix]
```

### S06 Book (8×16, used for the interaction highlight)

```
pixel art icon, 8x16, a single old book standing upright, side view of the spine, [COLOR] leather cover,
tiny gold line on the spine, transparent background, single black outline.
```

Replace `[COLOR]` with `dark red` / `plum` / `steel blue` / `amber brown`. 8×16 is tiny; if the AI output is poor, draw it by hand.

### S07 Large stars / nebula accents (8×8, 16×16)

```
pixel art sprite sheet of 8 space objects on a black background, each in its own 16x16 cell:
a bright four-point star, a soft blue star with a halo, a tiny distant galaxy spiral, a faint purple nebula puff,
a pale yellow star, a twin star, a small ringed planet, a dim red dwarf star.
[paste 0.2 style suffix]
```

The field of small stars is procedural; no images needed.

---

## 5. UI and letters

### U01 Title keycap `[E]` (24×24)

```
pixel art icon, 24x24, front view of a single mechanical keyboard keycap with a bold letter E on it,
dark grey keycap, pale letter, slight 3D bevel, soft terminal-green glow at the bottom edge,
black background, single black outline.
```

The generated E will most likely be off; use it as reference only and redraw the letter in Aseprite with the pixel font. `MET` is rendered with the font, not generated.

### U03 Letter notification icon (16×16, 3-frame blink)

```
pixel art icon, 16x16, a small folded paper envelope with a wax seal, front view,
pale paper, seal red seal, transparent background, single black outline.
```

The 3 blink frames are made by hand in Aseprite by changing brightness.

### U04 `[E]` interaction prompt (12×12)

Draw by hand: a 12×12 rounded box plus the letter E, in Terminal Green (`#4fd18b`). No AI.

### U05 Dialogue bubbles (9-slice)

Draw two by hand: the protagonist gets a square-cornered box (Paper White fill, Deep Navy border), the doctor a rounded box (Robe Dark fill, Lamp Gold border). No AI.

### U07 Archive report paper (seamless texture, 128×128, Retro Diffusion with Tiling on)

```
seamless tileable pixel art texture, 128x128, old archival paper, pale cream color,
very subtle fibers and faint blotches, low contrast so text stays readable, flat, no text, no lines.
```

**Stamp** (32×32):

```
pixel art stamp, 32x32, a round official ink stamp, seal red ink, slightly smudged and uneven,
contains only abstract symbols, a small starship silhouette in the center, no readable text, transparent background.
```

The stamp text (`NOD ARCHIVE`) is added afterwards with the pixel font; AI-written text is unusable.

### U08 Handwritten letter paper (seamless texture, 128×128)

```
seamless tileable pixel art texture, 128x128, aged handwritten-letter paper, yellowed, slight water stains,
a few faint ink blots and smudges, faint horizontal ruled lines, no text.
```

### U09 Garbled letter

Not generated separately: a collage of U07 and U08 plus a glitch shader. For torn edges:

```
pixel art texture, 128x128, torn piece of paper with ragged edges, half old archival cream paper and half
yellowed letter paper fused together, a few burnt dark edges, no text, transparent background.
```

---

## 6. 3D wheat field section

### 6.1 Mood references (general image model, for tone only, never shipped)

```
first-person view, endless golden wheat field at dusk, low-poly 3D style with flat vertex colors,
soft fog hiding the horizon, a single straight path through the wheat, pale gradient sky,
rendered at very low resolution and upscaled with hard pixels, calm, light, dreamlike, no people
```

City section:

```
first-person view, a straight empty street through a ruined, abandoned city at dusk, low-poly 3D,
flat colors, broken concrete walls, empty window frames, rubble, thick pale fog, no people, no vehicles,
ambiguous: could be a new world or a destroyed Earth, low resolution with hard pixels
```

Floating section:

```
first-person view floating in the air above chunks of ruined city that hover and drift apart,
low-poly 3D, colors fading to grey, thick white fog, light and weightless mood, low resolution with hard pixels
```

### F04 Ruin module concept art (for Tripo image-to-3D, one image per module)

Fixed prefix:

```
single isolated game asset, centered, plain pure white background, low poly 3D model concept,
flat matte colors in grey concrete and dusty tones, chunky simple shapes, three-quarter view from slightly above,
no characters, no ground shadow, no text, suitable for image-to-3D conversion.
```

Append one subject per image:

| # | Module | Append |
|---|---|---|
| R01 | Broken wall | `a ruined concrete wall segment about 4 meters long, broken jagged top edge, one empty window hole` |
| R02 | Half-collapsed building | `a half-collapsed three-story apartment block, one corner fallen away, empty window frames, exposed floor slabs` |
| R03 | Empty window frames | `a free-standing building facade fragment with a grid of six empty window frames, nothing behind it` |
| R04 | Broken road | `a square slab of cracked asphalt road about 4 by 4 meters, faded lane marking, a small pothole` |
| R05 | Rubble pile | `a low pile of rubble, broken bricks and concrete chunks with a few bent metal rods sticking out` |
| R06 | Utility pole | `a leaning wooden utility pole with a crossbar and snapped hanging wires` |
| R07 | Fallen street sign | `a bent metal street sign post with a blank rectangular sign, tilted` |
| R08 | Broken bridge pier | `a thick broken concrete bridge pillar with rebar exposed at the top` |
| R09 | Abandoned street lamp | `a tall bent street lamp with a broken empty lamp head` |
| R10 | Collapsed archway | `a broken stone archway, one side collapsed into blocks` |

**Tripo settings**: choose low poly / game-ready / low-poly output. Textures are fine to request; they are converted to vertex colors in Blender.

---

## 7. Steam store (optional; marketing assets require disclosure)

Capsule images should preferably be composed from in-game pixel assets. If a high-resolution key art is needed:

```
wide cinematic illustration, a tiny lone figure in a grey-blue captain's jacket standing in a dim wooden study,
facing a colossal glass wall that opens onto an infinite starfield, a tall old mirror beside him,
bookshelves fading into darkness on the left, warm lamp light versus cold starlight,
quiet, melancholic, sacred atmosphere, generous empty space at the top for a title, no text
```

Never show tentacles, the metal skull, the shattering or the 3D wheat field in any store asset (spoilers).
