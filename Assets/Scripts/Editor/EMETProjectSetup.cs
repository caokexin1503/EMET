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
    /// One-click project skeleton: project settings, Sorting Layers, 3D Renderer, TimelineConfig, Boot/Ship2D/Field3D scenes.
    /// Menu EMET/Setup Project, or command line -executeMethod EMET.EditorTools.EMETProjectSetup.Run.
    /// Safe to run repeatedly: existing assets and scenes are not overwritten (except scenes, which RebuildScenes forces).
    /// </summary>
    public static partial class EMETProjectSetup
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

        /// <summary>Imports only TMP Essential Resources (must run first in a separate batch run).</summary>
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
            EMETArtImport.Run();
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
            PlayerSettings.runInBackground = true;              // the world keeps going when the window loses focus (no pause)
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
                // Let URP fill in its default resources (PostProcessData etc.).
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

        /// <summary>Compile Assets/Ink/main.ink to main.json (the Ink integration also compiles automatically when the editor opens).</summary>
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

        // ---------------- TimelineConfig: the Story Outline's schedule ----------------
        static TimelineConfig EnsureTimelineConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TimelineConfig>(ConfigPath);
            if (cfg != null) return cfg;

            cfg = ScriptableObject.CreateInstance<TimelineConfig>();
            cfg.wakeTime = 60f;
            var e = cfg.events;
            void Add(float minutes, TimelineEventType type, int i = 0, string s = null, float f = 0, string note = null)
                => e.Add(new TimelineEvent { time = minutes * 60f, type = type, intParam = i, stringParam = s, floatParam = f, note = note });

            Add(1, TimelineEventType.PhaseChange, (int)GamePhase.Awake, note: "Phase 2: Awake");
            Add(1, TimelineEventType.InputGate, (int)InputGateState.Full);
            Add(1, TimelineEventType.MirrorState, 0, note: "Young");
            Add(1, TimelineEventType.ZoomStep, 6);
            Add(1, TimelineEventType.Music, s: "ambient_gentle", f: 4f);
            Add(1.05f, TimelineEventType.StartDialogue, s: "awake_first_thought");
            Add(3, TimelineEventType.StartDialogue, s: "awake_alone");
            Add(3.5f, TimelineEventType.ShowYearHint, note: "Top-left hint: how many years have passed");

            Add(5, TimelineEventType.PhaseChange, (int)GamePhase.Doctor, note: "Phase 3: Doctor appears");
            Add(5, TimelineEventType.DoctorMood, (int)DoctorMood.Gentle);
            Add(5, TimelineEventType.StartDialogue, s: "doctor_intro");
            Add(5, TimelineEventType.DeliverLetter, 1, note: "New home");
            Add(5, TimelineEventType.ZoomStep, 5, note: "Zoom-out 1");
            Add(6, TimelineEventType.PhaseChange, (int)GamePhase.Voyage, note: "Phase 4: Voyage");
            Add(10, TimelineEventType.StartDialogue, s: "interlude_10");

            Add(15, TimelineEventType.DeliverLetter, 2, note: "Ship speed");
            Add(20, TimelineEventType.StartDialogue, s: "interlude_20");
            Add(25, TimelineEventType.DeliverLetter, 3, note: "Technology");
            Add(25, TimelineEventType.MirrorState, 1, note: "Middle-aged");
            Add(25, TimelineEventType.ZoomStep, 4, note: "Zoom-out 2");
            Add(30, TimelineEventType.StartDialogue, s: "interlude_30");
            Add(35, TimelineEventType.DeliverLetter, 4, note: "Sleep cycles");
            Add(40, TimelineEventType.StartDialogue, s: "interlude_40", note: "Parable: the Ship of Theseus");
            Add(35, TimelineEventType.DoctorMood, (int)DoctorMood.Sermon);
            Add(35, TimelineEventType.Music, s: "ambient_sermon", f: 8f);
            Add(45, TimelineEventType.DeliverLetter, 5, note: "The doctor's past");
            Add(45, TimelineEventType.ZoomStep, 3, note: "Zoom-out 3");
            Add(50, TimelineEventType.StartDialogue, s: "interlude_50");
            Add(55, TimelineEventType.DeliverLetter, 6, note: "Idealist universe");
            Add(60, TimelineEventType.StartDialogue, s: "interlude_60", note: "Parable: the cave");
            Add(55, TimelineEventType.MirrorState, 2, note: "Old");
            Add(55, TimelineEventType.DoctorMood, (int)DoctorMood.Fanatic);
            Add(55, TimelineEventType.Music, s: "ambient_fanatic", f: 8f);
            Add(65, TimelineEventType.DeliverLetter, 7, note: "State of Earth");
            Add(65, TimelineEventType.ZoomStep, 2, note: "Zoom-out 4");
            Add(65, TimelineEventType.DoctorMood, (int)DoctorMood.Gloomy);
            Add(65, TimelineEventType.Music, s: "ambient_gloomy", f: 8f);
            Add(70, TimelineEventType.StartDialogue, s: "interlude_70");
            Add(75, TimelineEventType.DeliverLetter, 8, note: "Consciousness drive");
            Add(75, TimelineEventType.MirrorState, 3, note: "Decaying");
            Add(80, TimelineEventType.StartDialogue, s: "interlude_80");
            Add(85, TimelineEventType.DeliverLetter, 9, note: "Doctor's manuscript (first mention of EMET)");
            Add(85, TimelineEventType.MirrorState, 4, note: "Decaying + metal skull flash");
            Add(85, TimelineEventType.ZoomStep, 1, note: "Zoom-out 5, frame cracks");
            Add(90, TimelineEventType.StartDialogue, s: "interlude_90");

            Add(95, TimelineEventType.PhaseChange, (int)GamePhase.Doubt, note: "Phase 5: Doubt");
            Add(95, TimelineEventType.DeliverLetter, 10, note: "Religion (garbled)");
            Add(95, TimelineEventType.MirrorState, 5, note: "Tentacles");
            Add(95, TimelineEventType.Music, s: "doubt", f: 6f);
            Add(97, TimelineEventType.StartDialogue, s: "doubt_01");
            Add(100, TimelineEventType.StartDialogue, s: "doubt_02");
            Add(103, TimelineEventType.StartDialogue, s: "doubt_03");
            Add(105.5f, TimelineEventType.StartDialogue, s: "doubt_04");
            Add(108, TimelineEventType.StartDialogue, s: "doubt_final", note: "\"Then there's only one left\" → AutoWalk to the glass");

            cfg.SortByTime();
            Directory.CreateDirectory("Assets/Config");
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            return cfg;
        }

        // ---------------- Scenes ----------------
        static void CreateScenes(TimelineConfig config, bool rebuild)
        {
            // Note: NewScene(Single) unloads unreferenced assets, so each scene build must reload them; they can't be cached up front.
            InputActionAsset Actions() => AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            TimelineConfig Config() => AssetDatabase.LoadAssetAtPath<TimelineConfig>(ConfigPath);
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var (name, build) in new (string, System.Action)[]
                     {
                         ("Boot", () => BuildBoot()),
                         ("Ship2D", () => BuildShip2D(Config(), Actions())),
                         ("Field3D", () => BuildField3D(Actions())),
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
            // The 3D section after walking into the glass (generated by EMET > Build Field3D StyleB Test)
            const string styleB = "Assets/Scenes/Field3D_StyleB.unity";
            if (File.Exists(styleB)) scenes.Add(new EditorBuildSettingsScene(styleB, true));
            EditorBuildSettings.scenes = scenes.ToArray();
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
