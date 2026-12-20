using UnityEngine;

namespace Riddler.Characters
{
    /// <summary>
    /// Amplitude-driven lip sync: reads the character's voice AudioSource output each frame and turns
    /// loudness into jaw opening with attack/release smoothing. Works with any recorded voice clip,
    /// so replacing the scratch voices with real actors needs no changes here.
    /// </summary>
    [RequireComponent(typeof(HumanoidRig))]
    public class LipSync : MonoBehaviour
    {
        public float gain = 9f;
        public float attack = 28f, release = 14f;
        public float Open { get; private set; }

        AudioSource src;
        readonly float[] buf = new float[256];
        float syllable;

        void Start() => src = GetComponent<HumanoidRig>().voice;

        void Update()
        {
            float target = 0f;
            if (src && src.isPlaying)
            {
                src.GetOutputData(buf, 0);
                float sum = 0f;
                for (int i = 0; i < buf.Length; i++) sum += buf[i] * buf[i];
                float rms = Mathf.Sqrt(sum / buf.Length);
                target = Mathf.Clamp01((rms - 0.01f) * gain);
                // break steady vowels into syllable-like motion so the mouth never freezes open
                syllable += Time.deltaTime * 11f;
                target *= 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(syllable));
            }
            float rate = target > Open ? attack : release;
            Open = Mathf.Lerp(Open, target, 1f - Mathf.Exp(-rate * Time.deltaTime));
        }
    }
}
