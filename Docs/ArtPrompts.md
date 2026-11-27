# [E]MET 美术提示词手册

配合 `Docs/ArtPipeline.md` 使用。每一条都可以直接复制粘贴。资产 ID（C01、M00……）和总方案一致。

**使用规则**
- 提示词一律用英文，各工具对英文的理解最好。
- 先粘“角色设定卡”或“场景设定卡”，再粘具体资产那一段；工具有字数限制时，只保留资产那一段加设定卡的第一句。
- 每条出 4–8 张，挑一张，其余不要反复重抽，改用 Inpaint 局部修。
- 用得好的提示词和种子（seed）记进 `Docs/ArtProvenance.csv`。
- 所有结果都要过 `pixelize.py` 量化到 EMET 24 色，再进 Aseprite 修。

---

## 0. 通用设置

### 0.1 PixelLab 选项（界面里有就这样设）

| 选项 | 角色 / 小物件 | 背景 / 拼块 |
|---|---|---|
| View / Camera | `side` / Sidescroller | `side` / Sidescroller |
| Direction | `east`（朝右） | — |
| Outline | `single color black outline` | `lineless` 或 `selective outline` |
| Shading | `basic shading` | `medium shading` |
| Detail | `low detail` | `medium detail` |
| Size | 32×32（角色）、16×16 / 48×64（物件、拼块） | 见各条 |
| Colors / Palette | 载入或勾选当前调色板 `emet24` | 同左 |
| Background | transparent / Remove background | 不透明 |

### 0.2 通用风格尾句（粘在每条 2D 提示词最后）

```
pixel art, limited 24-color palette, hard pixel edges, no anti-aliasing, quiet melancholic sci-fi,
warm amber lamp light from the left, cold blue starlight from the right, muted colors, deep navy shadows
```

### 0.3 通用负面提示（工具支持时填）

```
blurry, anti-aliasing, soft gradient, 3D render, photorealistic, text, letters, watermark, signature,
isometric, top-down view, front view, noisy details, jpeg artifacts, extra limbs, cropped
```

---

## 1. 角色设定卡（每次生成角色都先粘这一段）

### 1.1 Adam（主角）

```
CHARACTER: Adam, a young starship captain in his mid twenties. Slim, upright, calm posture.
Short neat dark brown hair. Face is almost featureless: no mouth, eyes are at most two dark pixels.
Wears a grey-blue high-collar captain's jacket that reaches the hips, a single small amber badge on the left chest,
dark navy trousers, simple black boots. No hat, no cape, no weapon. Silhouette must be readable at 32 pixels tall.
```

### 1.2 Dr. Loew（博士）

```
CHARACTER: Dr. Loew, a very old scientist who looks like a priest. Taller than Adam but slightly hunched.
Bald on top with white hair on the sides and a long white beard reaching the chest.
Wears a long dark plum-purple robe that reaches the floor and hides the feet, wide sleeves,
hands usually clasped in front of the body. Gentle, solemn expression. No staff, no glasses, no hat.
His silhouette is wider at the bottom (robe) so it reads clearly different from Adam.
```

两人的区分点：Adam 窄、直、冷灰蓝；博士宽底、驼背、暖紫，胡子是一大块亮色。32 px 下靠这三点认人。

---

## 2. 角色（PixelLab）

### C01 Adam 标准姿态（32×32，朝右）

```
[粘 1.1 Adam 设定卡]
32x32 pixel art sprite, full body, side view facing right, standing idle, arms relaxed at the sides,
feet together on the ground, transparent background, single black outline, basic shading, low detail.
[粘 0.2 通用尾句]
```

挑图标准：头约 8 px、身体约 22 px 高、脚贴底边；放大到 6 倍看，轮廓不能有断线。

**动画（Animate with text / skeleton，都以定稿的 C01 为输入）**

| 动画 | 帧数 | 提示词 |
|---|---|---|
| Idle 待机 | 4 | `idle breathing loop, very subtle chest movement, standing still, side view facing right` |
| Walk 行走 | 8 | `slow calm walk cycle, side view facing right, arms swinging gently, steady pace, loop` |
| Interact 伸手 | 4 | `reaching one hand forward to touch something at chest height, then lowering it, side view facing right` |
| Read 读信 | 4 | `holding a sheet of paper in both hands at chest height and reading it, head tilted down slightly, small paper movement, loop` |

阶段五失控行走直接复用 Walk 放慢，不用再生成。

### C02 Dr. Loew 标准姿态（32×32，朝右）

先上传 C01 定稿作为风格参考（style reference）或参考图，再生成：

```
[粘 1.2 Dr. Loew 设定卡]
32x32 pixel art sprite, full body, side view facing right, standing, hands clasped in front,
same pixel scale, outline style and shading style as the reference character, transparent background,
single black outline, basic shading, low detail.
[粘 0.2 通用尾句]
```

**动画**

| 动画 | 帧数 | 提示词 |
|---|---|---|
| Idle 待机 | 4 | `idle loop, robe sways very slightly, beard moves slightly, hands clasped, side view facing right` |
| Walk 跟随行走 | 8 | `slow gliding walk, long robe hides the feet, hem of the robe sways with each step, side view facing right, loop` |
| Talk 说话手势 | 4 | `talking gesture, one hand opens outward from the chest like a priest giving a blessing, then returns, side view facing right` |

闪烁、透明、消失都由 Shader 做，不生成帧。

### C03 博士对话立绘（64×64，可选）

在通用图像模型（ChatGPT / Midjourney / Gemini）里出参考，再像素化。

```
[粘 1.2 Dr. Loew 设定卡]
bust portrait, head and shoulders, three-quarter view facing left, plain very dark navy background,
lit by warm lamp light from the left, painterly, simple shapes, strong value contrast, square 1:1
```

四种表情只换最后加一句：

| 表情 | 追加 |
|---|---|
| 温和 | `soft kind eyes, faint smile, like a gentle father` |
| 布道 | `eyes half closed, mouth open mid-sentence, preaching calmly, one hand raised` |
| 狂热 | `wide intense eyes, leaning forward, fervent, shadows deeper on the face` |
| 阴沉 | `looking down, eyes in shadow, mouth a thin line, face partly fading into darkness` |

做法：先定“温和”，其余三张用它做图生图（image prompt / 参考图），只改表情，保持构图一致。

---

## 3. 镜子特写 M00–M05（96×128）

在通用图像模型出 **3:4 竖图参考**，再用 Retro Diffusion 图生图或 `pixelize.py --size 96x128` 像素化。

### 3.1 镜像设定卡（每张都先粘）

```
MIRROR SUBJECT: the same man in every image, Adam, wearing a grey-blue high-collar captain's jacket
with a small amber badge, short dark hair. He looks straight into a mirror, so we see his face front-on,
head and upper chest, centered. Dim wooden study behind him, warm lamp light from the left,
cold blue starlight from the right. Painterly, simple shapes, strong value contrast,
plain dark background, 3:4 vertical portrait, no text, no frame.
```

### 3.2 各状态

| ID | 状态 | 追加提示词 |
|---|---|---|
| M00 | 年轻 | `age about 25, smooth skin, calm neutral expression, clear eyes` |
| M01 | 中年 | `the same man at age 50, grey streaks at the temples, faint lines around the eyes, tired but composed` |
| M02 | 老人 | `the same man at age 80, white thinning hair, deep wrinkles, sagging skin, eyes still steady` |
| M03 | 衰朽 | `the same man beyond old age, decaying, sunken eyes, skin like dry cracked paper, grey-green pallor, hollow cheeks` |
| M04 | 金属骨架闪现 | `the same decaying face, but the left half of the face is missing, revealing a metal robotic skull with dull steel plates and a single dim amber optical eye, mechanical jaw, no blood` |
| M05 | 触手 | `the same decaying man, dark glossy tentacles growing out of the face, neck and collar, curling upward, eyes still visible between them, unsettling and dreamlike, not gory, magenta and deep navy tones` |

**保持一致的方法**
1. 先出 M00，挑定。
2. M01–M05 每一张都把 M00（或上一张）作为参考图上传，追加 `keep the exact same face shape, pose, framing and lighting as the reference`。
3. 或者一次出一张四格对比图，再分别裁切：

```
[粘 3.1 镜像设定卡]
a 2x2 grid showing the same man aging: top left age 25, top right age 50,
bottom left age 80, bottom right decaying beyond old age. Identical pose, framing and lighting in all four.
```

**像素化后在 Aseprite 手做**：每态 2 帧眨眼、M05 的 6 帧触手蠕动、额头 `EMET` 叠加层（用等宽像素字体写，不用 AI）。M04 必须和 M03 逐像素对位。

**镜框**（单独一层，所有状态共用；Retro Diffusion 或 PixelLab）：

```
pixel art ornate dark wooden mirror frame, front view, 96x128, empty transparent center,
slightly worn carved edges, warm amber highlights on the left side
[粘 0.2 通用尾句]
```

---

## 4. 书房场景（Retro Diffusion 为主，PixelLab 备选）

### 4.1 场景设定卡

```
SETTING: a small, quiet wooden study inside the last human generation starship, the "Nod".
Left side: tall dark wooden bookshelves full of old books (the past, memory).
Middle: a tall standing mirror with a wooden frame.
Right side: a huge floor-to-ceiling glass wall with thin steel-blue frames, showing deep space and stars (the future, the universe).
Wooden plank floor. One warm desk lamp. No people. Lonely, still, slightly holy atmosphere.
```

### S01 书房主体（320×180）

```
[粘 4.1 场景设定卡]
pixel art background, 320x180, 2D side view like a platformer level, camera straight on,
floor line at the bottom fifth of the image, the bookshelf, mirror and glass wall all standing on the same floor line,
empty floor space in front of them for a 32-pixel-tall character to walk,
medium shading, medium detail.
[粘 0.2 通用尾句]
```

挑图标准：地平线水平、三件物件从左到右排开、角色走路的地面是空的。之后要拆成 墙面/地板、家具、前景 三层。

### S02 书架拼块（48×64，可无缝拼接，打开 Tiling / Seamless）

```
seamless tileable pixel art tile, 48x64, side view, section of a tall dark wooden bookshelf,
three shelves full of old books with varied spine heights and colors (dark wood, amber, plum, steel blue),
tiles seamlessly left-right and top-bottom, no top or bottom edge of the shelf visible.
[粘 0.2 通用尾句]
```

变体（每种出一块，共 3–4 块）：在末尾追加其一
- `some books leaning diagonally`
- `a small brass globe and a candle among the books`
- `a stack of loose papers and a closed notebook on one shelf`

**破旧版**（同样 3–4 块）追加：

```
abandoned for centuries, thick dust, several books fallen over, empty gaps on the shelves,
cobwebs in the corners, paper pages scattered, colors faded
```

### S03 玻璃墙 / 窗框拼块（32×32）

```
seamless tileable pixel art tile, 32x32, side view, a section of a giant glass wall on a starship,
thin steel-blue metal frame along the [EDGE], glass is dark transparent navy with a faint diagonal reflection,
tiles seamlessly.
[粘 0.2 通用尾句]
```

`[EDGE]` 依次换成：`left edge only`（竖框）/ `top edge only`（横框）/ `top-left corner`（框角）/ `no frame, glass only`（玻璃面）。

### S04 地板 / 墙面（16×16）

地板：

```
seamless tileable pixel art tile, 16x16, side view, dark wooden floor planks seen from the front edge,
horizontal planks, subtle wood grain, warm wood colors, tiles seamlessly.
```

墙面：

```
seamless tileable pixel art tile, 16x16, dark wood paneled wall, subtle vertical grain, very low contrast,
background element that must not distract, tiles seamlessly.
```

每种出 2–3 个变体（追加 `variation with a small knot in the wood` / `variation with a faint scratch`）。

### S05 落地镜（场景物件，32×64）

```
pixel art object, 32x64, side view, tall standing mirror with a dark carved wooden frame on two short legs,
the mirror surface is a blurry soft patch of navy and pale blue, no clear reflection, transparent background.
[粘 0.2 通用尾句]
```

### S06 书本（8×16，可交互高亮用）

```
pixel art icon, 8x16, a single old book standing upright, side view of the spine, [COLOR] leather cover,
tiny gold line on the spine, transparent background, single black outline.
```

`[COLOR]` 换成 `dark red` / `plum` / `steel blue` / `amber brown`。8×16 很小，AI 出图不理想就直接手画。

### S07 大星 / 星云点缀（8×8、16×16）

```
pixel art sprite sheet of 8 space objects on a black background, each in its own 16x16 cell:
a bright four-point star, a soft blue star with a halo, a tiny distant galaxy spiral, a faint purple nebula puff,
a pale yellow star, a twin star, a small ringed planet, a dim red dwarf star.
[粘 0.2 通用尾句]
```

满天的小星点是程序生成，不用出图。

---

## 5. UI 与信件

### U01 标题键帽 `[E]`（24×24）

```
pixel art icon, 24x24, front view of a single mechanical keyboard keycap with a bold letter E on it,
dark grey keycap, pale letter, slight 3D bevel, soft terminal-green glow at the bottom edge,
black background, single black outline.
```

字母 E 生成后多半会歪，参考用，最后在 Aseprite 里用像素字体重写字母。`MET` 用字体渲染，不生成。

### U03 信件提示图标（16×16，3 帧闪烁）

```
pixel art icon, 16x16, a small folded paper envelope with a wax seal, front view,
pale paper, seal red seal, transparent background, single black outline.
```

闪烁的 3 帧在 Aseprite 里改亮度手做。

### U04 `[E]` 交互提示（12×12）

直接手画：12×12 圆角方框 + 字母 E，Terminal Green（`#4fd18b`）。不用 AI。

### U05 对话气泡（9-slice）

直接手画两种：主角用直角方框（Paper White 底、Deep Navy 边），博士用圆角方框（Robe Dark 底、Lamp Gold 边）。不用 AI。

### U07 档案报告纸（无缝纹理，128×128，Retro Diffusion，打开 Tiling）

```
seamless tileable pixel art texture, 128x128, old archival paper, pale cream color,
very subtle fibers and faint blotches, low contrast so text stays readable, flat, no text, no lines.
```

**印章**（32×32）：

```
pixel art stamp, 32x32, a round official ink stamp, seal red ink, slightly smudged and uneven,
contains only abstract symbols, a small starship silhouette in the center, no readable text, transparent background.
```

印章里的文字（`NOD ARCHIVE`）之后用像素字体加，AI 写的字不可用。

### U08 手写稿纸（无缝纹理，128×128）

```
seamless tileable pixel art texture, 128x128, aged handwritten-letter paper, yellowed, slight water stains,
a few faint ink blots and smudges, faint horizontal ruled lines, no text.
```

### U09 乱码信

不另外生成：U07 和 U08 拼贴 + glitch shader。如果想要撕裂边缘：

```
pixel art texture, 128x128, torn piece of paper with ragged edges, half old archival cream paper and half
yellowed letter paper fused together, a few burnt dark edges, no text, transparent background.
```

---

## 6. 3D 麦田段

### 6.1 氛围参考（通用图像模型，只用于定调，不进游戏）

```
first-person view, endless golden wheat field at dusk, low-poly 3D style with flat vertex colors,
soft fog hiding the horizon, a single straight path through the wheat, pale gradient sky,
rendered at very low resolution and upscaled with hard pixels, calm, light, dreamlike, no people
```

城市段：

```
first-person view, a straight empty street through a ruined, abandoned city at dusk, low-poly 3D,
flat colors, broken concrete walls, empty window frames, rubble, thick pale fog, no people, no vehicles,
ambiguous: could be a new world or a destroyed Earth, low resolution with hard pixels
```

腾空段：

```
first-person view floating in the air above chunks of ruined city that hover and drift apart,
low-poly 3D, colors fading to grey, thick white fog, light and weightless mood, low resolution with hard pixels
```

### F04 废墟模块概念图（给 Tripo 图生 3D 用，每个模块一张）

固定前缀：

```
single isolated game asset, centered, plain pure white background, low poly 3D model concept,
flat matte colors in grey concrete and dusty tones, chunky simple shapes, three-quarter view from slightly above,
no characters, no ground shadow, no text, suitable for image-to-3D conversion.
```

每张追加一个主体：

| # | 模块 | 追加 |
|---|---|---|
| R01 | 断墙 | `a ruined concrete wall segment about 4 meters long, broken jagged top edge, one empty window hole` |
| R02 | 半倒的楼 | `a half-collapsed three-story apartment block, one corner fallen away, empty window frames, exposed floor slabs` |
| R03 | 空窗框 | `a free-standing building facade fragment with a grid of six empty window frames, nothing behind it` |
| R04 | 破路面 | `a square slab of cracked asphalt road about 4 by 4 meters, faded lane marking, a small pothole` |
| R05 | 瓦砾堆 | `a low pile of rubble, broken bricks and concrete chunks with a few bent metal rods sticking out` |
| R06 | 电线杆 | `a leaning wooden utility pole with a crossbar and snapped hanging wires` |
| R07 | 倒下的路牌 | `a bent metal street sign post with a blank rectangular sign, tilted` |
| R08 | 断裂桥墩 | `a thick broken concrete bridge pillar with rebar exposed at the top` |
| R09 | 废弃路灯 | `a tall bent street lamp with a broken empty lamp head` |
| R10 | 倒塌的拱门 | `a broken stone archway, one side collapsed into blocks` |

**Tripo 设置**：选低面数 / game-ready / low poly 输出；纹理可以先要，进 Blender 后会转成顶点色。

---

## 7. Steam 商店（可选，营销素材要披露）

胶囊图首选用游戏里的像素资产拼。若要一张高清 Key Art：

```
wide cinematic illustration, a tiny lone figure in a grey-blue captain's jacket standing in a dim wooden study,
facing a colossal glass wall that opens onto an infinite starfield, a tall old mirror beside him,
bookshelves fading into darkness on the left, warm lamp light versus cold starlight,
quiet, melancholic, sacred atmosphere, generous empty space at the top for a title, no text
```

不要在任何商店素材里出现触手、骨架、碎裂和 3D 麦田（剧透）。
