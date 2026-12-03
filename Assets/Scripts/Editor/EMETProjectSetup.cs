using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EMET.EditorTools
{
    /// <summary>
    /// 一键生成项目骨架：项目设置、Sorting Layer、3D Renderer、TimelineConfig、Boot/Ship2D/Field3D 场景。
    /// 菜单 EMET/Setup Project，或命令行 -executeMethod EMET.EditorTools.EMETProjectSetup.Run。
    /// 重复执行是安全的：已存在的资源和场景不会被覆盖（场景除外，用 RebuildScenes 强制重建）。
    /// </summary>
    public static class EMETProjectSetup
    {
        const string ConfigPath = "Assets/Config/TimelineConfig.asset";
        const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
        const string Renderer3DPath = "Assets/Settings/Renderer3D.asset";
        const string ActionsPath = "Assets/Input/EMET_Controls.inputactions";
        const string PlaceholderPath = "Assets/Art/Sprites/Placeholder/white16.png";
        const string InkJsonPath = "Assets/Ink/main.json";
        static readonly string[] SortingLayers = { "Starfield", "GlassWall", "RoomWall", "Props", "Characters", "Foreground" };

        [MenuItem("EMET/Setup Project")]
        public static void Run() => RunInternal(rebuildScenes: false);

        [MenuItem("EMET/Rebuild Scenes")]
        public static void RebuildScenes() => RunInternal(rebuildScenes: true);

        /// <summary>只导入 TMP Essential Resources（需要在单独一次批处理里先跑）。</summary>
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) { Debug.Log("[Setup] TMP essentials already present"); return; }
            string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(pkg, false);
            AssetDatabase.Refresh();
            Debug.Log("[Setup] Imported TMP Essential Resources");
        }

        static void RunInternal(bool rebuildScenes)
        {
            ConfigurePlayer();
            EnsureSortingLayers();
            EnsureRenderer3D();
            EnsurePlaceholderSprite();
            CompileInk();
            var config = EnsureTimelineConfig();
            CreateScenes(config, rebuildScenes);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] EMET project setup complete");
        }

        // ---------------- Project settings ----------------
        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "PhilC";
            PlayerSettings.productName = "[E]MET";
            PlayerSettings.runInBackground = true;              // 窗口失焦世界也不停（无暂停）
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            var standalone = UnityEditor.Build.NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApplicationIdentifier(standalone, "com.philc.emet");
            PlayerSettings.bundleVersion = "0.1.0";
            QualitySettings.vSyncCount = 1;
            Debug.Log("[Setup] PlayerSettings configured");
        }

        static void EnsureSortingLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("m_SortingLayers");
            var existing = new HashSet<string>();
            for (int i = 0; i < layers.arraySize; i++) existing.Add(layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue);
            foreach (var name in SortingLayers)
            {
                if (existing.Contains(name)) continue;
                int idx = layers.arraySize;
                layers.InsertArrayElementAtIndex(idx);
                var e = layers.GetArrayElementAtIndex(idx);
                e.FindPropertyRelative("name").stringValue = name;
                e.FindPropertyRelative("uniqueID").uintValue = (uint)(name.GetHashCode() & 0x7fffffff);
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- URP: 2D Renderer (index 0) + 3D Renderer (index 1) ----------------
        static void EnsureRenderer3D()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null) { Debug.LogError("[Setup] URP asset missing at " + UrpAssetPath); return; }

            var r3d = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
            if (r3d == null)
            {
                r3d = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(r3d, Renderer3DPath);
                // 让 URP 补齐默认资源（PostProcessData 等）。
                var so = new SerializedObject(r3d);
                var post = so.FindProperty("postProcessData");
                if (post != null && post.objectReferenceValue == null)
                {
                    var guid = AssetDatabase.FindAssets("PostProcessData t:PostProcessData").FirstOrDefault();
                    if (guid != null) post.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guid));
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var urpSo = new SerializedObject(urp);
            var list = urpSo.FindProperty("m_RendererDataList");
            bool present = false;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == r3d) present = true;
            if (!present)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = r3d;
                urpSo.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(urp);
            Debug.Log($"[Setup] URP renderers: {list.arraySize}");
        }

        static Sprite EnsurePlaceholderSprite()
        {
            if (!File.Exists(PlaceholderPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PlaceholderPath));
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                tex.SetPixels(Enumerable.Repeat(Color.white, 256).ToArray());
                File.WriteAllBytes(PlaceholderPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(PlaceholderPath, ImportAssetOptions.ForceSynchronousImport);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderPath);
        }

        /// <summary>把 Assets/Ink/main.ink 编译为 main.json（打开编辑器时 Ink 集成也会自动编译）。</summary>
        [MenuItem("EMET/Compile Ink")]
        public static void CompileInk()
        {
            const string main = "Assets/Ink/main.ink";
            var handler = new InkFolderFileHandler(Path.GetFullPath("Assets/Ink"));
            int errors = 0;
            var compiler = new Ink.Compiler(File.ReadAllText(main), new Ink.Compiler.Options
            {
                sourceFilename = main,
                fileHandler = handler,
                errorHandler = (msg, type) =>
                {
                    if (type == Ink.ErrorType.Error) { errors++; Debug.LogError("[Ink] " + msg); }
                    else Debug.LogWarning("[Ink] " + msg);
                },
            });
            var story = compiler.Compile();
            if (story == null || errors > 0) { Debug.LogError("[Setup] Ink compile failed"); return; }
            File.WriteAllText(InkJsonPath, story.ToJson());
            AssetDatabase.ImportAsset(InkJsonPath, ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Setup] Compiled Ink → " + InkJsonPath);
        }

        class InkFolderFileHandler : Ink.IFileHandler
        {
            readonly string root;
            public InkFolderFileHandler(string root) => this.root = root;
            public string ResolveInkFilename(string includeName) => Path.Combine(root, includeName);
            public string LoadInkFileContents(string fullFilename) => File.ReadAllText(fullFilename);
        }

        // ---------------- TimelineConfig：按剧情总纲的时间表 ----------------
        static TimelineConfig EnsureTimelineConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TimelineConfig>(ConfigPath);
            if (cfg != null) return cfg;

            cfg = ScriptableObject.CreateInstance<TimelineConfig>();
            cfg.wakeTime = 60f;
            var e = cfg.events;
            void Add(float minutes, TimelineEventType type, int i = 0, string s = null, float f = 0, string note = null)
                => e.Add(new TimelineEvent { time = minutes * 60f, type = type, intParam = i, stringParam = s, floatParam = f, note = note });

            Add(1, TimelineEventType.PhaseChange, (int)GamePhase.Awake, note: "阶段二：苏醒");
            Add(1, TimelineEventType.InputGate, (int)InputGateState.Full);
            Add(1, TimelineEventType.MirrorState, 0, note: "年轻人");
            Add(1, TimelineEventType.ZoomStep, 6);
            Add(1, TimelineEventType.Music, s: "ambient_gentle", f: 4f);
            Add(1.05f, TimelineEventType.StartDialogue, s: "awake_first_thought");
            Add(3, TimelineEventType.StartDialogue, s: "awake_alone");
            Add(3.5f, TimelineEventType.ShowYearHint, note: "左上角提示：过了多少年");

            Add(5, TimelineEventType.PhaseChange, (int)GamePhase.Doctor, note: "阶段三：博士出现");
            Add(5, TimelineEventType.DoctorMood, (int)DoctorMood.Gentle);
            Add(5, TimelineEventType.StartDialogue, s: "doctor_intro");
            Add(5, TimelineEventType.DeliverLetter, 1, note: "新家");
            Add(5, TimelineEventType.ZoomStep, 5, note: "第 1 次拉远");
            Add(6, TimelineEventType.PhaseChange, (int)GamePhase.Voyage, note: "阶段四：航行");
            Add(10, TimelineEventType.StartDialogue, s: "interlude_10");

            Add(15, TimelineEventType.DeliverLetter, 2, note: "航速");
            Add(20, TimelineEventType.StartDialogue, s: "interlude_20");
            Add(25, TimelineEventType.DeliverLetter, 3, note: "科技");
            Add(25, TimelineEventType.MirrorState, 1, note: "中年");
            Add(25, TimelineEventType.ZoomStep, 4, note: "第 2 次拉远");
            Add(30, TimelineEventType.StartDialogue, s: "interlude_30");
            Add(35, TimelineEventType.DeliverLetter, 4, note: "休眠循环");
            Add(40, TimelineEventType.StartDialogue, s: "interlude_40", note: "寓言：忒修斯之船");
            Add(35, TimelineEventType.DoctorMood, (int)DoctorMood.Sermon);
            Add(35, TimelineEventType.Music, s: "ambient_sermon", f: 8f);
            Add(45, TimelineEventType.DeliverLetter, 5, note: "博士身世");
            Add(45, TimelineEventType.ZoomStep, 3, note: "第 3 次拉远");
            Add(50, TimelineEventType.StartDialogue, s: "interlude_50");
            Add(55, TimelineEventType.DeliverLetter, 6, note: "唯心宇宙");
            Add(60, TimelineEventType.StartDialogue, s: "interlude_60", note: "寓言：洞穴");
            Add(55, TimelineEventType.MirrorState, 2, note: "老人");
            Add(55, TimelineEventType.DoctorMood, (int)DoctorMood.Fanatic);
            Add(55, TimelineEventType.Music, s: "ambient_fanatic", f: 8f);
            Add(65, TimelineEventType.DeliverLetter, 7, note: "地球现状");
            Add(65, TimelineEventType.ZoomStep, 2, note: "第 4 次拉远");
            Add(65, TimelineEventType.DoctorMood, (int)DoctorMood.Gloomy);
            Add(65, TimelineEventType.Music, s: "ambient_gloomy", f: 8f);
            Add(70, TimelineEventType.StartDialogue, s: "interlude_70");
            Add(75, TimelineEventType.DeliverLetter, 8, note: "意识推进");
            Add(75, TimelineEventType.MirrorState, 3, note: "衰朽");
            Add(80, TimelineEventType.StartDialogue, s: "interlude_80");
            Add(85, TimelineEventType.DeliverLetter, 9, note: "博士手稿（首次出现 EMET）");
            Add(85, TimelineEventType.MirrorState, 4, note: "衰朽 + 金属骨架闪现");
            Add(85, TimelineEventType.ZoomStep, 1, note: "第 5 次拉远，画框裂缝");
            Add(90, TimelineEventType.StartDialogue, s: "interlude_90");

            Add(95, TimelineEventType.PhaseChange, (int)GamePhase.Doubt, note: "阶段五：疑虑");
            Add(95, TimelineEventType.DeliverLetter, 10, note: "宗教（乱码）");
            Add(95, TimelineEventType.MirrorState, 5, note: "触手");
            Add(95, TimelineEventType.Music, s: "doubt", f: 6f);
            Add(97, TimelineEventType.StartDialogue, s: "doubt_01");
            Add(100, TimelineEventType.StartDialogue, s: "doubt_02");
            Add(103, TimelineEventType.StartDialogue, s: "doubt_03");
            Add(105.5f, TimelineEventType.StartDialogue, s: "doubt_04");
            Add(108, TimelineEventType.StartDialogue, s: "doubt_final", note: "“只剩下一条了” → AutoWalk 走向玻璃");

            cfg.SortByTime();
            Directory.CreateDirectory("Assets/Config");
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            return cfg;
        }

        // ---------------- Scenes ----------------
        static void CreateScenes(TimelineConfig config, bool rebuild)
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderPath);
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var (name, build) in new (string, System.Action)[]
                     {
                         ("Boot", () => BuildBoot()),
                         ("Ship2D", () => BuildShip2D(config, actions, sprite)),
                         ("Field3D", () => BuildField3D(actions)),
                     })
            {
                string path = $"Assets/Scenes/{name}.unity";
                if (rebuild || !File.Exists(path))
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    build();
                    EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), path);
                    Debug.Log("[Setup] Saved scene " + path);
                }
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void BuildBoot()
        {
            var cam = MakeCamera("Main Camera", orthographic: true, rendererIndex: 0);
            cam.backgroundColor = Color.black;
            cam.clearFlags = CameraClearFlags.SolidColor;

            var canvas = MakeCanvas("UI");
            var title = new GameObject("Title", typeof(RectTransform));
            title.transform.SetParent(canvas.transform, false);
            var keycap = MakeText(title.transform, "Keycap_E", "[E]", new Vector2(-90, 40), 96);
            MakeText(title.transform, "MET", "MET", new Vector2(90, 40), 96);
            var begin = MakeText(title.transform, "BEGIN", "BEGIN", new Vector2(0, -120), 40);
            var button = begin.gameObject.AddComponent<Button>();

            var notice = new GameObject("Notice", typeof(RectTransform));
            notice.transform.SetParent(canvas.transform, false);
            var noticeText = MakeText(notice.transform, "NoticeText", "", Vector2.zero, 36);

            var flow = new GameObject("BootFlow").AddComponent<BootFlow>();
            Set(flow, "keycapE", keycap.gameObject);
            Set(flow, "title", title);
            Set(flow, "notice", notice);
            Set(flow, "noticeText", noticeText);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, flow.Begin);
            MakeEventSystem();
        }

        static void BuildShip2D(TimelineConfig config, InputActionAsset actions, Sprite sprite)
        {
            // --- Systems ---
            var systems = new GameObject("[Systems]");
            var director = Child<GameDirector>(systems, "GameDirector");
            Set(director, "config", config);
            var gate = Child<InputGate>(systems, "InputGate");
            Set(gate, "actions", actions);
            Child<Observation>(systems, "Observation");
            var entry = Child<Ship2DEntry>(systems, "Ship2DEntry");
            Set(entry, "director", director);

            // --- World ---
            var world = new GameObject("World");
            Block(world, "Room_Wall", sprite, new Vector2(0, 0), new Vector2(18, 7), new Color(0.18f, 0.15f, 0.13f), "RoomWall");
            Block(world, "Floor", sprite, new Vector2(0, -3.2f), new Vector2(120, 0.6f), new Color(0.3f, 0.22f, 0.16f), "RoomWall");
            Block(world, "Bookshelf", sprite, new Vector2(-5, -0.9f), new Vector2(3, 4), new Color(0.35f, 0.2f, 0.12f), "Props");
            var mirrorGo = Block(world, "Mirror", sprite, new Vector2(2.5f, -0.6f), new Vector2(1.2f, 2.5f), new Color(0.6f, 0.65f, 0.7f), "Props");
            var glassGo = Block(world, "Glass", sprite, new Vector2(8.5f, 0), new Vector2(1, 7), new Color(0.2f, 0.3f, 0.5f, 0.5f), "GlassWall");

            var player = Block(world, "Player", sprite, new Vector2(0, -1.9f), new Vector2(1, 2), new Color(0.9f, 0.85f, 0.75f), "Characters");
            var rb = player.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var trigger = player.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            var pc = player.AddComponent<PlayerController2D>();

            var doctor = Block(world, "Doctor", sprite, new Vector2(-1.5f, -1.9f), new Vector2(1, 2.1f), new Color(0.6f, 0.7f, 0.9f, 0.9f), "Characters");
            var df = doctor.AddComponent<DoctorFollower>();
            Set(df, "player", pc);
            Set(df, "spriteRenderer", doctor.GetComponent<SpriteRenderer>());

            mirrorGo.AddComponent<Mirror>();
            mirrorGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var glass = glassGo.AddComponent<GlassWall>();
            glassGo.AddComponent<BoxCollider2D>().isTrigger = true;
            Set(glass, "player", pc);

            // 各档 Confiner 边界（按 16:9 可见范围）
            var bounds = new GameObject("ConfinerBounds");
            bounds.transform.SetParent(world.transform);
            var colliders = new Collider2D[6];
            for (int z = 6; z >= 1; z--)
            {
                var b = new GameObject($"Bounds_{z}x");
                b.transform.SetParent(bounds.transform);
                var poly = b.AddComponent<PolygonCollider2D>();
                poly.isTrigger = true;
                float h = PixelZoomController.OrthoSize(z) * 1.15f, w = h * 16f / 9f * 1.2f;
                poly.SetPath(0, new[] { new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w, h), new Vector2(-w, h) });
                colliders[6 - z] = poly;
            }

            // --- Camera ---
            var cam = MakeCamera("WorldCamera", orthographic: true, rendererIndex: 0);
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.orthographicSize = PixelZoomController.OrthoSize(6);
            cam.gameObject.AddComponent<CinemachineBrain>();

            var vcamGo = new GameObject("CM_FollowPlayer");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = player.transform;
            var lens = vcam.Lens; lens.OrthographicSize = PixelZoomController.OrthoSize(6); vcam.Lens = lens;
            vcamGo.AddComponent<CinemachinePositionComposer>().CameraDistance = 10f;
            var confiner = vcamGo.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = colliders[0];

            // --- UI ---
            var screen = MakeCanvas("ScreenOutput", sortingOrder: -100);
            var raw = new GameObject("WorldRT", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(screen.transform, false);
            Stretch(raw.rectTransform);
            raw.raycastTarget = false;

            var zoom = new GameObject("PixelZoom").AddComponent<PixelZoomController>();
            zoom.transform.SetParent(systems.transform);
            Set(zoom, "worldCamera", cam);
            Set(zoom, "output", raw);
            Set(zoom, "player", pc);
            Set(zoom, "confiner", confiner);
            Set(zoom, "vcam", vcam);
            SetArray(zoom, "confinerBounds", colliders);

            var ui = MakeCanvas("UI", sortingOrder: 10);
            var prompt = MakeText(ui.transform, "Prompt_E", "[E]", new Vector2(0, -260), 32);
            var bubble = new GameObject("DialogueBubble", typeof(RectTransform), typeof(CanvasGroup));
            bubble.transform.SetParent(ui.transform, false);
            var line = MakeText(bubble.transform, "Line", "", new Vector2(0, 320), 34);
            line.rectTransform.sizeDelta = new Vector2(1400, 200);
            var letterIcon = MakeText(ui.transform, "LetterIcon", "✉", Vector2.zero, 48);
            var iconRt = letterIcon.rectTransform;
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0, 1);
            iconRt.anchoredPosition = new Vector2(60, -60);
            var counter = MakeText(ui.transform, "PlaytimeCounter", "0s", Vector2.zero, 28);
            counter.alignment = TextAlignmentOptions.Left;
            var counterRt = counter.rectTransform;
            counterRt.anchorMin = counterRt.anchorMax = counterRt.pivot = new Vector2(0, 1);
            counterRt.anchoredPosition = new Vector2(110, -36);
            var yearHint = MakeText(ui.transform, "YearHint", "", Vector2.zero, 26);
            yearHint.alignment = TextAlignmentOptions.TopLeft;
            var hintRt = yearHint.rectTransform;
            hintRt.anchorMin = hintRt.anchorMax = hintRt.pivot = new Vector2(0, 1);
            hintRt.anchoredPosition = new Vector2(110, -80);
            hintRt.sizeDelta = new Vector2(900, 160);
            var letterRoot = new GameObject("LetterPanelRoot", typeof(RectTransform));
            letterRoot.transform.SetParent(ui.transform, false);
            Stretch((RectTransform)letterRoot.transform);

            var dialogue = Child<DialogueRunner>(systems, "DialogueRunner");
            Set(dialogue, "inkJson", AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath));
            Set(dialogue, "text", line);
            Set(dialogue, "bubble", bubble.GetComponent<CanvasGroup>());

            var hud = Child<PlaytimeHUD>(systems, "PlaytimeHUD");
            Set(hud, "inkJson", AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath));
            Set(hud, "counter", counter);
            Set(hud, "hint", yearHint);

            var letters = Child<LetterSystem>(systems, "LetterSystem");
            Set(letters, "icon", letterIcon.gameObject);
            Set(letters, "panelRoot", letterRoot.transform);

            var interactor = player.AddComponent<Interactor>();
            Set(interactor, "letters", letters);
            Set(interactor, "prompt", prompt.gameObject);
        }

        static void BuildField3D(InputActionAsset actions)
        {
            var systems = new GameObject("[Systems]");
            var gate = Child<InputGate>(systems, "InputGate");
            Set(gate, "actions", actions);

            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(35, -30, 0);

            var runnerGo = new GameObject("Runner");
            var cam = MakeCamera("FirstPersonCamera", orthographic: false, rendererIndex: 1);
            cam.transform.SetParent(runnerGo.transform, false);
            cam.transform.localPosition = new Vector3(0, 1.7f, 0);
            cam.fieldOfView = 70;
            cam.farClipPlane = 400;
            var runner = runnerGo.AddComponent<FieldRunner>();
            Set(runner, "cam", cam);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "GreyboxGround";
            ground.transform.localScale = new Vector3(4, 1, 30);
            ground.transform.position = new Vector3(0, 0, 140);

            var director = Child<FieldDirector>(systems, "FieldDirector");
            Set(director, "runner", runner);
            var origin = Child<FloatingOrigin>(systems, "FloatingOrigin");
            Set(origin, "player", runnerGo.transform);
            var streamer = Child<ChunkStreamer>(systems, "ChunkStreamer");
            Set(streamer, "runner", runner);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60;
            RenderSettings.fogEndDistance = 220;
        }

        // ---------------- Helpers ----------------
        static Camera MakeCamera(string name, bool orthographic, int rendererIndex)
        {
            var go = new GameObject(name) { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = orthographic;
            go.transform.position = orthographic ? new Vector3(0, 0, -10) : Vector3.zero;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.SetRenderer(rendererIndex);
            if (!orthographic) data.renderPostProcessing = true;
            return cam;
        }

        static Canvas MakeCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            return canvas;
        }

        static void MakeEventSystem()
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        static TMP_Text MakeText(Transform parent, string name, string text, Vector2 pos, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = new Vector2(600, 120);
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static GameObject Block(GameObject parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, string layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = layer;
            return go;
        }

        static T Child<T>(GameObject parent, string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            return go.AddComponent<T>();
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Setup] {target.GetType().Name}.{field} not found"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
