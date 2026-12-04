# 2D 段完成情况（Boot + Ship2D，阶段一至五）

依据：《[E]MET》剧情总纲与对话框架、《[E]MET》技术总纲。3D 麦田段不在本文范围内。
更新：2026-12-04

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
| 走进玻璃：AutoWalk、E 淡出、裂纹逐像素推进；**新** 碎片飞散后再黑屏，进入 `Field3D_StyleB`（2026-12-03 选定，已加入 Build Settings） | `GlassWall`、`GlassShard` |
| **新** Esc 只弹“退出？”确认，游戏继续；4 秒内再按 Esc 退出 | `QuitPrompt`（所有场景自动挂） |
| **新** 声音：音乐交叉淡入淡出、飞船低鸣随观测值变轻变闷、木地板脚步、信件提示音、失控时按键“咔嗒”、系统日志打字声、玻璃裂开/碎裂、博士消失、触手镜子的呼吸声 | `AudioDirector` |
| 左上角计时与“过了多少年”提示 | `PlaytimeHUD`（现在接进了场景） |
| 调试面板（F1） | `DebugPanel` |

## 2026-12-04 第一轮修改（PhilC）

| 要求 | 现在的做法 |
|---|---|
| 镜头拉远太生硬 | `PixelZoomController` 连续模式（默认开）：时间轴里 6 个 ZoomStep 事件当关键帧（1:00 6x → 5:00 5x → 25:00 4x → 45:00 3x → 1:05:00 2x → 1:25:00 1x），两帧之间按可见高度线性插值，RenderTexture 每次只变 1 像素高，一点一点拉远；走路范围和 Confiner 边界跟着插值；不再有过渡色差/暗角。关掉 `continuous` 回到旧的跳档 |
| 博士不跟着走、站在画面偏左 | `DoctorFollower`：第 5 分钟出现在固定位置 x = -7.5（书架前，主角左边），只转身面向主角；情绪、透明度、闪烁、溶解、按 E 说话照旧 |
| 对话框从人物旁边弹出，不出博士头像 | `DialogueRunner`：气泡贴着说话人头顶（离头 18 参考像素），底下一个阶梯状小尖角指向说话人，出现时从 70% 弹到 100%；博士立绘整个去掉 |
| 星空要有远近、恒星的光、银河 | `StarfieldLayer` 三种层：Stars / Glow / MilkyWay。从远到近 5 层：银河带（云雾 + 暗尘带 + 密集暗星，左右无缝，几乎不动）→ 远层暗密小星 → 中层 + 手绘点缀 → 5 颗/块的亮恒星（核心 + 十字光芒 + 3 圈光晕）→ 近层 2×2 大亮星（视差最大、流得最快）。颜色全取 EMET 24 |
| 测试用 F 键 | 开发版/编辑器：按 F 快进 1 分钟，按住 = 0.4 秒后每 0.25 秒一次。跳过的对话、年份提示算作已播（不排队补播，正在播的也停掉），状态事件和信件照常生效（`GameDirector.skipDialogueOnFastForward`）。快进到 2D 结尾（最后一个事件 doubt_final，1:48:00）直接开始结尾：主角贴着玻璃自动走进去 → 碎裂 → 熄灯 → 黑屏 → 3D（`endOnFastForwardPastEnd`） |
| 2D → 3D | `GlassWall`：碎片飞完 → 屋里的灯闪两下熄灭（只剩星光，亮度 0.3）→ 4.5 秒慢慢拖到很暗（0.05）→ 1.5 秒淡到全黑 → **黑屏 10 秒** → 加载 Field3D_StyleB（3D 自己从黑开始醒来，所以黑屏放在加载之前：`SceneLoader.Load(..., blackBeforeLoad)`）。画框裂缝跟着一起变暗 |
| 顺带修的 | 同一秒的事件里，状态型事件（阶段、镜子、缩放、情绪、门控、音乐）不再等对话播完：以前第 5 分钟“博士出现”会被博士开场对话卡住，他说话时人还没出现 |

## 2026-12-04 照镜子（PhilC）

| 要求 | 现在的做法 |
|---|---|
| 房间里的镜子有倒影 | `MirrorReflection`：主角当前帧左右翻转、缩到 85%、压暗偏蓝、55% 透明，SpriteMask 裁在镜面（S01 x 143–171、y 74–133）里。镜子当作微微侧着：主角在左边时倒影在镜面右侧，不被本人挡住。镜子状态 2 起倒影慢半拍（0.18 / 0.35 / 0.5 秒） |
| 按 E 照镜子不像弹窗 | `Mirror`：主角转向镜子（暂用伸手动作，凑近的姿势之后再画）→ 世界画面以镜面为中心 0.6 秒推近、周围压暗到 55%，推到镜面和特写里的脸对齐 → 推到七成时特写出现。关上时反过来（特写糊掉淡出 → 0.45 秒拉回）。主角一动就关上。特写打开时独白气泡放在镜子右边 |
| 特写“对焦” | `MirrorCloseup` + `EMET/UIMosaic` shader：脸先是 8 纹理像素一格的马赛克，0.4 秒内一级一级变清楚；关上时 0.3 秒糊掉。另外：每 3.6 秒呼吸一次（上移 1 美术像素）、一道很淡的斜向反光每 9 秒划过、5 颗灰尘慢慢飘 |
| 变异先不要 | `MirrorCloseup.showMutations = false`：状态 4（骨架闪现）、5（触手 + 额头 EMET）都显示状态 3 的衰朽脸，只眨眼；镜子里的呼吸声跟着关。`FrameCrackOverlay.show = false`：后期画面上像触手的白色裂缝不再出现。代码和美术都留着，打开开关就回来 |
| 需要注意的对白 | `objects.ink` mirror_4 的台词说的是骨架闪现（“刚才那是什么？”“我的脸下面有什么东西在发光”）；`doubt.ink` 第 44 行 “The thing in the mirror has tentacles.” 现在画面上没有这些，对白暂未改 |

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

1. 博士一直跟在身边，所以没有别的东西可交互时，[E] 会常驻在博士头上（对话进行中会隐藏）。如果嫌吵，可以改成只在站定时显示。
2. 2D 音乐用分轨还是四首独立曲子（技术总纲待定）：代码两种都支持，按曲目名接。
