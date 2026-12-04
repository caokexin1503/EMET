using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EMET.EditorTools
{
    /// <summary>
    /// Field3D (style B "Pixel Dusk", ArtPipeline 2.7.1): materials, four 40 m chunk prefabs, the scene.
    /// Called by EMET/Setup Project and EMET/Rebuild Scenes.
    /// </summary>
    public static partial class EMETProjectSetup
    {
        const string ModelDir = "Assets/Art/Models/Field/";
        const string FieldMatDir = "Assets/Art/Materials/Field/";
        const string ChunkDir = "Assets/Prefabs/Field/";

        static Color Lin(float r, float g, float b) => new Color(r, g, b);
        static Color Srgb(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c.linear; }

        static Material FieldMaterial(string name, string shader, System.Action<Material> setup)
        {
            Directory.CreateDirectory(FieldMatDir);
            string path = FieldMatDir + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = Shader.Find(shader);
            setup(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + name + ".fbx");
        static Mesh ModelMesh(string file, string mesh) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelDir + file + ".fbx").OfType<Mesh>().FirstOrDefault(m => m.name == mesh);

        /// <summary>Place an FBX instance and switch every submesh to the solid material (color comes from FBX vertex colors).</summary>
        static GameObject Place(Transform parent, string model, Vector3 pos, Material solid, float yaw = 0f, Vector3? scale = null)
        {
            var src = Model(model);
            if (src == null) { Debug.LogWarning("[Field] missing model " + model); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterials = Enumerable.Repeat(solid, r.sharedMaterials.Length).ToArray();
            return go;
        }

        /// <summary>One 40 m chunk (z 0–40): 3 ground tiles, 4 road segments, 1 utility pole + wires to the next chunk, plus placeables by type.</summary>
        static GameObject BuildChunkPrefab(string name, Material solid, int kind)
        {
            Directory.CreateDirectory(ChunkDir);
            var root = new GameObject(name);
            bool floating = kind == 3;
            if (!floating)
            {
                foreach (int x in new[] { -40, 0, 40 }) Place(root.transform, "Ground_Tile", new Vector3(x, 0, 20), solid);
                for (int i = 0; i < 4; i++) Place(root.transform, "Road_Segment", new Vector3(0, 0, 5 + 10 * i), solid);
                Place(root.transform, "Pole_Utility", new Vector3(4.6f, 0, 0), solid);
                // The 32 m wire span model is stretched to 40 m to reach the next chunk's pole
                Place(root.transform, "Pole_WireSpan", new Vector3(4.6f, 0, 0), solid, 0, new Vector3(1, 1, FieldChunk.Length / 32f));
            }

            var towers = new Transform[0];
            var debris = new Transform[0];
            Transform car = null, overpass = null;
            if (kind == 1 || kind == 2)
            {
                var names = kind == 1 ? new[] { "Ruin_Tower_A", "Ruin_Tower_B" } : new[] { "Ruin_Tower_A", "Ruin_Tower_B", "Ruin_Tower_C" };
                towers = names.Select(n => Place(root.transform, n, Vector3.zero, solid)?.transform).Where(t => t != null).ToArray();
            }
            if (kind >= 1)
            {
                var dn = new[] { "Debris_Chunk_A", "Debris_Chunk_B", "Debris_Chunk_C", "Debris_Chunk_D" };
                int count = floating ? 10 : 4;
                debris = Enumerable.Range(0, count).Select(i => Place(root.transform, dn[i % dn.Length], Vector3.zero, solid)?.transform)
                    .Where(t => t != null).ToArray();
            }
            if (kind <= 2) car = Place(root.transform, "Car_Rusted", Vector3.zero, solid)?.transform;
            if (kind == 2) overpass = Place(root.transform, "Overpass_Broken", Vector3.zero, solid)?.transform;

            var chunk = root.AddComponent<FieldChunk>();
            SetArray(chunk, "towers", towers);
            SetArray(chunk, "debris", debris);
            if (car != null) Set(chunk, "car", car);
            if (overpass != null) Set(chunk, "overpass", overpass);
            SetFloat(chunk, "towerChance", kind == 1 ? 0.35f : kind == 2 ? 0.8f : 0f);
            SetVector2(chunk, "towerDistance", kind == 1 ? new Vector2(70f, 140f) : new Vector2(24f, 60f));
            SetFloat(chunk, "carChance", kind == 0 ? 0.08f : kind == 1 ? 0.25f : 0.45f);
            SetFloat(chunk, "overpassChance", kind == 2 ? 0.2f : 0f);
            SetBool(chunk, "floating", floating);

            string path = ChunkDir + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Rebuild and open only Field3D (works while the editor is open; leaves Boot / Ship2D alone).</summary>
        [MenuItem("EMET/Build Field3D Scene")]
        public static void BuildField3DScene()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            BuildField3D(AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath));
            const string path = "Assets/Scenes/Field3D.unity";
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Field] Built and opened " + path + " — press Play (F1 panel: start at 20 s skips the rules).");
        }

        // ================= Field3D scene =================
        static void BuildField3D(InputActionAsset actions)
        {
            // --- Materials ---
            var solid = FieldMaterial("Field_Solid", "EMET/FieldLit", m =>
            {
                m.SetColor("_BaseColor", Color.white); m.SetFloat("_UseVertexColor", 1); m.SetFloat("_Cull", (float)CullMode.Back);
                m.SetFloat("_WindAmp", 0); m.enableInstancing = true;
            });
            var wheatMat = FieldMaterial("Field_Wheat", "EMET/FieldLit", m =>
            {
                m.SetColor("_BaseColor", Color.white); m.SetFloat("_UseVertexColor", 1); m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetFloat("_WindAmp", 0.07f); m.SetFloat("_WindSpeed", 1.6f); m.SetFloat("_WindScale", 0.35f); m.enableInstancing = true;
            });
            var farMat = FieldMaterial("Field_FarGround", "EMET/FieldLit", m =>
            {
                m.SetColor("_BaseColor", Srgb("#8f7a3a")); m.SetFloat("_UseVertexColor", 0); m.SetFloat("_Cull", (float)CullMode.Back);
            });
            var skyMat = FieldMaterial("Field_Sky", "EMET/FieldSky", m => { });
            var paletteMat = FieldMaterial("Field_PaletteDither", "Hidden/EMET/PaletteDither", m => m.SetFloat("_DitherAmount", 22f));

            // --- Chunk prefabs: 0 wheat field / 1 field with ruins / 2 ruined street / 3 floating debris ---
            var chunks = new Object[]
            {
                BuildChunkPrefab("Chunk_0_Wheat", solid, 0),
                BuildChunkPrefab("Chunk_1_WheatRuins", solid, 1),
                BuildChunkPrefab("Chunk_2_Ruins", solid, 2),
                BuildChunkPrefab("Chunk_3_Floating", solid, 3),
            };

            // --- Systems ---
            var systems = new GameObject("[Systems]");
            var gate = Child<InputGate>(systems, "InputGate");
            Set(gate, "actions", actions);
            var atmosphere = Child<FieldAtmosphere>(systems, "FieldAtmosphere");

            // --- Sun: elevation 7°, azimuth 25° right of "straight ahead along the road" (backlit), #ffce99 ---
            var sunDir = Quaternion.Euler(-7f, 25f, 0f) * Vector3.forward;   // points toward the sun
            var lightGo = new GameObject("Sun");
            lightGo.transform.rotation = Quaternion.LookRotation(-sunDir);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Srgb("#ffce99").gamma;   // Light.color takes an sRGB color
            light.intensity = 1.8f;
            light.shadows = LightShadows.Soft;
            lightGo.AddComponent<UniversalAdditionalLightData>();

            // --- First person ---
            var runnerGo = new GameObject("Runner");
            var cam = MakeCamera("FirstPersonCamera", orthographic: false, rendererIndex: 1);
            cam.transform.SetParent(runnerGo.transform, false);
            cam.transform.localPosition = new Vector3(0, 1.7f, 0);
            cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(70f, 16f / 9f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            var runner = runnerGo.AddComponent<FieldRunner>();
            Set(runner, "cam", cam);

            var far = GameObject.CreatePrimitive(PrimitiveType.Plane);
            far.name = "FarGround";
            Object.DestroyImmediate(far.GetComponent<Collider>());
            far.transform.localScale = new Vector3(800, 1, 800);   // 8 km
            far.GetComponent<MeshRenderer>().sharedMaterial = farMat;
            far.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var farGround = far.AddComponent<FieldFarGround>();
            Set(farGround, "viewer", runnerGo.transform);

            var director = Child<FieldDirector>(systems, "FieldDirector");
            Set(director, "runner", runner);
            var origin = Child<FloatingOrigin>(systems, "FloatingOrigin");
            Set(origin, "player", runnerGo.transform);
            var streamer = Child<ChunkStreamer>(systems, "ChunkStreamer");
            Set(streamer, "runner", runner);
            SetArray(streamer, "chunkPrefabs", chunks);
            SetInt(streamer, "poolPerType", 9);

            var wheat = Child<WheatField>(systems, "WheatField");
            Set(wheat, "viewer", runnerGo.transform);
            Set(wheat, "material", wheatMat);
            SetArray(wheat, "lod0", new[] { "A", "B", "C" }.Select(v => (Object)ModelMesh($"Wheat_Clump_{v}", $"Wheat_Clump_{v}_LOD0")).ToArray());
            SetArray(wheat, "lod1", new[] { "A", "B", "C" }.Select(v => (Object)ModelMesh($"Wheat_Clump_{v}", $"Wheat_Clump_{v}_LOD1")).ToArray());

            Set(director, "streamer", streamer);
            Set(director, "wheat", wheat);
            Set(director, "farGround", farGround);

            // --- Pixel output: 480×270 → EMET 24 + Bayer → Point upscale ---
            var screen = MakeCanvas("ScreenOutput", sortingOrder: -100);
            var raw = new GameObject("FieldRT", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(screen.transform, false);
            Stretch(raw.rectTransform);
            raw.raycastTarget = false;
            var pixel = Child<FieldPixelOutput>(systems, "FieldPixelOutput");
            Set(pixel, "cam", cam);
            Set(pixel, "output", raw);
            Set(pixel, "paletteMaterial", paletteMat);

            AddFieldOverlays(director);
            MakeEventSystem();

            // --- Environment: skybox = gradient; no built-in Unity fog (it fogs the sky); fog lives in FieldLit ---
            RenderSettings.fog = false;
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.sun = light;
        }

        static void SetVector2(Object target, string field, Vector2 v)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[Setup] {target.GetType().Name}.{field} not found"); return; }
            p.vector2Value = v; so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
