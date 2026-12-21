using System.Collections;
using UnityEngine;

namespace Gutao
{
    /// <summary>
    /// 樓層流程與判斷：
    /// 往右走到樓梯口 = 判斷「這層正常」；離開門口一小段再走回病房 = 判斷「這層有異常」。
    /// 答錯回到檢查點（原型只有 10F）。10F 第一次固定是正常樓層，答錯不扣進度。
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

        [Header("樓層")]
        public int[] floors = { 10, 9, 8 };
        public int checkpointIndex = 0;
        [Range(0f, 1f)] public float normalChance = 0.3f;

        [Header("走廊位置（X 座標）")]
        public float spawnX = 0.6f;
        public float roomDoorX = 0f;
        public float stairsX = 35.5f;
        [Tooltip("離開病房門口超過這個距離，再走回門口，才算「判斷有異常」")]
        public float turnBackLeaveDistance = 2f;

        [Header("節奏")]
        public float fadeTime = 0.8f;
        public float resultMessageTime = 2.8f;

        int _floorIndex;
        bool _tutorialCleared;
        bool _hasAnomaly;
        AnomalyType _current = AnomalyType.None;
        AnomalyType _last = AnomalyType.None;
        bool _leftRoom;
        bool _busy;

        IEnumerator Start()
        {
            _busy = true;
            SetControl(false);
            if (player != null) player.minX = roomDoorX; // 不能走到病房門的左邊，避免誤觸
            SetupFloor(0);
            yield return ui.Fade(0f, 1.2f);
            ui.ShowMessage("你在 " + floors[0] + "F 的病房醒來。\n先記住這條走廊的樣子。", 3.5f);
            _busy = false;
            SetControl(true);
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

        void SetupFloor(int index)
        {
            _floorIndex = index;
            int floor = floors[index];

            bool forceNormal = !_tutorialCleared && index == 0;
            _hasAnomaly = !forceNormal && Random.value >= normalChance;

            if (_hasAnomaly)
            {
                AnomalyType pick;
                do { pick = (AnomalyType)Random.Range(0, GutaoAnomalyDirector.Count); }
                while (pick == _last && GutaoAnomalyDirector.Count > 1);
                _current = pick;
                _last = pick;
            }
            else
            {
                _current = AnomalyType.None;
            }

            director.Apply(_current, floor);
            ui.SetFloor(floor);
            ui.SetHintVisible(!_tutorialCleared);
            if (wallFloorText != null) wallFloorText.text = floor + "F";

            player.Teleport(spawnX);
            if (cameraFollow != null) cameraFollow.SnapToTarget();
            _leftRoom = false;

#if UNITY_EDITOR
            Debug.Log("[Gutao] " + floor + "F：" + (_hasAnomaly ? "異常 - " + GutaoAnomalyDirector.GetName(_current) : "正常"));
#endif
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

            if (correct)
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
                next = _floorIndex + 1;
                if (next >= floors.Length)
                {
                    msg += "\n\n原型完成：你抵達了 " + (floors[floors.Length - 1] - 1) + "F。\n……但病院又把你送回了 " + floors[0] + "F。";
                    next = 0;
                    _tutorialCleared = false;
                }
            }
            else if (!_tutorialCleared)
            {
                msg = "這一層什麼都沒有變。\n（教學樓層，不扣進度）";
                next = _floorIndex;
            }
            else
            {
                msg = _hasAnomaly
                    ? "不對……這一層其實不對勁：\n" + GutaoAnomalyDirector.GetName(_current) + "\n\n你回到了 " + floors[checkpointIndex] + "F。"
                    : "不對……這一層什麼都沒有變。\n\n你回到了 " + floors[checkpointIndex] + "F。";
                next = checkpointIndex;
            }

            ui.ShowMessage(msg, 0f);
            yield return new WaitForSeconds(resultMessageTime);
            ui.ClearMessage();

            SetupFloor(next);
            yield return ui.Fade(0f, fadeTime);
            ui.ShowMessage("你在 " + floors[next] + "F 的病房醒來。", 2.5f);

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
