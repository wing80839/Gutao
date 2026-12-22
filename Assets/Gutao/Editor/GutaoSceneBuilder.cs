using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gutao.EditorTools
{
    /// <summary>
    /// 選單「Gutao → 建立原型場景」：自動建立《希狼孤逃》原型走廊場景。
    /// 只會在 Assets/Gutao 底下新增檔案，不會修改專案裡其他東西。
    /// </summary>
    public static class GutaoSceneBuilder
    {
        const string Root = "Assets/Gutao";
        const string ScenePath = Root + "/Scenes/Gutao_Prototype.unity";
        const string SpritePath = Root + "/Art/Placeholder_White.png";
        const string TemplatePath = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

        // 配色：冷調藍紫，紅色只用在出口燈。
        static readonly Color Wall = Hex("2B2A4C");
        static readonly Color WallLow = Hex("232242");
        static readonly Color Floor = Hex("16152B");
        static readonly Color CeilingLight = Hex("CFCBEA");
        static readonly Color Door = Hex("3E3D6B");
        static readonly Color RoomDoor = Hex("4B4A80");
        static readonly Color Plate = Hex("D8D6F0");
        static readonly Color PlateText = Hex("1A1930");
        static readonly Color Glass = Hex("0E0D1E");
        static readonly Color Frame = Hex("5A5890");
        static readonly Color Station = Hex("4F4D85");
        static readonly Color Metal = Hex("8A88B8");
        static readonly Color FireDoor = Hex("34506A");
        static readonly Color ExitRed = Hex("E0202A");
        static readonly Color PlayerColor = Hex("6C63FF");
        static readonly Color Soft = new Color(0.85f, 0.84f, 0.95f, 0.75f);

        static Sprite _white;
        static Font _font;

        [MenuItem("Gutao/建立原型場景")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                if (!EditorUtility.DisplayDialog("希狼孤逃",
                        "原型場景已經存在，要重新建立嗎？\n（只會覆蓋 " + ScenePath + "）", "重新建立", "取消"))
                    return;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(ScenePath);
            }

            EnsureFolder(Root + "/Scenes");
            EnsureFolder(Root + "/Art");
            _white = EnsureWhiteSprite();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Scene scene;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TemplatePath) != null && AssetDatabase.CopyAsset(TemplatePath, ScenePath))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else
                scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            BuildContent();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
            Debug.Log("[Gutao] 原型場景已建立：" + ScenePath + "，按下 Play 開始試玩。");
        }

        static void BuildContent()
        {
            // ---------- 環境 ----------
            Transform env = new GameObject("Corridor").transform;

            Box("Wall", env, 18f, 0.5f, 50f, 7f, Wall, -20);
            Box("WallLower", env, 18f, -2.2f, 50f, 1.6f, WallLow, -19);
            Box("Floor", env, 18f, -4f, 50f, 2f, Floor, -18);
            System.Collections.Generic.List<SpriteRenderer> strips = new System.Collections.Generic.List<SpriteRenderer>();
            System.Collections.Generic.List<SpriteRenderer> glows = new System.Collections.Generic.List<SpriteRenderer>();
            Transform lights = Group("CeilingLights", env, 0f, 0f);
            for (float x = -3f; x <= 40f; x += 6f)
            {
                Transform l = Group("CeilingLight", lights, x, 0f);
                strips.Add(Box("Strip", l, 0f, 3.6f, 2f, 0.15f, CeilingLight, -15).GetComponent<SpriteRenderer>());
                glows.Add(Box("Glow", l, 0f, 0.25f, 2.6f, 6.5f, new Color(0.85f, 0.84f, 1f, 0.06f), -14).GetComponent<SpriteRenderer>());
            }

            // 地標 1：自己的病房（左）
            Transform room = Group("Landmark_MyRoom", env, 0f, 0f);
            Box("Door", room, 0f, -1.25f, 1.8f, 3.5f, RoomDoor, -5);
            Box("DoorWindow", room, 0f, -0.4f, 0.6f, 0.6f, Glass, -4);
            Box("DoorPlate", room, 0f, 0.85f, 1.1f, 0.42f, Plate, -4);
            TextMesh doorPlateText = Label("DoorPlateText", room, "1003", 0f, 0.85f, 0.3f, PlateText, 5);

            Box("Nameplate", room, 2.6f, 0.2f, 1.7f, 0.5f, Plate, -4);
            TextMesh nameplateText = Label("NameplateText", room, "待出院", 2.6f, 0.2f, 0.3f, PlateText, 5);
            Label("NameplateCaption", room, "床位 03", 2.6f, 0.7f, 0.2f, Soft, 5);

            // 觀察窗
            Transform window = Group("ObservationWindow", env, 8f, 0.6f);
            Box("Frame", window, 0f, 0f, 3.4f, 2.2f, Frame, -6);
            Box("Glass", window, 0f, 0f, 3f, 1.8f, Glass, -5);
            Color refl = PlayerColor; refl.a = 0.35f;
            GameObject reflection = Box("Reflection", env, 8f, 0.15f, 0.5f, 1.0f, refl, -4);
            SpriteRenderer windowFog = Box("Fog", window, 0f, 0f, 3f, 1.8f, new Color(0.85f, 0.87f, 0.95f, 0f), -3).GetComponent<SpriteRenderer>();
            Vector2[] handPos = { new Vector2(-0.9f, 0.3f), new Vector2(0.6f, -0.2f), new Vector2(-0.2f, 0.45f), new Vector2(1.0f, 0.35f), new Vector2(-1.1f, -0.4f) };
            GameObject[] handprints = new GameObject[handPos.Length];
            Color hand = new Color(0.9f, 0.92f, 1f, 0.6f);
            for (int i = 0; i < handPos.Length; i++)
            {
                Transform h = Group("Handprint_" + i, window, handPos[i].x, handPos[i].y);
                Box("Palm", h, 0f, 0f, 0.26f, 0.26f, hand, -2);
                for (int f = 0; f < 4; f++)
                    Box("Finger", h, -0.1f + f * 0.067f, 0.22f, 0.045f, 0.18f, hand, -2);
                Box("Thumb", h, 0.17f, 0.02f, 0.12f, 0.045f, hand, -2);
                h.gameObject.SetActive(false);
                handprints[i] = h.gameObject;
            }

            // 衛教海報
            Transform poster = Group("HealthPoster", env, 12.5f, 0.8f);
            Box("Paper", poster, 0f, 0f, 1.4f, 1.9f, Plate, -6);
            Box("Head", poster, 0f, 0.35f, 0.7f, 0.75f, Hex("B9B6DA"), -5);
            Box("EyeWhiteL", poster, -0.15f, 0.42f, 0.18f, 0.12f, Color.white, -4);
            Box("EyeWhiteR", poster, 0.15f, 0.42f, 0.18f, 0.12f, Color.white, -4);
            Transform pupilL = Box("PupilL", poster, -0.15f, 0.42f, 0.07f, 0.07f, PlateText, -3).transform;
            Transform pupilR = Box("PupilR", poster, 0.15f, 0.42f, 0.07f, 0.07f, PlateText, -3).transform;
            Label("PosterText", poster, "洗手五步驟", 0f, -0.5f, 0.2f, PlateText, 5);

            // 地標 2：護理站（中）
            Transform station = Group("Landmark_NurseStation", env, 18f, 0f);
            Box("Counter", station, 0f, -2.1f, 6f, 1.8f, Station, -3);
            Box("CounterTop", station, 0f, -1.15f, 6.4f, 0.2f, Metal, -2);
            Label("StationSign", station, "護理站", 0f, 2.7f, 0.45f, Soft, 5);
            Box("ClockFace", station, 0f, 1.5f, 1.2f, 1.2f, Plate, -2);
            Transform hourPivot = Group("HourHandPivot", station, 0f, 1.5f);
            Box("HourHand", hourPivot, 0f, 0.2f, 0.09f, 0.4f, PlateText, -1);
            Transform minutePivot = Group("MinuteHandPivot", station, 0f, 1.5f);
            Box("MinuteHand", minutePivot, 0f, 0.28f, 0.05f, 0.56f, PlateText, -1);
            Box("ClockCenter", station, 0f, 1.5f, 0.12f, 0.12f, PlateText, 0);

            // 點滴架
            Transform iv = Group("IVStand", env, 24f, 0f);
            Box("Pole", iv, 0f, -1.5f, 0.08f, 3f, Metal, -1);
            Box("Base", iv, 0f, -2.95f, 0.8f, 0.1f, Metal, -1);
            Box("Hook", iv, 0f, 0f, 0.5f, 0.06f, Metal, -1);
            Box("Bag", iv, 0.18f, -0.35f, 0.3f, 0.5f, new Color(0.66f, 0.88f, 0.91f, 0.6f), 0);

            // 多出來的門（異常用，預設隱藏）
            Transform extra = Group("ExtraDoor", env, 29f, 0f);
            Box("Door", extra, 0f, -1.25f, 1.8f, 3.5f, Door, -5);
            Box("DoorWindow", extra, 0f, -0.4f, 0.6f, 0.6f, Glass, -4);
            Box("DoorPlate", extra, 0f, 0.85f, 1.1f, 0.42f, Plate, -4);
            extra.gameObject.SetActive(false);

            // 地標 3：樓梯口（右）
            Transform stairs = Group("Landmark_Stairs", env, 36f, 0f);
            Box("FireDoor", stairs, 0f, -1.25f, 2.2f, 3.5f, FireDoor, -5);
            Box("DoorSplit", stairs, 0f, -1.25f, 0.06f, 3.5f, Glass, -4);
            Box("ExitSign", stairs, 0f, 1.1f, 1.6f, 0.5f, ExitRed, -4);
            Label("ExitText", stairs, "EXIT 出口", 0f, 1.1f, 0.25f, Color.white, 5);
            Transform handlePivot = Group("HandlePivot", stairs, 0.45f, -1.4f);
            Box("Handle", handlePivot, 0.18f, 0f, 0.36f, 0.08f, Metal, -3);
            Box("GapLight", stairs, 0f, -2.97f, 2.0f, 0.05f, new Color(1f, 0.95f, 0.75f, 0.6f), -3);
            Transform feet = Group("FeetUnderDoor", stairs, 0f, 0f);
            Box("FootL", feet, -0.3f, -2.97f, 0.3f, 0.06f, Color.black, -2);
            Box("FootR", feet, 0.25f, -2.97f, 0.3f, 0.06f, Color.black, -2);
            feet.gameObject.SetActive(false);

            // 腳印樣板（執行時會複製）
            GameObject footprintTemplate = Box("FootprintTemplate", env, 0f, -3.15f, 0.26f, 0.07f, new Color(0.55f, 0.7f, 0.9f, 0.55f), -8);
            footprintTemplate.SetActive(false);
            TextMesh wallFloorText = Label("WallFloorNumber", env, "10F", 32.5f, 1.8f, 0.9f, new Color(0.85f, 0.84f, 0.95f, 0.5f), 4);

            // ---------- 主角 ----------
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0.6f, -3f, 0f);
            GameObject shadow = Box("Shadow", playerGo.transform, 0f, 0.02f, 1.1f, 0.14f, new Color(0f, 0f, 0f, 0.55f), 9);
            Transform visual = Group("Visual", playerGo.transform, 0f, 0f);
            Box("Body", visual, 0f, 0.8f, 0.7f, 1.6f, PlayerColor, 10);
            Box("Eye", visual, 0.18f, 1.3f, 0.14f, 0.14f, Color.white, 11);
            GutaoPlayer player = playerGo.AddComponent<GutaoPlayer>();
            player.visual = visual;
            playerGo.AddComponent<AudioSource>();
            GutaoFootsteps footsteps = playerGo.AddComponent<GutaoFootsteps>();
            footsteps.player = player;

            // ---------- 鏡頭 ----------
            Camera cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("0B0A16");
            cam.transform.position = new Vector3(4.5f, 0f, -10f);
            GutaoCameraFollow follow = cam.GetComponent<GutaoCameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<GutaoCameraFollow>();
            follow.target = playerGo.transform;

            // ---------- UI ----------
            GutaoUI ui = BuildUI();
            player.ui = ui;

            // ---------- 管理器 ----------
            GameObject game = new GameObject("GutaoGame");
            GutaoAnomalyDirector director = game.AddComponent<GutaoAnomalyDirector>();
            director.player = player;
            director.nameplateText = nameplateText;
            director.clockHourHand = hourPivot;
            director.clockMinuteHand = minutePivot;
            director.observationWindow = window;
            director.reflection = reflection.transform;
            director.ivStand = iv;
            director.doorPlateText = doorPlateText;
            director.extraDoor = extra.gameObject;
            director.posterPupils = new[] { pupilL, pupilR };
            director.footprintTemplate = footprintTemplate;
            director.footsteps = footsteps;
            director.windowFog = windowFog;
            director.handprints = handprints;
            director.lightStrips = strips.ToArray();
            director.lightGlows = glows.ToArray();
            director.playerShadow = shadow.transform;
            director.doorHandlePivot = handlePivot;
            director.doorFeet = feet.gameObject;

            GutaoAlarm alarm = game.AddComponent<GutaoAlarm>();

            GutaoGameManager gm = game.AddComponent<GutaoGameManager>();
            gm.player = player;
            gm.director = director;
            gm.ui = ui;
            gm.alarm = alarm;
            gm.cameraFollow = follow;
            gm.wallFloorText = wallFloorText;
        }

        static GutaoUI BuildUI()
        {
            GameObject canvasGo = new GameObject("GutaoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform c = canvasGo.transform;

            Text floorText = UIText("FloorText", c, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(300f, 90f), 64, TextAnchor.UpperLeft, "10F");
            Text hintText = UIText("HintText", c, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1800f, 50f), 26, TextAnchor.LowerCenter,
                "A / D 或 ← / → 移動　｜　Shift 跑步　｜　Tab 異常紀錄　｜　沒有異常：往右走下樓　｜　有異常：回頭走回病房");
            hintText.color = new Color(1f, 1f, 1f, 0.55f);

            // 異常紀錄面板
            GameObject panel = new GameObject("LogPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(c, false);
            Stretch(panel.GetComponent<RectTransform>(), new Vector2(0.2f, 0.06f), new Vector2(0.8f, 0.94f));
            Image panelImg = panel.GetComponent<Image>();
            panelImg.color = new Color(0.05f, 0.04f, 0.1f, 0.92f);
            panelImg.raycastTarget = false;
            Text logText = UIText("LogText", panel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 28, TextAnchor.UpperLeft, "");
            RectTransform lrt = logText.rectTransform;
            lrt.offsetMin = new Vector2(50f, 40f);
            lrt.offsetMax = new Vector2(-50f, -40f);

            // 黑幕（一開始全黑）
            GameObject fade = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            fade.transform.SetParent(c, false);
            Stretch(fade.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            Image fadeImg = fade.GetComponent<Image>();
            fadeImg.color = Color.black;
            fadeImg.raycastTarget = false;

            Text messageText = UIText("MessageText", c, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(1600f, 400f), 40, TextAnchor.MiddleCenter, "");

            GutaoUI ui = canvasGo.AddComponent<GutaoUI>();
            ui.floorText = floorText;
            ui.hintText = hintText;
            ui.logPanel = panel;
            ui.logText = logText;
            ui.fadeImage = fadeImg;
            ui.messageText = messageText;
            return ui;
        }

        // ---------- 小工具 ----------

        static GameObject Box(string name, Transform parent, float x, float y, float w, float h, Color color, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _white;
            sr.color = color;
            sr.sortingOrder = order;
            return go;
        }

        static Transform Group(string name, Transform parent, float x, float y)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            return go.transform;
        }

        static TextMesh Label(string name, Transform parent, string text, float x, float y, float height, Color color, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = _font;
            tm.fontSize = 64;
            tm.characterSize = height * 10f / 64f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (_font != null) mr.sharedMaterial = _font.material;
            mr.sortingOrder = order;
            return tm;
        }

        static Text UIText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, string text)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin == anchorMax ? anchorMin.x : 0.5f, anchorMin == anchorMax ? anchorMin.y : 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text t = go.GetComponent<Text>();
            t.font = _font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = Color.white;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static Sprite EnsureWhiteSprite()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (existing != null) return existing;

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 4f;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }
    }
}
