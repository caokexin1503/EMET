using System.IO;
using System.Linq;
using EMET.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EMET.EditorTools
{
    /// <summary>
    /// Renders a few key screens to PNG without entering Play mode (Screenshots/, not in the repo), to check art integration and layout.
    /// Menu EMET/Capture Screenshots, or batch mode -executeMethod EMET.EditorTools.EMETCapture.Run (do not add -nographics).
    /// </summary>
    public static class EMETCapture
    {
        const string OutDir = "Screenshots";

        [MenuItem("EMET/Capture Screenshots")]
        public static void Run()
        {
            Directory.CreateDirectory(OutDir);

            // ---- Boot: title / title after completion / notice screen / principle ----
            EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
            var title = Find("Title"); var notice = Find("Notice"); var principle = Find("Principle");
            var keycap = Find("Keycap_E");
            Show(title, true, notice, false, principle, false);
            CaptureUI("01_title");
            keycap.SetActive(false); CaptureUI("02_title_completed"); keycap.SetActive(true);
            Show(title, false, notice, true, principle, false);
            var nt = notice.GetComponentsInChildren<PixelText>(true).First(t => t.name == "NoticeText");
            nt.Text = new SerializedObject(Object.FindFirstObjectByType<TitleScreen>()).FindProperty("notice").stringValue;
            nt.Rebuild();
            CaptureUI("03_notice");
            Show(title, false, notice, false, principle, true);
            var pt = principle.GetComponentInChildren<PixelText>(true);
            pt.VisibleCharacters = 22; pt.CursorVisible = true; pt.Rebuild();
            CaptureUI("04_principle_typing");
            pt.VisibleCharacters = -1; pt.Rebuild();
            CaptureUI("05_principle_full");

            // ---- Ship2D: 6x opening, 1x panorama, mirror close-up ----
            EditorSceneManager.OpenScene("Assets/Scenes/Ship2D.unity");
            var cam = GameObject.Find("WorldCamera").GetComponent<Camera>();
            var layers = Object.FindObjectsByType<StarfieldLayer>(FindObjectsSortMode.None);
            foreach (var l in layers) l.Build();
            var bounds = GameObject.Find("ConfinerBounds").GetComponentsInChildren<PolygonCollider2D>();
            foreach (int z in new[] { 6, 3, 1 })
            {
                var b = bounds.First(p => p.name == $"Bounds_{z}x").bounds;
                var px = PixelZoomController.VisiblePixels(z);
                cam.orthographicSize = PixelZoomController.OrthoSize(z);
                float x = z == 6 ? b.center.x : Mathf.Clamp(-4f, b.min.x + cam.orthographicSize * 16f / 9f, b.max.x - cam.orthographicSize * 16f / 9f);
                cam.transform.position = new Vector3(x, b.center.y, -10);
                foreach (var l in layers) l.transform.position = new Vector3(Mathf.Round(x * 16) / 16, l.transform.position.y, 0);
                CaptureCamera(cam, px.x, px.y, $"1{z}_ship2d_{z}x", upscaleTo: 1920);
            }
            // Starfield only (checks the three layers behind the glass)
            var room = GameObject.Find("Room");
            room.SetActive(false);
            CaptureCamera(cam, 320, 180, "19_starfield_6x", upscaleTo: 1920);
            room.SetActive(true);
            var closeup = Object.FindObjectsByType<MirrorCloseup>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
            closeup.gameObject.SetActive(true);
            closeup.GetComponent<CanvasGroup>().alpha = 1f;
            foreach (var (state, sprite) in new[] { (0, "Mirror_M00"), (5, "Mirror_M05_Tentacles_02") })
            {
                var face = closeup.transform.Find("Face").GetComponent<UnityEngine.UI.Image>();
                face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Sprites/UI/Mirror/{sprite}.png");
                face.transform.Find("EMET").gameObject.SetActive(state == 5);
                Find("LetterIcon").SetActive(true);
                CaptureUI($"20_mirror_state{state}", "UI");
            }
            Debug.Log("[Capture] wrote " + Path.GetFullPath(OutDir));
        }

        static GameObject Find(string name) =>
            Resources.FindObjectsOfTypeAll<GameObject>().First(g => g.name == name && g.scene.IsValid());

        static void Show(GameObject a, bool av, GameObject b, bool bv, GameObject c, bool cv)
        {
            a.SetActive(av); b.SetActive(bv); c.SetActive(cv);
            foreach (var g in new[] { a, b, c }) { var cg = g.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f; }
            foreach (var t in Object.FindObjectsByType<PixelText>(FindObjectsSortMode.None)) t.Rebuild();
        }

        /// <summary>Temporarily switch an Overlay Canvas to Camera mode to render it.</summary>
        static void CaptureUI(string name, string canvasName = "UI")
        {
            var canvas = Resources.FindObjectsOfTypeAll<Canvas>().First(c => c.name == canvasName && c.gameObject.scene.IsValid());
            var go = new GameObject("CaptureCam");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.targetTexture = new RenderTexture(1920, 1080, 24);
            var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            CaptureCamera(cam, 1920, 1080, name);
            canvas.renderMode = mode;
            canvas.worldCamera = null;
            Object.DestroyImmediate(go);
        }

        static void CaptureCamera(Camera cam, int w, int h, string name, int upscaleTo = 0)
        {
            var prev = cam.targetTexture;
            var rt = prev != null && prev.width == w && prev.height == h ? prev : new RenderTexture(w, h, 24) { filterMode = FilterMode.Point };
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = prev;
            if (rt != prev) rt.Release();
            if (upscaleTo > w)
            {
                int k = upscaleTo / w;
                var big = new Texture2D(w * k, h * k, TextureFormat.RGB24, false);
                var src = tex.GetPixels32(); var dst = new Color32[w * k * h * k];
                for (int y = 0; y < h * k; y++) for (int x = 0; x < w * k; x++) dst[y * w * k + x] = src[(y / k) * w + x / k];
                big.SetPixels32(dst); big.Apply();
                Object.DestroyImmediate(tex); tex = big;
            }
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
