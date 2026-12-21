using UnityEngine;

namespace Gutao
{
    /// <summary>原型的 6 種異常。None 代表這層是正常的。</summary>
    public enum AnomalyType
    {
        None = -1,
        Nameplate = 0,   // 靜態：床位名牌變成「從未入院」
        ClockHand = 1,   // 靜態：護理站時鐘少了一根指針
        Reflection = 2,  // 動態：觀察窗倒影沒有跟著主角走
        IVStand = 3,     // 動態：背對點滴架時，點滴架移動
        DoorNumber = 4,  // 空間：病房門牌和樓層對不上
        ExtraDoor = 5,   // 空間：走廊多出一扇門
    }

    /// <summary>
    /// 負責把走廊上的物件切換成「正常」或「某一種異常」的樣子，並處理動態異常的演出。
    /// 做法都是物件替換（換文字、隱藏、移動），之後換成手繪圖也能沿用。
    /// </summary>
    public class GutaoAnomalyDirector : MonoBehaviour
    {
        public const int Count = 6;

        public static readonly string[] Names =
        {
            "床位名牌寫著「從未入院」",
            "護理站的時鐘少了一根指針",
            "觀察窗裡的倒影沒有跟著你走",
            "背對點滴架時，它移動了位置",
            "病房門牌號碼和樓層對不上",
            "走廊多出一扇原本不存在的門",
        };

        [Header("主角")]
        public GutaoPlayer player;

        [Header("1. 床位名牌")]
        public TextMesh nameplateText;
        public string normalNameplate = "待出院";
        public string anomalyNameplate = "從未入院";

        [Header("2. 護理站時鐘（指定指針的旋轉軸心）")]
        public Transform clockHourHand;
        public Transform clockMinuteHand;

        [Header("3. 觀察窗倒影")]
        public Transform observationWindow;
        public Transform reflection;
        public float windowHalfWidth = 1.2f;
        public float reflectionVisibleRange = 3.5f;

        [Header("4. 點滴架")]
        public Transform ivStand;
        public float ivHomeX = 24f;
        public float ivMinX = 20f;
        public float ivMaxX = 30f;
        public float ivStepDistance = 1.2f;
        public float ivStepInterval = 1.2f;

        [Header("5. 病房門牌")]
        public TextMesh doorPlateText;

        [Header("6. 多出來的門")]
        public GameObject extraDoor;

        [Header("1F 結局：防火門變成大門（留空會自動在 Landmark_Stairs 底下尋找）")]
        public TextMesh exitSignText;
        public SpriteRenderer fireDoorRenderer;
        public string endingExitText = "大門　EXIT";
        public Color endingDoorColor = new Color(0.55f, 0.56f, 0.72f);
        public float endingDoorWidthScale = 1.4f;

        public AnomalyType Current { get; private set; } = AnomalyType.None;

        SpriteRenderer _reflectionRenderer;
        float _ivTimer;

        string _normalExitText;
        Color _normalDoorColor;
        Vector3 _normalDoorScale;

        void Awake()
        {
            if (reflection != null) _reflectionRenderer = reflection.GetComponent<SpriteRenderer>();

            if (exitSignText == null || fireDoorRenderer == null)
            {
                GameObject stairs = GameObject.Find("Landmark_Stairs");
                if (stairs != null)
                {
                    if (exitSignText == null)
                    {
                        Transform t = stairs.transform.Find("ExitText");
                        if (t != null) exitSignText = t.GetComponent<TextMesh>();
                    }
                    if (fireDoorRenderer == null)
                    {
                        Transform t = stairs.transform.Find("FireDoor");
                        if (t != null) fireDoorRenderer = t.GetComponent<SpriteRenderer>();
                    }
                }
            }

            if (exitSignText != null) _normalExitText = exitSignText.text;
            if (fireDoorRenderer != null)
            {
                _normalDoorColor = fireDoorRenderer.color;
                _normalDoorScale = fireDoorRenderer.transform.localScale;
            }
        }

        /// <summary>1F 結局樓層：把右邊的防火門換成醫院大門。</summary>
        public void SetEndingFloor(bool ending)
        {
            if (exitSignText != null) exitSignText.text = ending ? endingExitText : _normalExitText;
            if (fireDoorRenderer != null)
            {
                fireDoorRenderer.color = ending ? endingDoorColor : _normalDoorColor;
                Vector3 s = _normalDoorScale;
                if (ending) s.x *= endingDoorWidthScale;
                fireDoorRenderer.transform.localScale = s;
            }
        }

        public static string GetName(AnomalyType type)
        {
            int i = (int)type;
            return i >= 0 && i < Names.Length ? Names[i] : "";
        }

        /// <summary>先把所有物件恢復正常，再打開指定的異常。</summary>
        public void Apply(AnomalyType type, int floor)
        {
            Current = type;

            if (nameplateText != null)
                nameplateText.text = type == AnomalyType.Nameplate ? anomalyNameplate : normalNameplate;

            if (clockMinuteHand != null)
                clockMinuteHand.gameObject.SetActive(type != AnomalyType.ClockHand);

            if (ivStand != null) SetX(ivStand, ivHomeX);
            _ivTimer = 0f;

            if (doorPlateText != null)
                doorPlateText.text = RoomNumber(type == AnomalyType.DoorNumber ? floor + 3 : floor);

            if (extraDoor != null)
                extraDoor.SetActive(type == AnomalyType.ExtraDoor);

            if (reflection != null && observationWindow != null)
                SetX(reflection, observationWindow.position.x);
        }

        static string RoomNumber(int floor) => floor + "03";

        void Update()
        {
            UpdateClock();
            UpdateReflection();
            UpdateIVStand();
        }

        void UpdateClock()
        {
            float t = Time.time;
            if (clockMinuteHand != null) clockMinuteHand.localRotation = Quaternion.Euler(0f, 0f, -t * 6f);
            if (clockHourHand != null) clockHourHand.localRotation = Quaternion.Euler(0f, 0f, -60f - t * 0.5f);
        }

        void UpdateReflection()
        {
            if (reflection == null || observationWindow == null || player == null) return;

            float wx = observationWindow.position.x;
            float dx = player.X - wx;
            if (_reflectionRenderer != null) _reflectionRenderer.enabled = Mathf.Abs(dx) < reflectionVisibleRange;

            if (Current == AnomalyType.Reflection)
            {
                // 倒影停在窗邊不動，而且一直「看著」左邊。
                SetX(reflection, wx + windowHalfWidth * 0.8f);
            }
            else
            {
                SetX(reflection, wx + Mathf.Clamp(dx, -windowHalfWidth, windowHalfWidth));
            }
        }

        void UpdateIVStand()
        {
            if (Current != AnomalyType.IVStand || ivStand == null || player == null) return;

            float toIV = ivStand.position.x - player.X;
            int dirToIV = toIV >= 0f ? 1 : -1;
            bool facingAway = player.Facing != dirToIV;

            if (facingAway && Mathf.Abs(toIV) < 9f)
            {
                _ivTimer += Time.deltaTime;
                if (_ivTimer >= ivStepInterval)
                {
                    _ivTimer = 0f;
                    // 往主角的方向靠近一步。
                    float nx = Mathf.Clamp(ivStand.position.x - dirToIV * ivStepDistance, ivMinX, ivMaxX);
                    SetX(ivStand, nx);
                }
            }
            else
            {
                _ivTimer = 0f;
            }
        }

        static void SetX(Transform t, float x)
        {
            Vector3 p = t.position;
            p.x = x;
            t.position = p;
        }
    }
}
