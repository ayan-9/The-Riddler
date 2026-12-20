using System;
using System.Collections.Generic;
using UnityEngine;

namespace Riddler.Audio
{
    /// <summary>
    /// One place to replace any sound in the game without touching code.
    /// Asset: Assets/_Project/Resources/AudioLibrary.asset (menu: The Riddler > Audio Library).
    /// Drag an AudioClip into a slot and it is used instead of the built-in placeholder:
    ///   - Music / Effects / Ambience: every sound name the game plays (rain, knock, music_grief...).
    ///   - Voice lines: every dialogue line, with its character and text shown so you know what to record.
    /// Empty slots fall back to Resources files, then to the generated placeholder.
    /// </summary>
    [CreateAssetMenu(menuName = "The Riddler/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class SoundSlot
        {
            public string name;
            [Tooltip("Leave empty to use the built-in placeholder sound.")]
            public AudioClip clip;
            [Range(0f, 2f)] public float volume = 1f;
        }

        [Serializable]
        public class VoiceSlot
        {
            public string name;               // shown as the list label: "OP_O08  (PoliceOfficer)"
            [HideInInspector] public string lineId;
            [TextArea(1, 4)] public string line;
            [Tooltip("Drag the recorded take here. Leave empty to use the scratch voice.")]
            public AudioClip clip;
        }

        [Header("Music")] public List<SoundSlot> music = new List<SoundSlot>();
        [Header("Sound effects")] public List<SoundSlot> effects = new List<SoundSlot>();
        [Header("Ambience loops")] public List<SoundSlot> ambience = new List<SoundSlot>();
        [Header("Voice lines (record these)")] public List<VoiceSlot> voices = new List<VoiceSlot>();

        static AudioLibrary instance; static bool loaded;
        public static AudioLibrary Instance
        {
            get
            {
                if (!loaded) { instance = Resources.Load<AudioLibrary>("AudioLibrary"); loaded = true; }
                return instance;
            }
        }

        public static AudioClip Sound(string name)
        {
            var lib = Instance; if (lib == null) return null;
            foreach (var list in new[] { lib.music, lib.effects, lib.ambience })
                foreach (var s in list) if (s.name == name && s.clip) return s.clip;
            return null;
        }

        public static float SoundVolume(string name)
        {
            var lib = Instance; if (lib == null) return 1f;
            foreach (var list in new[] { lib.music, lib.effects, lib.ambience })
                foreach (var s in list) if (s.name == name && s.clip) return s.volume;
            return 1f;
        }

        public static AudioClip Voice(string lineId)
        {
            var lib = Instance; if (lib == null) return null;
            foreach (var v in lib.voices) if (v.lineId == lineId && v.clip) return v.clip;
            return null;
        }

        /// <summary>Every sound name the game requests, grouped. Used to fill the asset's slots.</summary>
        public static readonly string[] MusicNames = { "music_grief", "music_suspense", "music_ending", "joker_card_theme" };
        public static readonly string[] EffectNames = { "knock", "explosion", "footstep", "click", "success", "error", "door", "horn", "glass", "typing", "notify", "heartbeat", "bag", "whoosh", "breath", "applause", "alarm", "engine", "cell_door" };
        public static readonly string[] AmbienceNames = { "rain", "traffic", "siren" };
    }
}
