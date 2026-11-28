# [E]MET 美术 AI 生成方案

依据：《[E]MET》技术总纲（项目设置、像素渲染、镜子、Shader、3D 麦田）和《剧情总纲》的“美术资源清单”“AI 生成 + 修正的流程”两节。
可直接复制的完整提示词见 `Docs/ArtPrompts.md`。

本文回答一件事：**每一个美术资产用什么生成、按什么规格、生成后怎么修、放到哪里**。

> 工具的价格和授权条款变动很快。本文写于 2026-11-27，标了“需核实”的地方在付费前务必去官网再看一眼当前条款，并把结论填进 `Docs/ArtProvenance.csv`。

---

## 0. 一页总结

| 资产大类 | 主要工具 | 备选 | 谁来修 |
|---|---|---|---|
| 2D 角色（Adam、Dr. Loew 小人 + 动画） | **PixelLab**（角色一致性、骨骼/文本驱动动画初稿） | Retro Diffusion 网站版 | Aseprite 手修每一帧 |
| 镜子特写 6 态、博士立绘 | **通用图像模型出参考**（ChatGPT 图像 / Midjourney / Gemini 任选其一）→ **Retro Diffusion** 像素化或 `pixelize.py` | PixelLab | Aseprite 手修 + 手做眨眼/触手帧 |
| 书房主体、书架/窗框/地砖拼块、落地镜、玻璃墙 | **Retro Diffusion**（像素背景、无缝拼块、调色板约束） | PixelLab 的 tileset 功能 | Aseprite 对齐 16 px 网格 |
| 信件纸张底纹、印章、信件图标 | Retro Diffusion（纹理）/ 手绘 | — | Aseprite |
| 星空、裂缝、玻璃碎裂、所有 Shader / 后处理 | **Claude 写代码**（程序生成 + URP HLSL） | — | 你在 Unity 里调参数 |
| 字体（等宽、手写感） | **不用 AI**：OFL 开源像素字体 | 自己画字模，Claude 转字体 | — |
| 3D 麦秆、地块、天空、碎块 | **Claude 写 Blender Python** | — | Blender 里看一眼 |
| 3D 废墟模块 6–10 个 | **Tripo**（图生 3D，低面数）← 用通用图像模型先出概念图 | Meshy；Kenney / Quaternius CC0 素材包 | Blender：减面、顶点色、导出 FBX（Claude 写批处理脚本） |
| Steam 商店图（胶囊图、截图） | 截图直接用游戏画面；胶囊图用像素资产拼 | 通用图像模型（属于“营销素材”，要披露） | Aseprite / 任意图像软件 |

**要买/装的工具**：Aseprite（Steam 上一次性买断，约 20 美元；仓库已经装了 Unity 的 `com.unity.2d.aseprite` 导入器，`.aseprite` 文件可以直接拖进 Unity 生成精灵和动画片段，这是选 Aseprite 而不是 LibreSprite 的主要理由）、PixelLab 订阅（按月，做角色那一两个月订就行）、Retro Diffusion（网站按积分，或 Aseprite 插件一次性 65 美元）、Tripo（按积分，做废墟时订一个月）。通用图像模型用你已有的任意一个即可。

---

## 1. 统一规范（先定规范，再生成）

技术总纲的风险表里写了“AI 美术风格不统一 → 固定调色板，所有素材量化后人工修整”。下面就是这套规范，所有资产都要过它。

### 1.1 尺寸与像素设置（与 `PixelArtImporter.cs` 一致）

- 像素基准 **320×180**，输出 1920×1080（6x）。
- **PPU = 16**，Filter = Point，Compression = None，无 mipmap。`Assets/Art/` 下的 PNG 导入时已自动设置（`Assets/Art/Models/` 除外）。
- 网格单位：**1 Unity 单位 = 16 美术像素**。所有拼块、物件的宽高尽量是 16 的倍数，摆放坐标也对齐 1/16。
- 1x 档时一屏能看到 **1920×1080 美术像素**，书房只占中间 320×180，其余全部靠拼块和程序星空填满（第 3 节）。
- 角色是**原生 2 倍尺寸**（2026-11-28 定稿，取代 36/32 px 版）：Adam 画布 80×80、人物 **77 px** 高，Loew 画布 72×72、人物 **70 px** 高，Adam 略高于 Loew；站在 S01 落地镜旁时头顶正好在镜框顶下面一点。画布是正方形（`EMET > Import Art` 按帧高切成正方形帧），脚在最底一行、水平居中，轴心脚底中点。在 1x 档就是屏幕上的 70–77 个物理像素，剪影必须一眼看清：主角和博士的轮廓、颜色明度要明显不同。

### 1.2 调色板：EMET 24

文件：`Tools/ArtPipeline/palettes/emet24.hex`（每行一个色，Retro Diffusion / PixelLab / `pixelize.py` 都能用）和 `emet24.gpl`（Aseprite：Palette → Load Palette）。

| # | 名称 | Hex | 用途 |
|---|---|---|---|
| 1 | Void | `#07060d` | 太空、黑屏、最深阴影 |
| 2 | Deep Navy | `#14132a` | 夜空、房间暗部 |
| 3 | Space Blue | `#262b4a` | 远处星云、玻璃反光暗部 |
| 4 | Steel Blue | `#3e4a72` | 窗框金属、冷色中间调 |
| 5 | Starlight | `#6f86b0` | 星光、玻璃高光 |
| 6 | Pale Star | `#c9d6ea` | 亮星、镜面反光 |
| 7 | Paper White | `#f4f1e6` | 信纸、最亮高光 |
| 8 | Dark Wood | `#2a1b17` | 书架阴影、地板缝 |
| 9 | Wood | `#4d2f24` | 书架、地板 |
| 10 | Warm Wood | `#7a4a32` | 木头受光面 |
| 11 | Amber | `#b07848` | 台灯光晕、书脊 |
| 12 | Lamp Gold | `#e3b46a` | 灯光最亮处、黄铜 |
| 13 | Skin Shadow | `#8a5a4a` | 肤色暗部 |
| 14 | Skin | `#c9907a` | 肤色 |
| 15 | Skin Light | `#e8c2a8` | 肤色亮部 |
| 16 | Robe Dark | `#3a2d3f` | 博士长袍暗部 |
| 17 | Robe | `#6b5070` | 博士长袍 |
| 18 | Wheat Dark | `#8f7a3a` | 麦田暗部（3D 顶点色） |
| 19 | Wheat | `#d8c27a` | 麦田（3D 顶点色） |
| 20 | Concrete | `#5b5d63` | 废墟、主角制服暗部 |
| 21 | Dust | `#9a9a96` | 废墟亮部、灰尘 |
| 22 | Terminal Green | `#4fd18b` | 系统日志字、[E] 提示 |
| 23 | Seal Red | `#c8324b` | 档案印章、警示 |
| 24 | Glitch Magenta | `#b23a8a` | 触手、glitch 色偏 |

思路：冷色（宇宙、未来，在右）对暖色（书房、过去，在左），和“左边书架=记忆，右边玻璃=宇宙”的构图一致。主角穿藏青制服、肤色白皙、眼睛可见；博士穿白色实验袍、白发白胡子（2026-11-28 定稿，取代最初的“灰蓝制服 / 暗紫长袍”设定），在 70–77 px 下靠明度和色相区分。这是初稿，做完垂直切片后可以调，但**改色只改这一份文件**，再对所有资产重跑一次量化。

### 1.3 通用风格提示词（所有 2D 生成都以它开头）

```
pixel art, limited 24-color palette, hard pixel edges, no anti-aliasing, no dithering gradients,
side view, 2D platformer camera, quiet melancholic sci-fi, a wooden study inside a generation starship,
warm lamp light on the left, cold starlight through a glass wall on the right,
muted colors, deep navy shadows, soft amber highlights
```

负面提示（支持的工具里填）：

```
blurry, anti-aliased edges, gradient shading, 3D render, photorealistic, text, watermark, signature,
isometric, top-down, high detail noise, jpeg artifacts
```

工具里有“调色板/Palette”选项时，一律上传 `emet24.hex`；没有的话生成后用 `pixelize.py` 强制量化。

### 1.4 AI 出图后的固定流程（每个 2D 资产都走）

1. **生成**：按第 2 节的提示词出 4–8 张，挑 1 张，原图存到仓库外（例如本地 `ArtSource/raw/`，不进 Git）。
2. **还原像素网格**：
   `python Tools/ArtPipeline/pixelize.py raw.png out.png --size 32x32 --preview 6`
   脚本按格子取众数色（抗 AI 的杂色边缘）、alpha 二值化、映射到 EMET 24。工具本身输出就是正确尺寸时用 `--palette-only`。
3. **Aseprite 手修**：修轮廓（1 px 外描边要连续、不能有双像素台阶）、清掉孤立杂点、统一光源方向（左上暖光 / 右侧冷光）、确认 32 px 下剪影可读。
4. **做动画**：AI 只给标准姿态或动画初稿，帧在 Aseprite 里逐帧改（剧情总纲：“动画要自己做”）。
5. **保存**：`.aseprite` 源文件直接放进 `Assets/Art/...`（Unity 的 Aseprite Importer 会自动切精灵、生成动画片段，标签名用 `Idle` / `Walk` / `Interact` / `Read`，和 Animator 状态同名）。静态图导出 PNG 也行。
> **例外：窗玻璃半透明。** 二值 alpha 的唯一例外是窗玻璃（`S01_Study.png` 的玻璃墙格、`Tiles/Window/` 全部窗格瓦片）：背后是程序化星空，所以玻璃里不画星星，只留量化成固定几档的 alpha——整格 Space Blue `#262b4a` 15%、贴窗框 2 px 30%、45° 反光条 Pale Star `#c9d6ea` 30%/45%、角上高光 Paper White `#f4f1e6` 60%。窗框/窗棂、镜子、地板保持完全不透明。导入时必须保留 alpha：`Alpha Is Transparency` 开、不压缩（`PixelArtImporter` 已默认），不要再对这些图跑 `pixelize.py` 的 alpha 二值化。

6. **记账**：在 `Docs/ArtProvenance.csv` 加一行：资产、工具与版本、日期、提示词、人工修改程度、授权依据。上架填 Steam 问卷和应对版权疑问都靠它。

---

## 2. 逐项资产清单

列：**ID** · 资产 · 规格 · 生成方式 · 修整 · 存放位置。规格里的帧数取自剧情总纲“美术资源清单”。

### 2.1 角色（2D）

| ID | 资产 | 规格 | 生成 | 修整 | 位置 |
|---|---|---|---|---|---|
| C01 | 主角 Adam 小人 | 画布 80×80，人物 77 px 高（比 Loew 略高，头顶在镜框顶下面一点），朝右；藏青制服、白皙肤色、眼睛可见；待机 4、行走 8、互动（伸手）4、Read 4 帧（Read = 回忆动作，手里没有信纸） | **PixelLab**：先生成标准姿态（侧面、朝右），锁定这个角色，再用它的动画功能出 walk / idle 初稿 | Aseprite 逐帧修；行走 8 帧要检查脚底不滑步（速度 2 单位/秒 = 32 px/秒，8 帧循环约 0.5 秒一步）；失控行走复用 Walk 放慢 | `Art/Sprites/Characters/Adam.aseprite` |
| C02 | 博士 Dr. Loew 小人 | 画布 72×72，人物 70 px 高，朝右；白色实验袍、白发白胡子；待机 4、跟随行走 8、说话手势 4 帧 | PixelLab，用 C01 的定稿作风格参考图，保证比例、描边一致 | 同上；闪烁/透明/消失由 Shader 做，**不画帧** | `Art/Sprites/Characters/Loew.aseprite` |
| C03 | 博士对话立绘（可选） | **160×160** 胸像 × 4 表情（已做：neutral / smile / worried / grave，共用同一身体） | 通用图像模型出半身肖像参考 → Retro Diffusion 像素化 或 `pixelize.py --size 64x64` | Aseprite；4 张共用同一底图，只改眉眼嘴和光影 | `Art/Sprites/Characters/Portraits/Portrait_Loew_*.png` |

**C01 提示词（PixelLab）**

```
32x32 pixel art character, side view facing right, full body, young man, starship captain,
simple grey-blue uniform, short dark hair, face almost featureless (no detailed eyes),
readable silhouette, 1px dark outline, limited palette
```

剧情要求“五官模糊、偏剪影”，所以提示词里故意不要细节五官。

> 2026-11-28 定稿与上面的初版提示词不同：Adam 为 80×80 画布（人物 77 px，底图 `raw/C01_Adam_big/…s5102-4`），Loew 为 72×72 画布（人物 70 px，底图 `raw/C02_Loew_big/…s5202-0`）。Adam 藏青制服、白色胸章、白皙肤色、**眼睛可见**；Loew 白色实验袍、白发白胡子。旧的 36×36 / 32×32 版已被替换。实际用到的提示词和修整记录见 `Docs/ArtProvenance.csv` 和 `Docs/Art/REPORT.md`。

**C02 提示词（PixelLab）**

```
32x32 pixel art character, side view facing right, full body, old priest-like scientist,
long dark purple robe, slightly hunched, white beard, gentle posture, hands clasped,
1px dark outline, limited palette, same proportions as reference
```

### 2.2 镜子特写（剧情的核心视觉，最值得花时间）

UI 层面板，**240×320 半身像**（头到腰，双手可见），镜框叠加层 **272×360**，内容放在 (16,24)；整数倍放大显示（2026-11-28 定稿，旧的 96×128 头像版已废弃）。主角小人全程不变，老、疯、触手只在这里出现。

| ID | 状态 | 帧 | 生成 | 修整 |
|---|---|---|---|---|
| M00 | 年轻 | 底图 + 2 帧眨眼 | 通用图像模型出“同一个人”的系列肖像参考 | `pixelize.py --size 240x320` → Aseprite |
| M01 | 中年（白发） | 底图 + 2 帧眨眼 | 同上，用 M00 作参考图保持脸型 | 同上 |
| M02 | 老人 | 底图 + 2 帧眨眼 | 同上 | 同上 |
| M03 | 衰朽 | 底图 + 2 帧眨眼 | 同上 | 同上 |
| M04 | 金属骨架（闪现 1 帧，约 80 ms） | 1 帧 | 用 M03 做图生图：“同一张脸，半边皮肤剥落露出机器骨架” | 手修，确保和 M03 逐像素对位（闪现时不能跳位） |
| M05 | 触手 | 底图 + 6 帧蠕动循环 | AI 出底图参考；**6 帧蠕动手画**（AI 做不出连贯循环） | Aseprite 洋葱皮逐帧画 |
| M05b | 额头 EMET 字样叠加层 | 240×320 透明图，单独一层 | 不用 AI：用等宽像素字体写 `EMET`，Aseprite 里沿额头弧度调整 | 呼吸式明暗由代码控制透明度 |

做法要点：

- **一致性比好看重要**。六张必须是同一张脸在变老，所以先让通用图像模型一次出一张“四格同一人从年轻到衰朽”的参考，再分别像素化；或固定一张 M00，后面每一张都用它做图生图参考。
- 肖像先在通用模型里出 768×1024 左右的**非像素**写实/插画参考，再像素化，比直接要求“像素画”更容易控制脸型。像素化可以用 Retro Diffusion 网站的图生图（上传参考 + EMET 24 调色板），或本仓库的 `pixelize.py`，两种都试，挑好修的那张。
- 镜框（落地镜的木框）画在面板上，所有状态共用一份。

**M00 参考提示词（通用图像模型）**

```
bust portrait of a young man looking straight into a mirror, neutral expression,
dim study lit by a warm lamp from the left and cold blue starlight from the right,
painterly, simple shapes, strong value contrast, plain dark background, 3:4 portrait
```

后续状态把 `young man` 换成 `the same man in his fifties with grey hair` / `the same man, very old, deep wrinkles` / `the same man, decaying, sunken eyes, skin like dry paper`；M04 加 `half of the face torn away revealing a metal robotic skull underneath`；M05 加 `dark tentacles growing from the face and neck, unsettling but not gory`。

### 2.3 场景（2D 书房）

背景要“按最远视角画全，开局只露中间”。1x 档可见 1920×1080 美术像素，Confiner 边界还要再大一点，所以**整面墙大约 2048×1152 像素**，只有中间 320×180 是手绘整图，其余全是拼块。

分层（Sorting Layer，由远到近）：星空 → 玻璃墙 → 房间墙面 → 物件 → 角色 → 前景。

| ID | 资产 | 规格 | 生成 | 修整 | 位置 |
|---|---|---|---|---|---|
| S01 | 书房主体 | 320×180 整图，分 3 层导出：墙面/地板、家具物件、前景 | **Retro Diffusion**（背景模式，上传 EMET 24）出 4–8 张，挑一张 | Aseprite：把书架、镜子、玻璃位置对齐到 16 px 网格，边缘要能和 S02–S04 拼块无缝接上。**已定稿**：左上角放在 16 px 网格上；窗栏 5 px 宽，竖栏每 48 px、横栏每 96 px（S01 坐标 x≡32 mod 48，y≡48 mod 96），全部落在拼块边上，无需偏移 | `Art/Sprites/Props/S01_Study.png` |
| S02 | 书架模块 ×3–4 种 + “破旧”版一套 | 每块 48×64（3×4 格），左右上下可无缝拼 | Retro Diffusion 的**无缝/tiling** 选项，或 PixelLab tileset；提示词见下 | Aseprite 用 Tile 模式检查四边接缝；破旧版在正常版上手改（书倒下、蛛网、空格） | `Art/Tiles/Bookshelf/` |
| S03 | 玻璃墙 / 窗框模块 | 16×16 格：玻璃面 8 种、竖栏 2、横栏 2、交叉 1；栏在拼块左/上边（与 S01 的 48/96 px 窗栏周期对齐） | Retro Diffusion tiling | 同上 | `Art/Tiles/Window/` |
| S04 | 地板 / 墙面拼块 | 16×16 地砖 2–3 种变体、墙面 16×16 2 种 | Retro Diffusion tiling，或直接手画（16×16 手画很快） | 同上 | `Art/Tiles/Floor/` `Art/Tiles/Wall/` |
| S05 | 落地镜（场景物件） | 约 32×64；镜面只是一块模糊色块，不反射主角 | 从 S01 里抠出来单独一层即可 | Aseprite | `Art/Sprites/Props/Mirror.aseprite` |
| S06 | 书本（可交互，书架上高亮） | 8×16 左右 3–4 种 | 手画 | — | `Art/Sprites/Props/Books.aseprite` |
| S07 | 大星 / 星云点缀 | 8×8、16×16 共 5–8 个 | 手画或 Retro Diffusion 出 sprite sheet | 量化 | `Art/Sprites/Starfield/` |

**S01 提示词（Retro Diffusion）**

```
pixel art background, 320x180, side view interior of a small wooden study inside a starship,
tall bookshelves on the left, a standing mirror in the middle, a huge glass wall on the right
showing deep space and stars, warm desk lamp, wooden floor, quiet and lonely atmosphere,
limited palette
```

**S02 提示词**

```
seamless tileable pixel art tile, wooden bookshelf section full of old books, side view,
48x64, warm lamp lighting from the left, limited palette
```

破旧版加 `abandoned, dusty, some books fallen, empty gaps, cobwebs`。

### 2.4 特效与序列帧（大部分由 Claude 写代码）

| ID | 资产 | 做法 | 谁做 |
|---|---|---|---|
| V01 | 星空 2–3 层视差 | 程序生成：按种子撒点、对齐像素、按“观测值”调速度；大星用 S07 精灵 | **Claude**：C# 生成器 + 粒子/精灵层 |
| V02 | 博士闪烁 / 透明 / 像素块溶解 | 精灵 Shader：透明度 + 噪声闪烁 + 水平错位；溶解按像素块裁切 | **Claude**：URP HLSL 精灵 shader |
| V03 | 按 A 的失真（色差 + 横向波纹） | 全屏效果，在 RenderTexture 放大**之前**做，保证是像素粒度 | **Claude**：URP Renderer Feature |
| V04 | 镜子 glitch（行错位 + RGB 分离） | UI Shader | **Claude** |
| V05 | 拉远过渡的色差 + 暗角 | 同 V03 的全屏通道 | **Claude** |
| V06 | 画框裂缝（第 5 次拉远） | 裂缝形状：Claude 用脚本按随机种子生成分叉裂缝遮罩 PNG（像素级、1–2 px 宽），你在 Aseprite 里挑一张修；裂缝内透出星空用 shader 做遮罩 | **Claude 生成初稿** + 你手修 |
| V07 | 玻璃碎裂 6 帧序列 | 同样由脚本生成：从撞击点向外的放射+环形裂纹，6 帧逐步扩展（第 6 帧碎开），每帧对齐像素；之后 Aseprite 修。碎片粒子用 3–4 个 4×4 / 6×6 碎片精灵 | **Claude 生成初稿** + 你手修 |
| V08 | 屏幕碎裂 Shader | 用 V07 最后一帧做遮罩，把画面按碎片位移 | **Claude** |
| V09 | EMET → MET 文字淡去 | TextMeshPro 单字透明度，不是美术资产 | **Claude**（代码已有接口） |

裂纹和碎裂用程序生成而不是 AI，是因为它们要逐帧推进（“每走一个像素推进一帧”），帧间必须严格连续，AI 图生不出这种连续性。

### 2.5 UI 与文字

| ID | 资产 | 规格 | 生成 | 位置 |
|---|---|---|---|---|
| U01 | 标题 Logo：`[E]` 键帽 + `MET` | 键帽约 24×24，MET 用等宽像素字；两个独立精灵 | 键帽手画（可让 PixelLab 出一张参考：`pixel art keyboard keycap with letter E, front view`）；MET 用字体渲染后修 | `Art/Sprites/UI/Logo_KeyE.aseprite` `Logo_MET.aseprite` |
| U02 | BEGIN 按钮 | 文字按钮 + 选中态 | 不需要 AI：字体 + 1 px 边框 | `Art/Sprites/UI/` |
| U03 | 左上角信件图标 | 16×16，3 帧闪烁 + 数量角标 | 手画（太小，AI 反而难修） | `Art/Sprites/UI/LetterIcon.aseprite` |
| U04 | `[E]` 交互提示 | 12×12 左右，Terminal Green | 手画；要能单独淡出（独立精灵） | `Art/Sprites/UI/PromptE.aseprite` |
| U05 | 对话气泡 ×2 样式（主角 / 博士） | 9-slice，角 4×4 | 手画 | `Art/Sprites/UI/Bubble_*.aseprite` |
| U06 | 信件面板：系统日志（1–3） | 黑底、绿或白字、扫描线 | 不需要 AI：纯色 + Claude 写的扫描线 shader | `Prefabs/Letters/` |
| U07 | 信件面板：档案报告（4–6） | 纸张底纹 + 编号框 + 印章 | **Retro Diffusion** 出无缝纸张纹理（`seamless pixel art old paper texture, subtle fibers, limited palette`）；印章 32×32 手画 Seal Red | `Art/Sprites/UI/Letters/` |
| U08 | 信件面板：手写稿（7–9） | 更旧的纸 + 墨渍、划痕 | Retro Diffusion 纹理 + 手画墨渍；删除线由 TMP 富文本做 | 同上 |
| U09 | 信件面板：乱码（10） | 撕裂、混合两种纸 | 用 U07/U08 拼贴 + V04 的 glitch shader | 同上 |
| U10 | 时长与内容提示屏 | 纯文字 | 不需要美术 | — |

### 2.6 字体（不要用 AI）

字体是“必须允许商用的授权”，AI 生成字体的授权和质量都不可靠，直接用开源字体：

- **等宽像素字**（守则、系统日志、抬头、`mov`）：从 Google Fonts 上 OFL 授权的像素字体里选，例如 *VT323*、*Silkscreen*、*Press Start 2P*（都是 OFL，可商用、可随游戏分发）。在 Unity 里做 TMP 字体资源时 Atlas Render Mode 选 **RASTER**（不是 SDF），字号用字体的原生像素尺寸或它的整数倍。
- **手写感字体**（博士手稿 7–9 封）：像素手写字体很少。两条路：(a) 找 OFL 的小字号手写字体，用 Point 采样渲染；(b) 你在 Aseprite 里画一张字模表（英文大小写 + 标点，约 8×12 一格），Claude 写脚本转成 TMP 可用的位图字体。推荐 (b)，手写稿本来就该“像一个人写的”。
- 字体文件放 `Art/Fonts/`，同目录放一份它的 `LICENSE.txt`（OFL 要求随附授权文本）。

### 2.7 3D 麦田段

3D 相机渲染到 480×270 再 Point 放大，所以模型越简单越好看：低多边形 + 顶点色（直接用 EMET 24 的颜色）或 16×16 小贴图。

| ID | 资产 | 做法 | 谁做 |
|---|---|---|---|
| F01 | 麦秆网格 | 一个十字面片或三角片，十几个顶点，顶点色从 Wheat Dark 渐变到 Wheat；由 `RenderMeshInstanced` 批量画 | **Claude**：Blender Python 生成并导出 FBX |
| F02 | 风吹摇摆 | 顶点 Shader，按顶点高度做正弦摇摆 | **Claude**：URP HLSL |
| F03 | 地块 40 m（麦田、麦田夹废墟、废墟街道） | 平面网格 + 预留的麦秆撒点数据；一条笔直通道保持空出 | **Claude**：Blender Python 或 Unity 里程序生成 |
| F04 | 废墟模块 6–10 个：断墙、半倒的楼、空窗框、破路面、瓦砾堆、电线杆、倒下的路牌、断裂的桥墩 | ① 通用图像模型出每个模块的单体概念图（白底、正侧 3/4 视角）→ ② **Tripo** 图生 3D（选低面数、game-ready 输出；它的低多边形模式上限约 2 万面，对这里绰绰有余）→ ③ Blender：再减面到 300–1500 面、删贴图改顶点色、统一尺度、原点放底部、导出 FBX | 你：①②；**Claude**：③ 的 Blender 批处理脚本（Decimate、顶点色烘焙到 EMET 24、批量导出） |
| F04′ | 废墟模块备选 | 如果 Tripo 结果太“圆润”：Claude 直接用 Blender Python 程序化建模（断墙=挤出的长方体加布尔缺口，楼=堆叠的方块加随机缺失），或者用 Kenney / Quaternius 的 CC0 城市包改色、打碎 | **Claude** |
| F05 | 悬浮碎块 | 用 F04 的模块在 Blender 里 Cell Fracture 打碎，导出 10–20 块 | **Claude**：Blender Python |
| F06 | 天空盒 + 雾 | 渐变天空 Shader（不需要贴图），URP 雾藏地块边界 | **Claude** |
| F07 | 几何体溶解 / 贴图→纯色 / 去饱和 | 溶解 Shader（噪声裁切 + 边缘发光）、全局参数 `_TextureFade`、后处理 Color Adjustments | **Claude** |
| F08 | 风线粒子、速度感 | 拉伸的粒子 + 径向模糊 | **Claude** |

**F04 概念图提示词（通用图像模型）**

```
single isolated game asset on plain white background, low poly 3D model concept,
ruined concrete wall segment with an empty window frame, broken edges, flat colors,
no characters, 3/4 view, simple chunky shapes, suitable for image-to-3D
```

每个模块换主体：`half-collapsed small apartment building` / `cracked asphalt road segment` / `pile of rubble and bricks` / `leaning wooden utility pole with snapped wires` 等。图生 3D 的输入图越“干净、单一物体、白底”，出模越好。

### 2.7.1 3D Field 风格（定稿：B「像素黄昏」，2026-11-28）

![Field3D 风格 B](Art/Field_StyleB.png)

五个方向的对比图：`Docs/Art/Field_StyleContact.png`（A PSX 复古 / **B 像素黄昏** / C 阴天卡通 / D 梦幻黄昏 / E 混合）。测试场景和脚本在本地 `ArtSource/work/3D_Style/`（`build_scene.py`、`style.py`、`post.py`，不进仓库）。下面的数值就是 B 图的出图参数，URP 版本照着它对齐。

**B 的精确参数**（Blender 里的颜色是线性值，括号里是换成 sRGB 的十六进制，Unity 的 Color 拾色器填这个）

| 项 | 值 |
|---|---|
| 渲染分辨率 | **480×270**，每帧先渲到这个尺寸，再 **×4 最近邻（Point）放大到 1920×1080** |
| 相机 | 水平 FOV 70°，眼高 1.7 m，近平面 0.1 m，远平面 2000 m |
| 着色 | 平直着色（每个面一个法线），不平滑；材质只有底色，粗糙度 0.9–1、无金属、无贴图 |
| 太阳 | 仰角 **7°**；方位 **25°**（从“沿公路向前”的方向往右转 25°，也就是太阳在前方偏右，逆光）；颜色线性 (1.0, 0.62, 0.32)（`#ffce99`）；强度 4.5（Blender W/m²，Unity 里先试 Intensity 1.6–2 再对图）；角直径 1.5°（软阴影很窄） |
| 天空 | 按视线方向的仰角做两色渐变：sin(仰角) = 0 处为地平线色 线性 (1.0, 0.62, 0.34)（`#ffce9e`），sin(仰角) = 0.45（约 27°）处为天顶色 线性 (0.20, 0.26, 0.48)（`#7c8bb8`），中间线性插值（线性色空间），27° 以上保持天顶色、地平线以下保持地平线色；环境光强度 0.7（天空同时作为环境光来源） |
| 雾 | 颜色 线性 (0.98, 0.66, 0.40)（`#fdd4aa`）；起点 **30 m**，深度 **800 m**，二次衰减：`m = saturate((d − 30) / 800)²`，**雾量 = 0.6 × m**（最多 60%），**只雾几何体，天空不加雾** |
| 调色板 | **EMET 24**（`Tools/ArtPipeline/palettes/emet24.hex`），sRGB 0–255 空间里做最近色，距离按通道加权：权重 = √(0.30, 0.59, 0.11)，即 `d² = Σ ((c − p) · w)²` |
| 抖动 | **4×4 Bayer**，矩阵 `[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]`，取 `v/16 − 0.5`（−0.5…+0.44），乘幅度 **22**（0–255 单位）后加到颜色上，再做最近色；抖动按 480×270 的像素格对齐（不是 1920 的屏幕像素） |
| 抗锯齿 | 渲染端 16 次 TAA、像素滤镜 1 px；URP 里在 480×270 上不开 MSAA 也可以，调色板 + 抖动会把边缘吃掉 |
| 动态模糊 | B 没有开。将来要开的话必须放在调色板之前（见下） |

**URP 实现方案**（Field3D 场景用 Renderer3D）

1. **低分辨率**：相机输出到一张 **480×270 的 RenderTexture**（`filterMode = Point`，无 mipmap，深度 24 位），再用一个全屏 Blit/RawImage 按 Point 放大到屏幕。不要用 URP Asset 的 Render Scale，它的放大是双线性的。
2. **平直着色**：模型导出时已经是面法线（FBX 里每个面独立法线）。Unity 里 Model 导入设置 Normals = Import；shader 用 Lit（Simple）或自写的 Lambert + 顶点色，阴影 1 级 cascade 即可（远景有雾）。
3. **雾**：不要用 Unity 自带的 Fog（它会把天空盒一起雾掉，也没有“起点 + 二次”这一档）。写一个 **自定义深度雾** 的全屏 pass：读 `_CameraDepthTexture` 还原线性距离，按上表公式算雾量；深度 = 远平面（天空）的像素跳过，所以天空保留渐变。天空本身用一个渐变 shader 的天空盒（按 `normalize(viewDir).y` 取上表两色）。
4. **调色板 + 抖动**：一个 **Full Screen Pass Renderer Feature**，注入点放在所有后处理之后（After Rendering Post Processing），在 480×270 的目标上运行：颜色先转 sRGB，加 Bayer 偏移，再查 **EMET 24 最近色 LUT**。LUT 做法：离线把 32×32×32（或 64³）的 sRGB 立方体按上面的加权距离映射到 EMET 24，存成 3D 纹理或 1024×32 的 2D 条带，Point 采样；不要在 shader 里循环 24 色逐个比（也行，但 LUT 便宜且结果一致）。
5. **顺序**：几何 → 深度雾 → （可选）动态模糊 / 其它后处理 → **调色板 + Bayer 永远最后** → Point ×4 放大。动态模糊如果放在调色板之后，会把抖动点抹成新的颜色，画面就不再“只有 24 色”了。
6. **麦田**：数量巨大，必须实例化。每种麦丛一个 Mesh、一个材质（`Field_Wheat`，打开 Enable GPU Instancing），用 `Graphics.RenderMeshInstanced`，数量上万时用 `Graphics.RenderMeshIndirect` + Compute Shader 做视锥剔除和距离分级：0–25 m 画 LOD0，25–80 m 画 LOD1，80 m 以外不画（雾和地面的 Wheat Dark 色已经能代替麦田）。麦丛不要做成独立 GameObject，也不要给它们碰撞体。
7. **风**：麦丛的 UV0 已经写好：`u` = 每根麦秆的随机数（做相位），`v` = 高度 0…1（做摆动权重，根部不动）。顶点 shader 里 `offset = sin(_Time.y * speed + worldPos.x * k + u * 6.28) * amp * v²`。麦丛 shader 要 **Cull Off**（LOD1 的麦秆和麦穗是单面片）。

> **警告：永远不要对麦田开 Freestyle（Blender 描边）。** Freestyle 会对场景里所有几何（实例化的麦子约 1700 万三角面）建视图图，风格测试时直接把 Blender 内存吃光。需要描边时只用反向外壳（Solidify + 翻转法线 + 背面剔除）给废墟、电线杆这类大件加，麦子、地面、公路一律不描边；URP 里同理。

**模块化资产**（`Assets/Art/Models/Field/`，由 `Tools/ArtPipeline/blender/field_assets.py` 生成；Blender 源文件 `ArtSource/blender/Field_Assets.blend` 在本地，不进仓库）

全部是 Blender Python 程序化建模，单位米，导出设置 Apply Scalings = FBX All、Forward −Z、Up Y、Apply Transform（导进 Unity 后旋转 0、缩放 1、Y 轴朝上）、无动画、已三角化。轴向换算：Unity (x, y, z) = Blender (−x, z, −y)；每个模型的“正面”朝 Unity +Z。原点在底面中心（例外见备注）。每个顶点带 sRGB 顶点色（= 材质底色，麦子是渐变），UV 是 1 单位 = 1 m 的盒式投影（地块和公路是 0–1 平铺）。材质只有一个底色，取自 EMET 24：

| 材质 | EMET 24 | 用在 |
|---|---|---|
| Field_Wheat | Wheat `#d8c27a`（顶点色：根部 Wheat Dark `#8f7a3a` → 秆 Wheat → 麦穗 Lamp Gold `#e3b46a`） | 麦丛 |
| Field_Ground | Wheat Dark `#8f7a3a` | 地块 |
| Field_RoadDirt / RoadRut / RoadVerge | Dust `#9a9a96` / Skin Shadow `#8a5a4a` / Wheat Dark `#8f7a3a` | 公路路面 / 车辙 / 路肩 |
| Field_Concrete / ConcreteDark | Dust `#9a9a96` / Concrete `#5b5d63` | 楼、桥、碎块 |
| Field_PoleWood / Wire | Wood `#4d2f24` / Dark Wood `#2a1b17` | 电线杆 / 电线 |
| Field_Rust / CarWindow / Tyre | Warm Wood `#7a4a32` / Space Blue `#262b4a` / Dark Wood `#2a1b17` | 锈车 |
| Field_Rebar | Amber `#b07848` | 碎块上的钢筋 |

| 资产（FBX） | 三角面 | 尺寸 宽×高×深 (m) | 备注 |
|---|---|---|---|
| Wheat_Clump_A | LOD0 108 / LOD1 20 | 0.46×1.10×0.40 | 9 根麦秆；LOD1 是同一批麦秆隔一根取一根，切换不跳 |
| Wheat_Clump_B | LOD0 132 / LOD1 24 | 0.46×1.19×0.50 | 11 根 |
| Wheat_Clump_C | LOD0 156 / LOD1 28 | 0.52×1.18×0.54 | 13 根 |
| Road_Segment | 80 | 6.0×0.07×10.0 | 沿 Z 每 10 m 无缝平铺；路面 4.4 m + 两侧 0.8 m 路肩，路肩外缘高度 0，正好落在地块上；车辙与路面同一张网格（不叠面，不会 Z-fighting） |
| Pole_Utility | 68 | 2.4×9.0×0.32 | 三个挂线点在本地 (−1, 8.5, 0)、(0, 8.5, 0)、(1, 8.5, 0)；杆距 32 m |
| Pole_WireSpan | 144 | 2.0×1.1×32.0 | 三根电线，垂度 1.1 m；原点 = 起点那根杆的底部，沿 +Z 走 32 m，放在杆上后 `LookAt` 下一根杆；跨度不等于 32 m 时沿 Z 缩放 |
| Car_Rusted | 160 | 1.94×1.52×4.3 | 车头朝 +Z |
| Ruin_Tower_A | 510 | 17×102×14 | 细高，顶部露出楼板和柱子，一角被咬掉 |
| Ruin_Tower_B | 742 | 30×61×24 | 宽矮，两处缺口 |
| Ruin_Tower_C | 978 | 15×114×13 | 最高，顶部大面积缺失 |
| Overpass_Broken | 240 | 78×12.7×14.1 | 横跨 X 方向，原点 = 桥下公路中心的地面；中间一段塌落，碎块有一部分埋在地下 |
| Debris_Chunk_A | 60 | 3.1×0.5×3.9 | 带钢筋的楼板 |
| Debris_Chunk_B / C | 80 / 80 | 1.9×2.2×2.5 / 3.8×1.3×2.0 | 不规则碎石（C 压扁） |
| Debris_Chunk_D | 16 | 2.4×1.8×0.36 | 斜断的墙片 |
| Ground_Tile | 200 | 40×0.12×40 | 10×10 格，边缘高度 0 便于拼接，内部只往下起伏（最多 −0.12 m），不会顶穿公路 |

备注：碎块（Debris_Chunk_*）的原点在**包围盒中心**而不是底面，因为它们主要是漂浮、自转的（“重力是可选的”），绕中心转才不晃；放在地上时往上抬半个高度。楼和桥本身都是直立的，倾斜在摆放时给（测试场景里楼体有 ±0.08 rad 的随机倾斜）。

重新生成：`blender -b --factory-startup --python Tools/ArtPipeline/blender/field_assets.py`（会覆盖 `Assets/Art/Models/Field/*.fbx`，`.meta` 不变，引用不断）。

**结局卡 E01-v2**（`Assets/Art/Sprites/Ending/Ending_RobotField.png`，320×180，16 PPU，2026-11-28 替换 E01）：Field3D 白屏之后淡入的 2D 静帧。**概念**：这片麦田是机器人的墓园——每一个机器人都曾是“船长”，一个个发疯，下一个继承同样的记忆、被时间以同样的方式磨损，最后都埋在这里。Adam 是唯一显眼的一个，姿势取米开朗基罗《创造亚当》：半躺、一肘撑地、一膝抬起，另一只手臂无力地伸向远处冷色的高科技城市，手指几乎碰到却够不到。构图借勃鲁盖尔《伊卡洛斯坠落的风景》：Adam 不在正中，放在左下前景；旁边的小木屋毫不知情、安然如常；城市远在地平线上，低角度的暖金色光，整个画面静止而冷漠。周围无数机器人残骸几乎整个埋在土和麦子里，只露出一只手、一个头顶、一块肩甲、一根天线、一点徽章反光、一个膝关节，向远处递减，存在但不抢 Adam。

制作：PixelLab `create_image_pro` 320×180，风格图 S01_Study（只取描边/细节/明暗），参考图 Adam 待机第 1 帧 + 旧版 E01（seed 7104，只取调色和气氛）；8 张候选 seed 7201–7208（左下/右下 × 残骸稀/密 × 纯文字/加一张手摆的构图草图做第三张参考），原图和草图在 `ArtSource/raw/E01_Ending_v2/`，编号对照 `ArtSource/work/Ending/contact_v2.png`。选 seed 7205（加草图、左下、稀疏）：唯一一张手臂是真正“无力下垂”的伸手而不是指向，残骸以露出的手、头顶、天线为主，层层退远。原样使用（1:1 像素，52 色，不吸附调色板）。旧版 E01（seed 7104，躺倒的 Adam）原图保留在 `ArtSource/raw/E01_Ending/`。场景里是全屏 RawImage，整数倍放大（1920×1080 时 ×6）、黑边留白（`StyleBEndCard`）。

### 2.8 Steam 商店素材（营销，也算 AI 披露范围）

- 截图：直接用游戏画面，只展示 2D 书房（技术总纲：不要透露触手镜子、碎裂和 3D 段）。
- 胶囊图（各尺寸以 Steamworks 后台当前要求为准）：建议用现成像素资产拼——书房 + 小小的主角 + 大玻璃外的星空 + `[E]MET` Logo，用整数倍放大。这样不需要额外的 AI 图。
- 如果要画一张高清 Key Art 再用 AI 放大：放大器只用于这种**非像素**的营销图；像素资产永远只做最近邻整数倍放大，**不要**用 AI 放大器（会糊掉像素边）。

---

## 3. 拉远时 2048×1152 的整面墙怎么拼

1. S01（320×180）放在正中，坐标原点在它的中心。
2. 左侧和上方：书架 Tilemap，用 S02 的 3–4 种模块随机交替（Tilemap Extras 的 Random Tile / Rule Tile），每次拉远露出更多书架。
3. 右侧和上方：窗框 Tilemap（S03），玻璃面后面是星空层 V01。
4. 地面：地砖 Tilemap（S04）。
5. 全部按档位提前铺满，靠 Cinemachine Confiner 2D 控制可见范围（技术总纲“场景搭建”）。

只要拼块是 16 px 的倍数、四边无缝，整面墙就不需要再单独画任何大图。**这是控制美术工作量的关键**，所以拼块的接缝质量要在垂直切片阶段就验收。

---

## 4. Claude 能直接用代码做的部分

下面这些不需要任何 AI 绘图工具，我可以直接写成代码提交到仓库，你在 Unity / Blender 里运行、调参：

1. **`Tools/ArtPipeline/pixelize.py`**（本 PR 已附带）：AI 图 → 网格对齐 + EMET 24 量化。
2. **裂缝 / 玻璃碎裂生成器**（V06、V07）：Python 脚本按种子输出像素级 PNG 序列。
3. **星空**（V01）：Unity C# 程序生成，2–3 层视差，速度绑“观测值”。
4. **所有 Shader 与后处理**（V02–V05、V08、F02、F06、F07）：写成 URP 的 HLSL `.shader` 和 Renderer Feature。说明：Shader Graph 的 `.shadergraph` 是很长的 JSON，手写容易坏，所以由我写 HLSL，效果相同，参数照样能在材质面板里调。
5. **Blender Python 脚本**（F01、F03、F04′、F05，以及 F04 的批处理）：生成麦秆、地块、程序化废墟、打碎碎块，批量减面、改顶点色、导出 FBX 到 `Assets/Art/Models/`。在 Blender 5.3 里打开 Scripting 工作区运行，或命令行 `blender -b -P script.py`。
6. **位图字体转换**（2.6 (b)）：把你画的字模表转成 TMP 位图字体。
7. **Aseprite 批量导出脚本**（Lua），以及一个 Unity 编辑器检查：扫描 `Assets/Art/`，报出颜色不在 EMET 24 里、尺寸不是 16 倍数、有半透明像素的贴图。

### 4.1 已经提交的代码资产

| 文件 | 内容 | 用法 |
|---|---|---|
| `Tools/ArtPipeline/generators/glass_shatter.py` | V07 玻璃碎裂 6 帧 + 4 个碎片精灵 | 在项目根目录运行一次即生成到 `Assets/Art/VFX/GlassShatter/`，再拖进 `GlassWall` 的 `crackFrames`。换形状：改 `--seed`、`--impact`、`--size` 重跑 |
| `Tools/ArtPipeline/generators/frame_crack.py` | V06 画框裂缝：3 个生长阶段的遮罩 + 亮边（1920×1080） | 运行一次即生成到 `Assets/Art/VFX/FrameCrack/`。遮罩做成 Sprite Mask，星空层设为 Visible Inside Mask，亮边精灵叠在最上层，不需要额外 shader |
| `Assets/Scripts/Effects/StarfieldLayer.cs` | V01 程序星空，一层一个组件 | 建 2–3 个物体各挂一个，`parallax` 设 0.3 / 0.6 / 1，`seed` 各不相同，放在“星空”Sorting Layer |
| `Assets/Art/Shaders/DoctorSprite.shader` | V02 博士闪烁、透明、水平错位、像素块溶解 | 博士的 SpriteRenderer 用这个 shader 的材质；`DoctorFollower` 已经在写 `_Opacity` 和 `_Flicker`；阶段五把 `_Dissolve` 推到 1 |
| `Assets/Art/Shaders/PixelFX.shader` + `Assets/Scripts/Effects/PixelFXController.cs` | V03 按 A 失真、V05 拉远色差与暗角、去饱和 | Renderer2D 加 Full Screen Pass Renderer Feature（材质用 PixelFX，注入点 Before Rendering Post Processing）；场景里挂 `PixelFXController` 并拖入主角和 `PixelZoomController` |

> 这些 shader 和脚本是在没有 Unity 编辑器的环境里写的，第一次打开项目时请看一眼 Console 有没有编译错误。还没做的代码资产：V04 镜子 glitch（UI shader）、V08 屏幕碎裂、3D 段的 F01–F08。

---

## 5. 授权与 Steam 披露

### 5.1 各工具（付费前请再核实）

| 工具 | 输出能否商用 | 要注意的 |
|---|---|---|
| PixelLab | 可以，输出可商用 | 条款禁止未经书面许可用输出去训练别的模型 |
| Retro Diffusion | 可以，输出归用户（开发者说明；授权文本在插件文件里，**需核实**） | 插件本身的代码和模型不能商用转卖；官方说训练数据来自自有和取得同意的像素画师素材。Windows 插件需要 NVIDIA 显卡；没有的话用网站版 |
| ChatGPT 图像 / Midjourney / Gemini | 一般付费账户可商用 | Midjourney 需付费订阅才有商用权（年收入超过一定额度的公司需更高档，**需核实**）；以你所用账户的当期条款为准 |
| Tripo / Meshy | 付费档通常可商用 | 免费档常有限制（如只能非商用或要署名），**需核实**你所在档位 |
| Hunyuan3D（腾讯开源权重） | **不推荐** | 其社区许可证历来把欧盟、英国、韩国排除在授权地域之外（**需核实当前版本**）；Steam 面向全球发售，避免踩坑 |
| OFL 字体 | 可以 | 随游戏附上授权文本，不能单独卖字体 |
| Kenney / Quaternius 素材 | CC0，可以 | 记录来源即可 |

另外：在美国，纯 AI 生成、没有人类创作成分的图像通常不受版权保护。我们的流程里每个资产都经过人工量化、修边和手做动画，这些修改也要在 `ArtProvenance.csv` 里写清楚，作为“人类创作”的记录。

### 5.2 Steam 内容问卷

Valve 在 2026 年 1 月改写了披露表：重点是**随游戏发布、被玩家看到的 AI 生成内容**，以及**商店页/营销素材**；用 AI 做开发效率工具（比如写代码）不是这一节关注的。本作属于“预先生成的内容”（不是运行时实时生成），按实填写即可。

问卷草稿（英文，可以直接改用）：

> Some 2D pixel art (character base poses, background and tile drafts, mirror portraits, paper textures) and some 3D ruin models were initially generated with AI tools, then reduced to a fixed 24-color palette and hand-edited pixel by pixel; all animation frames were drawn by hand. No AI-generated content is created while the game is running. Fonts, music and sound are not AI-generated.

（音乐和音效如果之后也用了 AI，要改最后一句。）

---

## 6. 制作顺序（对齐技术总纲里程碑 4–5）

**第一批 · 垂直切片（开局前 10 分钟要用的）**
1. 定调色板：先用 Retro Diffusion 出 S01 书房主体，确认 EMET 24 在画面上成立，必要时调色。
2. C01 Adam、C02 Dr. Loew 小人 + 全部动画。
3. S02–S04 拼块（至少拉远到第 2 档要用的量）。
4. M00 年轻镜像。
5. U01–U06：Logo、信件图标、[E] 提示、气泡、系统日志面板；等宽字体。
6. Claude：星空、博士闪烁 shader、按 A 失真、拉远色差。

**第二批 · 内容完整**
7. M01–M05 镜子全部状态 + 触手 6 帧 + EMET 叠加。
8. U07–U09 信件另外三种样式；手写字体。
9. S02 破旧版、V06 裂缝、V07 玻璃碎裂。
10. 3D：F01–F08（先灰盒跑通，再替换 F04 废墟正式模型）。
11. C03 博士立绘（可选，看时间）。

**第三批 · 上架**
12. 商店截图、胶囊图、问卷。

---

## 7. 目录约定

```
Assets/Art/
  Sprites/Characters/   Adam.aseprite, Loew.aseprite, Loew_Portraits.aseprite
  Sprites/Props/        Study_Main.aseprite, Mirror.aseprite, Books.aseprite
  Sprites/UI/           Logo_*, LetterIcon, PromptE, Bubble_*, Letters/, Mirror/M00–M05
  Sprites/Starfield/    大星、星云点缀
  Tiles/                Bookshelf/, Window/, Floor/, Wall/（+ Tile Palette 资产）
  VFX/                  Crack/, GlassShatter/, Shards/
  Shaders/ Materials/   Claude 写的 shader 与材质
  Sprites/Ending/       Ending_RobotField.png（Field3D 结局卡，见 2.7.1 末尾）
  Models/Field/         Field3D：Wheat_Clump_*, Road_Segment, Pole_*, Car_Rusted, Ruin_Tower_*, Overpass_Broken, Debris_Chunk_*, Ground_Tile（见 2.7.1）
  Fonts/                字体 + LICENSE.txt
Tools/ArtPipeline/      pixelize.py, palettes/, blender/, generators/
Docs/ArtProvenance.csv  每个资产的来源记录
```

AI 原始出图（几十上百张候选）**不要进仓库**，放本地 `ArtSource/`（已在 `.gitignore` 里忽略），只提交修好的成品和 `.aseprite` 源文件。
