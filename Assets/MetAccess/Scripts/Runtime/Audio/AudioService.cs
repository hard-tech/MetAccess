using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Sons générés par code (aucun fichier audio) : bips lecteur, buzzer POTL,
    /// sonnerie d'alarme de la supervision, clics d'interface.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        const int Rate = 44100;
        AudioClip m_BeepOk, m_BeepDenied, m_Buzzer, m_AlarmChime, m_Click, m_Error, m_DoorClunk, m_Success, m_Rattle;
        AudioSource m_UiSource;
        AudioSource[] m_Pool;
        int m_PoolIndex;

        public static AudioService Create()
        {
            var go = new GameObject("AudioService");
            var a = go.AddComponent<AudioService>();
            a.Build();
            return a;
        }

        void Build()
        {
            m_BeepOk = Sequence("BeepOk", 0.35f, false, (1800, 0.08f), (0, 0.05f), (1800, 0.08f));
            m_BeepDenied = Sequence("BeepDenied", 0.35f, true, (420, 0.55f));
            m_Buzzer = Sequence("Buzzer", 0.3f, true, (900, 0.25f), (0, 0.25f));
            m_AlarmChime = Sequence("AlarmChime", 0.35f, false, (880, 0.18f), (660, 0.18f), (0, 0.6f));
            m_Click = Sequence("Click", 0.25f, false, (2400, 0.02f));
            m_Error = Sequence("Error", 0.3f, true, (220, 0.12f));
            m_DoorClunk = Noise("DoorClunk", 0.08f, 0.5f);
            m_Rattle = Noise("Rattle", 0.25f, 0.35f);
            m_Success = Sequence("Success", 0.3f, false, (660, 0.1f), (880, 0.1f), (1320, 0.18f));

            m_UiSource = gameObject.AddComponent<AudioSource>();
            m_UiSource.spatialBlend = 0f;
            m_UiSource.playOnAwake = false;

            m_Pool = new AudioSource[8];
            for (int i = 0; i < m_Pool.Length; i++)
            {
                var go = new GameObject("AudioPool" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.spatialBlend = 1f;
                s.minDistance = 1f;
                s.maxDistance = 20f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.playOnAwake = false;
                m_Pool[i] = s;
            }
        }

        // --- Générateurs ---------------------------------------------------
        static AudioClip Sequence(string name, float volume, bool square, params (float freq, float dur)[] parts)
        {
            float total = 0f;
            foreach (var p in parts) total += p.dur;
            int samples = Mathf.Max(1, Mathf.CeilToInt(total * Rate));
            var data = new float[samples];
            int idx = 0;
            foreach (var p in parts)
            {
                int n = Mathf.CeilToInt(p.dur * Rate);
                for (int i = 0; i < n && idx < samples; i++, idx++)
                {
                    if (p.freq <= 0f) { data[idx] = 0f; continue; }
                    float t = (float)i / Rate;
                    float env = Mathf.Clamp01(i / (Rate * 0.005f)) * Mathf.Clamp01((n - i) / (Rate * 0.01f));
                    float s = Mathf.Sin(2f * Mathf.PI * p.freq * t);
                    if (square) s = Mathf.Sign(s) * 0.6f;
                    data[idx] = s * env * volume;
                }
            }
            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Noise(string name, float dur, float volume)
        {
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            var rnd = new System.Random(42);
            for (int i = 0; i < n; i++)
            {
                float env = 1f - (float)i / n;
                data[i] = ((float)rnd.NextDouble() * 2f - 1f) * env * env * volume;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // --- Lecture ------------------------------------------------------
        public void PlayAt(AudioClip clip, Vector3 pos, float volume = 1f)
        {
            if (clip == null) return;
            var s = m_Pool[m_PoolIndex];
            m_PoolIndex = (m_PoolIndex + 1) % m_Pool.Length;
            s.transform.position = pos;
            s.volume = volume;
            s.PlayOneShot(clip);
        }

        public void PlayUiClick() => m_UiSource.PlayOneShot(m_Click, 0.6f);
        public void PlayUiError() => m_UiSource.PlayOneShot(m_Error, 0.6f);
        public void PlaySuccess() => m_UiSource.PlayOneShot(m_Success, 0.8f);
        public void PlayBeepOk(Vector3 p) => PlayAt(m_BeepOk, p);
        public void PlayBeepDenied(Vector3 p) => PlayAt(m_BeepDenied, p);
        public void PlayDoorClunk(Vector3 p) => PlayAt(m_DoorClunk, p);
        public void PlayRattle(Vector3 p) => PlayAt(m_Rattle, p);
        public void PlayChime(Vector3 p) => PlayAt(m_AlarmChime, p);

        /// <summary>Crée une source en boucle (buzzer du lecteur, sonnerie de la supervision).</summary>
        public AudioSource CreateLoop(Transform parent, Vector3 localPos, bool alarmChime, float volume)
        {
            var go = new GameObject(alarmChime ? "AlarmLoop" : "BuzzerLoop");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var s = go.AddComponent<AudioSource>();
            s.clip = alarmChime ? m_AlarmChime : m_Buzzer;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.minDistance = 1.5f;
            s.maxDistance = 25f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.volume = volume;
            return s;
        }
    }
}
