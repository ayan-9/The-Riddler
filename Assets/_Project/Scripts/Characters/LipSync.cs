using UnityEngine;

namespace Riddler.Characters
{
    /// <summary>
    /// Amplitude-driven lip sync: reads the character's voice AudioSource output each frame and turns
    /// loudness into jaw opening with attack/release smoothing. Works with any recorded voice clip,
    /// so replacing the scratch voices with real actors needs no changes here.
    /// In the browser build AudioSource.GetOutputData returns silence (Web Audio gives Unity no samples),
    /// so there, and whenever the measured output stays silent while a clip plays, the jaw is driven by a
    /// syllable rhythm instead, timed to the clip so the mouth moves exactly while the line is heard.
    /// </summary>
    [RequireComponent(typeof(HumanoidRig))]
    public class LipSync : MonoBehaviour
    {
        public float gain = 9f;
        public float attack = 28f, release = 14f;
        public float Open { get; private set; }

        AudioSource src;
        readonly float[] buf = new float[256];
        float syllable, silentFor, seed;

        static readonly bool noOutputData =
#if UNITY_WEBGL && !UNITY_EDITOR
            true;
#else
            false;
#endif

        void Start()
        {
            src = GetComponent<HumanoidRig>().voice;
            seed = Random.Range(0f, 100f);
        }

        void Update()
        {
            if (!src) src = GetComponent<HumanoidRig>().voice;
            float target = 0f;
            if (src && src.isPlaying && src.clip)
            {
                float measured = 0f;
                if (!noOutputData)
                {
                    src.GetOutputData(buf, 0);
                    float sum = 0f;
                    for (int i = 0; i < buf.Length; i++) sum += buf[i] * buf[i];
                    float rms = Mathf.Sqrt(sum / buf.Length);
                    measured = Mathf.Clamp01((rms - 0.01f) * gain);
                    silentFor = rms > 0.002f ? 0f : silentFor + Time.deltaTime;
                }
                // fall back to a syllable rhythm when the platform gives no samples (or keeps giving zeros)
                bool synth = noOutputData || silentFor > 0.25f;
                target = synth ? Syllables(src.time) : measured;
                // break steady vowels into syllable-like motion so the mouth never freezes open
                syllable += Time.deltaTime * 11f;
                if (!synth) target *= 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(syllable));
                // close the mouth over the clip's last moments (TTS clips end in a short tail of silence)
                float left = src.clip.length - src.time;
                if (left < 0.12f) target *= Mathf.Clamp01(left / 0.12f);
            }
            else silentFor = 0f;
            float rate = target > Open ? attack : release;
            Open = Mathf.Lerp(Open, target, 1f - Mathf.Exp(-rate * Time.deltaTime));
        }

        /// <summary>Speech-like jaw rhythm (~5-6 syllables/s with short word gaps) keyed to the clip time.</summary>
        float Syllables(float t)
        {
            t *= Mathf.Max(0.5f, src.pitch);
            float s = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 5.5f + Mathf.PerlinNoise(seed, t * 1.3f) * 3f));
            float loud = 0.45f + 0.55f * Mathf.PerlinNoise(t * 2.1f, seed);
            float gap = Mathf.PerlinNoise(seed + 7f, t * 2.6f) < 0.28f ? 0.1f : 1f; // brief pauses between words
            if (t < 0.08f) gap *= t / 0.08f;
            return Mathf.Clamp01(s * loud * gap * 0.95f);
        }
    }
}
