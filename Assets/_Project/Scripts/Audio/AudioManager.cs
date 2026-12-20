using System.Collections;
using System.Collections.Generic;
using Riddler.Core;
using UnityEngine;

namespace Riddler.Audio
{
    public enum AudioBus { Music, Sfx, Dialogue, Ambience }

    /// <summary>
    /// Music with crossfades, ambience loops, 2D/3D one-shots and per-bus volumes from settings.
    /// (Unity's AudioMixer assets cannot be authored from script, so buses are applied here; an
    /// AudioMixer can be slotted in later by assigning outputAudioMixerGroup on these sources.)
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        AudioSource musicA, musicB, sfx2D;
        bool aIsActive = true;
        float musicTarget = 1f;
        readonly List<AudioSource> loops = new List<AudioSource>();
        readonly Dictionary<AudioSource, float> loopLevels = new Dictionary<AudioSource, float>();

        void Awake()
        {
            Instance = this;
            musicA = NewSource("MusicA", true); musicB = NewSource("MusicB", true);
            sfx2D = NewSource("Sfx2D", false);
        }

        AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            return s;
        }

        static GameSettings S => GameManager.Exists ? GameManager.Instance.Settings : new GameSettings();

        public static float BusVolume(AudioBus bus)
        {
            var s = S;
            switch (bus)
            {
                case AudioBus.Music: return s.musicVolume;
                case AudioBus.Dialogue: return s.dialogueVolume;
                case AudioBus.Ambience: return s.ambienceVolume;
                default: return s.sfxVolume;
            }
        }

        void Update()
        {
            var active = aIsActive ? musicA : musicB;
            var other = aIsActive ? musicB : musicA;
            float target = musicTarget * BusVolume(AudioBus.Music);
            active.volume = Mathf.MoveTowards(active.volume, target, Time.unscaledDeltaTime * 0.35f);
            other.volume = Mathf.MoveTowards(other.volume, 0f, Time.unscaledDeltaTime * 0.35f);
            if (other.volume <= 0f && other.isPlaying) other.Stop();
            // ambience follows the settings slider live
            float amb = BusVolume(AudioBus.Ambience);
            foreach (var kv in loopLevels) if (kv.Key) kv.Key.volume = kv.Value * amb;
        }

        public void PlayMusic(string synthName, float volume = 1f)
        {
            var clip = AudioSynth.Get(synthName);
            if (clip == null) return;
            var current = aIsActive ? musicA : musicB;
            if (current.clip == clip && current.isPlaying) { musicTarget = volume; return; }
            aIsActive = !aIsActive;
            var next = aIsActive ? musicA : musicB;
            next.clip = clip; next.volume = 0f; next.Play();
            musicTarget = volume;
        }

        public void StopMusic() => musicTarget = 0f;

        public void SetMusicLevel(float v) => musicTarget = v;

        public void Play2D(string synthName, float volume = 1f, float pitch = 1f)
        {
            var clip = AudioSynth.Get(synthName);
            if (clip == null) return;
            sfx2D.pitch = pitch;
            sfx2D.PlayOneShot(clip, volume * BusVolume(AudioBus.Sfx));
        }

        /// <summary>A one-off music cue on the music bus (follows the Music slider). Returns its length in seconds.</summary>
        public float PlayCue(string name, float volume = 1f)
        {
            var clip = AudioSynth.Get(name);
            if (clip == null) return 0f;
            var go = new GameObject("Cue_" + name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.spatialBlend = 0f; s.ignoreListenerPause = true;
            s.volume = volume * BusVolume(AudioBus.Music);
            s.Play();
            Destroy(go, clip.length + 0.2f);
            return clip.length;
        }

        public static void Play3D(string synthName, Vector3 pos, float volume = 1f, float minDist = 2f, float maxDist = 40f, float pitch = 1f)
        {
            var clip = AudioSynth.Get(synthName);
            if (clip == null) return;
            var go = new GameObject("OneShot_" + synthName);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.spatialBlend = 1f; s.minDistance = minDist; s.maxDistance = maxDist;
            s.rolloffMode = AudioRolloffMode.Logarithmic; s.pitch = pitch;
            s.volume = volume * BusVolume(AudioBus.Sfx);
            s.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }

        /// <summary>A looping ambience source (rain, traffic...). Positional if a parent is given.</summary>
        public AudioSource PlayLoop(string synthName, float volume, Transform parent = null, float spatial = 0f, float maxDist = 60f)
        {
            var clip = AudioSynth.Get(synthName);
            if (clip == null) return null;
            var go = new GameObject("Loop_" + synthName);
            if (parent) go.transform.SetParent(parent, false); else go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.spatialBlend = spatial; s.maxDistance = maxDist; s.minDistance = 3f;
            s.volume = volume * BusVolume(AudioBus.Ambience);
            s.time = Random.Range(0f, clip.length * 0.9f);
            s.Play();
            loops.Add(s);
            loopLevels[s] = volume;
            return s;
        }

        public void StopAllLoops()
        {
            foreach (var l in loops) if (l) Destroy(l.gameObject);
            loops.Clear(); loopLevels.Clear();
        }

        /// <summary>Change a loop's level (before the ambience slider is applied).</summary>
        public void SetLoopLevel(AudioSource s, float level) { if (s) loopLevels[s] = level; }

        public void StopLoop(AudioSource s) { if (!s) return; loops.Remove(s); loopLevels.Remove(s); Destroy(s.gameObject); }

        public IEnumerator FadeSource(AudioSource s, float to, float time)
        {
            if (!s) yield break;
            float from = s.volume, t = 0;
            while (t < time && s) { t += Time.unscaledDeltaTime; s.volume = Mathf.Lerp(from, to, t / time); yield return null; }
        }
    }
}
