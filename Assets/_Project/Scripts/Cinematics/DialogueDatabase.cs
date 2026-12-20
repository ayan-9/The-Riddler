using System;
using System.Collections.Generic;
using Riddler.Characters;
using Riddler.Audio;
using UnityEngine;

namespace Riddler.Cinematics
{
    [Serializable]
    public class VoiceProfile
    {
        public string character;
        public string ttsVoice;
        public int ttsRate;
        public float unityPitch = 1f;
    }

    [Serializable]
    public class DialogueLine
    {
        public string id;
        public string scene;
        public string character;
        public string expression;
        public string gesture;
        public float pauseAfter;
        public string text;

        public string AudioPath => $"Dialogue/{character}/{id}";
        public Expression Expr => Enum.TryParse(expression, out Expression e) ? e : Expression.Neutral;
        public Gesture Gest => Enum.TryParse(gesture, out Gesture g) ? g : Gesture.None;
    }

    [Serializable]
    class DialogueFile
    {
        public VoiceProfile[] voices;
        public DialogueLine[] lines;
    }

    /// <summary>
    /// Single source of truth for every spoken line: character, audio clip, facial expression,
    /// body gesture, timing and subtitle text (Resources/Dialogue/dialogue_database.json). The same
    /// file drives Tools/GenerateScratchVoices.ps1, so audio file names always match line ids.
    /// </summary>
    public static class DialogueDatabase
    {
        static Dictionary<string, DialogueLine> lines;
        static Dictionary<string, VoiceProfile> voices;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        static void Load()
        {
            if (lines != null) return;
            lines = new Dictionary<string, DialogueLine>();
            voices = new Dictionary<string, VoiceProfile>();
            var ta = Resources.Load<TextAsset>("Dialogue/dialogue_database");
            if (ta == null) { Debug.LogError("[Dialogue] dialogue_database.json missing from Resources/Dialogue."); return; }
            var file = JsonUtility.FromJson<DialogueFile>(ta.text);
            foreach (var v in file.voices) voices[v.character] = v;
            foreach (var l in file.lines)
            {
                if (lines.ContainsKey(l.id)) Debug.LogError($"[Dialogue] Duplicate line id {l.id}");
                lines[l.id] = l;
            }
        }

        public static DialogueLine Get(string id)
        {
            Load();
            if (lines.TryGetValue(id, out var l)) return l;
            Debug.LogError($"[Dialogue] Unknown line '{id}'");
            return new DialogueLine { id = id, character = "?", text = "" };
        }

        public static VoiceProfile Voice(string character)
        {
            Load();
            return voices.TryGetValue(character, out var v) ? v : new VoiceProfile { character = character };
        }

        public static AudioClip Clip(DialogueLine line)
        {
            if (clips.TryGetValue(line.id, out var c) && c) return c;
            c = AudioLibrary.Voice(line.id);                    // a recording assigned in the Audio Library wins
            if (c == null) c = Resources.Load<AudioClip>(line.AudioPath);
            if (c == null) Debug.LogWarning($"[Dialogue] MISSING VOICE AUDIO: Resources/{line.AudioPath}.wav ('{line.text}')");
            clips[line.id] = c;
            return c;
        }

        public static IEnumerable<DialogueLine> All() { Load(); return lines.Values; }

        public static string DisplayName(string character)
        {
            switch (character)
            {
                case "Detective": return "ARSALAN";
                case "PoliceOfficer": return "BILAL";
                case "Riddler": return "THE RIDDLER";
                case "FemaleOfficer": return "DIRECTOR MALIK";
                case "Joker": return "";
                case "Hania": return "HANIA";
                default: return character.ToUpperInvariant();
            }
        }
    }
}
