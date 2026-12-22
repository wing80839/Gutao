using UnityEngine;

namespace Gutao
{
    /// <summary>原型的 12 種異常。None 代表這層是正常的。</summary>
    public enum AnomalyType
    {
        None = -1,
        Nameplate = 0,   // 靜態：床位名牌變成「從未入院」
        ClockHand = 1,   // 靜態：護理站時鐘少了一根指針
        Reflection = 2,  // 動態：觀察窗倒影沒有跟著主角走
        IVStand = 3,     // 動態：背對點滴架時，點滴架移動
        DoorNumber = 4,  // 空間：病房門牌和樓層對不上
        ExtraDoor = 5,   // 空間：走廊多出一扇門
        Poster = 6,        // 動態：衛教海報的眼睛跟著主角
        Footprints = 7,    // 動態：身後多一組濕腳印，停下時多一聲腳步
        Handprints = 8,    // 動態：觀察窗起霧，手印從裡面浮現
        LightsOff = 9,     // 動態：走過的燈在身後一盞盞熄掉
        ShadowReverse = 10,// 動態：影子往主角移動的反方向走
        DoorBehind = 11,   // 動態：防火門門把自己轉動，門縫下有腳影
    }

    /// <summary>
    /// 負責把走廊上的物件切換成「正常」或「某一種異常」的樣子，並處理動態異常的演出。
    /// 做法都是物件替換（換文字、隱藏、移動），之後換成手繪圖也能沿用。
    /// </summary>
    public class GutaoAnomalyDirector : MonoBehaviour
    {
        public const int Count = 12;

        public static readonly string[] Names =
        {
            "床位名牌寫著「從未入院」",
            "護理站的時鐘少了一根指針",
            "觀察窗裡的倒影沒有跟著你走",
            "背對點滴架時，它移動了位置",
            "病房門牌號碼和樓層對不上",
            "走廊多出一扇原本不存在的門",
            "衛教海報上的眼睛跟著你移動",
            "你身後多了一組濕腳印",
            "觀察窗起霧，手印從裡面浮現",
            "走過的燈在你身後一盞盞熄掉",
            "影子往你移動的反方向走",
            "防火門的門把自己轉動，門縫下有一雙腳",
        };

        /// <summary>每種異常屬於哪一層：0 = 上層（細微）、1 = 中層、2 = 低層（明顯）。</summary>
        public static readonly int[] Tiers = { 0, 0, 0, 1, 0, 1, 0, 1, 1, 1, 2, 2 };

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

        [Header("7. 衛教海報（眼珠）")]
        public Transform[] posterPupils;
        public float pupilMaxOffset = 0.06f;

        [Header("8. 多一組腳印")]
        public GameObject footprintTemplate;
        public GutaoFootsteps footsteps;
        public float footprintSpacing = 0.55f;
        public float footprintLifetime = 6f;
        public float footprintBehindDistance = 1.3f;

        [Header("9. 窗內手印")]
        public SpriteRenderer windowFog;
        public float fogAlpha = 0.22f;
        public GameObject[] handprints;
        public float handprintInterval = 0.8f;
        public float handprintTriggerRange = 4.5f;

        [Header("10. 熄燈跟隨")]
        public SpriteRenderer[] lightStrips;
        public SpriteRenderer[] lightGlows;
        public Color lightOffColor = new Color(0.2f, 0.2f, 0.28f);
        public float lightOffBehindDistance = 1.5f;

        [Header("11. 影子反向")]
        public Transform playerShadow;
        public float shadowMaxOffset = 4f;

        [Header("12. 門後有人")]
        public Transform doorHandlePivot;
        public GameObject doorFeet;
        public float handleTriggerRange = 12f;
        public float handleInterval = 2.5f;

        [Header("1F 結局：防火門變成大門（留空會自動在 Landmark_Stairs 底下尋找）")]
        public TextMesh exitSignText;
        public SpriteRenderer fireDoorRenderer;
        public string endingExitText = "大門　EXIT";
        public Color endingDoorColor = new Color(0.55f, 0.56f, 0.72f);
        public float endingDoorWidthScale = 1.4f;

        public AnomalyType Current { get; private set; } = AnomalyType.None;

        SpriteRenderer _reflectionRenderer;
        float _ivTimer;

        // 動態異常的暫存狀態
        Vector3[] _pupilHome;
        GameObject[] _footprintPool;
        float[] _footprintAge;
        int _footprintNext;
        float _footprintDistance;
        float _lastPlayerX;
        bool _footprintLeft;
        bool _wasMoving;
        float _stopTimer = -1f;
        float _handprintTimer;
        int _handprintsShown;
        Color[] _lightOnColor;
        bool[] _lightOff;
        float _spawnX;
        float _shadowOffset;
        float _handleTimer;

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

            if (posterPupils != null)
            {
                _pupilHome = new Vector3[posterPupils.Length];
                for (int i = 0; i < posterPupils.Length; i++)
                    if (posterPupils[i] != null) _pupilHome[i] = posterPupils[i].localPosition;
            }

            if (footprintTemplate != null)
            {
                footprintTemplate.SetActive(false);
                _footprintPool = new GameObject[24];
                _footprintAge = new float[_footprintPool.Length];
                for (int i = 0; i < _footprintPool.Length; i++)
                {
                    _footprintPool[i] = Instantiate(footprintTemplate, footprintTemplate.transform.parent);
                    _footprintPool[i].name = "Footprint_" + i;
                }
            }

            if (lightStrips != null)
            {
                _lightOnColor = new Color[lightStrips.Length];
                _lightOff = new bool[lightStrips.Length];
                for (int i = 0; i < lightStrips.Length; i++)
                    if (lightStrips[i] != null) _lightOnColor[i] = lightStrips[i].color;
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

            ResetDynamicAnomalies(type);
        }

        void ResetDynamicAnomalies(AnomalyType type)
        {
            _spawnX = player != null ? player.X : 0f;
            _lastPlayerX = _spawnX;

            // 海報
            if (posterPupils != null && _pupilHome != null)
                for (int i = 0; i < posterPupils.Length; i++)
                    if (posterPupils[i] != null) posterPupils[i].localPosition = _pupilHome[i];

            // 腳印
            if (_footprintPool != null)
                foreach (GameObject f in _footprintPool) f.SetActive(false);
            _footprintDistance = 0f;
            _wasMoving = false;
            _stopTimer = -1f;

            // 手印
            if (windowFog != null)
            {
                Color c = windowFog.color;
                c.a = type == AnomalyType.Handprints ? fogAlpha : 0f;
                windowFog.color = c;
            }
            if (handprints != null)
                foreach (GameObject h in handprints) if (h != null) h.SetActive(false);
            _handprintTimer = 0f;
            _handprintsShown = 0;

            // 燈
            if (lightStrips != null)
                for (int i = 0; i < lightStrips.Length; i++) SetLight(i, true);

            // 影子
            _shadowOffset = 0f;
            if (playerShadow != null) SetLocalX(playerShadow, 0f);

            // 門後
            if (doorFeet != null) doorFeet.SetActive(type == AnomalyType.DoorBehind);
            if (doorHandlePivot != null) doorHandlePivot.localRotation = Quaternion.identity;
            _handleTimer = 0f;
        }

        static string RoomNumber(int floor) => floor + "03";

        void Update()
        {
            UpdateClock();
            UpdateReflection();
            UpdateIVStand();
            if (player == null) return;
            UpdatePoster();
            UpdateFootprints();
            UpdateHandprints();
            UpdateLights();
            UpdateShadow();
            UpdateDoorHandle();
            _lastPlayerX = player.X;
        }

        void UpdatePoster()
        {
            if (Current != AnomalyType.Poster || posterPupils == null || _pupilHome == null) return;
            for (int i = 0; i < posterPupils.Length; i++)
            {
                Transform p = posterPupils[i];
                if (p == null) continue;
                float dx = player.X - p.position.x;
                float ox = Mathf.Clamp(dx * 0.03f, -pupilMaxOffset, pupilMaxOffset);
                p.localPosition = _pupilHome[i] + new Vector3(ox, -pupilMaxOffset * 0.4f, 0f);
            }
        }

        void UpdateFootprints()
        {
            if (Current != AnomalyType.Footprints) return;

            // 腳印慢慢淡掉
            if (_footprintPool != null)
            {
                for (int i = 0; i < _footprintPool.Length; i++)
                {
                    GameObject f = _footprintPool[i];
                    if (!f.activeSelf) continue;
                    _footprintAge[i] += Time.deltaTime;
                    SpriteRenderer sr = f.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        Color c = sr.color;
                        c.a = Mathf.Lerp(0.55f, 0f, _footprintAge[i] / footprintLifetime);
                        sr.color = c;
                    }
                    if (_footprintAge[i] >= footprintLifetime) f.SetActive(false);
                }

                _footprintDistance += Mathf.Abs(player.X - _lastPlayerX);
                if (player.IsMoving && _footprintDistance >= footprintSpacing)
                {
                    _footprintDistance = 0f;
                    SpawnFootprint(player.X - player.Facing * footprintBehindDistance);
                }
            }

            // 停下來時，身後多一聲腳步
            if (_wasMoving && !player.IsMoving) _stopTimer = 0.35f;
            _wasMoving = player.IsMoving;
            if (_stopTimer >= 0f)
            {
                _stopTimer -= Time.deltaTime;
                if (_stopTimer < 0f && footsteps != null) footsteps.PlayExtraStep();
            }
        }

        void SpawnFootprint(float x)
        {
            GameObject f = _footprintPool[_footprintNext];
            _footprintAge[_footprintNext] = 0f;
            _footprintNext = (_footprintNext + 1) % _footprintPool.Length;
            _footprintLeft = !_footprintLeft;
            Vector3 p = footprintTemplate.transform.position;
            p.x = x;
            p.y += _footprintLeft ? 0.07f : -0.07f;
            f.transform.position = p;
            f.SetActive(true);
        }

        void UpdateHandprints()
        {
            if (Current != AnomalyType.Handprints || handprints == null || observationWindow == null) return;
            if (_handprintsShown >= handprints.Length) return;
            if (Mathf.Abs(player.X - observationWindow.position.x) > handprintTriggerRange) return;

            _handprintTimer += Time.deltaTime;
            if (_handprintTimer >= handprintInterval)
            {
                _handprintTimer = 0f;
                if (handprints[_handprintsShown] != null) handprints[_handprintsShown].SetActive(true);
                _handprintsShown++;
            }
        }

        void UpdateLights()
        {
            if (Current != AnomalyType.LightsOff || lightStrips == null) return;
            for (int i = 0; i < lightStrips.Length; i++)
            {
                if (lightStrips[i] == null || _lightOff[i]) continue;
                float lx = lightStrips[i].transform.position.x;
                if (lx > _spawnX && player.X > lx + lightOffBehindDistance) SetLight(i, false);
            }
        }

        void SetLight(int i, bool on)
        {
            if (lightStrips[i] != null) lightStrips[i].color = on ? _lightOnColor[i] : lightOffColor;
            if (lightGlows != null && i < lightGlows.Length && lightGlows[i] != null) lightGlows[i].enabled = on;
            _lightOff[i] = !on;
        }

        void UpdateShadow()
        {
            if (Current != AnomalyType.ShadowReverse || playerShadow == null) return;
            float dx = player.X - _lastPlayerX;
            if (player.IsMoving)
                _shadowOffset = Mathf.Clamp(_shadowOffset - dx * 2f, -shadowMaxOffset, shadowMaxOffset);
            else
                _shadowOffset = Mathf.MoveTowards(_shadowOffset, 0f, Time.deltaTime * 1f);
            SetLocalX(playerShadow, _shadowOffset);
        }

        void UpdateDoorHandle()
        {
            if (Current != AnomalyType.DoorBehind || doorHandlePivot == null || doorFeet == null) return;
            if (Mathf.Abs(player.X - doorFeet.transform.position.x) > handleTriggerRange)
            {
                doorHandlePivot.localRotation = Quaternion.identity;
                return;
            }

            _handleTimer += Time.deltaTime;
            if (_handleTimer >= handleInterval) _handleTimer = 0f;
            // 每輪的前 0.6 秒門把往下轉再回來
            float t = _handleTimer / 0.6f;
            float angle = t < 1f ? -35f * Mathf.Sin(t * Mathf.PI) : 0f;
            doorHandlePivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        static void SetLocalX(Transform t, float x)
        {
            Vector3 p = t.localPosition;
            p.x = x;
            t.localPosition = p;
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
