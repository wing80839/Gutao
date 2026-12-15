using UnityEngine;

namespace Gutao
{
    /// <summary>連續捲動鏡頭：水平跟著主角，限制在走廊範圍內。</summary>
    public class GutaoCameraFollow : MonoBehaviour
    {
        public Transform target;
        public float minX = 4.5f;
        public float maxX = 31f;
        public float smooth = 6f;

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 p = transform.position;
            float tx = Mathf.Clamp(target.position.x, minX, maxX);
            p.x = Mathf.Lerp(p.x, tx, 1f - Mathf.Exp(-smooth * Time.deltaTime));
            transform.position = p;
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(target.position.x, minX, maxX);
            transform.position = p;
        }
    }
}
