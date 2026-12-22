using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Gutao
{
    /// <summary>樓層顯示、訊息、黑幕轉場與異常紀錄面板。</summary>
    public class GutaoUI : MonoBehaviour
    {
        public Text floorText;
        public Text messageText;
        public Text hintText;
        public Image fadeImage;
        public GameObject logPanel;
        public Text logText;

        [Tooltip("執行時改用的系統字型（依序尋找），用來正確顯示中文")]
        public string[] osFontNames = { "Microsoft JhengHei", "Microsoft JhengHei UI", "PingFang TC", "Noto Sans CJK TC", "Microsoft YaHei", "Arial" };

        [Tooltip("只在 Unity 編輯器有效：每次按 Play 都清空異常紀錄，方便測試。輸出的正式遊戲不受影響。")]
        public bool clearLogOnPlayInEditor = true;

        [HideInInspector] public bool logLocked;

        const string PrefKey = "Gutao_FoundAnomaly_";
        Coroutine _messageRoutine;

        public bool LogOpen => logPanel != null && logPanel.activeSelf;
        public bool CanToggleLog => !logLocked;

        void Awake()
        {
            ApplyChineseFont();
#if UNITY_EDITOR
            if (clearLogOnPlayInEditor) ClearRecords();
#endif
            if (logPanel != null) logPanel.SetActive(false);
            if (messageText != null) messageText.text = "";
            RefreshLog();
        }

        void ApplyChineseFont()
        {
            Font font = null;
            try { font = Font.CreateDynamicFontFromOSFont(osFontNames, 48); }
            catch { /* 找不到就保留原字型 */ }
            if (font == null) return;

            foreach (Text t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                t.font = font;

            foreach (TextMesh tm in FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                tm.font = font;
                MeshRenderer r = tm.GetComponent<MeshRenderer>();
                if (r != null) r.sharedMaterial = font.material;
            }
        }

        /// <summary>底部操作說明：只在教學樓層顯示。</summary>
        public void SetHintVisible(bool visible)
        {
            if (hintText != null) hintText.gameObject.SetActive(visible);
        }

        public void SetFloor(int floor)
        {
            if (floorText != null) floorText.text = floor + "F";
        }

        /// <summary>顯示訊息；duration &lt;= 0 代表一直顯示，直到 ClearMessage。</summary>
        public void ShowMessage(string message, float duration)
        {
            if (messageText == null) return;
            if (_messageRoutine != null) StopCoroutine(_messageRoutine);
            messageText.text = message;
            if (duration > 0f) _messageRoutine = StartCoroutine(ClearAfter(duration));
        }

        public void ClearMessage()
        {
            if (_messageRoutine != null) StopCoroutine(_messageRoutine);
            _messageRoutine = null;
            if (messageText != null) messageText.text = "";
        }

        IEnumerator ClearAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (messageText != null) messageText.text = "";
            _messageRoutine = null;
        }

        public IEnumerator Fade(float targetAlpha, float duration)
        {
            if (fadeImage == null) yield break;
            Color c = fadeImage.color;
            float start = c.a;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                c.a = Mathf.Lerp(start, targetAlpha, t / duration);
                fadeImage.color = c;
                yield return null;
            }
            c.a = targetAlpha;
            fadeImage.color = c;
        }

        public void ToggleLog()
        {
            if (logPanel == null) return;
            logPanel.SetActive(!logPanel.activeSelf);
            if (logPanel.activeSelf) RefreshLog();
        }

        public void RecordFound(AnomalyType type)
        {
            if (type == AnomalyType.None) return;
            PlayerPrefs.SetInt(PrefKey + (int)type, 1);
            PlayerPrefs.Save();
            RefreshLog();
        }

        public static bool IsFound(int index) => PlayerPrefs.GetInt(PrefKey + index, 0) == 1;

        void RefreshLog()
        {
            if (logText == null) return;
            int found = 0;
            StringBuilder list = new StringBuilder();
            for (int i = 0; i < GutaoAnomalyDirector.Count; i++)
            {
                bool f = IsFound(i);
                if (f) found++;
                list.AppendLine(f ? "■ " + GutaoAnomalyDirector.Names[i] : "□ ？？？？？？");
            }
            logText.text = "異常紀錄　" + found + " / " + GutaoAnomalyDirector.Count + "\n\n" + list
                + "\n—— 規則 ——\n"
                + "A / D 或 ← / → 移動，Shift 跑步\n"
                + "沒有異常：往右走到樓梯口下樓\n"
                + "有異常：回頭走回自己的病房\n\n［Tab］關閉";
        }

        [ContextMenu("清除異常紀錄")]
        void ClearRecords()
        {
            for (int i = 0; i < GutaoAnomalyDirector.Count; i++) PlayerPrefs.DeleteKey(PrefKey + i);
            PlayerPrefs.Save();
            RefreshLog();
        }
    }
}
