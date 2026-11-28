using System.IO;
using System.Linq;
using EMET.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EMET.EditorTools
{
    /// <summary>三个场景的搭建（由 EMET/Setup Project、EMET/Rebuild Scenes 调用）。</summary>
    public static partial class EMETProjectSetup
    {
        const string UiDir = "Assets/Art/Sprites/UI/";
        const string MirrorDir = "Assets/Art/Sprites/UI/Mirror/";
        const int ArtPx = 6;          // UI 参考分辨率 1920×1080 ÷ 320×180

        public static readonly Color32 PaperWhite = new Color32(244, 241, 230, 255);
        public static readonly Color32 PaleStar = new Color32(201, 214, 234, 255);
        public static readonly Color32 TerminalGreen = new Color32(79, 209, 139, 255);
        public static readonly Color32 Dust = new Color32(154, 154, 150, 255);

        // ================= Boot：标题 → 提示屏 → 黑屏守则 =================
        static void BuildBoot()
        {
            var cam = MakeCamera("Main Camera", orthographic: true, rendererIndex: 0);
            cam.backgroundColor = Color.black;
            cam.clearFlags = CameraClearFlags.SolidColor;
            var canvas = MakeCanvas("UI");

            // --- 标题 ---
            var title = Group(canvas.transform, "Title");
            var logo = new GameObject("Logo", typeof(RectTransform));
            logo.transform.SetParent(title.transform, false);
            ((RectTransform)logo.transform).anchoredPosition = new Vector2(0, 110);

            // [E] 键帽 24×24 → ×6；MET 用像素字 ×18（1 字像素 = 3 美术像素，字高与键帽相近）
            const int metScale = 18;
            int metW = (3 * PixelFont.Advance - 1 + 2) * metScale;            // 3 个字 + 左右 1px 边
            int keyW = 24 * ArtPx, gap = ArtPx;
            float left = -(keyW + gap + metW) / 2f;
            var keycap = UiImage(logo.transform, "Keycap_E", Sprite(UiDir + "UI_Keycap_E.png"), new Vector2(keyW, keyW),
                                 new Vector2(left + keyW / 2f, 0));
            var met = MakePixelText(logo.transform, "MET", "MET", metScale, PaperWhite, PixelText.Align.Left, reserveCursor: false);
            // 字形只占 11 行里的前 8 行：下移 1 字像素，和键帽视觉居中
            met.rectTransform.anchoredPosition = new Vector2(left + keyW + gap + metW / 2f, -metScale);

            var beginText = MakePixelText(title.transform, "BEGIN", "  BEGIN  ", ArtPx, Dust, PixelText.Align.Left, reserveCursor: false);
            beginText.rectTransform.anchoredPosition = new Vector2(0, -170);
            beginText.GetComponent<RawImage>().raycastTarget = true;
            var beginButton = beginText.gameObject.AddComponent<PixelButton>();

            // --- 提示屏 ---
            var notice = Group(canvas.transform, "Notice");
            var noticeText = MakePixelText(notice.transform, "NoticeText", "", ArtPx, PaleStar, PixelText.Align.Center, reserveCursor: false);
            noticeText.rectTransform.anchoredPosition = new Vector2(0, 60);
            var cont = MakePixelText(notice.transform, "Continue", "[E]", ArtPx, Dust, PixelText.Align.Center, reserveCursor: false);
            cont.rectTransform.anchoredPosition = new Vector2(0, -250);

            // --- 黑屏守则 ---
            var principleGroup = Group(canvas.transform, "Principle");
            var principleText = MakePixelText(principleGroup.transform, "PrincipleText", PrincipleSequence.DefaultText,
                                              ArtPx, TerminalGreen, PixelText.Align.Left, reserveCursor: true);
            var principle = principleGroup.AddComponent<PrincipleSequence>();
            Set(principle, "text", principleText);
            Set(principle, "group", principleGroup.GetComponent<CanvasGroup>());

            var flow = new GameObject("TitleScreen").AddComponent<TitleScreen>();
            Set(flow, "titleGroup", title.GetComponent<CanvasGroup>());
            Set(flow, "keycap", keycap.rectTransform);
            Set(flow, "keycapImage", keycap);
            Set(flow, "met", met);
            Set(flow, "begin", beginButton);
            Set(flow, "noticeGroup", notice.GetComponent<CanvasGroup>());
            Set(flow, "noticeText", noticeText);
            Set(flow, "noticeContinue", cont);
            Set(flow, "principle", principle);
            MakeEventSystem();
        }

        // ================= Ship2D：书房 =================
        static void BuildShip2D(TimelineConfig config, InputActionAsset actions)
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
            var s01 = AssetDatabase.LoadAssetAtPath<Sprite>(EMETArtImport.S01Path);
            RoomBuilder.Build(world.transform, s01);

            // 主角 Adam（帧尺寸取自精灵表，轴心脚底），地板线 y = 0
            var player = Character(world.transform, "Adam", "Adam_Idle", EMETArtImport.AdamController, new Vector2(-4f, 0f));
            var rb = player.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var box = player.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            // 碰撞盒按精灵的实际高度：宽 1 单位，高 = 帧高（换了新尺寸的立绘不用改这里）
            var frameH = player.GetComponent<SpriteRenderer>().sprite != null ? player.GetComponent<SpriteRenderer>().sprite.bounds.size.y : 2f;
            box.size = new Vector2(1f, frameH); box.offset = new Vector2(0, frameH / 2f);
            var pc = player.AddComponent<PlayerController2D>();
            Set(pc, "animator", player.GetComponent<Animator>());
            Set(pc, "spriteRenderer", player.GetComponent<SpriteRenderer>());

            // 博士 Loew，第 5 分钟才出现
            var doctor = Character(world.transform, "Loew", "Loew_Idle", EMETArtImport.LoewController, new Vector2(-5.5f, 0f));
            var dsr = doctor.GetComponent<SpriteRenderer>();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(EMETArtImport.DoctorMaterialPath);
            if (mat != null) dsr.sharedMaterial = mat;
            var df = doctor.AddComponent<DoctorFollower>();
            Set(df, "player", pc);
            Set(df, "spriteRenderer", dsr);
            Set(df, "animator", doctor.GetComponent<Animator>());

            // 交互物：位置按 S01 像素
            var mirrorGo = Trigger(world.transform, "Mirror", RoomBuilder.World(158, 0), new Vector2(2.5f, 4f));
            var mirror = mirrorGo.AddComponent<Mirror>();
            Set(mirror, "promptAnchor", mirrorGo.transform.Find("PromptAnchor"));
            Set(mirror, "player", player.transform);
            var shelfGo = Trigger(world.transform, "Bookshelf", RoomBuilder.World(60, 0), new Vector2(6f, 4f));
            Set(shelfGo.AddComponent<InkInteractable>(), "promptAnchor", shelfGo.transform.Find("PromptAnchor"));

            float glassX = RoomBuilder.World(300, 0).x;
            var glassGo = Trigger(world.transform, "Glass", new Vector2(glassX - 0.75f, 0), new Vector2(2f, 4f));
            var glass = glassGo.AddComponent<GlassWall>();
            Set(glass, "promptAnchor", glassGo.transform.Find("PromptAnchor"));
            Set(glass, "player", pc);
            SetFloat(glass, "contactX", glassX);
            var crack = new GameObject("GlassCrack").AddComponent<SpriteRenderer>();
            crack.transform.SetParent(glassGo.transform, false);
            crack.transform.position = new Vector2(glassX, 96f / 2f / RoomBuilder.PPU);
            crack.sortingLayerName = "Foreground";
            SetArray(glass, "crackFrames", Enumerable.Range(0, 6)
                .Select(i => (Object)Sprite($"Assets/Art/VFX/GlassShatter/GlassCrack_{i:00}.png")).ToArray());
            Set(glass, "crackRenderer", crack);

            // 各档 Confiner 边界：6x 正好框住 S01，1x 正好是整张 1920×1080 画布；纵向不留余量（镜头只横向跟随）
            var bounds = new GameObject("ConfinerBounds");
            bounds.transform.SetParent(world.transform);
            var colliders = new Collider2D[6];
            var walk = new float[6];
            var canvasRect = RoomBuilder.CanvasWorld;
            float topRatio = 640f / (640f + 260f);
            for (int z = 6; z >= 1; z--)
            {
                float h = PixelZoomController.OrthoSize(z) * 2f, w = h * 16f / 9f;
                float extra = h - 180f / RoomBuilder.PPU;
                float top = RoomBuilder.S01Top + extra * topRatio, bottom = top - h;
                float half = Mathf.Min(canvasRect.width / 2f, w / 2f + (6 - z) * 1.5f);
                var b = new GameObject($"Bounds_{z}x");
                b.transform.SetParent(bounds.transform);
                var poly = b.AddComponent<PolygonCollider2D>();
                poly.isTrigger = true;
                poly.SetPath(0, new[] { new Vector2(-half, bottom), new Vector2(half, bottom), new Vector2(half, top), new Vector2(-half, top) });
                colliders[6 - z] = poly;
                walk[6 - z] = half - 1f;
            }

            // --- Camera ---
            var cam = MakeCamera("WorldCamera", orthographic: true, rendererIndex: 0);
            cam.backgroundColor = new Color32(7, 6, 13, 255);   // Void
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.orthographicSize = PixelZoomController.OrthoSize(6);
            cam.transform.position = new Vector3(0, RoomBuilder.S01Top - 180f / 32f, -10);
            cam.gameObject.AddComponent<CinemachineBrain>();
            Starfield(world.transform, cam);

            var vcamGo = new GameObject("CM_FollowPlayer");
            vcamGo.transform.position = cam.transform.position;
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = player.transform;
            var lens = vcam.Lens; lens.OrthographicSize = PixelZoomController.OrthoSize(6); vcam.Lens = lens;
            var composer = vcamGo.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 10f;
            // 纵向由各档 Confiner 边界锁死（边界高 = 画面高），这里的偏移只影响横向跟随的手感
            composer.TargetOffset = new Vector3(0, 1.5f, 0);
            var confiner = vcamGo.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = colliders[0];

            // --- 世界 → RenderTexture → 屏幕 ---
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
            SetFloats(zoom, "walkHalfWidth", walk);
            SetFloat(zoom, "rightLimit", glassX - 0.5f);

            var fx = Child<PixelFXController>(systems, "PixelFX");
            Set(fx, "player", pc);
            Set(fx, "zoom", zoom);

            // --- UI（不随拉远缩小） ---
            var ui = MakeCanvas("UI", sortingOrder: 10);
            var prompt = MakePixelText(ui.transform, "Prompt_E", "[E]", ArtPx, TerminalGreen, PixelText.Align.Left, reserveCursor: false);
            var promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            var promptFade = prompt.gameObject.AddComponent<EmetFadeTarget>();
            Set(promptFade, "group", promptGroup);

            var bubble = new GameObject("DialogueBubble", typeof(RectTransform), typeof(CanvasGroup));
            bubble.transform.SetParent(ui.transform, false);
            var line = MakeText(bubble.transform, "Line", "", new Vector2(0, 320), 34);
            line.rectTransform.sizeDelta = new Vector2(1400, 200);

            // 左上角信件图标（16×16 → ×6）
            var envelope = UiImage(ui.transform, "LetterIcon", Sprite(UiDir + "UI_Envelope_00.png"), new Vector2(96, 96), Vector2.zero);
            var iconRt = envelope.rectTransform;
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0, 1);
            iconRt.anchoredPosition = new Vector2(48 + 36, -48 - 36);
            var icon = envelope.gameObject.AddComponent<LetterIcon>();
            Set(icon, "image", envelope);
            SetArray(icon, "frames", new Object[] { Sprite(UiDir + "UI_Envelope_00.png"), Sprite(UiDir + "UI_Envelope_01.png"), Sprite(UiDir + "UI_Envelope_02.png") });
            var count = MakePixelText(envelope.transform, "Count", "2", ArtPx, PaperWhite, PixelText.Align.Left, reserveCursor: false);
            count.rectTransform.anchoredPosition = new Vector2(48, -48);
            count.gameObject.SetActive(false);
            Set(icon, "count", count);
            envelope.gameObject.SetActive(false);

            var letterRoot = new GameObject("LetterPanelRoot", typeof(RectTransform));
            letterRoot.transform.SetParent(ui.transform, false);
            Stretch((RectTransform)letterRoot.transform);

            var closeup = MirrorPanel(ui.transform);
            Set(mirror, "closeup", closeup);

            var dialogue = Child<DialogueRunner>(systems, "DialogueRunner");
            Set(dialogue, "inkJson", AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath));
            Set(dialogue, "text", line);
            Set(dialogue, "bubble", bubble.GetComponent<CanvasGroup>());

            var letters = Child<LetterSystem>(systems, "LetterSystem");
            Set(letters, "icon", envelope.gameObject);
            Set(letters, "panelRoot", letterRoot.transform);

            var interactor = player.AddComponent<Interactor>();
            Set(interactor, "letters", letters);
            Set(interactor, "prompt", prompt.gameObject);
            Set(interactor, "worldCamera", cam);
            Set(interactor, "uiCanvas", ui.GetComponent<RectTransform>());
        }

        /// <summary>镜子特写：外框 272×360、画面 240×320 放在外框 (16,24)，整体 ×3 = 816×1080。</summary>
        static MirrorCloseup MirrorPanel(Transform parent)
        {
            const int s = 3;
            var root = new GameObject("MirrorCloseup", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(272 * s, 360 * s);
            // 画面中心相对外框中心：(16+120, 24+160) - (136, 180) = (0, +4)（向下）
            var face = UiImage(root.transform, "Face", Sprite(MirrorDir + "Mirror_M00.png"), new Vector2(240 * s, 320 * s), new Vector2(0, -4 * s));
            var emet = UiImage(face.transform, "EMET", Sprite(MirrorDir + "Mirror_M05_EMET_Overlay.png"), new Vector2(240 * s, 320 * s), Vector2.zero);
            emet.gameObject.SetActive(false);
            UiImage(root.transform, "Frame", Sprite(MirrorDir + "Mirror_Frame_Overlay.png"), new Vector2(272 * s, 360 * s), Vector2.zero);

            var c = root.AddComponent<MirrorCloseup>();
            Set(c, "group", root.GetComponent<CanvasGroup>());
            Set(c, "face", face);
            Set(c, "emetOverlay", emet);
            Set(c, "glitchTarget", face.rectTransform);
            SetArray(c, "open", Enumerable.Range(0, 4).Select(i => (Object)Sprite($"{MirrorDir}Mirror_M0{i}.png")).ToArray());
            SetArray(c, "blink", Enumerable.Range(0, 4).Select(i => (Object)Sprite($"{MirrorDir}Mirror_M0{i}_Blink.png")).ToArray());
            Set(c, "skeleton", Sprite(MirrorDir + "Mirror_M04.png"));
            SetArray(c, "tentacles", Enumerable.Range(0, 6).Select(i => (Object)Sprite($"{MirrorDir}Mirror_M05_Tentacles_{i:00}.png")).ToArray());
            root.SetActive(false);
            return c;
        }

        /// <summary>玻璃后面三层星空：远层暗、密、慢、几乎不随房间动；近层亮、稀、快，带手绘大星。</summary>
        static void Starfield(Transform parent, Camera cam)
        {
            var root = new GameObject("Starfield");
            root.transform.SetParent(parent, false);
            var stamps = Directory.GetFiles("Assets/Art/Sprites/Starfield", "*.png")
                .Select(p => (Object)AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\', '/'))).Where(s => s != null).ToArray();
            (int seed, float parallax, float density, float brightness, float depth, int stamps)[] layers =
            {
                (1, 0.3f, 0.005f, 0.55f, 0.04f, 0),
                (2, 0.6f, 0.0025f, 0.8f, 0.12f, 2),
                (3, 1f, 0.001f, 1f, 0.25f, 5),
            };
            for (int i = 0; i < layers.Length; i++)
            {
                var go = new GameObject($"Layer_{i}", typeof(SpriteRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(0, RoomBuilder.CanvasWorld.center.y, 0);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sortingLayerName = "Starfield";
                sr.sortingOrder = i;
                var layer = go.AddComponent<StarfieldLayer>();
                SetInt(layer, "seed", layers[i].seed);
                SetFloat(layer, "parallax", layers[i].parallax);
                SetFloat(layer, "density", layers[i].density);
                SetFloat(layer, "brightness", layers[i].brightness);
                SetFloat(layer, "depth", layers[i].depth);
                Set(layer, "viewCamera", cam);
                SetArray(layer, "stamps", stamps);
                SetInt(layer, "stampCount", layers[i].stamps);
            }
        }

        static GameObject Character(Transform parent, string name, string firstSheet, string controllerPath, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = EMETArtImport.Frames(firstSheet).FirstOrDefault();
            sr.sortingLayerName = "Characters";
            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
            return go;
        }

        static GameObject Trigger(Transform parent, string name, Vector2 floorPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = floorPos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            col.offset = new Vector2(0, size.y / 2f);
            var anchor = new GameObject("PromptAnchor").transform;
            anchor.SetParent(go.transform, false);
            anchor.localPosition = new Vector3(0, size.y + 0.25f, 0);
            return go;
        }

        // ================= Field3D：开头黑屏守则 + 结尾 mov =================
        static void AddFieldOverlays(FieldDirector director)
        {
            var canvas = MakeCanvas("Overlay", sortingOrder: 100);

            var pGroup = Group(canvas.transform, "Principle", blackBackground: true);
            var pText = MakePixelText(pGroup.transform, "PrincipleText", PrincipleSequence.DefaultText, ArtPx, TerminalGreen,
                                      PixelText.Align.Left, reserveCursor: true);
            var principle = pGroup.AddComponent<PrincipleSequence>();
            Set(principle, "text", pText);
            Set(principle, "group", pGroup.GetComponent<CanvasGroup>());
            SetBool(principle, "fadeSecondRule", true);

            var eGroup = Group(canvas.transform, "End", blackBackground: true);
            var eText = MakePixelText(eGroup.transform, "Mov", "mov", ArtPx, PaperWhite, PixelText.Align.Left, reserveCursor: true);
            var end = eGroup.AddComponent<EndSequence>();
            Set(end, "group", eGroup.GetComponent<CanvasGroup>());
            Set(end, "text", eText);

            Set(director, "principle", principle);
            Set(director, "ending", end);
        }

        // ================= Helpers =================
        static GameObject Group(Transform parent, string name, bool blackBackground = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            if (blackBackground)
            {
                var bg = go.AddComponent<Image>();
                bg.color = Color.black;
                bg.raycastTarget = false;
            }
            return go;
        }

        static PixelText MakePixelText(Transform parent, string name, string text, int scale, Color32 color,
                                       PixelText.Align align, bool reserveCursor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            go.GetComponent<RawImage>().raycastTarget = false;
            var t = go.AddComponent<PixelText>();
            var so = new SerializedObject(t);
            so.FindProperty("text").stringValue = text;
            so.FindProperty("pixelScale").intValue = scale;
            so.FindProperty("lineAlign").enumValueIndex = (int)align;
            so.FindProperty("reserveCursorCell").boolValue = reserveCursor;
            var c = so.FindProperty("color");
            c.colorValue = (Color)color;
            so.ApplyModifiedPropertiesWithoutUndo();
            t.Rebuild();
            return t;
        }

        static Image UiImage(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            img.rectTransform.anchoredPosition = pos;
            return img;
        }

        static Sprite Sprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("[Setup] missing sprite " + path);
            return s;
        }

        static void SetFloat(Object target, string field, float v) { var so = new SerializedObject(target); var p = so.FindProperty(field); if (p == null) { Debug.LogError($"[Setup] {target.GetType().Name}.{field} not found"); return; } p.floatValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
        static void SetInt(Object target, string field, int v) { var so = new SerializedObject(target); var p = so.FindProperty(field); if (p == null) { Debug.LogError($"[Setup] {target.GetType().Name}.{field} not found"); return; } p.intValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
        static void SetBool(Object target, string field, bool v) { var so = new SerializedObject(target); var p = so.FindProperty(field); if (p == null) { Debug.LogError($"[Setup] {target.GetType().Name}.{field} not found"); return; } p.boolValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
        static void SetFloats(Object target, string field, float[] v)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(field);
            p.arraySize = v.Length;
            for (int i = 0; i < v.Length; i++) p.GetArrayElementAtIndex(i).floatValue = v[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
