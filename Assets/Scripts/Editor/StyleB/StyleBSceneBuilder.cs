using System.IO;
using System.Linq;
using EMET.StyleB;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

namespace EMET.EditorTools.StyleB
{
    /// <summary>
    /// Builds the self-contained style-B scene Assets/Scenes/Field3D_StyleB.unity — the scripted walk-to-liftoff
    /// ending (StyleBSequence) — and its materials in Assets/Art/Materials/StyleB/. Touches no other scene or setting.
    /// Menu: EMET > Build Field3D StyleB Test.
    /// Batch: -executeMethod EMET.EditorTools.StyleB.StyleBSceneBuilder.Build  (then .Capture for a PNG, no -nographics).
    /// </summary>
    public static class StyleBSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Field3D_StyleB.unity";
        const string MatDir = "Assets/Art/Materials/StyleB/";
        const string ModelDir = "Assets/Art/Models/Field/";
        const string CapturePath = "ArtSource/work/3D_Style/unity_check.png";
        const int Renderer3D = 1;   // UniversalRP.asset renderer list: 0 = 2D, 1 = 3D
        const int UILayer = 5;

        [MenuItem("EMET/Build Field3D StyleB Test")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build()
        {
            // Vertex colours are the EMET 24 asset colours; _BaseColor tints them toward the Blender test materials
            // of style_B.png (road dirt, field ground, wheat, concrete). _SunScale stands in for shadows: with the
            // sun 7° up, the wheat shades the road and the ground and most of the wheat itself.
            var solid = Mat("SB_Solid", "EMET/StyleB/FieldLit", m => Lit(m, CullMode.Back, new Color(1.45f, 1.45f, 1.45f), 0.65f));
            var twoSided = Mat("SB_TwoSided", "EMET/StyleB/FieldLit", m => Lit(m, CullMode.Off, Color.white, 1f));
            var roadMat = Mat("SB_Road", "EMET/StyleB/FieldLit", m => Lit(m, CullMode.Back, new Color(1.19f, 0.82f, 0.55f), 0.15f));
            var groundMat = Mat("SB_Ground", "EMET/StyleB/FieldLit", m => Lit(m, CullMode.Back, new Color(0.61f, 0.58f, 0.89f), 0.3f));
            var vergeMat = Mat("SB_Verge", "EMET/StyleB/FieldLit", m => Lit(m, CullMode.Back, new Color(1.67f, 2.1f, 4.5f), 0.15f));
            var wheat = Mat("SB_Wheat", "EMET/StyleB/FieldLit", m => { Lit(m, CullMode.Off, new Color(1.5f, 1.75f, 1.9f), 0.3f); m.SetFloat("_WindAmp", 0.06f); });
            var sky = Mat("SB_Sky", "EMET/StyleB/FieldSky", m => m.SetFloat("_SunDisc", 1f));
            var palette = Mat("SB_PalettePresent", "EMET/StyleB/PalettePresent", m => m.SetFloat("_DitherAmount", 22f));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var atmo = new GameObject("Atmosphere").AddComponent<StyleBAtmosphere>();
            atmo.Apply();

            // Runner rig + first-person camera
            var rig = new GameObject("Runner");
            var runner = rig.AddComponent<StyleBRunner>();
            var head = new GameObject("FirstPersonCamera") { tag = "MainCamera" };
            head.transform.SetParent(rig.transform, false);
            head.transform.localPosition = new Vector3(0, 1.7f, 0);
            head.transform.localRotation = Quaternion.Euler(2.5f, 0, 0);
            var cam = head.AddComponent<Camera>();
            cam.cullingMask = ~(1 << UILayer);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(70f, 16f / 9f);
            var camData = head.AddComponent<UniversalAdditionalCameraData>();
            camData.SetRenderer(Renderer3D);
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            camData.renderShadows = false;
            camData.requiresDepthOption = CameraOverrideOption.Off;
            camData.requiresColorOption = CameraOverrideOption.Off;
            Set(runner, "head", head.transform);

            // Screen: a camera that clears to black (letterbox) and draws the canvas (Screen Space - Camera, so a capture
            // can render it into a texture): the 480x270 frame, the "move forward" line and the white overlay.
            var display = new GameObject("DisplayCamera").AddComponent<Camera>();
            display.cullingMask = 1 << UILayer;
            display.orthographic = true;
            display.nearClipPlane = 0.01f;
            display.farClipPlane = 10f;
            display.clearFlags = CameraClearFlags.SolidColor;
            display.backgroundColor = Color.black;
            display.depth = -100;
            display.gameObject.AddComponent<UniversalAdditionalCameraData>().SetRenderer(Renderer3D);

            var canvasGo = new GameObject("Screen", typeof(Canvas), typeof(CanvasScaler)) { layer = UILayer };
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = display;
            canvas.planeDistance = 1f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var rawGo = new GameObject("Frame480x270", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)) { layer = UILayer };
            rawGo.transform.SetParent(canvasGo.transform, false);
            var rt = rawGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var raw = rawGo.GetComponent<RawImage>();
            raw.raycastTarget = false;
            var fit = rawGo.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;

            // "move forward": one small, clean line, centred low on the 16:9 frame
            var promptGo = new GameObject("Prompt", typeof(RectTransform), typeof(CanvasGroup)) { layer = UILayer };
            promptGo.transform.SetParent(rawGo.transform, false);
            var prt = promptGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0, 0.17f); prt.anchorMax = new Vector2(1, 0.17f);
            prt.sizeDelta = new Vector2(0, 60);
            var promptGroup = promptGo.GetComponent<CanvasGroup>();
            promptGroup.alpha = 0;
            promptGroup.interactable = promptGroup.blocksRaycasts = false;
            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = UILayer };
            textGo.transform.SetParent(promptGo.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            var text = textGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = "move forward";
            text.fontSize = 26;
            text.characterSpacing = 12;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.97f, 0.92f, 0.92f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;

            // full-screen white for the end (covers the letterbox too)
            var whiteGo = new GameObject("WhiteOverlay", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)) { layer = UILayer };
            whiteGo.transform.SetParent(canvasGo.transform, false);
            var wrt = whiteGo.GetComponent<RectTransform>();
            wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one; wrt.offsetMin = wrt.offsetMax = Vector2.zero;
            whiteGo.GetComponent<Image>().color = Color.white;
            whiteGo.GetComponent<Image>().raycastTarget = false;
            var whiteGroup = whiteGo.GetComponent<CanvasGroup>();
            whiteGroup.alpha = 0;
            whiteGroup.interactable = whiteGroup.blocksRaycasts = false;

            var pixel = new GameObject("PixelOutput").AddComponent<StyleBPixelOutput>();
            Set(pixel, "cam", cam);
            Set(pixel, "output", raw);
            Set(pixel, "paletteMaterial", palette);
            pixel.quantize = false;

            // World
            var world = new GameObject("World").AddComponent<StyleBWorld>();
            Set(world, "runner", runner);
            Set(world, "viewCamera", head.transform);
            Set(world, "solid", solid);
            Set(world, "twoSided", twoSided);
            Set(world, "wheat", wheat);
            Set(world, "roadMaterial", roadMat);
            Set(world, "groundMaterial", groundMat);
            // Road_Segment submeshes: road surface + ruts keep SB_Road, the verges (Wheat Dark) get SB_Verge
            var roadMesh = MeshOf("Road_Segment");
            if (roadMesh != null)
                SetArray(world, "roadSubmeshMaterials", Enumerable.Range(0, roadMesh.subMeshCount)
                    .Select(i => (Object)(IsVerge(roadMesh, i) ? vergeMat : roadMat)).ToArray());
            Set(world, "road", MeshOf("Road_Segment"));
            Set(world, "ground", MeshOf("Ground_Tile"));
            Set(world, "pole", MeshOf("Pole_Utility"));
            Set(world, "wireSpan", MeshOf("Pole_WireSpan"));
            Set(world, "car", MeshOf("Car_Rusted"));
            Set(world, "overpass", MeshOf("Overpass_Broken"));
            SetArray(world, "towers", MeshOf("Ruin_Tower_A"), MeshOf("Ruin_Tower_B"), MeshOf("Ruin_Tower_C"));
            SetArray(world, "debris", MeshOf("Debris_Chunk_A"), MeshOf("Debris_Chunk_B"), MeshOf("Debris_Chunk_C"), MeshOf("Debris_Chunk_D"));
            SetArray(world, "wheatLod0", MeshOf("Wheat_Clump_A", "_LOD0"), MeshOf("Wheat_Clump_B", "_LOD0"), MeshOf("Wheat_Clump_C", "_LOD0"));
            SetArray(world, "wheatLod1", MeshOf("Wheat_Clump_A", "_LOD1"), MeshOf("Wheat_Clump_B", "_LOD1"), MeshOf("Wheat_Clump_C", "_LOD1"));

            // The scripted ending: every timing and speed is on this component
            var seq = new GameObject("Sequence").AddComponent<StyleBSequence>();
            Set(seq, "runner", runner);
            Set(seq, "atmosphere", atmo);
            Set(seq, "pixel", pixel);
            Set(seq, "prompt", promptGroup);
            Set(seq, "whiteOverlay", whiteGroup);

            // Per-scene lighting settings only (Unity fog off: FieldLit does its own; sky = gradient skybox)
            RenderSettings.fog = false;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[StyleB] Built " + ScenePath + " — press Play. The ending plays by itself; the mouse looks around. Timings: Sequence object.");
        }

        /// <summary>Render one frame of the scene camera (no Play mode) to ArtSource/work/3D_Style/unity_check.png (+ _raw).</summary>
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Object.FindFirstObjectByType<StyleBAtmosphere>().Apply();
            var pixel = Object.FindFirstObjectByType<StyleBPixelOutput>();
            var world = Object.FindFirstObjectByType<StyleBWorld>();
            pixel.Setup();
            if (System.Environment.GetEnvironmentVariable("STYLEB_NOWHEAT") == "1") world.drawWheat = false;
            Directory.CreateDirectory(Path.GetDirectoryName(CapturePath));
            foreach (bool q in new[] { false, true })
            {
                world.Draw();
                pixel.quantize = q;
                pixel.RenderNow();
                Save(pixel.Final, q ? CapturePath : CapturePath.Replace(".png", "_raw.png"));
            }
            Debug.Log($"[StyleB] Captured {CapturePath} ({world.LastInstanceCount} instances)");
        }

        static void Save(RenderTexture rt, string path)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static Material Mat(string name, string shader, System.Action<Material> setup)
        {
            Directory.CreateDirectory(MatDir);
            string path = MatDir + name + ".mat";
            var s = Shader.Find(shader);
            if (s == null) throw new System.Exception("[StyleB] shader not found: " + shader);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(s); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = s;
            mat.enableInstancing = true;
            setup(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The verge submesh is the one whose vertex colour is Wheat Dark (#8f7a3a).</summary>
        static bool IsVerge(Mesh mesh, int sub)
        {
            var cols = mesh.colors32;
            var idx = mesh.GetIndices(sub);
            if (cols == null || cols.Length == 0 || idx.Length == 0) return false;
            var c = cols[idx[0]];
            return Mathf.Abs(c.r - 0x8f) < 6 && Mathf.Abs(c.g - 0x7a) < 6 && Mathf.Abs(c.b - 0x3a) < 6;
        }

        static void Lit(Material m, CullMode cull, Color tint, float sunScale)
        {
            m.SetFloat("_Cull", (float)cull);
            m.SetColor("_BaseColor", Color.white);
            m.SetVector("_Tint", (Vector4)tint);   // linear multiplier (a Color property would be sRGB-converted)
            m.SetFloat("_SunScale", sunScale);
            m.SetFloat("_WindAmp", 0f);
        }

        static Mesh MeshOf(string file, string suffix = "")
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelDir + file + ".fbx").OfType<Mesh>().ToArray();
            var m = meshes.FirstOrDefault(x => x.name == file + suffix) ?? meshes.FirstOrDefault();
            if (m == null) Debug.LogWarning("[StyleB] missing mesh " + file + suffix);
            return m;
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.Exception($"[StyleB] no field {field} on {target.GetType().Name}");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, params Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
