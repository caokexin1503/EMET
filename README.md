# [E]MET

Unity 6.3 LTS (6000.3.29f1) · URP · Windows / macOS (Steam)

设计依据：项目文件里的《[E]MET》技术总纲、《[E]MET》剧情总纲与对话框架。

## 打开项目

1. 安装 Git LFS 后克隆：`git lfs install && git clone https://github.com/caokexin1503/EMET.git`
2. Unity Hub → Add → 选择仓库目录，用 **6000.3.29f1** 打开（需要 Windows Build Support (IL2CPP) 模块才能出 Windows 包）。
3. 首次打开会自动解析包（包括从 GitHub 拉取 Ink 集成）。
4. 如果场景缺失，菜单 **EMET → Setup Project** 重新生成；**EMET → Rebuild Scenes** 强制重建三个场景（会先跑一遍 **EMET → Import Art**）。
5. 运行：打开 `Assets/Scenes/Boot.unity` 按 Play。开发版按 **F1** 打开调试面板（×1/×10/×60、跳转事件、加载 Field3D、清除通关标记）。

## 包

| 用途 | 包 |
|---|---|
| 渲染 | URP 17.3（`Renderer2D` = 2D 段，`Renderer3D` = 麦田段）、Shader Graph |
| 镜头 | Cinemachine 3.1（Position Composer + Confiner 2D） |
| 输入 | Input System 1.20（`Assets/Input/EMET_Controls.inputactions`：Ship2D A/D/E/Esc，Field3D W） |
| 文字 | TextMeshPro（ugui 2.0 内置） |
| 对话 | ink-unity-integration（`Assets/Ink/*.ink` → 编译为 `main.json`） |
| 2D | Sprite、Tilemap (+Extras)、2D Animation、Aseprite Importer |

像素拉远不用 Pixel Perfect Camera 组件，而是按总纲“实现”一节：世界渲染到当前档位大小的 RenderTexture（Point），再整数倍放大（`PixelZoomController`）。Steamworks.NET 留到上架阶段再接入。

## 目录

```
Assets/
  Scripts/      EMET.Runtime 程序集
    Core/         GameDirector（主时钟）、GamePhase、Observation（观测值）、CompletionFlag、SceneLoader
    Timeline/     TimelineConfig（ScriptableObject）、TimelineEvent
    Input/        InputGate（Full / NoA / AutoWalk / WOnly / Driven / None）
    Player/ Doctor/ Interaction/ Dialogue/ Letters/ Mirror/ CameraSystem/
    Field3D/      FieldDirector、FieldRunner（指数加速）、ChunkStreamer、FloatingOrigin
    DevTools/     DebugPanel（仅开发版）
    Editor/       EMETProjectSetup（一键生成）、PixelArtImporter（Art/ 下贴图自动 Point / 无压缩 / PPU 16）
  Tests/Editor/ 时间轴排序、Ink knot 完整性、缩放与加速公式
  Config/       TimelineConfig.asset —— 策划调节奏只改这张表
  Ink/          main.ink + awake / doctor / letters / objects / doubt / pools
  Art/ Audio/ Prefabs/ Scenes/ Settings/
```

## 开始界面与守则

`Boot` 场景由 `TitleScreen` 驱动：黑底 Logo（`[E]` 键帽精灵 + `MET` 两个独立对象；通关后键帽不在，开局按下 E 的瞬间它闪两下回来）→ `BEGIN`（点击或按 E，悬停变成 `> BEGIN <`）→ 提示屏（时长、无法暂停或存档、自杀主题内容提示，至少停 3 秒后按 E / 点击继续）→ 黑屏守则 `PrincipleSequence`（逐字打出、光标闪烁、停 2 秒）→ 黑屏切到 `Ship2D`，书房 3 秒缓缓亮起。
`Field3D` 开头复用同一个守则组件（`do not harm humans` 褪去），结尾 `EndSequence` 打出 `mov`、光标闪 3 次后写通关标记回到标题。

所有“终端”文字用自绘的 5×7 等宽像素字 **EMET Mono**（`PixelText` 组件，1 字像素 = 1 美术像素，原创字模无授权问题）。改字形：编辑 `Tools/PixelFont/glyphs.py`，运行 `python3 Tools/PixelFont/gen.py` 重新生成 `PixelFontData.cs` 和预览图。对话气泡和信件暂时仍用 TMP 默认字体。

2D 段功能清单、占位素材和待定事项见 [`Docs/2D_Status.md`](Docs/2D_Status.md)。

## 美术接入

**EMET → Import Art**（可重复执行）：
- `Art/Sprites/Characters/*_Sheet.png` 按帧高切成正方形帧（Adam 36×36、Loew 32×32），轴心在脚底；生成 `Art/Animations/` 下的剪辑和 `Adam.controller`（Idle/Walk/Interact/Read，`speed` 同时作为 Walk 播放倍率）、`Loew.controller`（Idle/Walk/Talk）。
- `Art/Tiles/**` 每张拼块生成一个 Tile（`Art/Tiles/_Tiles/`），并从 S01 截出窗边立柱、窗台、地板线细条（`Art/Tiles/Extension/`）。
- 博士材质 `Art/Materials/Doctor.mat`（`EMET/DoctorSprite`）。

`Ship2D` 的书房由 `RoomBuilder` 生成：S01 摆在 16 像素网格上，地板线在世界 y = 0；外面按美术的 mockup_1920x1080 规则铺墙板、窗格、书架模块（加权随机、相邻不重复、高处远处混入破旧版）、地板和船体带，正好铺满 1x 档。各档 Confiner 边界：6x 正好框住 S01，1x 正好是整张画布；主角向右最远到玻璃前。
镜子特写 `MirrorCloseup`：画面 240×320、外框 272×360（画面在 16,24），按 3 倍放大到 816×1080；0–3 眨眼循环，4 = M03 + 随机插一帧 M04 骨架和错位，5 = 触手 6 帧循环 + 额头 EMET 呼吸明暗。

**EMET → Capture Screenshots** 不进 Play 模式把标题、提示屏、守则、书房 6x/3x/1x、镜子特写渲染到 `Screenshots/`（不进仓库）。

## 测试

- EditMode：时间轴、Ink knot、缩放公式，加上像素字覆盖、精灵切片、场景接线。
- PlayMode：`BootFlowPlayTests` 从标题一路走到书房（BEGIN → 提示屏 → 守则 → Ship2D），再开关镜子、跳到第 5 分钟看博士出现。约 20 秒。

```
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults play.xml
```

## 时间轴

`TimelineConfig.asset` 的时间是从 BEGIN 起算的现实秒，按剧情总纲时间表预填（0:01 苏醒，0:05 博士与情报 1，之后每 10 分钟一封，1:35 情报 10，1:48 走进玻璃）。`Ship2D` 从 `wakeTime`（60 秒）开始走表。

## Git

- 图片、音频、模型、字体、视频走 Git LFS（见 `.gitattributes`）。
- Unity YAML 建议配置 SmartMerge：
  ```
  git config merge.unityyamlmerge.name "Unity SmartMerge"
  git config merge.unityyamlmerge.driver '"/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/Tools/UnityYAMLMerge" merge -p %O %B %A %A'
  ```
