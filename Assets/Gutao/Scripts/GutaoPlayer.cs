using UnityEngine;
using UnityEngine.InputSystem;

namespace Gutao
{
    /// <summary>主角：只有左右移動，另外用 Tab 開關異常紀錄。</summary>
    public class GutaoPlayer : MonoBehaviour
    {
        public float speed = 3.5f;
        public float minX = -1f;
        public float maxX = 36.2f;

        [Tooltip("會左右翻轉、上下晃動的外觀物件")]
        public Transform visual;
        public GutaoUI ui;

        [HideInInspector] public bool canMove = true;

        public int Facing { get; private set; } = 1;
        public float X => transform.position.x;

        float _bob;

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.tabKey.wasPressedThisFrame && ui != null && ui.CanToggleLog)
                ui.ToggleLog();

            float input = 0f;
            bool logOpen = ui != null && ui.LogOpen;
            if (canMove && !logOpen)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input += 1f;
            }

            if (input != 0f)
            {
                Facing = input > 0f ? 1 : -1;
                Vector3 p = transform.position;
                p.x = Mathf.Clamp(p.x + input * speed * Time.deltaTime, minX, maxX);
                transform.position = p;
                _bob += Time.deltaTime * 10f;
            }
            else
            {
                _bob = 0f;
            }

            if (visual != null)
            {
                Vector3 s = visual.localScale;
                s.x = Mathf.Abs(s.x) * Facing;
                visual.localScale = s;
                visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_bob)) * 0.06f, 0f);
            }
        }

        public void Teleport(float x)
        {
            Vector3 p = transform.position;
            p.x = x;
            transform.position = p;
            Facing = 1;
        }
    }
}
