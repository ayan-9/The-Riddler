using System.Collections.Generic;
using System.Linq;
using System.Text;
using Riddler.Puzzles;
using UnityEngine;

namespace Riddler.Cinematics
{
    /// <summary>A line whose words depend on the run (a name, a shop, what a witness was told), with its voice.</summary>
    public struct SeededLine
    {
        public string character, expression, text;
        public SeededLine(string character, string expression, string text) { this.character = character; this.expression = expression; this.text = text; }
        public string Key => SeededVoice.Key(character, text);
    }

    /// <summary>
    /// Voices for lines written at run time. Every line the investigation can produce is listed by <see cref="All"/>;
    /// Tools/GenerateSeededVoices.ps1 renders each one to Resources/Dialogue/Seeded/&lt;Character&gt;/&lt;key&gt;.wav,
    /// where the key is a hash of the character and the text. A line with no file is still subtitled.
    /// </summary>
    public static class SeededVoice
    {
        // ---- the lines (Investigation speaks these; the export lists every one)

        public static string WorkerVoice(Venue v) => v.female ? "ShopkeeperF" : "Shopkeeper";
        public static string WitnessVoice(Person p) => p.female ? "WitnessF" : "Witness";

        public static string PointsAt(Person p) => $"{p.name}? Right there, sahib - next to me.";

        public static string[] Chatter(Venue v) => new[]
        {
            $"Welcome, sahib. Best {v.kind} in {CaseRoute.DistrictById(v.district).name}.",
            "Late night, Detective sahib? Everything is quiet here. Too quiet, with all these explosions on the news.",
            "Nobody left anything here tonight, sahib. I would have told you.",
        };

        public static string WitnessGist(string registerIntro) => string.IsNullOrEmpty(registerIntro)
            ? "He said you would know what to do with it."
            : $"He said: \"{registerIntro}\" Then a list of names and places. It is all in my notes - here.";

        /// <summary>Every seeded line the game can speak, on any seed.</summary>
        public static IEnumerable<SeededLine> All()
        {
            foreach (var v in CaseRoute.Venues)
                foreach (var t in Chatter(v)) yield return new SeededLine(WorkerVoice(v), "Neutral", t);
            foreach (var p in CaseRoute.People)
                foreach (var w in new[] { "Shopkeeper", "ShopkeeperF" }) yield return new SeededLine(w, "Neutral", PointsAt(p));
            foreach (var intro in CaseRoute.RegisterIntros.Concat(new string[] { null }))
                foreach (var w in new[] { "Witness", "WitnessF" }) yield return new SeededLine(w, "Neutral", WitnessGist(intro));
        }

        // ---- clips

        public static string Key(string character, string text)
        {
            uint h = 2166136261;
            foreach (char c in character + "|" + text.Trim()) { h ^= c; h *= 16777619; }
            return h.ToString("x8");
        }

        public static string ResourcePath(string character, string text) => $"Dialogue/Seeded/{character}/{Key(character, text)}";

        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public static AudioClip Clip(string character, string text)
        {
            if (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(text)) return null;
            string path = ResourcePath(character, text);
            if (cache.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>(path);
            if (c == null) Debug.LogWarning($"[Dialogue] MISSING SEEDED VOICE: Resources/{path}.wav ({character}: '{text}') - run Tools/GenerateSeededVoices.ps1");
            cache[path] = c;
            return c;
        }
    }
}
