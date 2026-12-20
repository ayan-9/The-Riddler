using System;
using System.Collections.Generic;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace Riddler.Puzzles
{
    /// <summary>Deterministic randomness and the real crypto/encoding primitives the puzzles teach.</summary>
    public static class PuzzleUtil
    {
        /// <summary>Stable per-(seed, puzzle, salt) RNG. Never uses UnityEngine.Random or hash codes.</summary>
        public static Random Rng(int seed, int puzzle, int salt = 0)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (int v in new[] { seed, puzzle * 7919, salt * 104729 })
                {
                    h ^= (uint)v; h *= 16777619; h ^= h >> 15; h *= 2246822519; h ^= h >> 13;
                }
                return new Random((int)(h & 0x7FFFFFFF));
            }
        }

        public static T Pick<T>(this Random r, IList<T> list) => list[r.Next(list.Count)];

        public static List<T> Shuffled<T>(this Random r, IEnumerable<T> src)
        {
            var l = new List<T>(src);
            for (int i = l.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
            return l;
        }

        public static readonly string[] Words =
        {
            "LANTERN", "MONSOON", "SAFFRON", "HARBOUR", "MINARET", "RICKSHAW", "FALCON", "KESTREL", "CARAVAN",
            "COMPASS", "MERIDIAN", "TAMARIND", "MANGROVE", "CORMORANT", "BAZAAR", "CITADEL", "VERDICT",
            "PARADOX", "ENIGMA", "LABYRINTH", "SPARROW", "CRESCENT", "TIDEWATER", "GALLOWS", "MIRAGE",
            "SANDSTORM", "CINDER", "QUARRY", "OBELISK", "PENDULUM", "SILHOUETTE", "WILDFIRE"
        };

        public static string Caesar(string text, int shift)
        {
            var sb = new StringBuilder(text.Length);
            shift = ((shift % 26) + 26) % 26;
            foreach (char c in text)
            {
                if (c >= 'A' && c <= 'Z') sb.Append((char)('A' + (c - 'A' + shift) % 26));
                else if (c >= 'a' && c <= 'z') sb.Append((char)('a' + (c - 'a' + shift) % 26));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Vigenère over A-Z; non-letters pass through and do not advance the key.</summary>
        public static string Vigenere(string text, string key, bool decrypt)
        {
            key = PuzzleInstance.Normalize(key);
            var letters = new StringBuilder();
            foreach (char k in key) if (k >= 'A' && k <= 'Z') letters.Append(k);
            if (letters.Length == 0) return text;
            var sb = new StringBuilder(text.Length); int ki = 0;
            foreach (char ch in text.ToUpperInvariant())
            {
                if (ch < 'A' || ch > 'Z') { sb.Append(ch); continue; }
                int s = letters[ki++ % letters.Length] - 'A';
                if (decrypt) s = 26 - s;
                sb.Append((char)('A' + (ch - 'A' + s) % 26));
            }
            return sb.ToString();
        }

        public static string ToBinary(string text)
        {
            var parts = new List<string>();
            foreach (byte b in Encoding.ASCII.GetBytes(text)) parts.Add(Convert.ToString(b, 2).PadLeft(8, '0'));
            return string.Join(" ", parts);
        }

        public static string FromBinary(string bits)
        {
            var sb = new StringBuilder();
            foreach (var g in bits.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                try { sb.Append((char)Convert.ToByte(g, 2)); } catch { sb.Append('?'); }
            }
            return sb.ToString();
        }

        public static string Sha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(data);
                var sb = new StringBuilder(64);
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static string Sha256Hex(string s) => Sha256Hex(Encoding.UTF8.GetBytes(s));

        public static string Md5Hex(string s)
        {
            using (var md5 = MD5.Create())
            {
                var h = md5.ComputeHash(Encoding.UTF8.GetBytes(s));
                var sb = new StringBuilder(32);
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));

        public static string FromB64(string s)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(s.Trim())); }
            catch { return null; }
        }

        public static string Hex(byte[] b, string sep = " ")
        {
            var parts = new string[b.Length];
            for (int i = 0; i < b.Length; i++) parts[i] = b[i].ToString("X2");
            return string.Join(sep, parts);
        }

        public static BigInteger ModPow(BigInteger b, BigInteger e, BigInteger m) => BigInteger.ModPow(b, e, m);

        public static bool IsPrime(int n)
        {
            if (n < 2) return false;
            for (int i = 2; (long)i * i <= n; i++) if (n % i == 0) return false;
            return true;
        }

        public static long ModInverse(long a, long m)
        {
            long m0 = m, x0 = 0, x1 = 1;
            a %= m; if (a < 0) a += m;
            while (a > 1)
            {
                long q = a / m; long t = m; m = a % m; a = t;
                t = x0; x0 = x1 - q * x0; x1 = t;
            }
            return x1 < 0 ? x1 + m0 : x1;
        }

        public static long Gcd(long a, long b) { while (b != 0) { (a, b) = (b, a % b); } return Math.Abs(a); }

        public static string RandHex(Random r, int bytes, string sep = "")
        {
            var b = new byte[bytes]; r.NextBytes(b);
            return Hex(b, sep);
        }

        /// <summary>Decimal degrees -> EXIF-style "24 deg 51' 38.88\" N".</summary>
        public static string ToDms(double dec, bool lat)
        {
            char hemi = lat ? (dec >= 0 ? 'N' : 'S') : (dec >= 0 ? 'E' : 'W');
            dec = Math.Abs(dec);
            int d = (int)dec; double mf = (dec - d) * 60; int m = (int)mf; double s = (mf - m) * 60;
            return $"{d} deg {m}' {s:0.00}\" {hemi}";
        }

        public static long ToEpoch(DateTime utc) => (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        public static DateTime FromEpoch(long s) => new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s);
        public static readonly TimeSpan PKT = TimeSpan.FromHours(5);
    }
}
