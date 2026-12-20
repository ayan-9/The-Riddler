using System.Collections.Generic;
using UnityEngine;

namespace Riddler.Audio
{
    /// <summary>
    /// Procedurally synthesised sound effects and music beds. These are real, audible sounds generated
    /// from DSP code (noise, filters, oscillators) so the game has a full soundscape without downloaded
    /// assets. Each can be replaced by dropping a clip of the same name into Resources/Audio.
    /// </summary>
    public static class AudioSynth
    {
        const int SR = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public static AudioClip Get(string name)
        {
            if (cache.TryGetValue(name, out var c) && c) return c;
            c = AudioLibrary.Sound(name);                       // 1. clip assigned in the Audio Library asset
            if (c == null) c = Resources.Load<AudioClip>("Audio/" + name);   // 2. Resources/Audio/<name>.wav
            if (c == null)
            {
                switch (name)
                {
                    case "rain": c = Rain(); break;
                    case "breath": c = Breath(); break;
                    case "knock": c = Knock(); break;
                    case "applause": c = Applause(); break;
                    case "alarm": c = Alarm(); break;
                    case "engine": c = Engine(); break;
                    case "cell_door": c = CellDoor(); break;
                    case "explosion": c = Explosion(); break;
                    case "footstep": c = Footstep(); break;
                    case "click": c = Click(); break;
                    case "success": c = Success(); break;
                    case "error": c = ErrorBuzz(); break;
                    case "door": c = Door(); break;
                    case "music_grief": c = Pad("music_grief", new[] { 57, 53, 60, 55 }, 7f, 0.5f); break;   // Am F C G
                    case "music_suspense": c = Drone("music_suspense"); break;
                    case "music_ending": c = Pad("music_ending", new[] { 50, 46, 53, 48 }, 6f, 0.55f); break;
                    case "traffic": c = Traffic(); break;
                    case "horn": c = Horn(); break;
                    case "siren": c = Siren(); break;
                    case "glass": c = Glass(); break;
                    case "typing": c = Typing(); break;
                    case "notify": c = Notify(); break;
                    case "heartbeat": c = Heartbeat(); break;
                    case "bag": c = Bag(); break;
                    case "whoosh": c = Whoosh(); break;
                    default: Debug.LogWarning($"[AudioSynth] Unknown sound '{name}'"); return null;
                }
            }
            cache[name] = c;
            return c;
        }

        static AudioClip Make(string name, float[] data, int channels = 1)
        {
            var clip = AudioClip.Create(name, data.Length / channels, channels, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Rand(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 8388608f - 1f; }

        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d);

        /// <summary>A soft intake of breath before an emotional line (filtered noise, rising then falling).</summary>
        static AudioClip Breath()
        {
            float len = 0.55f; int n = (int)(SR * len); var d = new float[n]; uint s = 777;
            float lp = 0, hp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float w = Rand(ref s);
                lp += 0.18f * (w - lp); hp += 0.02f * (lp - hp);
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)) * (1f - t * 0.3f);
                d[i] = (lp - hp) * env * 0.55f;
            }
            return Make("breath", d);
        }

        static AudioClip Rain()
        {
            // Stereo: lowpassed pink-ish noise bed + randomly spaced droplet ticks. Loops seamlessly.
            float len = 8f; int n = (int)(SR * len); var d = new float[n * 2]; uint s = 12345;
            float l1 = 0, l2 = 0, r1 = 0, r2 = 0;
            for (int i = 0; i < n; i++)
            {
                float wl = Rand(ref s), wr = Rand(ref s);
                l1 += 0.08f * (wl - l1); l2 += 0.02f * (wl - l2);
                r1 += 0.08f * (wr - r1); r2 += 0.02f * (wr - r2);
                float L = (l1 - l2) * 2.2f + l2 * 0.6f, R = (r1 - r2) * 2.2f + r2 * 0.6f;
                d[i * 2] = L * 0.5f; d[i * 2 + 1] = R * 0.5f;
            }
            for (int k = 0; k < 900; k++)
            {
                int at = (int)((Rand(ref s) * 0.5f + 0.5f) * (n - 2000)); float amp = 0.05f + (Rand(ref s) * 0.5f + 0.5f) * 0.12f;
                int ch = Rand(ref s) > 0 ? 0 : 1; float f = 2500 + Rand(ref s) * 1500;
                for (int j = 0; j < 600; j++) d[(at + j) * 2 + ch] += Mathf.Sin(j * f / SR * 6.283f) * amp * Mathf.Exp(-j / 90f);
            }
            int fade = 4000; // crossfade tail into head for a clean loop
            for (int i = 0; i < fade; i++) { float t = i / (float)fade; for (int ch = 0; ch < 2; ch++) d[i * 2 + ch] = d[i * 2 + ch] * t + d[(n - fade + i) * 2 + ch] * (1 - t); }
            return Make("rain", d, 2);
        }

        static AudioClip Knock()
        {
            int n = (int)(SR * 1.6f); var d = new float[n]; uint s = 99;
            float[] at = { 0f, 0.38f, 0.74f };
            foreach (var t0 in at)
            {
                int st = (int)(t0 * SR);
                for (int i = 0; i < SR * 0.25f && st + i < n; i++)
                {
                    float t = i / (float)SR;
                    float body = Mathf.Sin(6.283f * 95 * t) * 0.9f + Mathf.Sin(6.283f * 180 * t) * 0.4f;
                    d[st + i] += (body + Rand(ref s) * 0.6f * Mathf.Exp(-t * 90)) * Mathf.Exp(-t * 28) * 0.8f;
                }
            }
            return Make("knock", d);
        }

        static AudioClip Explosion()
        {
            float len = 6f; int n = (int)(SR * len); var d = new float[n * 2]; uint s = 7; float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float w = Rand(ref s);
                float cutoff = Mathf.Lerp(0.25f, 0.012f, Mathf.Clamp01(t / 2.5f));
                lp += cutoff * (w - lp); lp2 += 0.004f * (w - lp2);
                float boom = Mathf.Sin(6.283f * (45 - t * 8) * t) * Mathf.Exp(-t * 1.6f) * 0.9f;
                float v = (lp * 2.4f + lp2 * 4f) * Env(t, 0.01f, 1.3f) + boom;
                float rumble = Mathf.Sin(6.283f * 28 * t + Mathf.Sin(t * 3) * 2) * 0.25f * Env(t, 0.3f, 2.2f);
                v += rumble;
                d[i * 2] = Mathf.Clamp(v * 0.9f, -1, 1); d[i * 2 + 1] = Mathf.Clamp(v * 0.85f + lp * 0.1f, -1, 1);
            }
            return Make("explosion", d, 2);
        }

        static AudioClip Footstep()
        {
            int n = (int)(SR * 0.18f); var d = new float[n]; uint s = 3; float lp = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)SR; float w = Rand(ref s); lp += 0.2f * (w - lp); d[i] = (lp * 1.6f + Mathf.Sin(6.283f * 70 * t) * 0.5f) * Mathf.Exp(-t * 40) * 0.6f; }
            return Make("footstep", d);
        }

        static AudioClip Click()
        {
            int n = (int)(SR * 0.06f); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)SR; d[i] = Mathf.Sin(6.283f * 1900 * t) * Mathf.Exp(-t * 120) * 0.35f; }
            return Make("click", d);
        }

        static AudioClip Success()
        {
            int n = (int)(SR * 1.4f); var d = new float[n]; float[] notes = { 69, 73, 76, 81 };
            for (int k = 0; k < notes.Length; k++)
            {
                float f = 440f * Mathf.Pow(2, (notes[k] - 69) / 12f); int st = (int)(k * 0.09f * SR);
                for (int i = st; i < n; i++) { float t = (i - st) / (float)SR; d[i] += (Mathf.Sin(6.283f * f * t) + 0.3f * Mathf.Sin(6.283f * f * 2 * t)) * Env(t, 0.005f, 0.45f) * 0.18f; }
            }
            return Make("success", d);
        }

        static AudioClip ErrorBuzz()
        {
            int n = (int)(SR * 0.45f); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)SR; float sq = Mathf.Sign(Mathf.Sin(6.283f * 110 * t)); d[i] = sq * 0.18f * (t < 0.18f || t > 0.24f ? 1 : 0) * Mathf.Exp(-t * 3); }
            return Make("error", d);
        }

        static AudioClip Door()
        {
            int n = (int)(SR * 1.3f); var d = new float[n]; uint s = 5; float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float w = Rand(ref s); lp += 0.05f * (w - lp);
                float creak = Mathf.Sin(6.283f * (380 + Mathf.Sin(t * 13) * 60) * t) * 0.12f * Env(t, 0.1f, 0.5f) * (t < 0.9f ? 1 : 0);
                float latch = t > 0.02f && t < 0.06f ? Rand(ref s) * 0.5f : 0;
                d[i] = creak + lp * 0.3f * Env(t, 0.05f, 0.4f) + latch;
            }
            return Make("door", d);
        }

        /// <summary>Slow, emotional string-like pad: detuned saws through a soft lowpass, long chords.</summary>
        static AudioClip Pad(string name, int[] chordRoots, float chordLen, float gain)
        {
            int perChord = (int)(SR * chordLen); int n = perChord * chordRoots.Length; var d = new float[n * 2];
            float lpL = 0, lpR = 0;
            for (int c = 0; c < chordRoots.Length; c++)
            {
                int root = chordRoots[c];
                bool minor = c == 0;
                int[] tones = { root - 12, root, root + (minor ? 3 : 4), root + 7, root + 12 };
                var freqs = new float[tones.Length];
                for (int k = 0; k < tones.Length; k++) freqs[k] = 440f * Mathf.Pow(2, (tones[k] - 69) / 12f);
                float mf = 440f * Mathf.Pow(2, (root + 19 - 69) / 12f);
                for (int i = 0; i < perChord; i++)
                {
                    float t = i / (float)SR; int idx = c * perChord + i;
                    float env = Mathf.Clamp01(t / 2.2f) * Mathf.Clamp01((chordLen - t) / 1.8f);
                    float L = 0, R = 0;
                    for (int k = 0; k < tones.Length; k++)
                    {
                        float f = freqs[k];
                        float ph1 = (f * 1.003f * t) % 1f, ph2 = (f * 0.997f * t) % 1f;
                        float saw1 = ph1 * 2 - 1, saw2 = ph2 * 2 - 1;
                        float sine = Mathf.Sin(6.283f * f * t);
                        float w = k == 0 ? 0.9f : 0.5f;
                        L += (saw1 * 0.35f + sine * 0.65f) * w; R += (saw2 * 0.35f + sine * 0.65f) * w;
                    }
                    // piano-ish melody note on each chord: the 5th, struck gently
                    float mel = Mathf.Sin(6.283f * mf * t) * Env(t, 0.004f, 1.6f) * 0.35f;
                    lpL += 0.06f * (L - lpL); lpR += 0.06f * (R - lpR);
                    d[idx * 2] = (lpL * 0.16f * env + mel * 0.6f) * gain;
                    d[idx * 2 + 1] = (lpR * 0.16f * env + mel * 0.4f) * gain;
                }
            }
            return Make(name, d, 2);
        }

        static AudioClip Drone(string name)
        {
            float len = 16f; int n = (int)(SR * len); var d = new float[n * 2]; uint s = 21; float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float w = Rand(ref s); lp += 0.003f * (w - lp);
                float lfo = 0.5f + 0.5f * Mathf.Sin(6.283f * t / len);
                float v = Mathf.Sin(6.283f * 55 * t) * 0.35f + Mathf.Sin(6.283f * 58.3f * t) * 0.25f * lfo
                          + Mathf.Sin(6.283f * 82.4f * t + Mathf.Sin(t * 0.7f)) * 0.12f + lp * 3f;
                float pulse = Mathf.Exp(-((t % 2f) * 7f)) * Mathf.Sin(6.283f * 48 * t) * 0.4f; // low heartbeat-like pulse
                d[i * 2] = (v + pulse) * 0.35f; d[i * 2 + 1] = (v * 0.95f + pulse) * 0.35f;
            }
            return Make(name, d, 2);
        }

        static AudioClip Traffic()
        {
            float len = 10f; int n = (int)(SR * len); var d = new float[n * 2]; uint s = 77; float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float w = Rand(ref s); lp += 0.01f * (w - lp); lp2 += 0.002f * (w - lp2);
                float swell = 0.6f + 0.4f * Mathf.Sin(6.283f * t / 5f);
                float engine = Mathf.Sin(6.283f * (62 + Mathf.Sin(t * 0.5f) * 8) * t) * 0.08f;
                float v = (lp * 2.5f + lp2 * 4f) * swell + engine;
                d[i * 2] = v * 0.5f; d[i * 2 + 1] = (lp * 2.2f + lp2 * 4.2f) * (1.2f - swell) * 0.5f + engine * 0.5f;
            }
            return Make("traffic", d, 2);
        }

        static AudioClip Horn()
        {
            int n = (int)(SR * 0.7f); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float g = t < 0.55f ? Mathf.Clamp01(t * 60) : Mathf.Exp(-(t - 0.55f) * 40);
                float sq1 = Mathf.Sign(Mathf.Sin(6.283f * 420 * t)), sq2 = Mathf.Sign(Mathf.Sin(6.283f * 505 * t));
                d[i] = (sq1 + sq2) * 0.09f * g;
            }
            return Make("horn", d);
        }

        static AudioClip Siren()
        {
            float len = 6f; int n = (int)(SR * len); var d = new float[n]; float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float f = 650 + 350 * Mathf.Sin(6.283f * t / 3f);
                ph += f / SR; d[i] = Mathf.Sin(6.283f * ph) * 0.25f + Mathf.Sin(6.283f * ph * 2) * 0.05f;
            }
            return Make("siren", d);
        }

        static AudioClip Glass()
        {
            int n = (int)(SR * 1.5f); var d = new float[n]; uint s = 31;
            for (int k = 0; k < 40; k++)
            {
                int st = (int)((Rand(ref s) * 0.5f + 0.5f) * SR * 0.8f); float f = 2500 + (Rand(ref s) * 0.5f + 0.5f) * 4000;
                for (int i = 0; i < SR * 0.3f && st + i < n; i++) { float t = i / (float)SR; d[st + i] += Mathf.Sin(6.283f * f * t) * Mathf.Exp(-t * 25) * 0.08f; }
            }
            return Make("glass", d);
        }

        static AudioClip Typing()
        {
            int n = (int)(SR * 0.05f); var d = new float[n]; uint s = 41;
            for (int i = 0; i < n; i++) { float t = i / (float)SR; d[i] = Rand(ref s) * Mathf.Exp(-t * 200) * 0.25f; }
            return Make("typing", d);
        }

        static AudioClip Notify()
        {
            int n = (int)(SR * 0.5f); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)SR; float f = t < 0.12f ? 880 : 1320; d[i] = Mathf.Sin(6.283f * f * t) * Env(t % 0.12f, 0.003f, 0.12f) * 0.18f; }
            return Make("notify", d);
        }

        /// <summary>A crowd clapping and cheering (loopable, 4 s).</summary>
        static AudioClip Applause()
        {
            int n = SR * 4; var d = new float[n]; uint s = 4242;
            var rng = new System.Random(7);
            for (int c = 0; c < 1400; c++)   // individual claps
            {
                int st = rng.Next(n); float amp = 0.15f + (float)rng.NextDouble() * 0.25f;
                for (int i = 0; i < SR * 0.03f; i++)
                {
                    int j = (st + i) % n;
                    d[j] += Rand(ref s) * amp * Mathf.Exp(-i / (float)SR * 160f);
                }
            }
            float lp = 0;
            for (int i = 0; i < n; i++)   // a cheering bed underneath
            {
                float t = i / (float)SR;
                lp += 0.05f * (Rand(ref s) - lp);
                d[i] = d[i] * 0.8f + lp * 1.6f * (0.7f + 0.3f * Mathf.Sin(t * 1.3f));
            }
            return Make("applause", d);
        }

        /// <summary>Two-tone control room alarm (loopable, 1 s).</summary>
        static AudioClip Alarm()
        {
            int n = SR; var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float f = t < 0.5f ? 880f : 660f;
                d[i] = Mathf.Sign(Mathf.Sin(6.283f * f * t)) * 0.18f + Mathf.Sin(6.283f * f * 2 * t) * 0.08f;
            }
            return Make("alarm", d);
        }

        /// <summary>Motorbike engine idle loop (pitch it up with speed).</summary>
        static AudioClip Engine()
        {
            int n = SR * 2; var d = new float[n]; uint s = 77;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float fire = Mathf.Pow(Mathf.Abs(Mathf.Sin(6.283f * 22f * t)), 6f);   // 44 firings a second, 2 s loops cleanly
                d[i] = (fire * 0.7f + Mathf.Sin(6.283f * 88f * t) * 0.25f + Rand(ref s) * 0.06f) * 0.6f;
            }
            return Make("engine", d);
        }

        /// <summary>Steel cell door slamming shut.</summary>
        static AudioClip CellDoor()
        {
            int n = (int)(SR * 1.8f); var d = new float[n]; uint s = 31;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float ring = (Mathf.Sin(6.283f * 310 * t) + Mathf.Sin(6.283f * 517 * t) * 0.6f + Mathf.Sin(6.283f * 1210 * t) * 0.3f) * Mathf.Exp(-t * 3.5f);
                d[i] = (ring * 0.5f + Rand(ref s) * Mathf.Exp(-t * 40f)) * 0.7f;
            }
            return Make("cell_door", d);
        }

        static AudioClip Heartbeat()
        {
            int n = (int)(SR * 1.0f); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float b1 = Mathf.Sin(6.283f * 50 * t) * Mathf.Exp(-t * 18);
                float t2 = t - 0.28f; float b2 = t2 > 0 ? Mathf.Sin(6.283f * 45 * t2) * Mathf.Exp(-t2 * 20) * 0.7f : 0;
                d[i] = (b1 + b2) * 0.7f;
            }
            return Make("heartbeat", d);
        }

        static AudioClip Bag()
        {
            int n = (int)(SR * 0.9f); var d = new float[n]; uint s = 51; float lp = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)SR; float w = Rand(ref s); lp += 0.3f * (w - lp); float g = Mathf.PerlinNoise(t * 25, 0.5f); d[i] = lp * g * 0.4f * Env(t, 0.05f, 0.35f); }
            return Make("bag", d);
        }

        static AudioClip Whoosh()
        {
            int n = (int)(SR * 1.2f); var d = new float[n]; uint s = 61; float lp = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)SR; float w = Rand(ref s); float c = 0.02f + 0.2f * Mathf.Sin(Mathf.PI * t / 1.2f); lp += c * (w - lp); d[i] = lp * Mathf.Sin(Mathf.PI * t / 1.2f) * 0.9f; }
            return Make("whoosh", d);
        }
    }
}
