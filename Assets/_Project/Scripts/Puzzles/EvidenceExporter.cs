using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Riddler.Puzzles
{
    /// <summary>
    /// Exports a puzzle's evidence as real, harmless files for investigation with tools on the
    /// player's own PC (ExifTool, CyberChef, hex editors, spreadsheets). Nothing exported is executable.
    /// Folder: Documents\The Riddler\Run_<seed>\R##_<title>\  (falls back to persistentDataPath).
    /// </summary>
    public static class EvidenceExporter
    {
        public static string RootFolder
        {
            get
            {
                string docs = null;
                try { docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); } catch { }
                if (string.IsNullOrEmpty(docs)) docs = Application.persistentDataPath;
                return Path.Combine(docs, "The Riddler");
            }
        }

        public static string RunFolder(int seed) => Path.Combine(RootFolder, $"Run_{seed}");
        public static string InboxFolder(int seed) => Path.Combine(RunFolder(seed), "_ANSWERS_INBOX");

        public static string Export(PuzzleInstance p, int seed)
        {
            string dir = Path.Combine(RunFolder(seed), FolderName(p));
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(InboxFolder(seed));
            foreach (var f in Collect(p, seed))
            {
                string path = Path.Combine(dir, f.Key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, f.Value);
            }
            return dir;
        }

        public static string FolderName(PuzzleInstance p) => $"{p.Code}_{Safe(p.title)}";

        /// <summary>The case file as a zip (the web build downloads this instead of writing a folder).</summary>
        public static byte[] ExportZip(PuzzleInstance p, int seed, out string fileName)
        {
            string folder = FolderName(p);
            fileName = $"TheRiddler_Run{seed}_{folder}.zip";
            var entries = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, byte[]>>();
            foreach (var f in Collect(p, seed)) entries.Add(new System.Collections.Generic.KeyValuePair<string, byte[]>(folder + "/" + f.Key, f.Value));
            return MiniZip.Many(entries);
        }

        /// <summary>Every exported file as (relative path with '/', exact bytes).</summary>
        public static System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, byte[]>> Collect(PuzzleInstance p, int seed)
        {
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, byte[]>>();
            void Add(string rel, byte[] bytes) => list.Add(new System.Collections.Generic.KeyValuePair<string, byte[]>(rel, bytes));
            var utf8 = new UTF8Encoding(false);
            foreach (var d in p.docs)
            {
                string name = Safe(d.name, true);
                switch (d.kind)
                {
                    case DocKind.Image: Add(name, EncodeImage(d, name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))); break;
                    case DocKind.Archive: CollectArchive(d, Add); break;
                    default: Add(name, d.Bytes); break;   // exact bytes so hashes match the in-game tool
                }
            }
            Add("README_CASE.txt", utf8.GetBytes(Readme(p, seed)));
            Add("answer_template.json", utf8.GetBytes($"{{\n  \"seed\": {seed},\n  \"riddle\": {p.index},\n  \"answer\": \"\"\n}}\n"));
            return list;
        }

        static string Readme(PuzzleInstance p, int seed) =>
$@"THE RIDDLER - CASE FILE {p.Code}: {p.title}
Topic: {p.topic}
Run seed: {seed}

{p.riddle}

{p.briefing}

QUESTION: {p.question}

Suggested tools on your PC: {p.externalHint}

All files in this folder are harmless, fictional training artifacts. Nothing here is executable.

HOW TO ANSWER
  - Type the answer into the in-game computer (Case Files > Submit), OR
  - Fill in answer_template.json, save it into the _ANSWERS_INBOX folder of this run,
    then press 'Import Answer Files' on the in-game computer.
";

        public static byte[] EncodeImage(EvidenceDoc d, bool jpeg)
        {
            var tex = ToTexture(d);
            try
            {
                if (!jpeg) return tex.EncodeToPNG();     // lossless: steganography survives
                var bytes = tex.EncodeToJPG(92);
                return d.meta.Count > 0 ? ExifJpeg.Insert(bytes, ExifJpeg.BuildExifSegment(d)) : bytes;
            }
            finally { if (Application.isPlaying) UnityEngine.Object.Destroy(tex); else UnityEngine.Object.DestroyImmediate(tex); }
        }

        /// <summary>Evidence pixels are stored top row first; Unity textures are bottom row first.</summary>
        public static Texture2D ToTexture(EvidenceDoc d)
        {
            var tex = new Texture2D(d.width, d.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = d.name };
            var flipped = new Color32[d.pixels.Length];
            for (int y = 0; y < d.height; y++)
                Array.Copy(d.pixels, y * d.width, flipped, (d.height - 1 - y) * d.width, d.width);
            tex.SetPixels32(flipped);
            tex.Apply(false);
            return tex;
        }

        static void CollectArchive(EvidenceDoc d, Action<string, byte[]> add)
        {
            string root = Path.GetFileNameWithoutExtension(d.name);
            foreach (var e in d.archive)
            {
                bool liar = PuzzleGenD.TypeForExtension(e.path) != PuzzleGenD.TypeForHeader(e.header);
                byte[] bytes;
                if (liar && e.trueType == "ZIP") bytes = MiniZip.Single("key.txt", Encoding.ASCII.GetBytes(ExtractQuoted(e.openedContent) + "\n"));
                else if (liar && e.trueType == "PNG") bytes = MiniPng.WithText(ExtractQuoted(e.openedContent));
                else
                {
                    // harmless stub: correct magic bytes + a plain description (not a working file of that type)
                    var body = Encoding.ASCII.GetBytes("\n[training stub] " + e.openedContent + "\n");
                    bytes = new byte[e.header.Length + body.Length];
                    Array.Copy(e.header, bytes, e.header.Length); Array.Copy(body, 0, bytes, e.header.Length, body.Length);
                }
                add(root + "/" + e.path.Replace('\\', '/'), bytes);
            }
            add("archive_listing.txt", new UTF8Encoding(false).GetBytes(d.content));
        }

        static string ExtractQuoted(string s)
        {
            int a = s.IndexOf('"'), b = s.LastIndexOf('"');
            return a >= 0 && b > a ? s.Substring(a + 1, b - a - 1) : s;
        }

        static string Safe(string s, bool keepDot = false)
        {
            var sb = new StringBuilder();
            foreach (char c in s)
                sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' || (keepDot && (c == '.' || c == ' ' || c == '(' || c == ')')) ? c : '_');
            return sb.ToString();
        }

        public static void OpenFolder(string path)
        {
            if (Riddler.Core.WebBridge.IsWeb) return;
            try { Application.OpenURL("file:///" + path.Replace('\\', '/')); }
            catch (Exception e) { Debug.LogWarning($"[Export] Could not open folder: {e.Message}"); }
        }
    }

    public static class Crc32
    {
        static readonly uint[] table = Build();
        static uint[] Build()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; t[i] = c; }
            return t;
        }
        public static uint Compute(byte[] data, int offset = 0, int count = -1)
        {
            if (count < 0) count = data.Length - offset;
            uint c = 0xFFFFFFFF;
            for (int i = offset; i < offset + count; i++) c = table[(c ^ data[i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFF;
        }
    }

    /// <summary>A valid single-file ZIP (method 0, stored) - opens in Windows Explorer and 7-Zip.</summary>
    public static class MiniZip
    {
        /// <summary>A stored (uncompressed) zip with many entries; names use '/'.</summary>
        public static byte[] Many(System.Collections.Generic.IList<System.Collections.Generic.KeyValuePair<string, byte[]>> files)
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            var offsets = new uint[files.Count]; var crcs = new uint[files.Count];
            for (int i = 0; i < files.Count; i++)
            {
                var nameB = Encoding.UTF8.GetBytes(files[i].Key); var c = files[i].Value; crcs[i] = Crc32.Compute(c); offsets[i] = (uint)ms.Position;
                w.Write(0x04034b50u); w.Write((ushort)20); w.Write((ushort)0x0800); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0x5A21);
                w.Write(crcs[i]); w.Write((uint)c.Length); w.Write((uint)c.Length); w.Write((ushort)nameB.Length); w.Write((ushort)0);
                w.Write(nameB); w.Write(c);
            }
            uint cdOffset = (uint)ms.Position;
            for (int i = 0; i < files.Count; i++)
            {
                var nameB = Encoding.UTF8.GetBytes(files[i].Key); var c = files[i].Value;
                w.Write(0x02014b50u); w.Write((ushort)20); w.Write((ushort)20); w.Write((ushort)0x0800); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0x5A21);
                w.Write(crcs[i]); w.Write((uint)c.Length); w.Write((uint)c.Length); w.Write((ushort)nameB.Length);
                w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write(0u); w.Write(offsets[i]); w.Write(nameB);
            }
            uint cdSize = (uint)ms.Position - cdOffset;
            w.Write(0x06054b50u); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)files.Count); w.Write((ushort)files.Count); w.Write(cdSize); w.Write(cdOffset); w.Write((ushort)0);
            w.Flush();
            return ms.ToArray();
        }

        public static byte[] Single(string name, byte[] content)
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            var nameB = Encoding.ASCII.GetBytes(name); uint crc = Crc32.Compute(content);
            w.Write(0x04034b50u); w.Write((ushort)20); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0x5A21);
            w.Write(crc); w.Write((uint)content.Length); w.Write((uint)content.Length); w.Write((ushort)nameB.Length); w.Write((ushort)0);
            w.Write(nameB); w.Write(content);
            uint cdOffset = (uint)ms.Position;
            w.Write(0x02014b50u); w.Write((ushort)20); w.Write((ushort)20); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0x5A21);
            w.Write(crc); w.Write((uint)content.Length); w.Write((uint)content.Length); w.Write((ushort)nameB.Length);
            w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0); w.Write(0u); w.Write(0u); w.Write(nameB);
            uint cdSize = (uint)ms.Position - cdOffset;
            w.Write(0x06054b50u); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)1); w.Write(cdSize); w.Write(cdOffset); w.Write((ushort)0);
            w.Flush();
            return ms.ToArray();
        }
    }

    /// <summary>A tiny real PNG with the clue in a tEXt chunk (visible to ExifTool, pngcheck, strings).</summary>
    public static class MiniPng
    {
        public static byte[] WithText(string text)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var px = new Color32[32 * 32];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(20, (byte)(60 + i % 32 * 4), 30, 255);
            tex.SetPixels32(px); tex.Apply();
            var png = tex.EncodeToPNG();
            if (Application.isPlaying) UnityEngine.Object.Destroy(tex); else UnityEngine.Object.DestroyImmediate(tex);
            // build tEXt chunk: keyword "Comment" \0 text
            var data = Encoding.ASCII.GetBytes("Comment\0" + text);
            var chunk = new byte[12 + data.Length];
            chunk[0] = (byte)(data.Length >> 24); chunk[1] = (byte)(data.Length >> 16); chunk[2] = (byte)(data.Length >> 8); chunk[3] = (byte)data.Length;
            Encoding.ASCII.GetBytes("tEXt").CopyTo(chunk, 4);
            data.CopyTo(chunk, 8);
            uint crc = Crc32.Compute(chunk, 4, 4 + data.Length);
            chunk[8 + data.Length] = (byte)(crc >> 24); chunk[9 + data.Length] = (byte)(crc >> 16); chunk[10 + data.Length] = (byte)(crc >> 8); chunk[11 + data.Length] = (byte)crc;
            // insert after IHDR (8-byte signature + 25-byte IHDR chunk)
            int pos = 8 + 25;
            var o = new byte[png.Length + chunk.Length];
            Array.Copy(png, 0, o, 0, pos); Array.Copy(chunk, 0, o, pos, chunk.Length); Array.Copy(png, pos, o, pos + chunk.Length, png.Length - pos);
            return o;
        }
    }

    public enum AnswerFileResult { Correct, Wrong, WrongRun, Invalid }

    [Serializable]
    public class AnswerFile { public int seed; public int riddle; public string answer; }

    /// <summary>Validates player-written answer JSON. Untrusted input: size-capped, parsed as data only.</summary>
    public static class AnswerFiles
    {
        public static AnswerFileResult Validate(string json, PuzzleSet set, out AnswerFile parsed)
        {
            parsed = null;
            if (string.IsNullOrEmpty(json) || json.Length > 4096) return AnswerFileResult.Invalid;
            try { parsed = JsonUtility.FromJson<AnswerFile>(json); }
            catch { return AnswerFileResult.Invalid; }
            if (parsed == null || parsed.riddle < 1 || parsed.riddle > 20 || parsed.answer == null || parsed.answer.Length > 200)
                return AnswerFileResult.Invalid;
            if (parsed.seed != set.Seed) return AnswerFileResult.WrongRun;
            return set.Get(parsed.riddle).Check(parsed.answer) ? AnswerFileResult.Correct : AnswerFileResult.Wrong;
        }
    }
}
