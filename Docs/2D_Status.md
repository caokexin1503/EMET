# 2D 段完成情况（Boot + Ship2D，阶段一至五）

依据：《[E]MET》剧情总纲与对话框架、《[E]MET》技术总纲。3D 麦田段不在本文范围内。
更新：2026-12-03

## 对照总纲：已实现

| 总纲条目 | 实现 |
|---|---|
| 启动界面 + BEGIN、提示屏、黑屏守则 | `TitleScreen`、`PrincipleSequence`；提示屏文字改为读 Ink `screen_notice` |
| 主时钟、时间轴、阶段状态机、事件排队（≤60 秒） | `GameDirector`、`TimelineConfig.asset` |
| 电脑休眠再唤醒 | 一帧最多计 1 秒：从休眠前继续，不跳剧情（总纲推荐方案） |
| A / D 行走、像素对齐、边界随拉远放宽 | `PlayerController2D`、`PixelZoomController` |
| 6 档整数倍拉远 + 过渡色差暗角 | `PixelZoomController`、`PixelFXController` |
| 按 A 失真；“别回头”台词池（每阶段第一次必触发，之后冷却 90 秒） | `PixelFXController`、**新** `AmbientLines` |
| 长时间不动：星空变慢、博士变淡；再动时台词池 | `Observation`、`StarfieldLayer`、**新** `AmbientLines` |
| 博士跟随、不透明度随观测值、闪烁随语气 | `DoctorFollower` |
| **新** 按 E 和博士说话 | `DoctorFollower` 实现 `IInteractable`，Ink `doctor_talk`（按镜子状态 6 档） |
| **新** 博士 `#flicker` 闪一阵、`#doctor_vanish` 像素块溶解后不再出现 | `DoctorFollower` 监听 `DialogueRunner.TagRaised` |
| E 交互：最近优先、信件优先、主角伸手动画 | `Interactor`（新增 Interact 动画触发） |
| **新** 信件 4 种样式：系统日志（黑底绿字打字机）/ 档案报告（纸纹、编号、印章）/ 手写稿（斜体、逐封加倾斜、删除线）/ 乱码（字符替换 + 抖动、年份不可读） | `LetterView` × 4 面板（场景里生成），`LetterSystem` |
| 抬头 `UNIT: EMET`，失控时 E 淡出成 `UNIT: MET` | `LetterView`（TMP `<alpha>` 单独控制 E） |
| 关信触发 `letter_NN_reaction`；未读挂着、图标显示数量；一封不读也能通关 | `LetterSystem` |
| **新** 读信时主角播放 Read 姿势 | `PlayerController2D` 监听 `LetterSystem.Opened/Closed` |
| **新** 对话气泡跟随说话人头顶（UI 层、对齐 6 像素网格、不出屏）；主角 / 博士两种样式；`#thought` 斜体括号偏暗；`#voice:player` 博士用主角样式且不出立绘；`#shake`；`#mood` 换博士立绘 | `DialogueRunner` |
| 镜子 6 状态特写、眨眼、骨架闪现 glitch、触手 + 额头 EMET | `Mirror`、`MirrorCloseup` |
| **新** 拉远后左边露出更多书架（5 个额外可翻的书架位） | 场景生成 |
| **新** 画框裂缝：第 5 次拉远出现，疑虑阶段、走向玻璃时再长两次 | `FrameCrackOverlay` |
| 走进玻璃：AutoWalk、E 淡出、裂纹逐像素推进；**新** 碎片飞散后再黑屏 | `GlassWall`、`GlassShard` |
| **新** Esc 只弹“退出？”确认，游戏继续；4 秒内再按 Esc 退出 | `QuitPrompt`（所有场景自动挂） |
| **新** 声音：音乐交叉淡入淡出、飞船低鸣随观测值变轻变闷、木地板脚步、信件提示音、失控时按键“咔嗒”、系统日志打字声、玻璃裂开/碎裂、博士消失、触手镜子的呼吸声 | `AudioDirector` |
| 左上角计时与“过了多少年”提示 | `PlaytimeHUD`（现在接进了场景） |
| 调试面板（F1） | `DebugPanel` |

## 对白

- 全部 53 个 knot 都已接入：苏醒 2、博士开场 1、信件 10 + 反应 10、幕间 9、疑虑 5、镜子 6、书架、玻璃、**博士搭话（新写）**、两个台词池、提示屏、年份提示，以及 3 个黑屏文字（和代码里的守则 / mov 一致）。
- `main.json` 用 inkjs 2.3.2 重新编译（之前的 `main.json` 还是骨架版本，新对白没进游戏）。
- 中英对照稿重新导出：项目文件 `dialogue/EMET_对话初版_中英.md`。

## 占位（PLACEHOLDER），等正式素材

| 缺的东西 | 现在用什么 | 放到哪里就会自动接上 |
|---|---|---|
| 所有音乐和音效 | `AudioDirector` 运行时合成的正弦和弦、噪声（clip 名带 `PLACEHOLDER_`） | `Assets/Audio/Music/{ambient_gentle,ambient_sermon,ambient_fanatic,ambient_gloomy,doubt}`、`Ambience/ship_hum`、`UI/{letter_chime,click,type}`、`SFX/{glass_crack,glass_shatter,doctor_vanish,breathing}`、`Footsteps/wood_01…06`（wav/ogg/mp3），然后 **EMET → Rebuild Scenes** |
| 手写感像素字体（信件 7–10） | TMP 默认字体斜体 | 需要接字体资源 |
| 对话气泡、信件正文的像素字体 | TMP 默认字体（LiberationSans） | 同上；标题 / 守则已经是自绘 EMET Mono |
| 对话气泡底板 | 半透明纯色块 | 可换 9 宫格精灵 |
| 系统日志信纸 | 纯黑底 | — |
| 屏幕碎裂 shader | 只有裂纹序列帧 + 碎片飞散 | — |
| AudioMixer 分组 | 各组是独立 AudioSource | 3D 段分组静音时再建 Mixer |
| Adam 行走头部起伏不均 | 现有动画 | 美术线程 |

## 需要在 Unity 里做一次

本次只改了代码和 Ink（云端推不了 LFS 图片，也没有 Unity）。在 Mac 上打开项目后：**EMET → Rebuild Scenes**，场景里才会有新的信件面板、气泡底板、博士触发区、声音、裂缝层。然后跑 EditMode / PlayMode 测试（新增 `Ship2DContentTests`、`Ship2DPlayTests`）。

## 还没定的事

1. 走进玻璃之后切到哪个 3D 场景：现在是 `Field3D`（技术总纲的灰盒版），而你选定的结尾在 `Field3D_StyleB`（不在 Build Settings 里）。`GlassWall.nextScene` 一个字段就能改。
2. 博士一直跟在身边，所以没有别的东西可交互时，[E] 会常驻在博士头上（对话进行中会隐藏）。如果嫌吵，可以改成只在站定时显示。
3. 2D 音乐用分轨还是四首独立曲子（技术总纲待定）：代码两种都支持，按曲目名接。
