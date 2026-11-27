# [E]MET

Unity 6.3 LTS (6000.3.29f1) · URP · Windows / macOS (Steam)

设计依据：项目文件里的《[E]MET》技术总纲、《[E]MET》剧情总纲与对话框架。

## 打开项目

1. 安装 Git LFS 后克隆：`git lfs install && git clone https://github.com/caokexin1503/EMET.git`
2. Unity Hub → Add → 选择仓库目录，用 **6000.3.29f1** 打开（需要 Windows Build Support (IL2CPP) 模块才能出 Windows 包）。
3. 首次打开会自动解析包（包括从 GitHub 拉取 Ink 集成）。
4. 如果场景缺失，菜单 **EMET → Setup Project** 重新生成；**EMET → Rebuild Scenes** 强制重建三个场景。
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
    Core/         GameDirector（主时钟）、GamePhase、Observation（观测值）、CompletionFlag、SceneLoader、BootFlow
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

## 时间轴

`TimelineConfig.asset` 的时间是从 BEGIN 起算的现实秒，按剧情总纲时间表预填（0:01 苏醒，0:05 博士与情报 1，之后每 10 分钟一封，1:35 情报 10，1:48 走进玻璃）。`Ship2D` 从 `wakeTime`（60 秒）开始走表。

## Git

- 图片、音频、模型、字体、视频走 Git LFS（见 `.gitattributes`）。
- Unity YAML 建议配置 SmartMerge：
  ```
  git config merge.unityyamlmerge.name "Unity SmartMerge"
  git config merge.unityyamlmerge.driver '"/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/Tools/UnityYAMLMerge" merge -p %O %B %A %A'
  ```
