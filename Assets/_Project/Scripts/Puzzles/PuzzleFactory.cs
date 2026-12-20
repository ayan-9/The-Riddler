using System;
using UnityEngine;

namespace Riddler.Puzzles
{
    /// <summary>
    /// Dispatches to the 20 deterministic generators. The concepts are fixed; every value, key,
    /// password, timestamp and answer is derived from the run seed, so each run is different but
    /// always solvable (see PuzzleSolvers, which re-derives every answer from the evidence alone).
    /// </summary>
    public static class PuzzleFactory
    {
        public static readonly string[] Titles =
        {
            "", "The Hidden Photograph", "Caesar's Revenge", "The Invisible Message", "The Last Connection",
            "Malicious Intent", "Binary Confession", "Deleted Evidence", "The Insider", "Fingerprint of a File",
            "The Forgotten Password", "The False Certificate", "DNS Trail", "The Broken Key", "Time Doesn't Lie",
            "The Phishing Trap", "The Hidden Archive", "The Source Code", "The Memory Fragment",
            "The Digital Identity", "The Final Encryption"
        };

        public static readonly string[] Topics =
        {
            "", "EXIF Metadata & Digital Forensics", "Classical Cryptography", "Steganography", "Network Forensics",
            "Static Malware Analysis", "Binary & ASCII Encoding", "File-System Forensics", "Authentication Log Analysis",
            "Hashing & File Integrity", "Password Security", "Digital Certificates", "DNS Investigation",
            "Public-Key Cryptography", "Timestamps & Event Correlation", "Phishing Detection", "Archive & File Analysis",
            "Source-Code Analysis", "Memory Forensics", "Digital Identity Correlation", "Combined Cryptography"
        };

        /// <summary>Generates under the invariant culture so evidence text (numbers, times) is identical on every PC.</summary>
        public static PuzzleInstance Generate(int index, int seed)
        {
            var prev = System.Threading.Thread.CurrentThread.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            try { return GenerateInvariant(index, seed); }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = prev; }
        }

        static PuzzleInstance GenerateInvariant(int index, int seed)
        {
            PuzzleInstance p;
            switch (index)
            {
                case 1: p = PuzzleGenA.R01(seed); break;
                case 2: p = PuzzleGenA.R02(seed); break;
                case 3: p = PuzzleGenA.R03(seed); break;
                case 4: p = PuzzleGenA.R04(seed); break;
                case 5: p = PuzzleGenA.R05(seed); break;
                case 6: p = PuzzleGenB.R06(seed); break;
                case 7: p = PuzzleGenB.R07(seed); break;
                case 8: p = PuzzleGenB.R08(seed); break;
                case 9: p = PuzzleGenB.R09(seed); break;
                case 10: p = PuzzleGenB.R10(seed); break;
                case 11: p = PuzzleGenC.R11(seed); break;
                case 12: p = PuzzleGenC.R12(seed); break;
                case 13: p = PuzzleGenC.R13(seed); break;
                case 14: p = PuzzleGenC.R14(seed); break;
                case 15: p = PuzzleGenC.R15(seed); break;
                case 16: p = PuzzleGenD.R16(seed); break;
                case 17: p = PuzzleGenD.R17(seed); break;
                case 18: p = PuzzleGenD.R18(seed); break;
                case 19: p = PuzzleGenD.R19(seed); break;
                case 20: p = PuzzleGenD.R20(seed); break;
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
            p.index = index;
            p.title = Titles[index];
            p.topic = Topics[index];
            if (string.IsNullOrEmpty(p.success)) p.success = "The Riddler's question is answered.";
            return p;
        }

        // ------------------------------------------------------------ shared art

        /// <summary>Small procedural night-street "photo" (row 0 = top).</summary>
        public static Color32[] NightPhoto(System.Random r, int w, int h)
        {
            var px = new Color32[w * h];
            float horizon = 0.55f + (float)r.NextDouble() * 0.1f;
            var lamps = new (float x, float y, Color c)[6];
            for (int i = 0; i < lamps.Length; i++)
                lamps[i] = ((float)r.NextDouble(), horizon - 0.1f + (float)r.NextDouble() * 0.2f,
                    r.NextDouble() < 0.6 ? new Color(1f, 0.65f, 0.3f) : new Color(0.6f, 0.85f, 1f));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h; // v=0 top
                    Color c = v < horizon ? Color.Lerp(new Color(0.05f, 0.06f, 0.12f), new Color(0.2f, 0.13f, 0.12f), v / horizon)
                                          : Color.Lerp(new Color(0.08f, 0.07f, 0.07f), new Color(0.02f, 0.02f, 0.02f), (v - horizon) / (1 - horizon));
                    // building silhouettes with windows
                    float bh = Mathf.PerlinNoise(Mathf.Floor(u * 9) * 3.1f, 0.5f) * 0.35f + 0.15f;
                    if (v > horizon - bh && v < horizon)
                    {
                        c = new Color(0.04f, 0.04f, 0.05f);
                        if ((x % 5 == 2) && (y % 6 == 3) && Mathf.PerlinNoise(x * 0.7f, y * 0.7f) > 0.55f) c = new Color(0.9f, 0.7f, 0.4f);
                    }
                    foreach (var l in lamps)
                    {
                        float d = Mathf.Sqrt((u - l.x) * (u - l.x) * 2.5f + (v - l.y) * (v - l.y));
                        c += l.c * Mathf.Clamp01(0.06f / (d + 0.02f) - 0.4f) * 0.5f;
                    }
                    c += Color.white * (float)(r.NextDouble() - 0.5) * 0.04f;
                    c.a = 1;
                    px[y * w + x] = c;
                }
            return px;
        }
    }
}
