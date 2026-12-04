using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EMET.EditorTools
{
    /// <summary>
    /// Art import (menu EMET/Import Art; EMET/Setup Project runs it first too). Safe to run repeatedly:
    ///   1. Character sprite sheets are sliced into square frames by frame height (side = sheet height, e.g. Adam 80×80, Loew 72×72), pivot at the bottom center;
    ///   2. Animation clips and Animators are generated (Adam: Idle/Walk/Interact/Read; Loew: Idle/Walk/Talk);
    ///   3. Thin strips for extending the study (window jamb, sill, floor line) are cut from S01 into Tiles/Extension/;
    ///   4. One Tile asset per tile image (Tiles/_Tiles/);
    ///   5. Doctor material (EMET/DoctorSprite shader).
    /// </summary>
    public static class EMETArtImport
    {
        public const string CharactersDir = "Assets/Art/Sprites/Characters/";
        public const string AnimDir = "Assets/Art/Animations/";
        public const string TilesDir = "Assets/Art/Tiles/";
        public const string TileAssetDir = "Assets/Art/Tiles/_Tiles/";
        public const string ExtDir = "Assets/Art/Tiles/Extension/";
        public const string S01Path = "Assets/Art/Sprites/Props/S01_Study.png";
        public const string DoctorMaterialPath = "Assets/Art/Materials/Doctor.mat";
        public const string AdamController = AnimDir + "Adam.controller";
        public const string LoewController = AnimDir + "Loew.controller";

        // Seconds per frame. Adam's Walk matches Adam.aseprite (100 ms).
        static readonly (string sheet, float frameTime, bool loop)[] Clips =
        {
            ("Adam_Idle", 0.25f, true), ("Adam_Walk", 0.1f, true), ("Adam_Interact", 0.12f, false), ("Adam_Read", 0.3f, true),
            ("Loew_Idle", 0.28f, true), ("Loew_Walk", 0.11f, true), ("Loew_Talk", 0.16f, true),
        };

        [MenuItem("EMET/Import Art")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            SliceSheets();
            BuildClipsAndControllers();
            BuildExtensionStrips();
            BuildTiles();
            EnsureDoctorMaterial();
            AssetDatabase.SaveAssets();
            Debug.Log("[ArtImport] done");
        }

        // ---------------- 1. Slicing ----------------
        static void SliceSheets()
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            foreach (var path in Directory.GetFiles(CharactersDir, "*_Sheet.png").Select(p => p.Replace('\\', '/')))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti == null) continue;
                ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                int n = w / h;
                string baseName = Path.GetFileNameWithoutExtension(path).Replace("_Sheet", "");

                var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
                dp.InitSpriteEditorDataProvider();
                var existing = dp.GetSpriteRects();
                var byName = existing.ToDictionary(r => r.name, r => r);
                var rects = new SpriteRect[n];
                bool same = existing.Length == n;
                for (int i = 0; i < n; i++)
                {
                    string name = $"{baseName}_{i:00}";
                    var rect = new Rect(i * h, 0, h, h);
                    byName.TryGetValue(name, out var old);
                    if (old == null || old.rect != rect || old.alignment != SpriteAlignment.BottomCenter) same = false;
                    rects[i] = new SpriteRect
                    {
                        name = name,
                        rect = rect,
                        alignment = SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f),
                        spriteID = old != null ? old.spriteID : GUID.Generate(),
                    };
                }
                if (same) continue;
                dp.SetSpriteRects(rects);
                var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
                names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
                dp.Apply();
                ti.SaveAndReimport();
                Debug.Log($"[ArtImport] sliced {path} → {n} × {h}px");
            }
        }

        public static Sprite[] Frames(string sheet) =>
            AssetDatabase.LoadAllAssetsAtPath($"{CharactersDir}{sheet}_Sheet.png").OfType<Sprite>()
                .OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();

        // ---------------- 2. Animation ----------------
        static void BuildClipsAndControllers()
        {
            Directory.CreateDirectory(AnimDir);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var (sheet, frameTime, loop) in Clips)
            {
                var frames = Frames(sheet);
                if (frames.Length == 0) { Debug.LogWarning($"[ArtImport] no frames for {sheet}"); continue; }
                clips[sheet] = MakeClip(AnimDir + sheet + ".anim", frames, frameTime, loop);
            }
            if (!File.Exists(AdamController) && clips.ContainsKey("Adam_Idle")) BuildAdamController(clips);
            if (!File.Exists(LoewController) && clips.ContainsKey("Loew_Idle")) BuildLoewController(clips);
        }

        static AnimationClip MakeClip(string path, Sprite[] frames, float frameTime, bool loop)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
            clip.frameRate = 60f;
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = frames[i] };
            // Repeat the last frame at the end so it also holds for a full frameTime
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length * frameTime - 1f / 60f, value = frames[^1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var s = AnimationUtility.GetAnimationClipSettings(clip);
            s.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        const float Moving = 0.05f;

        static void BuildAdamController(Dictionary<string, AnimationClip> c)
        {
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(AdamController);
            ctrl.AddParameter("speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("interact", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("reading", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle"); idle.motion = c["Adam_Idle"];
            var walk = sm.AddState("Walk"); walk.motion = c["Adam_Walk"];
            // The out-of-control walk reuses Walk: the speed parameter (relative to normal) doubles as playback rate, so at 0.4× speed the animation slows too
            walk.speedParameterActive = true; walk.speedParameter = "speed";
            var interact = sm.AddState("Interact"); interact.motion = c["Adam_Interact"];
            var read = sm.AddState("Read"); read.motion = c["Adam_Read"];
            sm.defaultState = idle;

            Instant(idle.AddTransition(walk)).AddCondition(AnimatorConditionMode.Greater, Moving, "speed");
            Instant(walk.AddTransition(idle)).AddCondition(AnimatorConditionMode.Less, Moving, "speed");
            Instant(sm.AddAnyStateTransition(interact)).AddCondition(AnimatorConditionMode.If, 0, "interact");
            var back = interact.AddTransition(idle); back.hasExitTime = true; back.exitTime = 1f; back.duration = 0f;
            Instant(sm.AddAnyStateTransition(read)).AddCondition(AnimatorConditionMode.If, 0, "reading");
            Instant(read.AddTransition(idle)).AddCondition(AnimatorConditionMode.IfNot, 0, "reading");
            foreach (var t in sm.anyStateTransitions) t.canTransitionToSelf = false;
            EditorUtility.SetDirty(ctrl);
        }

        static void BuildLoewController(Dictionary<string, AnimationClip> c)
        {
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(LoewController);
            ctrl.AddParameter("speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("talking", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle"); idle.motion = c["Loew_Idle"];
            var walk = sm.AddState("Walk"); walk.motion = c["Loew_Walk"];
            var talk = sm.AddState("Talk"); talk.motion = c["Loew_Talk"];
            sm.defaultState = idle;

            Instant(idle.AddTransition(walk)).AddCondition(AnimatorConditionMode.Greater, Moving, "speed");
            Instant(talk.AddTransition(walk)).AddCondition(AnimatorConditionMode.Greater, Moving, "speed");
            Instant(walk.AddTransition(idle)).AddCondition(AnimatorConditionMode.Less, Moving, "speed");
            var toTalk = Instant(idle.AddTransition(talk));
            toTalk.AddCondition(AnimatorConditionMode.If, 0, "talking");
            Instant(talk.AddTransition(idle)).AddCondition(AnimatorConditionMode.IfNot, 0, "talking");
            EditorUtility.SetDirty(ctrl);
        }

        static AnimatorStateTransition Instant(AnimatorStateTransition t)
        {
            t.hasExitTime = false; t.duration = 0f; t.exitTime = 0f;
            return t;
        }

        // ---------------- 3. Extension strips (cut from S01) ----------------
        static void BuildExtensionStrips()
        {
            if (!File.Exists(S01Path)) return;
            Directory.CreateDirectory(ExtDir);
            var src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes(S01Path));
            // (output name, S01 x, S01 y (top-down), width, height, height to repeat vertically to)
            Crop(src, "Ext_JambStrip", 118, 20, 15, 1, 16);   // window jamb + wall strip, extends upward
            Crop(src, "Ext_Sill", 300, 143, 16, 5, 5);        // sill + skirting, extends right
            Crop(src, "Ext_FloorLine", 0, 146, 16, 2, 2);     // floor line, extends left
            Object.DestroyImmediate(src);
        }

        static void Crop(Texture2D s01, string name, int x, int yDown, int w, int h, int outH)
        {
            string path = ExtDir + name + ".png";
            var tex = new Texture2D(w, outH, TextureFormat.RGBA32, false);
            for (int oy = 0; oy < outH; oy++)
            {
                int row = yDown + (oy % h);                   // top-down
                int srcY = s01.height - 1 - row;
                int dstY = outH - 1 - oy;
                for (int ox = 0; ox < w; ox++) tex.SetPixel(ox, dstY, s01.GetPixel(x + ox, srcY));
            }
            tex.Apply();
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(bytes)) return;
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        // ---------------- 4. Tile assets ----------------
        static void BuildTiles()
        {
            Directory.CreateDirectory(TileAssetDir);
            foreach (var dir in new[] { "Bookshelf", "Window", "Floor", "Wall", "Hull" })
            {
                if (!Directory.Exists(TilesDir + dir)) continue;
                foreach (var png in Directory.GetFiles(TilesDir + dir, "*.png").Select(p => p.Replace('\\', '/')))
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
                    if (sprite == null) continue;
                    string path = TileAssetDir + Path.GetFileNameWithoutExtension(png) + ".asset";
                    var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                    tile.sprite = sprite;
                    tile.colliderType = Tile.ColliderType.None;
                    EditorUtility.SetDirty(tile);
                }
            }
        }

        public static Tile LoadTile(string name) => AssetDatabase.LoadAssetAtPath<Tile>(TileAssetDir + name + ".asset");

        // ---------------- 5. Materials ----------------
        static void EnsureDoctorMaterial()
        {
            if (File.Exists(DoctorMaterialPath)) return;
            var shader = Shader.Find("EMET/DoctorSprite");
            if (shader == null) { Debug.LogWarning("[ArtImport] EMET/DoctorSprite shader not found"); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(DoctorMaterialPath));
            AssetDatabase.CreateAsset(new Material(shader) { name = "Doctor" }, DoctorMaterialPath);
        }
    }
}
