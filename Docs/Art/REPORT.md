# [E]MET art batch — report (2026-11-27)

PixelLab Tier 1. Balance before: **2000** generations. Used this session: **86.1**. Remaining: **1913.9**.
Nothing was copied into `Assets/` and nothing was committed.

**Blocked:** after about 50 generations, my machine's auto-mode permission check started refusing some PixelLab generation calls (create_image_pro ×3, create_image_pixflux ×1, edit_image_pro_flash ×2). Refusals came even when only one call was running. Those calls never ran, so they cost nothing. Because of this, the items under "Not done" below are unfinished, and some items were hand-built instead of generated (marked **hand-built**).

## Cost per call

| Call | Tool | Gen |
|---|---|---|
| Loew skeleton estimate | estimate_skeleton | 0.1 |
| S01 candidate A (refs = Loew + Adam) | create_image_pro 320x180 | 10 |
| S01 candidate B (style = Adam) | create_image_pro 320x180 | 10 |
| S01 candidates C, D | create_image_pixflux | 1 + 1 |
| Loew Walk, try 1 | animate_with_skeleton_v3 (8 frames) | 3 |
| Loew Walk, try 2 (used) | animate_with_skeleton_v3 (8 frames) | 3 |
| Loew Talk | animate_with_skeleton_v3 (4 frames) | 3 |
| Loew Idle, AI version (not used) | animate_image (4 frames) | 1 |
| Worn bookshelf, 16 candidates | create_image_pro 48x64 | 10 |
| Standing mirror A, B | create_image_pixflux 32x64 | 1 + 1 |
| Space objects A, B | create_image_pixflux 64x32 | 1 + 1 |
| M00, 4 candidates | create_image_pro 96x128 (ref = Adam sprite) | 10 |
| M01, M02, M03 | edit_image_pro_flash (each made from the one before) | 6 + 6 + 6 |
| M04, try 1 (inpaint; changed almost nothing) | inpaint_image_pro_flash | 6 |
| M04, try 2 (used) | edit_image_pro_flash + composite | 6 |
| **Total** | | **86.1** |

## Assets

### Part A — Dr. Loew (`work/Loew/`)
- `Loew_base_east.png`: copy of `raw/C02_Loew/C02_Loew_s2302.png`, 32x32. Checked: he faces east.
- **Walk** (8 frames, try 2): I posed the skeleton myself. Slightly hunched; hands stay clasped; legs are mirrored, so both halves of the stride match. The steps read clearly in frames 2–3 and 6–7, and the body dips 1px in frames 2 and 6. Try 1 is kept in `raw_dl/walk/`; its stride was too small to show under the coat. Known issue: in frame 3 the coat hem flares a little stiffly.
- **Talk** (4 frames): base → hand rising → hand open forward, palm up → returning. Frame 0 is the exact base. Rows 17–31 (legs and lower coat) are locked to the base.
- **Idle** (4 frames, **hand-built**): head, beard and shoulders drop 1px, so the outline moves; the coat hem sways 1px. The AI version (`raw_dl/idle/`) swung the coat much too far. Known issue: the beard moves with the head, not on its own.
- No colour snapping was needed (the outputs use only Loew's own colours), and there is no vertical drift.
- `Loew.aseprite`: tags Idle 1–4, Walk 5–12, Talk 13–16. I exported each tag and compared it pixel by pixel with the source PNGs: 0 differences. Sheets `Loew_{Idle,Walk,Talk}_sheet.png`; 6x GIFs and strips in `preview/`.

### Part B — Study S01 (`raw/S01_Study/`, chosen copy in `work/Study/`)
Each candidate has an `_x4` preview and a `_mockup_x4` with Adam and Loew at their real size, feet on the floor (magenta line = floor line).
- **A — chosen.** Truly straight-on side view. The floor line is straight at y=146 (34px from the bottom; 30 was asked for). The floor band runs to y=163, then dark void. Bookshelf left, carved mirror in the middle, steel-blue glass wall with stars on the right, warm lamp on the left; muted. Its style is the closest match to the characters. It had a 1–4px white border, which I removed → `work/Study/S01_Study.png`.
- B: good mood, but the room is drawn in 3/4 perspective (floor and ceiling recede). Rejected.
- C: flat side view, but cartoony and bright, with a porthole window and the floor too low. Rejected.
- D: side view, but the floor planks are drawn in perspective, the mirror is an arch, and colours are more saturated. Second choice.

### 1. Tiles (`work/Tiles/`; 3x3 tiling checks in `preview/`)
- **Bookshelf 01–04** (48x64, **cut from S01**): the create_image_pro call for normal shelves was refused, so I cut book compartments from S01's own bookshelf (avoiding the lamp-lit part). I rebuilt them into 2 shelves × 32px, with 1px post halves on the left and right edges so tiles join into a 2px post. They tile seamlessly in both directions and match S01 exactly. Known issue: 03 and 01 share some book rows with S01, so repetition shows when placed next to it.
- **Bookshelf_worn 01–04** (48x64, AI): picked from 16 candidates (worn_00, 02, 06, 15) and rebuilt the same way. All 16 are in `raw/Tiles/Bookshelf/`.
- **Window** (32x32, **built from S01's frame pixels**): glass, frame_vertical, frame_horizontal, frame_cross (where bars meet), frame_corner_topleft (outer corner). Glass is a star-field crop from S01. Seamless. Known issue: S01's own bars are about 48px apart, so the 32px tile grid doesn't line up with them (visible in the mock-up).
- **Floor 01–03** (16x16): S01 floor rows 148–163, at x positions where the left–right seam matches exactly. Top-to-bottom repeats as plank joints.
- **Wall 01–02** (16x16, **hand-built**): dark wood panels in S01 colours, low contrast; 02 has a knot.
- `mockup_960x540.png` (+ x2 preview): S01 in the centre; shelves fill left and up (worn ones higher up), windows fill right and up, the floor and baseboard extend left and right.

### 2. Props (`work/Props/`, raw in `raw/Props/`)
- `Mirror_32x64.png`: pixflux candidate B, recoloured to S01's wood and mirror-blue colours (candidate A came out with a blue-black frame).
- `Book_{DarkRed,Plum,SteelBlue,AmberBrown}.png` (8x16, **hand-drawn**): the generation call was refused, and the prompt file says to hand-draw at this size anyway.
- `Space_01..08_*.png` (16x16): candidate A sliced, black made transparent. Known issue: the "ringed planet" and "twin star" are weak at this size; the objects are small blobs rather than crisp icons.

### 3. Mirror close-ups (`work/Mirror/`, raw in `raw/Mirror/`)
- **M00**: create_image_pro candidate 4 of 4. Front-on; navy high-collar uniform with clasp, short dark brown hair, fair skin, clear eyes, warm light on the left, blue rim light on the right.
- **M01** (~50, grey temples), **M02** (~80, white hair, deep wrinkles), **M03** (decaying, sunken eyes, cracked paper skin, grey-green): each is an edit of the previous one. Framing and identity hold well. Known issue: M02's hair is thick rather than thin.
- **M04**: robot skull with an amber eye on the viewer's left half. Only the changed skull pixels were composited onto M03, so every other pixel is identical to M03 (verified). The first inpaint try changed almost nothing; it is kept as `M04_inpaint_a_weak_00.png`.
- **Blinks** `M00..M03_blink.png` (**hand-built**): eyes filled with skin colour plus a lash line; GIFs in `preview/`. Known issue: simple lids with no eyelash detail.
- `Mirror_frame_overlay.png` (96x128, **hand-built**): dark carved wood, arched transparent opening, amber highlights on the left. Preview: `M00_framed_preview.png`.
- **M05 and the 6-frame tentacle loop: NOT DONE** (call refused).

### 4. Loew portraits (`work/Loew/Portraits/`): **NOT DONE** (call refused).

### 5. UI (`work/UI/`): all **hand-built**, because generation calls were being refused at this point.
- `Keycap_E_24.png`: dark grey keycap with bevel and a green glow underneath; the E is a placeholder to redraw later.
- `Envelope_16_f0..f2.png` + `Envelope_blink_x6.gif`: 3 brightness frames with a red seal; f2 has a sparkle.
- `Stamp_seal_32.png`: seal-red double ring, abstract marks, starship silhouette, worn gaps. No text.
- `Paper_archival_128.png`, `Paper_letter_128.png` (ruled lines, water stains, ink blots): seamless by construction (wrapping noise). 3x3 checks are next to them. Known issue: the stains repeat visibly in a 3x3 tiling.

### 6. Adam walk fix: **NOT DONE** (needs animate_with_skeleton_v3). Keypoints with symmetric, stronger arm swing are ready (`work/Adam/walk2_symmetric_keypoints.json`); my helper scripts are in `work/_scripts/`. The old Adam files are untouched.

### 7. Overview
`work/OVERVIEW.png`: everything at 1x–4x, labelled.

## What is needed to finish
Allow the PixelLab generation tools for this session (or add a permission rule for `mcp__pixellab__*`), then: M05 plus the tentacle loop (~6 + ~3 gen), 4 Loew portraits (~10 + 3×5), the Adam walk (3), and optionally AI replacements for the hand-built UI pieces and walls (~5). That is about 45 more generations.

## Tile fixes v2 (2026-11-28)
Old versions kept: `Tiles/Bookshelf_v1/`, `Tiles/Window_v1/`, `Study/S01_Study_v1.png`, `Tiles/mockup_960x540_v1.png`, `preview/*_v1.png`.
- **Window: regular grid.** S01's bars were irregular (vertical at x=177/227/279, 50–52 apart; horizontal at y=26 and 114, 88 apart). I repainted S01's window area (x 133–319, y 0–142) to a regular grid: 5px bars, **48px horizontal period, 96px vertical period** (tall panes like the original). In S01 coordinates the vertical bars sit at x ≡ 32 (mod 48) (128 = the existing jamb, 176, 224, 272, 320) and horizontal bars at y ≡ 48 (mod 96). The mirror, jamb, sill, floor, lamp and bookcase are untouched (mirror cut out with a per-pixel mask). The nebula was removed, so the glass is the same star field as the tiles.
- **Window tiles** (`Tiles/Window/`, 16x16): glass_01–08, bar_v_01/02, bar_h_01/02, bar_cross. Bars sit on the tile's left/top edge. With S01's top-left on the 16px grid, every bar lands on a tile edge, so no tilemap offset is needed. The placement rule is `_scripts/win2.py: tile_at()`.
- **Bookshelf modules** (`Tiles/Bookshelf/`, 48x64, same posts and boards as before, so they tile seamlessly): 01 mixed full, 02 stacks + inkwell, 03 globe + tall folios, 04 framed photo + candle, 05 rolled papers + leaning run, 06 matching red set + closed box, 07 telescope + hourglass + fallen book, 08 armillary + tall stack, 09 step-ladder, 10 cabinet-door lower, 11 encyclopaedia sets + candle stub. Books are hand-painted in S01's palette (`_scripts/shelf2.py`); curios are from 2 PixelLab Pro Flash calls with an S01 shelf crop as the style image, recoloured into S01's palette (`Props/Curios/`, raw in `raw/Tiles/Bookshelf/curios_*`).
- **Worn 01–04**, each different: 01 dusty, cobweb top-left, leaning books; 02 cracked, sagging middle board, books slid, loose pages; 03 nearly empty, fallen pile, pages, web bottom-right; 04 webs top-right and lower-left, collapsed diagonal pile, hourglass.
- **Layout** (`_scripts/tmock2.py`): seeded, weighted random. No module id repeats next to itself horizontally or vertically. About half the modules are mirrored (Unity tile flip). Ladder and cabinet appear only on the floor row. Worn modules only in rows ≥4 above the floor or the outer two left columns.
- **Hull band** (`Tiles/Hull/`, 16x16): joist (under the floor boards), plate_01/02 (two halves of a 32px riveted plate, staggered), deep, rib. It fills from S01 row 164 down, including S01's own empty bottom 16 rows.
- Mock-ups: `mockup_960x540.png` (S01 at 320,176), `preview/mockup_960x540_x2.png`, `mockup_1920x1080.png` (S01 at 800,640). Previews: `preview/Bookshelf_modules_v2_x4.png`, `Window_grid_v2_x3.png`, `Hull_band_x3.png`.
- PixelLab: 10 generations (2 × create_image_pro_flash, 96x64 and 96x24). No calls refused.

## Mirror v2, Loew portraits, Adam walk v2 (2026-11-28)
PixelLab: balance before **1903.9**, after **1737.9** → **166 generations** used (more than the ~120 budget, mainly because Pro Flash tools stop at 256px, so every full 240x320 image is 15). No calls were refused.

| Call | Tool | Gen |
|---|---|---|
| M00 candidates ×4 (ref = old M00 ×2) | create_image_pro 240x320 | 4 × 15 |
| M00 background cut-out | remove_background | 1 |
| M01 (~50), M02 (~80), M03 (decaying), each from the previous | edit_image 240x320 | 3 × 15 |
| M04 robot half (mask on top 240x256 crop) | inpaint_image_pro_flash | 9 |
| M05 tentacles (ellipse mask on top 240x256 crop) | inpaint_image_pro_flash | 9 |
| M05 tentacle loop, 6 frames (240x256, last frame pinned to first) | animate_image | 6 |
| Loew portrait, 4 candidates (ref = Loew sprite + M00 style) | create_image_pro 160x160 | 15 |
| Loew smile / worried / grave | edit_image_pro_flash ×3 | 18 |
| Adam Walk v2 (symmetric keypoints) | animate_with_skeleton_v3 (8 frames) | 3 |
| **Total** | | **166** |

### Mirror v2 (`work/Mirror_v2/`, raw in `raw/Mirror_v2/`; old `work/Mirror/` untouched)
- **M00** (240x320): candidate 1 of 4 (`raw/Mirror_v2/M00_cand0_00.png`). Half body, head to waist, both hands visible, gold shoulder trim, amber/white chevron badge, warm left / blue right light. The generator drew a sci-fi room and frame behind him, so I cut him out (remove_background) and put him on flat navy `#0E1020`, moved down 17px so the body runs off the bottom edge. Candidates 2–3 had white borders and plain shoulders; candidate 4 a busy room.
- **M01–M03**: each is an edit of the previous one, then **only the head box (x60–181, y40–149) and the two hand boxes** were pasted onto the previous frame (`_scripts/mcomp.py`). So the uniform, belt and background are pixel-identical across M00–M05; near-background pixels are snapped to `#0E1020`. Known issue: M01 reads closer to 60 than 50.
- **M04** = M03 + inpaint on a jagged mask (viewer's left half of the face, left neck, upper-left chest): steel skull, dim amber lens eye, neck pistons and cables, ribbed chest plating through the torn uniform. Checked: 0 pixels differ from M03 outside the mask (4701 changed inside).
- **M05**: decaying man with glossy magenta/navy tentacles from face (mouth, eye), neck and chest. Rows 256–319 (belt, hands) are M03's. The mouth area is a little visceral (dark red), with no blood.
- **Blinks** `M00..M03_blink.png` (hand-made, 0 gen): only the eye boxes change (checked: diff bbox is the eye rows 92–97 only). Lid = per-column skin from just below the eye, a darker crease row, a curved lash line. M03's lid is darkened forehead skin inside the sunken socket. GIFs `preview/M0x_blink_x2.gif` (1.8s open, 130ms closed).
- **Tentacle loop** `M05_tentacles_00..05.png` (240x320, play 00→05 and loop; 140ms/frame in the GIF). Frame 00 = M05 exactly. Lock rule (`_scripts/tentlock.py`): a pixel may change only where the base pixel is tentacle-coloured or background, or where the new pixel is tentacle-coloured; face, uniform and hands are locked to M05. 1.2k–1.7k pixels change per frame. Known issue: the generated 7th frame differs from frame 0 in ~600 px, so there is a small hitch at the loop point.
- **EMET overlay** `M05_EMET_overlay.png` (240x320 transparent): 3x5/5x5 pixel letters E-M-E-T, 17px wide at x109–125, top row y64, sides 1–2px lower to follow the forehead dome. Engraved look: dark ink at alpha 150 plus a faint highlight row under it. Preview `preview/M05_with_EMET_x2.png`. Made to sit on M05 (frame 00); the head does not move in the tentacle loop, so it fits every frame.
- **Frame** `Mirror_v2_frame_overlay.png` (hand-made, `_scripts/frame2.py`): canvas **272x360, content goes at (16,24)**. Dark carved wood with grain, beads, amber diamond crest, amber lamp light on the left, transparent opening with a shallow arch (covers the top corners of the content by up to 18px; only background there). Previews `preview/M0x_framed(_x2).png`, `Mirror_v2_framed_contact.png`.
- Contact sheet `preview/Mirror_v2_contact_x2.png`; x2 previews of every frame in `preview/`.

### Loew portraits (`work/Loew/Portraits/`, raw in `raw/Loew_Portraits/`)
- 160x160, transparent, bust (head to mid-chest): it reads better than head-to-waist at this size. Bald crown, white side hair and beard, white coat, navy shirt and tie, same amber/blue lighting as the mirror set.
- `Loew_portrait_neutral.png` = candidate 3 of 4 (a 2px grey ground line removed; moved so the coat runs off the bottom edge). `_smile`, `_worried`, `_grave` are Pro Flash edits of it (palette-locked to the neutral). Only rows 0–115 (head, beard, collar) come from the edits; the coat below is the neutral's pixels, so all four share one body. Preview `preview_Loew_portraits_x3.png`. Known issue: in worried/grave the head turns a bit more toward the viewer than in neutral/smile.

### Adam walk v2 (`work/Adam/`)
- New Walk from `walk2_symmetric_keypoints.json` (side view, east). Arms now swing evenly forward and back on both sides, 1px body bob. Snapped to Adam's base palette (≤24 px per frame), feet aligned to the bottom row. `Walk/Adam_Walk_00..07.png`, `Adam_Walk_sheet.png`, `preview/Adam_Walk_x6.gif`, `preview/Adam_Walk_v2_strip_x6.png`; raw in `raw_dl/walk2/`.
- `Adam.aseprite` rebuilt (`_scripts/abuild.lua`): tags Idle 1–4, Walk 5–12 (100ms), Interact 13–16, Read 17–20; Idle/Interact/Read unchanged. I exported every tag and compared it with the PNGs: 0 differences.
- Old walk kept in `raw/C01_Adam_walk_v1/` (frames, sheet, GIF, `Adam_v1.aseprite`).

`OVERVIEW.png` has a new section at the bottom for all of the above (the old version is `raw/OVERVIEW_before_mirror_v2.png`). Nothing copied into `Assets/`, nothing committed.
