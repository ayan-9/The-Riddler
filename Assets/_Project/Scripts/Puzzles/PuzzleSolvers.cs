using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using static Riddler.Puzzles.PuzzleUtil;

namespace Riddler.Puzzles
{
    /// <summary>
    /// Independent solvers that work like a player: they read ONLY the evidence documents (never the
    /// generator's answer) and derive the solution. Tests run these across hundreds of seeds to prove
    /// every generated puzzle is solvable and unambiguous.
    /// </summary>
    public static class PuzzleSolvers
    {
        public static string Solve(PuzzleInstance p, Func<int, PuzzleInstance> other)
        {
            string value = SolveValue(p, other);
            if (value == null || p.registerDoc == null) return value;
            return FollowRegister(p, value);
        }

        /// <summary>Second step of riddles 2-19: the register row for the value names the place or person.</summary>
        public static string FollowRegister(PuzzleInstance p, string value)
        {
            var doc = p.Doc(p.registerDoc);
            if (doc == null) return null;
            foreach (var line in doc.content.Split('\n'))
            {
                int at = line.IndexOf("  =>  ", StringComparison.Ordinal);
                if (at < 0) continue;
                string k = line.Substring(0, at);
                bool match = p.keyExact ? k.Trim() == value.Trim() : PuzzleInstance.Normalize(k) == PuzzleInstance.Normalize(value);
                if (match) return CaseRoute.ParseTarget(line.Substring(at + 6).Trim());
            }
            return null;
        }

        /// <summary>The cyber value the evidence produces (before the register).</summary>
        public static string SolveValue(PuzzleInstance p, Func<int, PuzzleInstance> other)
        {
            switch (p.index)
            {
                case 1: return S01(p);
                case 2: return S02(p);
                case 3: return S03(p);
                case 4: return S04(p);
                case 5: return S05(p);
                case 6: return S06(p);
                case 7: return S07(p);
                case 8: return S08(p);
                case 9: return S09(p);
                case 10: return S10(p);
                case 11: return S11(p);
                case 12: return S12(p, other(4));
                case 13: return S13(p);
                case 14: return S14(p);
                case 15: return S15(p);
                case 16: return S16(p);
                case 17: return S17(p);
                case 18: return S18(p);
                case 19: return S19(p);
                case 20: return S20(p, other(6));
            }
            return null;
        }

        static string Text(PuzzleInstance p, int i = 0) => p.docs[i].content;
        static string Text(PuzzleInstance p, string name) => p.docs.First(d => d.name == name).content;

        public static double ParseDms(string dms)
        {
            var m = Regex.Match(dms, @"(\d+) deg (\d+)' ([\d.]+)""");
            return int.Parse(m.Groups[1].Value) + int.Parse(m.Groups[2].Value) / 60.0 + double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) / 3600.0;
        }

        static string S01(PuzzleInstance p)
        {
            var d = p.docs[0];
            double lat = ParseDms(d.Meta("GPSLatitude")), lon = ParseDms(d.Meta("GPSLongitude"));
            return KarachiLocations.All.OrderBy(l => (l.lat - lat) * (l.lat - lat) + (l.lon - lon) * (l.lon - lon)).First().name;
        }

        static string S02(PuzzleInstance p)
        {
            for (int s = 1; s < 26; s++)
            {
                var plain = Caesar(Text(p), 26 - s);
                var m = Regex.Match(plain, @"KEY WORD IS ([A-Z]+)");
                if (m.Success) return m.Groups[1].Value;
            }
            return null;
        }

        static string S03(PuzzleInstance p)
        {
            var d = p.docs[0];
            for (int ch = 0; ch < 3; ch++)
            {
                var m = Regex.Match(StegoCodec.Extract(d.pixels, ch, 0, 200), @"R03:([A-Z]+)#");
                if (m.Success) return m.Groups[1].Value;
            }
            return null;
        }

        static string S04(PuzzleInstance p)
        {
            var normal = new HashSet<int> { 53, 80, 123, 443, 445, 993 };
            foreach (var line in Text(p).Split('\n'))
            {
                if (line.StartsWith("#") || line.Trim().Length == 0) continue;
                var f = Regex.Split(line.Trim(), @"\s+");
                if (!normal.Contains(int.Parse(f[3]))) return f[2];
            }
            return null;
        }

        static string S05(PuzzleInstance p)
        {
            foreach (Match m in Regex.Matches(Text(p), @"'([A-Za-z0-9+/=]{12,})'"))
            {
                var s = FromB64(m.Groups[1].Value);
                if (s != null && s.StartsWith("https://")) return new Uri(s).Host;
            }
            return null;
        }

        static string S06(PuzzleInstance p) => Regex.Match(FromBinary(Text(p)), @"I CONFESS: ([A-Z]+)").Groups[1].Value;

        static string S07(PuzzleInstance p)
        {
            var shotPkt = TimeSpan.Parse(Regex.Match(p.briefing, @"at (\d\d:\d\d:\d\d) Pakistan").Groups[1].Value);
            var shotUtc = shotPkt - TimeSpan.FromHours(5);
            foreach (var line in Text(p).Split('\n'))
            {
                if (line.TrimStart().StartsWith("#") || !line.Contains("DELETED")) continue;   // skip the header row
                var f = Regex.Split(line.Trim(), @"\s+");
                // inode status size crDate crTime modDate modTime delDate delTime name
                var del = TimeSpan.Parse(f[8]);
                var diff = (del - shotUtc).TotalMinutes;
                if (diff >= 3 && diff < 4) return f[9];
            }
            return null;
        }

        static string S08(PuzzleInstance p)
        {
            var m = Regex.Match(Text(p, "auth.log"), @"sudo: (\S+) : .*?/srv/restricted");
            return m.Groups[1].Value;
        }

        static string S09(PuzzleInstance p)
        {
            var target = Regex.Match(Text(p, "chain_of_custody.txt"), @"\b([0-9a-f]{64})\b").Groups[1].Value;
            return p.docs.Where(d => d.name.StartsWith("statement")).First(d => Sha256Hex(d.Bytes) == target).name;
        }

        static string S10(PuzzleInstance p)
        {
            var target = Regex.Match(Text(p, "leak_row.txt"), @"\b([0-9a-f]{64})\b").Groups[1].Value;
            var hits = Text(p, "wordlist.txt").Split('\n').Where(w => w.Length > 0 && Sha256Hex(w) == target).ToList();
            return hits.Count == 1 ? hits[0] : null;
        }

        static string S11(PuzzleInstance p)
        {
            var text = Text(p);
            var trusted = Regex.Matches(text, @"^  - (.+)$", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value.Trim()).ToList();
            var date = DateTime.Parse(Regex.Match(text, @"Investigation date: (\S+)").Groups[1].Value, CultureInfo.InvariantCulture);
            var bad = new List<string>();
            foreach (var block in text.Split(new[] { "=== Certificate presented by https://" }, StringSplitOptions.None).Skip(1))
            {
                string site = block.Substring(0, block.IndexOf(' '));
                string Field(string n) => Regex.Match(block, n + @":\s+(.+)").Groups[1].Value.Trim();
                string cn = Field("Subject").Replace("CN=", ""), san = Field("SubjectAltName").Replace("DNS:", ""), issuer = Field("Issuer").Replace("CN=", "");
                var from = DateTime.Parse(Field("Valid from"), CultureInfo.InvariantCulture);
                var to = DateTime.Parse(Field("Valid to"), CultureInfo.InvariantCulture);
                bool ok = trusted.Contains(issuer) && from <= date && date <= to && (cn == site || san == site);
                if (!ok) bad.Add(Field("Serial"));
            }
            return bad.Count == 1 ? bad[0] : null;
        }

        static string S12(PuzzleInstance p, PuzzleInstance r04)
        {
            string ip = r04.data["ip"];
            foreach (var line in Text(p).Split('\n'))
                if (line.TrimEnd().EndsWith("-> " + ip)) return Regex.Split(line.Trim(), @"\s+")[3];
            return null;
        }

        static string S13(PuzzleInstance p)
        {
            var t = Text(p);
            var h = BigInteger.Parse(Regex.Match(t, @"digest h .*?: (\d+)").Groups[1].Value);
            var s = BigInteger.Parse(Regex.Match(t, @"Signature s: (\d+)").Groups[1].Value);
            var hits = new List<string>();
            foreach (Match m in Regex.Matches(t, @"^  (.+?)\s+n = (\d+)\s+e = (\d+)", RegexOptions.Multiline))
                if (BigInteger.ModPow(s, BigInteger.Parse(m.Groups[3].Value), BigInteger.Parse(m.Groups[2].Value)) == h)
                    hits.Add(m.Groups[1].Value.Trim());
            return hits.Count == 1 ? hits[0] : null;
        }

        static string S14(PuzzleInstance p)
        {
            var list = new List<(char l, DateTime utc)>();
            foreach (var line in Text(p).Split('\n'))
            {
                var m = Regex.Match(line, @"^\[([A-D])\] (.+?)  ");
                if (!m.Success) continue;
                string st = m.Groups[2].Value.Trim(); DateTime utc;
                if (st.EndsWith("PKT")) utc = DateTime.ParseExact(st.Substring(0, 19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).AddHours(-5);
                else if (st.StartsWith("unix")) utc = FromEpoch(long.Parse(st.Substring(5)));
                else if (st.Contains("GST")) utc = DateTime.ParseExact(st.Substring(0, 19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).AddHours(-4);
                else utc = DateTime.ParseExact(st.Substring(0, 19), "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
                list.Add((m.Groups[1].Value[0], utc));
            }
            return new string(list.OrderBy(x => x.utc).Select(x => x.l).ToArray());
        }

        static string S15(PuzzleInstance p)
        {
            var ids = new List<int>();
            var blocks = Text(p).Split(new[] { "################ EMAIL " }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var b in blocks)
            {
                int id = int.Parse(b.Substring(0, b.IndexOf(' ')));
                bool fail = Regex.IsMatch(b, @"spf=(fail|softfail)|dkim=(fail|none)");
                var link = Regex.Match(b, @"Link: \[(.+?)\] -> (\S+)");
                bool mismatch = link.Groups[1].Value != link.Groups[2].Value;
                if (fail || mismatch) ids.Add(id);
            }
            return string.Join(",", ids.OrderBy(x => x));
        }

        static string S16(PuzzleInstance p)
        {
            foreach (var e in p.docs[0].archive)
                if (PuzzleGenD.TypeForExtension(e.path) != PuzzleGenD.TypeForHeader(e.header))
                    return Regex.Match(e.openedContent, "the word is ([A-Z]+)").Groups[1].Value;
            return null;
        }

        static string S17(PuzzleInstance p)
        {
            var t = Text(p);
            var bytes = Regex.Match(t, @"table = \{ (.+?) \}").Groups[1].Value.Split(',').Select(x => Convert.ToInt32(x.Trim(), 16)).ToArray();
            int salt = Convert.ToInt32(Regex.Match(t, @"SALT = 0x([0-9A-F]+)").Groups[1].Value, 16);
            return new string(bytes.Select((b, i) => (char)(b ^ (salt + i))).ToArray());
        }

        static string S18(PuzzleInstance p)
        {
            foreach (var sec in Text(p).Split(new[] { "--- PID " }, StringSplitOptions.RemoveEmptyEntries))
            {
                var head = sec.Split('\n')[0];
                var m = Regex.Match(head, @"\d+\s+(\S+)\s+(.+?) ---");
                if (!m.Success) continue;
                string proc = m.Groups[1].Value, path = m.Groups[2].Value;
                bool impostor = (proc.Contains("0") && proc.StartsWith("svch")) || (proc.StartsWith("svch") && !path.StartsWith(@"C:\Windows\System32"));
                if (impostor) return Regex.Match(sec, @"vault_code=(\S+)").Groups[1].Value;
            }
            return null;
        }

        static string S19(PuzzleInstance p)
        {
            var prof = Text(p, "forum_profile.txt");
            string mask = Regex.Match(prof, @"Recovery email: (\S+)").Groups[1].Value;
            string avatar = Regex.Match(prof, @"Avatar MD5: (\S+)").Groups[1].Value;
            var maskRx = new Regex("^" + Regex.Escape(mask).Replace(@"\*", "[a-z]") + "$");
            string phone = null;
            foreach (var line in Text(p, "leaked_db.txt").Split('\n'))
            {
                var f = Regex.Split(line.Trim(), @"\s+");
                if (f.Length == 3 && maskRx.IsMatch(f[0]) && f[2] == avatar) phone = f[1];
            }
            if (phone == null) return null;
            var m = Regex.Match(Text(p, "suspects.txt"), @"^  (.+?)\s+phone " + Regex.Escape(phone), RegexOptions.Multiline);
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        static string S20(PuzzleInstance p, PuzzleInstance r06)
        {
            string key = S06(r06);
            var plain = Vigenere(Text(p).Trim(), key, true);
            var m = Regex.Match(plain, @"ROOFTOP OF (.+?) IN ");
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}
