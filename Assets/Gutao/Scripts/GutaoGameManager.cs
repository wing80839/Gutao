using System.Collections;
using UnityEngine;

namespace Gutao
{
    /// <summary>
    /// 樓層流程與判斷：
    /// 往右走到樓梯口 = 判斷「這層正常」；離開門口一小段再走回病房 = 判斷「這層有異常」。
    /// 從 10F 一路往下到 1F。抵達 10F / 7F / 4F 會存成檢查點，答錯回到最近抵達的檢查點。
    /// 10F 第一次固定是正常樓層，答錯不扣進度。
    /// 1F 固定是結局樓層：右邊變成「大門」，走出去是陷阱；回頭進病房才是逃出結局。
    /// </summary>
    public class GutaoGameManager : MonoBehaviour
    {
        [Header("參照")]
        public GutaoPlayer player;
        public GutaoAnomalyDirector director;
        public GutaoUI ui;
        public GutaoAlarm alarm;
        public GutaoCameraFollow cameraFollow;
        public TextMesh wallFloorText;

        [Header("樓層（由上到下，最後一層是結局樓層）")]
        public int[] floorList = { 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 };
        public int[] checkpointFloors = { 10, 7, 4 };
        [Range(0f, 1f)] public float normalChance = 0.3f;
        [Tooltip("從這一層開始，會出現中層異常")]
        public int midTierFromFloor = 7;
        [Tooltip("從這一層開始，會出現低層異常")]
        public int lowTierFromFloor = 4;
        [Tooltip("目前這一層專屬的異常，被抽到的權重倍數")]
        public float currentTierWeight = 2f;

        [Header("走廊位置（X 座標）")]
        public float spawnX = 0.6f;
        public float roomDoorX = 0f;
        public float stairsX = 35.5f;
        [Tooltip("離開病房門口超過這個距離，再走回門口，才算「判斷有異常」")]
        public float turnBackLeaveDistance = 2f;

        [Header("節奏")]
        public float fadeTime = 0.8f;
        public float resultMessageTime = 2.8f;
        public float endingMessageTime = 5f;

        [Header("結局文字（暫用）")]
        [TextArea] public string endingText = "你背對大門，走回自己的病房。\n推開窗，外面是真正的早晨。\n\n【逃出結局】";
        [TextArea] public string endingTrapText = "門外，是你醒來的那間病房……";

        int _floorIndex;
        int _checkpointIndex;
        bool _tutorialCleared;
        bool _hasAnomaly;
        bool _isEnding;
        AnomalyType _current = AnomalyType.None;
        AnomalyType _last = AnomalyType.None;
        bool _leftRoom;
        bool _busy;

        bool IsEndingIndex(int index) => index == floorList.Length - 1;

        IEnumerator Start()
        {
            _busy = true;
            SetControl(false);
            if (player != null) player.minX = roomDoorX; // 不能走到病房門的左邊，避免誤觸
            ResetRun();
            SetupFloor(0);
            yield return ui.Fade(0f, 1.2f);
            ui.ShowMessage("你在 " + floorList[0] + "F 的病房醒來。\n先記住這條走廊的樣子。", 3.5f);
            _busy = false;
            SetControl(true);
        }

        void ResetRun()
        {
            _checkpointIndex = 0;
            _tutorialCleared = false;
        }

        void Update()
        {
            if (_busy || player == null) return;
            if (ui != null && ui.LogOpen) return;

            float x = player.X;
            if (!_leftRoom && x > roomDoorX + turnBackLeaveDistance) _leftRoom = true;

            if (x >= stairsX) StartCoroutine(Resolve(false));
            else if (_leftRoom && x <= roomDoorX + 0.3f) StartCoroutine(Resolve(true));
        }

        /// <returns>這次是不是新抵達檢查點</returns>
        bool SetupFloor(int index)
        {
            _floorIndex = index;
            int floor = floorList[index];
            _isEnding = IsEndingIndex(index);

            bool newCheckpoint = false;
            if (index > _checkpointIndex && System.Array.IndexOf(checkpointFloors, floor) >= 0)
            {
                _checkpointIndex = index;
                newCheckpoint = true;
            }

            if (_isEnding)
            {
                // 結局樓層：大門本身就是異常，答案永遠是「回頭」。
                _hasAnomaly = true;
                _current = AnomalyType.None;
            }
            else
            {
                bool forceNormal = !_tutorialCleared && index == 0;
                _hasAnomaly = !forceNormal && Random.value >= normalChance;

                if (_hasAnomaly)
                {
                    _current = PickAnomaly(floor);
                    _last = _current;
                }
                else
                {
                    _current = AnomalyType.None;
                }
            }

            player.Teleport(spawnX);
            if (cameraFollow != null) cameraFollow.SnapToTarget();

            director.Apply(_current, floor);
            director.SetEndingFloor(_isEnding);
            ui.SetFloor(floor);
            ui.SetHintVisible(!_tutorialCleared);
            if (wallFloorText != null) wallFloorText.text = floor + "F";
            _leftRoom = false;

#if UNITY_EDITOR
            string state = _isEnding ? "結局樓層（大門）" : _hasAnomaly ? "異常 - " + GutaoAnomalyDirector.GetName(_current) : "正常";
            Debug.Log("[Gutao] " + floor + "F：" + state);
#endif
            return newCheckpoint;
        }

        /// <summary>依樓層分級抽異常：上層只有細微異常，往下會加入更明顯的異常（上層的也還會出現）。</summary>
        AnomalyType PickAnomaly(int floor)
        {
            int maxTier = floor <= lowTierFromFloor ? 2 : floor <= midTierFromFloor ? 1 : 0;

            float total = 0f;
            float[] weights = new float[GutaoAnomalyDirector.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                int tier = GutaoAnomalyDirector.Tiers[i];
                if (tier > maxTier || (AnomalyType)i == _last) continue;
                weights[i] = tier == maxTier ? currentTierWeight : 1f;
                total += weights[i];
            }

            float r = Random.value * total;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                r -= weights[i];
                if (r <= 0f) return (AnomalyType)i;
            }
            return (AnomalyType)0;
        }

        IEnumerator Resolve(bool saidAnomaly)
        {
            _busy = true;
            SetControl(false);

            if (saidAnomaly && alarm != null) alarm.PlayAlarm();
            yield return ui.Fade(1f, fadeTime);

            bool correct = saidAnomaly == _hasAnomaly;
            string msg;
            int next;
            float wait = resultMessageTime;

            if (_isEnding)
            {
                if (correct)
                {
                    msg = endingText;
                    wait = endingMessageTime;
                    ResetRun();
                    next = 0;
                }
                else
                {
                    next = _checkpointIndex;
                    msg = endingTrapText + "\n\n你回到了 " + floorList[next] + "F。";
                }
            }
            else if (correct)
            {
                if (saidAnomaly)
                {
                    ui.RecordFound(_current);
                    msg = "你關上了門。\n（發現異常：" + GutaoAnomalyDirector.GetName(_current) + "）";
                }
                else
                {
                    msg = "你推開防火門，往下走。";
                }

                _tutorialCleared = true;
                next = Mathf.Min(_floorIndex + 1, floorList.Length - 1);
            }
            else if (!_tutorialCleared)
            {
                msg = "這一層什麼都沒有變。\n（教學樓層，不扣進度）";
                next = _floorIndex;
            }
            else
            {
                next = _checkpointIndex;
                msg = _hasAnomaly
                    ? "不對……這一層其實不對勁：\n" + GutaoAnomalyDirector.GetName(_current) + "\n\n你回到了 " + floorList[next] + "F。"
                    : "不對……這一層什麼都沒有變。\n\n你回到了 " + floorList[next] + "F。";
            }

            ui.ShowMessage(msg, 0f);
            yield return new WaitForSeconds(wait);
            ui.ClearMessage();

            bool newCheckpoint = SetupFloor(next);
            yield return ui.Fade(0f, fadeTime);

            string wake = "你在 " + floorList[next] + "F 的病房醒來。";
            if (newCheckpoint) wake += "\n<size=26>（已到達檢查點）</size>";
            ui.ShowMessage(wake, 2.5f);

            _busy = false;
            SetControl(true);
        }

        void SetControl(bool on)
        {
            if (player != null) player.canMove = on;
            if (ui != null) ui.logLocked = !on;
        }
    }
}
