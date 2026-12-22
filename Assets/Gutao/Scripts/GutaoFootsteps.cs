using UnityEngine;

namespace Gutao
{
    /// <summary>
    /// 主角的腳步聲：每走一段距離響一聲（跑步時自然變快）。
    /// 「多一組腳印」異常會呼叫 PlayExtraStep，在主角停下後多響一聲。
    /// 聲音用程式產生；有正式音效時指定到 customStep 即可。
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GutaoFootsteps : MonoBehaviour
    {
        public GutaoPlayer player;
        public AudioClip customStep;
        public float strideDistance = 0.9f;
        [Range(0f, 1f)] public float stepVolume = 0.15f;
        [Range(0f, 1f)] public float extraStepLoudness = 0.2f;

        AudioSource _source;
        AudioClip _clip;
        float _distance;
        float _lastX;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _clip = customStep != null ? customStep : BuildStep();
            if (player == null) player = GetComponent<GutaoPlayer>();
            if (player != null) _lastX = player.X;
        }

        void Update()
        {
            if (player == null) return;
            float x = player.X;
            float moved = Mathf.Abs(x - _lastX);
            _lastX = x;

            // 被傳送（換樓層）時不要響
            if (moved > 1f) { _distance = 0f; return; }

            if (player.IsMoving)
            {
                _distance += moved;
                if (_distance >= strideDistance)
                {
                    _distance = 0f;
                    _source.pitch = Random.Range(0.95f, 1.03f);
                    _source.PlayOneShot(_clip, stepVolume);
                }
            }
            else
            {
                _distance = strideDistance * 0.6f; // 起步很快就會響第一聲
            }
        }

        /// <summary>多出來的一聲腳步：音調稍低，像是從身後傳來。</summary>
        public void PlayExtraStep()
        {
            if (_source == null || _clip == null) return;
            _source.pitch = 0.85f;
            _source.PlayOneShot(_clip, extraStepLoudness);
        }

        /// <summary>柔和的「咚」：以低頻為主、起音放軟，只留一點點悶住的雜訊。</summary>
        static AudioClip BuildStep()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.16f);
            float[] data = new float[len];
            System.Random rng = new System.Random(7);
            float lp1 = 0f, lp2 = 0f;
            float peak = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 += (noise - lp1) * 0.02f; // 兩次低通，把刺耳的高頻濾掉
                lp2 += (lp1 - lp2) * 0.02f;
                float attack = Mathf.Clamp01(t / 0.012f);          // 12ms 起音，不會「啪」一聲
                float body = Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 28f);
                float scuff = lp2 * 6f * Mathf.Exp(-t * 35f);
                float v = (body * 0.8f + scuff * 0.2f) * attack;
                data[i] = v;
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            if (peak > 0f)
                for (int i = 0; i < len; i++) data[i] = data[i] / peak * 0.8f;
            AudioClip clip = AudioClip.Create("GutaoStep", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
