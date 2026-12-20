using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Riddler.Puzzles
{
    public enum DocKind { Text, Table, Code, Log, Email, Image, Archive }

    /// <summary>One piece of evidence inside a puzzle (file, log, image...).</summary>
    [Serializable]
    public class EvidenceDoc
    {
        public string name;
        public DocKind kind;
        public string content;                       // human-readable body (UTF-8, LF line endings)
        public byte[] bytes;                         // exact bytes for hashing/export (defaults to content)
        public Color32[] pixels;                     // images: row 0 = TOP row
        public int width, height;
        public List<KeyValuePair<string, string>> meta = new List<KeyValuePair<string, string>>();
        public List<ArchiveEntry> archive;           // archive evidence

        public byte[] Bytes => bytes ?? Encoding.UTF8.GetBytes(content ?? "");
        public string Meta(string key) => meta.FirstOrDefault(kv => kv.Key == key).Value;
    }

    [Serializable]
    public class ArchiveEntry
    {
        public string path;
        public byte[] header;          // first bytes (magic number)
        public string trueType;        // ZIP, PNG, JPEG, PDF, PE, MP3, TEXT
        public string openedContent;   // what is revealed when opened as its true type
    }

    /// <summary>A fully generated riddle for one run seed: evidence, question, answer, hints.</summary>
    public class PuzzleInstance
    {
        public int index;                       // 1..20
        public string Code => $"R{index:00}";
        public string title, topic;
        public string riddle;                   // the Riddler's taunt
        public string briefing;                 // story context
        public string question;                 // exactly what to submit
        public string toolHint;                 // which in-game app helps
        public string externalHint;             // which real tools work on exported files
        public List<EvidenceDoc> docs = new List<EvidenceDoc>();
        public string answer;                   // canonical display answer
        public List<string> accepted = new List<string>();
        public string[] hints = new string[3];
        public string success;
        public string nextLocation;
        public Dictionary<string, string> data = new Dictionary<string, string>(); // generator facts (for cross-puzzle links)
        public bool exactMatch;                 // passwords: case and symbols must match exactly

        // the trail (riddles 2-19): the cyber value the evidence produces, and the place or person it leads to
        public string key;                      // e.g. the IP address; the answer itself is the lead's name
        public bool keyExact;
        public List<string> keyAccepted = new List<string>();
        public Lead lead;
        public string registerDoc;              // the evidence file that ties the value to the lead

        /// <summary>The player typed the cyber value instead of where it leads: right track, one step short.</summary>
        public bool CheckKey(string submitted)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (keyExact) return submitted != null && submitted.Trim() == key;
            var n = Normalize(submitted);
            if (string.IsNullOrEmpty(n)) return false;
            if (n == Normalize(key)) return true;
            foreach (var a in keyAccepted) if (n == Normalize(a)) return true;
            return false;
        }

        public bool Check(string submitted)
        {
            if (exactMatch) return submitted != null && submitted.Trim() == answer;
            var n = Normalize(submitted);
            if (string.IsNullOrEmpty(n)) return false;
            if (n == Normalize(answer)) return true;
            foreach (var a in accepted) if (n == Normalize(a)) return true;
            return false;
        }

        /// <summary>Case-, space- and punctuation-insensitive comparison key.</summary>
        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s.Trim().ToUpperInvariant())
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        public EvidenceDoc Doc(string name) => docs.FirstOrDefault(d => d.name == name);
    }

    /// <summary>The 20 puzzles of one run. Generated lazily and cached; fully determined by the seed.</summary>
    public class PuzzleSet
    {
        public int Seed { get; }
        readonly PuzzleInstance[] cache = new PuzzleInstance[21];
        public PuzzleSet(int seed) { Seed = seed; }

        Lead[] route;
        /// <summary>Where each riddle's answer sends the detective (index 1..19).</summary>
        public Lead[] Route => route ?? (route = CaseRoute.Build(Seed, Get(1).data["location"]));
        public Lead LeadFor(int riddle) => riddle >= 1 && riddle <= CaseRoute.LastLead ? Route[riddle] : null;

        /// <summary>Another value of the same kind for a register's decoy rows. Riddle 3 builds a stego image,
        /// so its codewords come straight from the word list instead of from whole puzzles.</summary>
        static string DecoyValue(int index, int seed, int k)
        {
            if (index == CaseRoute.LastLead) return null;
            if (index == 3) return PuzzleUtil.Words[(int)(((uint)seed * 2654435761u + (uint)k * 40503u) % (uint)PuzzleUtil.Words.Length)];
            return PuzzleFactory.Generate(index, seed + 104729 * k).answer;
        }

        public PuzzleInstance Get(int index)
        {
            if (index < 1 || index > 20) throw new ArgumentOutOfRangeException(nameof(index));
            if (cache[index] != null) return cache[index];
            var p = PuzzleFactory.Generate(index, Seed);
            cache[index] = p;
            if (index >= CaseRoute.FirstLead && index <= CaseRoute.LastLead)
            {
                var rng = new System.Random(Seed * 7 + index * 101);
                int baseSeed = Seed;
                CaseRoute.Apply(p, Route[index], Route[index - 1], k => DecoyValue(index, baseSeed, k), rng);
            }
            return p;
        }
    }
}
