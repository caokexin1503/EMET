using System.Collections;
using TMPro;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Boot 场景：标题 [E]MET（通关后为 MET）→ BEGIN（鼠标或 E）→ 时长与内容提示屏 → 进入 Ship2D。
    /// 再玩一遍时，第一次按下 E 的瞬间 [E] 键帽重新出现。
    /// </summary>
    public class BootFlow : MonoBehaviour
    {
        [SerializeField] GameObject keycapE;   // [E] 键帽精灵，与 MET 独立
        [SerializeField] GameObject title;
        [SerializeField] GameObject notice;
        [SerializeField] TMP_Text noticeText;
        [SerializeField] float noticeSeconds = 6f;

        bool started;

        void Start()
        {
            Application.runInBackground = true;
            if (keycapE != null) keycapE.SetActive(!CompletionFlag.IsCompleted);
            if (notice != null) notice.SetActive(false);
            if (noticeText != null)
                noticeText.text = "This journey takes about two hours.\nIt cannot be paused or saved.\n\nContent note: this story deals with suicide."; // 与 Ink screen_notice 一致
        }

        /// <summary>BEGIN 按钮 onClick，或按 E。</summary>
        public void Begin()
        {
            if (started) return;
            started = true;
            if (keycapE != null) keycapE.SetActive(true);
            StartCoroutine(Run());
        }

        void LateUpdate()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (!started && kb != null && kb.eKey.wasPressedThisFrame) Begin(); // 玩家第一次按下 E：再次把它写回去
        }

        IEnumerator Run()
        {
            if (title != null) title.SetActive(false);
            if (notice != null) notice.SetActive(true);
            yield return new WaitForSecondsRealtime(noticeSeconds);
            SceneLoader.Load(SceneLoader.Ship2D);
        }
    }
}
