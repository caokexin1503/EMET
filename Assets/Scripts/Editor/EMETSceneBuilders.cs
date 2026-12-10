using System.IO;
using System.Linq;
using TMPro;
using EMET.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EMET.EditorTools
{
    /// <summary>Builds the three scenes (called by EMET/Setup Project and EMET/Rebuild Scenes).</summary>
    public static partial class EMETProjectSetup
    {
        const string UiDir = "Assets/Art/Sprites/UI/";
        const string MirrorDir = "Assets/Art/Sprites/UI/Mirror/";
        const int ArtPx = 6;          // UI reference resolution 1920×1080 ÷ 320×180

        public static readonly Color32 PaperWhite = new Color32(244, 241, 230, 255);
        public static readonly Color32 PaleStar = new Color32(201, 214, 234, 255);
        public static readonly Color32 TerminalGreen = new Color32(79, 209, 139, 255);
        public static readonly Color32 Dust = new Color32(154, 154, 150, 255);

        // ================= Boot: title → notice screen → black-screen principle =================
        static void BuildBoot()
        {
            var cam = MakeCamera("Main Camera", orthographic: true, rendererIndex: 0);
            cam.backgroundColor = Color.black;
            cam.clearFlags = CameraClearFlags.SolidColor;
            var canvas = MakeCanvas("UI");

            // --- Title ---
            var title = Group(canvas.transform, "Title");
            var logo = new GameObject("Logo", typeof(RectTransform));
            logo.transform.SetParent(title.transform, false);
            ((RectTransform)logo.transform).anchoredPosition = new Vector2(0, 110);

            // [E] keycap 24×24 → ×6; MET in the pixel font ×18 (1 glyph pixel = 3 art pixels, about the keycap's height)
            const int metScale = 18;
            int metW = (3 * PixelFont.Advance - 1 + 2) * metScale;            // 3 glyphs + 1px margin each side
            int keyW = 24 * ArtPx, gap = ArtPx;
            float left = -(keyW + gap + metW) / 2f;
            var keycap = UiImage(logo.transform, "Keycap_E", Sprite(UiDir + "UI_Keycap_E.png"), new Vector2(keyW, keyW),
                                 new Vector2(left + keyW / 2f, 0));
            var met = MakePixelText(logo.transform, "MET", "MET", metScale, PaperWhite, PixelText.Align.Left, reserveCursor: false);
            // Glyphs only use the first 8 of 11 rows: shift down 1 glyph pixel to center visually with the keycap
            met.rectTransform.anchoredPosition = new Vector2(left + keyW + gap + metW / 2f, -metScale);

            var beginText = MakePixelText(title.transform, "BEGIN", "  BEGIN  ", ArtPx, Dust, PixelText.Align.Left, reserveCursor: false);
            beginText.rectTransform.anchoredPosition = new Vector2(0, -170);
            beginText.GetComponent<RawImage>().raycastTarget = true;
            var beginButton = beginText.gameObject.AddComponent<PixelButton>();

            // --- Notice screen ---
            var notice = Group(canvas.transform, "Notice");
            var noticeText = MakePixelText(notice.transform, "NoticeText", "", ArtPx, PaleStar, PixelText.Align.Center, reserveCursor: false);
            noticeText.rectTransform.anchoredPosition = new Vector2(0, 60);
            var cont = MakePixelText(notice.transform, "Continue", "[E]", ArtPx, Dust, PixelText.Align.Center, reserveCursor: false);
            cont.rectTransform.anchoredPosition = new Vector2(0, -250);

            // --- Black-screen principle ---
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
            Set(flow, "inkJson", AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath));
            MakeEventSystem();
        }

        // ================= Ship2D: the study =================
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

            // Protagonist Adam (frame size taken from the sprite sheet, pivot at the feet), floor line at y = 0
            var player = Character(world.transform, "Adam", "Adam_Idle", EMETArtImport.AdamController, new Vector2(-4f, 0f));
            var rb = player.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var box = player.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            // Collider follows the sprite's real height: 1 unit wide, height = frame height (new sprite sizes need no change here)
            var frameH = player.GetComponent<SpriteRenderer>().sprite != null ? player.GetComponent<SpriteRenderer>().sprite.bounds.size.y : 2f;
            box.size = new Vector2(1f, frameH); box.offset = new Vector2(0, frameH / 2f);
            var pc = player.AddComponent<PlayerController2D>();
            Set(pc, "animator", player.GetComponent<Animator>());
            Set(pc, "spriteRenderer", player.GetComponent<SpriteRenderer>());
            var playerHead = Anchor(player.transform, "Head", frameH);

            // Doctor Loew, appears only at minute 5, stands left of center (in front of the bookshelf), does not follow the protagonist
            var doctor = Character(world.transform, "Loew", "Loew_Idle", EMETArtImport.LoewController, new Vector2(-7.5f, 0f));
            var dsr = doctor.GetComponent<SpriteRenderer>();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(EMETArtImport.DoctorMaterialPath);
            if (mat != null) dsr.sharedMaterial = mat;
            var df = doctor.AddComponent<DoctorFollower>();
            Set(df, "player", pc);
            Set(df, "spriteRenderer", dsr);
            Set(df, "animator", doctor.GetComponent<Animator>());
            // Talking to the doctor with E: trigger area + Kinematic rigidbody
            var drb = doctor.AddComponent<Rigidbody2D>();
            drb.bodyType = RigidbodyType2D.Kinematic;
            var dbox = doctor.AddComponent<BoxCollider2D>();
            dbox.isTrigger = true;
            float doctorH = dsr.sprite != null ? dsr.sprite.bounds.size.y : 2f;
            dbox.size = new Vector2(1f, doctorH); dbox.offset = new Vector2(0, doctorH / 2f);
            var doctorHead = Anchor(doctor.transform, "Head", doctorH);
            Set(df, "promptAnchor", Anchor(doctor.transform, "PromptAnchor", doctorH + 0.25f));

            // Interactables: positions in S01 pixels
            var mirrorGo = Trigger(world.transform, "Mirror", RoomBuilder.World(158, 0), new Vector2(2.5f, 4f));
            var mirror = mirrorGo.AddComponent<Mirror>();
            Set(mirror, "promptAnchor", mirrorGo.transform.Find("PromptAnchor"));
            Set(mirror, "player", player.transform);
            // Reflection in the mirror: clipped to the mirror surface (S01 x 143–171, y 74–133), drawn over S01
            var glassMin = RoomBuilder.World(143, 134);
            var glassMax = RoomBuilder.World(172, 74);
            var glassRect = Rect.MinMaxRect(glassMin.x, glassMin.y, glassMax.x, glassMax.y);
            var reflGo = new GameObject("MirrorReflection", typeof(SpriteRenderer));
            reflGo.transform.SetParent(world.transform, false);
            var reflSr = reflGo.GetComponent<SpriteRenderer>();
            reflSr.sortingLayerName = "RoomWall";
            reflSr.sortingOrder = 1;
            var refl = reflGo.AddComponent<MirrorReflection>();
            Set(refl, "source", player.GetComponent<SpriteRenderer>());
            SetRect(refl, "glass", glassRect);
            SetRect(mirror, "glass", glassRect);
            var shelfGo = Trigger(world.transform, "Bookshelf", RoomBuilder.World(60, 0), new Vector2(6f, 4f));
            Set(shelfGo.AddComponent<InkInteractable>(), "promptAnchor", shelfGo.transform.Find("PromptAnchor"));
            // Zooming out reveals more bookshelves on the left: every level's walkable range has books to browse (same bookshelf knot, content varies by phase)
            foreach (var sx in new[] { -60, -200, -360, -540, -720 })
            {
                var more = Trigger(world.transform, $"Bookshelf_{-sx}", RoomBuilder.World(sx, 0), new Vector2(4f, 4f));
                Set(more.AddComponent<InkInteractable>(), "promptAnchor", more.transform.Find("PromptAnchor"));
            }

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
            SetArray(glass, "shardSprites", Enumerable.Range(0, 4)
                .Select(i => (Object)AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/VFX/GlassShatter/Shard_{i}.png")).Where(x => x != null).ToArray());

            // Confiner bounds per level: 6x frames S01 exactly, 1x is exactly the whole 1920×1080 canvas; no vertical margin (the camera only follows horizontally)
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
            // Vertical is locked by each level's Confiner bounds (bounds height = view height); this offset only affects how horizontal following feels
            composer.TargetOffset = new Vector3(0, 1.5f, 0);
            var confiner = vcamGo.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = colliders[0];

            // --- World → RenderTexture → screen ---
            var screen = MakeCanvas("ScreenOutput", sortingOrder: -100);
            var raw = new GameObject("WorldRT", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(screen.transform, false);
            Stretch(raw.rectTransform);
            raw.raycastTarget = false;
            FrameCrack(screen.transform, systems);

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
            Set(mirror, "screen", zoom);
            Set(glass, "screen", zoom);

            var fx = Child<PixelFXController>(systems, "PixelFX");
            Set(fx, "player", pc);
            Set(fx, "zoom", zoom);

            // --- UI (does not shrink with zoom-out) ---
            var ui = MakeCanvas("UI", sortingOrder: 10);
            var prompt = MakePixelText(ui.transform, "Prompt_E", "[E]", ArtPx, TerminalGreen, PixelText.Align.Left, reserveCursor: false);
            var promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
            var promptFade = prompt.gameObject.AddComponent<EmetFadeTarget>();
            Set(promptFade, "group", promptGroup);

            var bubble = new GameObject("DialogueBubble", typeof(RectTransform), typeof(CanvasGroup));
            bubble.transform.SetParent(ui.transform, false);
            ((RectTransform)bubble.transform).anchoredPosition = new Vector2(0, 320);
            var bubbleBg = UiImage(bubble.transform, "Background", null, new Vector2(600, 90), Vector2.zero);
            bubbleBg.color = new Color(0.05f, 0.05f, 0.09f, 0.82f);
            var line = MakeText(bubble.transform, "Line", "", Vector2.zero, 34);
            line.rectTransform.sizeDelta = new Vector2(900, 200);
            line.textWrappingMode = TextWrappingModes.Normal;
            // Small tail under the bubble (two stepped blocks: 18×6 + 6×6) pointing at the speaker; no doctor portrait anymore (PhilC 2026-12-04)
            var tail = UiImage(bubble.transform, "Tail", null, new Vector2(18, 6), Vector2.zero);
            tail.color = bubbleBg.color;
            var tailTip = UiImage(tail.transform, "Tip", null, new Vector2(6, 6), new Vector2(0, -6));
            tailTip.color = bubbleBg.color;
            tail.transform.SetAsFirstSibling();

            // Top-left letter icon (16×16 → ×6)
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
            envelope.gameObject.AddComponent<CanvasGroup>();
            envelope.gameObject.SetActive(false);

            // Top-left timer (1 second = 1 ship year) and the "how many years have passed" hint
            var counter = MakeText(ui.transform, "PlaytimeCounter", "0s", Vector2.zero, 28);
            counter.alignment = TMPro.TextAlignmentOptions.Left;
            var counterRt = counter.rectTransform;
            counterRt.anchorMin = counterRt.anchorMax = counterRt.pivot = new Vector2(0, 1);
            counterRt.anchoredPosition = new Vector2(150, -40);
            var yearHint = MakeText(ui.transform, "YearHint", "", Vector2.zero, 26);
            yearHint.alignment = TMPro.TextAlignmentOptions.TopLeft;
            var hintRt = yearHint.rectTransform;
            hintRt.anchorMin = hintRt.anchorMax = hintRt.pivot = new Vector2(0, 1);
            hintRt.anchoredPosition = new Vector2(150, -84);
            hintRt.sizeDelta = new Vector2(900, 160);

            var letterRoot = new GameObject("LetterPanelRoot", typeof(RectTransform));
            letterRoot.transform.SetParent(ui.transform, false);
            Stretch((RectTransform)letterRoot.transform);
            var letterPanels = new Object[4];
            for (int i = 0; i < 4; i++) letterPanels[i] = LetterPanel(letterRoot.transform, (LetterStyle)i);

            var closeup = MirrorPanel(ui.transform);
            Set(mirror, "closeup", closeup);

            var dialogue = Child<DialogueRunner>(systems, "DialogueRunner");
            Set(dialogue, "inkJson", AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath));
            Set(dialogue, "text", line);
            Set(dialogue, "bubble", bubble.GetComponent<CanvasGroup>());
            Set(dialogue, "worldCamera", cam);
            Set(dialogue, "uiCanvas", ui.GetComponent<RectTransform>());
            Set(dialogue, "playerHead", playerHead);
            Set(dialogue, "doctorHead", doctorHead);
            Set(dialogue, "bubbleBackground", bubbleBg);
            Set(dialogue, "bubbleTail", tail);

            var hud = Child<PlaytimeHUD>(systems, "PlaytimeHUD");
            Set(hud, "inkJson", AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath));
            Set(hud, "counter", counter);
            Set(hud, "hint", yearHint);

            var ambient = Child<AmbientLines>(systems, "AmbientLines");
            Set(ambient, "player", pc);

            var audio = Child<AudioDirector>(systems, "AudioDirector");
            Set(audio, "player", pc);
            WireAudio(audio);

            var letters = Child<LetterSystem>(systems, "LetterSystem");
            Set(letters, "icon", envelope.gameObject);
            SetArray(letters, "stylePanels", letterPanels);
            Set(letters, "inkJson", AssetDatabase.LoadAssetAtPath<TextAsset>(InkJsonPath));

            var interactor = player.AddComponent<Interactor>();
            Set(interactor, "letters", letters);
            Set(interactor, "prompt", prompt.gameObject);
            Set(interactor, "worldCamera", cam);
            Set(interactor, "uiCanvas", ui.GetComponent<RectTransform>());
            Set(interactor, "animator", player.GetComponent<Animator>());
        }

        static Transform Anchor(Transform parent, string name, float y)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(0, y, 0);
            return t;
        }

        // ================= Letter panels: 4 styles =================
        static readonly Color32 ArchiveInk = new Color32(0x2B, 0x21, 0x18, 0xFF);
        static readonly Color32 ManuscriptInk = new Color32(0x1F, 0x2A, 0x44, 0xFF);
        static readonly Color32 CorruptInk = new Color32(0x3A, 0x10, 0x10, 0xFF);

        /// <summary>
        /// Full-screen letter: dim backdrop + paper (1320×960) + header / body / "[E]" prompt. Paper texture tiled at ×6 (1 art pixel = 6 reference pixels).
        /// PLACEHOLDER: no handwriting font yet for the manuscripts and the garbled letter; italic TMP default font for now.
        /// </summary>
        static LetterView LetterPanel(Transform parent, LetterStyle style)
        {
            var root = new GameObject($"Letter_{style}", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Stretch((RectTransform)root.transform);
            var dim = root.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.88f);
            dim.raycastTarget = false;

            Sprite paperSprite = style switch
            {
                LetterStyle.ArchiveReport => Sprite("Assets/Art/Sprites/UI/Letters/Paper_Archival.png"),
                LetterStyle.Manuscript => Sprite("Assets/Art/Sprites/UI/Letters/Paper_Letter.png"),
                LetterStyle.Corrupted => Sprite("Assets/Art/Sprites/UI/Letters/Paper_Letter.png"),
                _ => null,
            };
            var paper = UiImage(root.transform, "Paper", paperSprite, new Vector2(1320, 960), Vector2.zero);
            if (paperSprite != null)
            {
                paper.type = Image.Type.Tiled;
                paper.pixelsPerUnitMultiplier = 100f / (RoomBuilder.PPU * ArtPx);
                paper.color = style == LetterStyle.Corrupted ? new Color(0.78f, 0.74f, 0.72f) : Color.white;
            }
            else paper.color = new Color32(0x05, 0x0A, 0x07, 0xFF);   // system log: black background

            Color ink = style switch
            {
                LetterStyle.SystemLog => (Color)TerminalGreen,
                LetterStyle.ArchiveReport => (Color)ArchiveInk,
                LetterStyle.Manuscript => (Color)ManuscriptInk,
                _ => (Color)CorruptInk,
            };

            var header = MakeText(paper.transform, "Header", "", Vector2.zero, 26);
            var hrt = header.rectTransform;
            hrt.anchorMin = new Vector2(0, 1); hrt.anchorMax = new Vector2(1, 1); hrt.pivot = new Vector2(0.5f, 1);
            hrt.offsetMin = new Vector2(80, -100); hrt.offsetMax = new Vector2(-80, -40);
            header.alignment = TMPro.TextAlignmentOptions.TopLeft;
            header.color = style == LetterStyle.SystemLog ? (Color)Dust : ink;

            var body = MakeText(paper.transform, "Body", "", Vector2.zero, 30);
            var brt = body.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(80, 90); brt.offsetMax = new Vector2(-80, -120);
            body.alignment = TMPro.TextAlignmentOptions.TopLeft;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 18; body.fontSizeMax = 32;
            body.paragraphSpacing = 14;
            body.color = ink;

            var footer = MakeText(paper.transform, "Footer", "[E]", Vector2.zero, 24);
            var frt = footer.rectTransform;
            frt.anchorMin = frt.anchorMax = frt.pivot = new Vector2(1, 0);
            frt.anchoredPosition = new Vector2(-60, 30);
            frt.sizeDelta = new Vector2(200, 50);
            footer.alignment = TMPro.TextAlignmentOptions.BottomRight;
            footer.color = style == LetterStyle.SystemLog ? (Color)Dust : ink;

            if (style == LetterStyle.ArchiveReport)
            {
                var seal = UiImage(paper.transform, "Seal", Sprite(UiDir + "UI_Stamp_Seal.png"), new Vector2(32 * ArtPx, 32 * ArtPx), Vector2.zero);
                var srt = seal.rectTransform;
                srt.anchorMin = srt.anchorMax = new Vector2(1, 0);
                srt.anchoredPosition = new Vector2(-220, 150);
                srt.localRotation = Quaternion.Euler(0, 0, -12f);
                seal.color = new Color(1, 1, 1, 0.8f);
            }

            var view = root.AddComponent<LetterView>();
            SetInt(view, "style", (int)style);
            Set(view, "header", header);
            Set(view, "body", body);
            Set(view, "footer", footer);
            SetFloat(view, "charsPerSecond", style == LetterStyle.SystemLog ? 90f : 0f);
            SetFloat(view, "corruptRatio", style == LetterStyle.Corrupted ? 0.06f : 0f);
            SetFloat(view, "jitter", style == LetterStyle.Corrupted ? 6f : 0f);
            SetFloat(view, "tiltPerLetter", style == LetterStyle.Manuscript ? 0.5f : 0f);
            root.SetActive(false);
            return view;
        }

        /// <summary>Frame cracks: full screen, above the world image and below the UI. The mask is tinted void color with the bright edges on top.</summary>
        static void FrameCrack(Transform screen, GameObject systems)
        {
            var mask = UiImage(screen, "FrameCrack_Mask", null, Vector2.zero, Vector2.zero);
            Stretch(mask.rectTransform);
            var edge = UiImage(screen, "FrameCrack_Edge", null, Vector2.zero, Vector2.zero);
            Stretch(edge.rectTransform);
            var overlay = Child<FrameCrackOverlay>(systems, "FrameCrack");
            Set(overlay, "mask", mask);
            Set(overlay, "edge", edge);
            SetArray(overlay, "maskStages", Enumerable.Range(0, 3).Select(i => (Object)AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/VFX/FrameCrack/FrameCrack_mask_{i}.png")).ToArray());
            SetArray(overlay, "edgeStages", Enumerable.Range(0, 3).Select(i => (Object)AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/VFX/FrameCrack/FrameCrack_edge_{i}.png")).ToArray());
        }

        /// <summary>Wire final audio if present (Assets/Audio/...); otherwise leave empty and synthesized placeholders are used at runtime.</summary>
        static void WireAudio(AudioDirector audio)
        {
            AudioClip Clip(string pathNoExt)
            {
                foreach (var ext in new[] { ".wav", ".ogg", ".mp3", ".aif" })
                {
                    var c = AssetDatabase.LoadAssetAtPath<AudioClip>(pathNoExt + ext);
                    if (c != null) return c;
                }
                return null;
            }
            var so = new SerializedObject(audio);
            var music = so.FindProperty("music");
            var tracks = new[] { "ambient_gentle", "ambient_sermon", "ambient_fanatic", "ambient_gloomy", "doubt" };
            music.arraySize = tracks.Length;
            for (int i = 0; i < tracks.Length; i++)
            {
                var el = music.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("name").stringValue = tracks[i];
                el.FindPropertyRelative("clip").objectReferenceValue = Clip("Assets/Audio/Music/" + tracks[i]);
            }
            void One(string field, string path) => so.FindProperty(field).objectReferenceValue = Clip(path);
            One("shipHum", "Assets/Audio/Ambience/ship_hum");
            One("letterChime", "Assets/Audio/UI/letter_chime");
            One("swallowedClick", "Assets/Audio/UI/click");
            One("typeTick", "Assets/Audio/UI/type");
            One("glassCrack", "Assets/Audio/SFX/glass_crack");
            One("glassShatter", "Assets/Audio/SFX/glass_shatter");
            One("doctorVanish", "Assets/Audio/SFX/doctor_vanish");
            One("breathing", "Assets/Audio/SFX/breathing");
            var steps = Enumerable.Range(1, 6).Select(i => Clip($"Assets/Audio/Footsteps/wood_{i:00}")).Where(c => c != null).ToArray();
            var sp = so.FindProperty("footstepsWood");
            sp.arraySize = steps.Length;
            for (int i = 0; i < steps.Length; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = steps[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Mirror close-up: frame 272×360, picture 240×320 at (16,24) in the frame, all ×3 = 816×1080.</summary>
        static MirrorCloseup MirrorPanel(Transform parent)
        {
            const int s = 3;
            var root = new GameObject("MirrorCloseup", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(272 * s, 360 * s);
            // Picture center relative to frame center: (16+120, 24+160) - (136, 180) = (0, +4) (downward)
            var face = UiImage(root.transform, "Face", Sprite(MirrorDir + "Mirror_M00.png"), new Vector2(240 * s, 320 * s), new Vector2(0, -4 * s));
            var emet = UiImage(face.transform, "EMET", Sprite(MirrorDir + "Mirror_M05_EMET_Overlay.png"), new Vector2(240 * s, 320 * s), Vector2.zero);
            emet.gameObject.SetActive(false);
            UiImage(root.transform, "Frame", Sprite(MirrorDir + "Mirror_Frame_Overlay.png"), new Vector2(272 * s, 360 * s), Vector2.zero);

            var c = root.AddComponent<MirrorCloseup>();
            Set(c, "group", root.GetComponent<CanvasGroup>());
            Set(c, "face", face);
            Set(c, "mosaicShader", AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/UIMosaic.shader"));
            Set(c, "emetOverlay", emet);
            Set(c, "glitchTarget", face.rectTransform);
            SetArray(c, "open", Enumerable.Range(0, 4).Select(i => (Object)Sprite($"{MirrorDir}Mirror_M0{i}.png")).ToArray());
            SetArray(c, "blink", Enumerable.Range(0, 4).Select(i => (Object)Sprite($"{MirrorDir}Mirror_M0{i}_Blink.png")).ToArray());
            Set(c, "skeleton", Sprite(MirrorDir + "Mirror_M04.png"));
            SetArray(c, "tentacles", Enumerable.Range(0, 6).Select(i => (Object)Sprite($"{MirrorDir}Mirror_M05_Tentacles_{i:00}.png")).ToArray());
            root.SetActive(false);
            return c;
        }

        /// <summary>
        /// Starfield behind the glass (PhilC 2026-12-04: depth, glowing stars, a continuous milky way), far to near:
        ///   milky way band (almost static) → far layer of small dim dense stars → middle layer + hand-drawn accents → bright stars with halos → near layer of large 2×2 bright stars (most parallax, fastest drift).
        /// </summary>
        static void Starfield(Transform parent, Camera cam)
        {
            var root = new GameObject("Starfield");
            root.transform.SetParent(parent, false);
            var stamps = Directory.GetFiles("Assets/Art/Sprites/Starfield", "*.png")
                .Select(p => (Object)AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\', '/'))).Where(s => s != null).ToArray();
            (string name, StarfieldLayer.Kind kind, int seed, float parallax, float density, float brightness, float depth, int stamps, int tile, int starPx)[] layers =
            {
                ("MilkyWay", StarfieldLayer.Kind.MilkyWay, 7, 0.12f, 0f, 0.95f, 0.02f, 0, 2048, 1),
                ("Far", StarfieldLayer.Kind.Stars, 1, 0.3f, 0.006f, 0.5f, 0.04f, 0, 256, 1),
                ("Mid", StarfieldLayer.Kind.Stars, 2, 0.6f, 0.0025f, 0.8f, 0.12f, 2, 256, 1),
                ("Glow", StarfieldLayer.Kind.Glow, 4, 0.8f, 0f, 1f, 0.18f, 0, 384, 1),
                ("Near", StarfieldLayer.Kind.Stars, 3, 1.6f, 0.0008f, 1f, 0.35f, 4, 256, 2),
            };
            for (int i = 0; i < layers.Length; i++)
            {
                var L = layers[i];
                var go = new GameObject($"Layer_{i}_{L.name}", typeof(SpriteRenderer));
                go.transform.SetParent(root.transform, false);
                bool band = L.kind == StarfieldLayer.Kind.MilkyWay;
                go.transform.position = new Vector3(0, RoomBuilder.CanvasWorld.center.y, 0);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sortingLayerName = "Starfield";
                sr.sortingOrder = i;
                var layer = go.AddComponent<StarfieldLayer>();
                SetEnum(layer, "kind", (int)L.kind);
                SetInt(layer, "seed", L.seed);
                SetInt(layer, "tileSize", L.tile);
                SetInt(layer, "starPixels", L.starPx);
                SetInt(layer, "glowCount", 5);
                SetBool(layer, "lockY", false);   // milky way follows the camera: stays across the middle of the window after zooming out
                SetInt(layer, "bandHeight", 320);
                SetFloat(layer, "parallax", L.parallax);
                SetFloat(layer, "density", L.density);
                SetFloat(layer, "brightness", L.brightness);
                SetFloat(layer, "depth", L.depth);
                Set(layer, "viewCamera", cam);
                SetArray(layer, "stamps", stamps);
                SetInt(layer, "stampCount", L.stamps);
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

        // ================= Field3D: black-screen principle at the start + mov at the end =================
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
        static void SetRect(Object o, string field, Rect value)
        {
            var so = new SerializedObject(o);
            so.FindProperty(field).rectValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(Object o, string field, int value)
        {
            var so = new SerializedObject(o);
            so.FindProperty(field).enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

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
