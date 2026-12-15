using UnityEngine;

namespace Gutao
{
    /// <summary>
    /// 警鈴（回頭時的普通蜂鳴）與日光燈嗡嗡聲。聲音都用程式產生，不需要音檔；
    /// 之後有正式音效時，把 AudioClip 指定到 customAlarm / customHum 即可。
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GutaoAlarm : MonoBehaviour
    {
        [Header("警鈴")]
        public AudioClip customAlarm;
        public float frequency = 880f;
        public int beeps = 4;
        [Range(0f, 1f)] public float alarmVolume = 0.35f;

        [Header("日光燈嗡嗡聲")]
        public bool playHum = true;
        public AudioClip customHum;
        [Range(0f, 1f)] public float humVolume = 0.05f;

        AudioSource _alarmSource;
        AudioClip _alarmClip;

        void Awake()
        {
            _alarmSource = GetComponent<AudioSource>();
            _alarmSource.playOnAwake = false;
            _alarmClip = customAlarm != null ? customAlarm : BuildBeep();

            if (playHum)
            {
                AudioSource hum = gameObject.AddComponent<AudioSource>();
                hum.clip = customHum != null ? customHum : BuildHum();
                hum.loop = true;
                hum.volume = humVolume;
                hum.Play();
            }
        }

        public void PlayAlarm()
        {
            if (_alarmSource != null && _alarmClip != null)
                _alarmSource.PlayOneShot(_alarmClip, alarmVolume);
        }

        AudioClip BuildBeep()
        {
            const int sr = 44100;
            const float on = 0.22f, off = 0.13f, period = on + off;
            int len = Mathf.CeilToInt(sr * period * beeps);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float c = t % period;
                if (c >= on) continue;
                float env = Mathf.Clamp01(c * 80f) * Mathf.Clamp01((on - c) * 80f);
                data[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * frequency * t)) * 0.5f * env;
            }
            AudioClip clip = AudioClip.Create("GutaoAlarm", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildHum()
        {
            const int sr = 44100;
            float[] data = new float[sr]; // 剛好一秒，整數週期，可無縫循環
            for (int i = 0; i < sr; i++)
            {
                float t = (float)i / sr;
                data[i] = 0.5f * Mathf.Sin(2f * Mathf.PI * 100f * t)
                        + 0.25f * Mathf.Sin(2f * Mathf.PI * 200f * t)
                        + 0.1f * Mathf.Sin(2f * Mathf.PI * 300f * t);
            }
            AudioClip clip = AudioClip.Create("GutaoHum", sr, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
