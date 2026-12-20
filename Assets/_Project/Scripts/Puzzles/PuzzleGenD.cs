using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static Riddler.Puzzles.PuzzleUtil;

namespace Riddler.Puzzles
{
    /// <summary>Riddles 16-20 (Chapter 4 - The Truth, and the Finale).</summary>
    public static class PuzzleGenD
    {
        public static readonly Dictionary<string, byte[]> Magic = new Dictionary<string, byte[]>
        {
            { "ZIP",  new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00 } },
            { "PNG",  new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } },
            { "JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 } },
            { "PDF",  new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37 } },
            { "PE",   new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 } },
            { "MP3",  new byte[] { 0x49, 0x44, 0x33, 0x04, 0x00, 0x00, 0x00, 0x00 } },
            { "TEXT", new byte[] { 0x4D, 0x65, 0x65, 0x74, 0x69, 0x6E, 0x67, 0x20 } },
        };

        static readonly Dictionary<string, string> ExtType = new Dictionary<string, string>
        {
            { ".zip", "ZIP" }, { ".docx", "ZIP" }, { ".png", "PNG" }, { ".jpg", "JPEG" }, { ".pdf", "PDF" }, { ".dll", "PE" }, { ".mp3", "MP3" }, { ".txt", "TEXT" }
        };

        public static string TypeForExtension(string path)
        {
            foreach (var kv in ExtType) if (path.EndsWith(kv.Key, StringComparison.OrdinalIgnoreCase)) return kv.Value;
            return "?";
        }

        public static string TypeForHeader(byte[] h)
        {
            foreach (var kv in Magic) if (h.Take(4).SequenceEqual(kv.Value.Take(4))) return kv.Key;
            return "?";
        }

        // ------------------------------------------------------------------ R16 Archive
        public static PuzzleInstance R16(int seed)
        {
            var r = Rng(seed, 16);
            string word = r.Pick(Words);
            var files = new List<(string path, string type, string content)>
            {
                ("docs/report_draft.docx", "ZIP", "A Word document: notes on Karachi traffic signal maintenance contracts."),
                ("img/cctv_0412.jpg", "JPEG", "A CCTV still of an empty corridor."),
                ("img/map_overlay.png", "PNG", "A map of Saddar with traffic junctions circled in red."),
                ("bin/driver_x64.dll", "PE", "A Windows library. (Static strings: 'SCATS', 'signal_phase', 'override')"),
                ("audio/call_0915.mp3", "MP3", "A 40-second phone call: '...the control room will be empty on Sunday...'"),
                ("notes/meeting.txt", "TEXT", "Meeting at 9. Bring the access card. Burn this note."),
                ("docs/invoice_2211.pdf", "PDF", "An invoice from 'Indus Signal Systems' for 'controller firmware update'."),
            };
            // pick one file to lie about its type: keep its extension, change its real header to ZIP or PNG
            // (a .docx really is a ZIP container, so it is never the liar)
            int liar;
            do liar = r.Next(files.Count); while (files[liar].path.EndsWith(".docx"));
            string realType = files[liar].type == "PNG" ? "ZIP" : r.Pick(new[] { "ZIP", "PNG" });
            var entries = new List<ArchiveEntry>();
            for (int i = 0; i < files.Count; i++)
            {
                var f = files[i];
                bool isLiar = i == liar;
                string t = isLiar ? realType : f.type;
                entries.Add(new ArchiveEntry
                {
                    path = f.path, trueType = t, header = Magic[t],
                    openedContent = isLiar
                        ? (t == "ZIP" ? $"Nested archive! Contents:\n  key.txt  ->  \"the word is {word}\"" : $"An image of a hand-written card: \"the word is {word}\"")
                        : f.content
                });
            }
            var listing = new StringBuilder($"evidence_pack_{r.Next(100, 999)}.zip  ({entries.Count} files)\n\n  PATH                          FIRST 8 BYTES (hex)\n");
            foreach (var e in entries) listing.AppendLine($"  {e.path,-28}  {Hex(e.header)}");
            listing.AppendLine("\nKnown signatures: ZIP/DOCX 50 4B 03 04 | PNG 89 50 4E 47 | JPEG FF D8 FF | PDF 25 50 44 46 | EXE/DLL 4D 5A | MP3 49 44 33");
            var p = new PuzzleInstance
            {
                riddle = "\"A name is just a label. A file's first bytes are its true face. One of my files is wearing a mask.\"",
                briefing = "An evidence package was left for you in a locker at Cantt Station. Operating systems trust file extensions, but every format really begins with a 'magic number' - a fixed byte signature. A file whose extension doesn't match its signature is hiding something.",
                question = "Open the file that lies about its type. What is the hidden word?",
                toolHint = "Archive Explorer: compare each file's extension with its first bytes, then 'Open as' its real type.",
                externalHint = "Export to PC and check with a hex editor (HxD) or: file <name> / TrID / CyberChef 'Detect File Type'.",
                answer = word,
                hints = new[]
                {
                    "Write next to each file what its extension claims and what its first bytes say.",
                    "A .docx file is really a ZIP container - that one is NOT lying.",
                    $"The liar is {files[liar].path}."
                },
                success = $"{files[liar].path} was really a {realType}. Inside: \"{word}\". And every other file is about traffic signals..."
            };
            p.docs.Add(new EvidenceDoc { name = "evidence_pack.zip", kind = DocKind.Archive, content = listing.ToString(), archive = entries });
            p.data["liar"] = files[liar].path;
            return p;
        }

        // ------------------------------------------------------------------ R17 Source code
        public static PuzzleInstance R17(int seed)
        {
            var r = Rng(seed, 17);
            string word = r.Pick(Words);
            int key = 0x20 + r.Next(0x40);
            var data = new List<int>();
            for (int i = 0; i < word.Length; i++) data.Add(word[i] ^ (key + i));
            int day = 1 + r.Next(28);
            string code =
$@"// TrafficSync.cs - found on the controller maintenance laptop (DEFANGED, read-only)
using System;
using System.Text;

static class TrafficSync
{{
    // 'calibration table' - or is it?
    static readonly int[] table = {{ {string.Join(", ", data.Select(x => "0x" + x.ToString("X2")))} }};
    const int SALT = 0x{key:X2};

    static string Phrase()
    {{
        var sb = new StringBuilder();
        for (int i = 0; i < table.Length; i++)
            sb.Append((char)(table[i] ^ (SALT + i)));   // the key grows by one each character
        return sb.ToString();
    }}

    public static void Tick(DateTime now)
    {{
        if (now.Day == {day} && now.Hour == 21)          // hidden trigger
            SetAllJunctions(""RED"", Phrase());           // every light in the city at once
        else
            NormalCycle();
    }}

    static void NormalCycle() {{ /* 60 s green / 4 s amber / 50 s red */ }}
    static void SetAllJunctions(string state, string auth) {{ /* removed by forensics lab */ }}
}}
";
            var p = new PuzzleInstance
            {
                riddle = "\"My servant counts cars all day, and one night it will count to zero. Read the recipe, not the label.\"",
                briefing = "Firmware for the city's traffic controllers was modified. Source-code review means reading what a program really does - including logic that only runs under special conditions (a 'logic bomb'). The trigger here needs an authorisation phrase that is built at runtime from an innocent-looking table.",
                question = "What phrase does Phrase() return?",
                toolHint = "Decoder > XOR: enter the table bytes, start key = SALT, and enable 'key + 1 per byte'.",
                externalHint = "Paste the bytes into CyberChef 'From Hex' then 'XOR' (key per byte increases - do it in Python: chr(b ^ (salt + i))).",
                answer = word,
                hints = new[]
                {
                    "XOR is reversible: (c ^ k) ^ k = c. The table holds the characters XORed with a key.",
                    "The key is SALT for the first byte, SALT+1 for the second, and so on.",
                    $"The first character is (char)(0x{data[0]:X2} ^ 0x{key:X2}) = '{word[0]}'."
                },
                success = $"The phrase is {word}. On day {day} at 21:00 every signal in Karachi turns red. Gridlock - so no ambulance can move."
            };
            p.docs.Add(new EvidenceDoc { name = "TrafficSync.cs", kind = DocKind.Code, content = code });
            p.data["word"] = word; p.data["key"] = key.ToString();
            return p;
        }

        // ------------------------------------------------------------------ R18 Memory
        public static PuzzleInstance R18(int seed)
        {
            var r = Rng(seed, 18);
            const string alpha = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            string Code() => new string(Enumerable.Range(0, 4).Select(_ => alpha[r.Next(alpha.Length)]).ToArray()) + "-" + new string(Enumerable.Range(0, 4).Select(_ => alpha[r.Next(alpha.Length)]).ToArray());
            string real = Code(), decoy1 = Code(), decoy2 = Code();
            int pidEvil = 3000 + r.Next(6000), pidSvc = 700 + r.Next(600), pidNote = 9000 + r.Next(900);
            string Noise(int n) { var sb = new StringBuilder(); for (int i = 0; i < n; i++) sb.AppendLine("  " + RandHex(r, 6 + r.Next(6)).ToLowerInvariant()); return sb.ToString(); }
            var sections = new List<string>
            {
$@"--- PID {pidSvc}  svchost.exe   C:\Windows\System32\svchost.exe -k netsvcs ---
{Noise(3)}  BITS
  wuauserv
  vault_service_status=RUNNING
{Noise(2)}",
$@"--- PID {pidNote}  notepad.exe   C:\Windows\System32\notepad.exe ---
  shopping: doodh, anday, chai patti
  vault_code={decoy1}   (old - expired in October)
{Noise(2)}",
$@"--- PID {pidEvil}  svch0st.exe   C:\Users\Public\Libraries\svch0st.exe ---
{Noise(2)}  {B64("beacon:" + PuzzleGenA.R05(seed).data["host"])}
  vault_code={real}
  vault_code_backup_hint=same as primary
{Noise(3)}",
$@"--- PID {1000 + r.Next(900)}  chrome.exe   C:\Program Files\Google\Chrome\Application\chrome.exe ---
  https://www.dawn.com/news
  vault_code={decoy2}  <- forum post: 'default code for SmartVault 3000 safes'
{Noise(2)}",
            };
            var dump = new StringBuilder($"strings -n 6 memdump_{r.Next(100, 999)}.raw   (grouped by process)\n\n");
            foreach (var s in r.Shuffled(sections)) dump.AppendLine(s);
            var p = new PuzzleInstance
            {
                riddle = "\"What a machine is thinking is never written down. But until you switch it off, it remembers everything.\"",
                briefing = "A laptop seized at the lieutenant's flat was still powered on, so the lab captured its RAM. Memory forensics finds secrets that never touch the disk: decrypted keys, typed codes, running malware. Malware often disguises itself with a name that looks like a Windows process.",
                question = "Recover the vault code held by the Riddler's implant.",
                toolHint = "Read the memory strings. Which process is not what it pretends to be? (check its name and path)",
                externalHint = "Real tools: Volatility 3 (windows.pslist, windows.strings) or 'strings' on the raw dump.",
                answer = real,
                hints = new[]
                {
                    "Genuine svchost.exe always runs from C:\\Windows\\System32.",
                    "Look very closely at the spelling of each process name: a zero can pretend to be an 'o'.",
                    "Other processes contain codes too, but they belong to a shopping list and a web page."
                },
                success = $"svch0st.exe held vault code {real}. The vault is in the Riddler's old office - his name is on the lease."
            };
            p.docs.Add(new EvidenceDoc { name = "memdump_strings.txt", kind = DocKind.Log, content = dump.ToString() });
            p.data["code"] = real;
            return p;
        }

        // ------------------------------------------------------------------ R19 Identity correlation
        public static PuzzleInstance R19(int seed)
        {
            var r = Rng(seed, 19);
            var people = new List<(string name, string email, string phone)>
            {
                ("Rehan Siddiqui", "rehan.sidd@mail.example", "0321-" + r.Next(1000000, 9999999)),
                ("Rehana Saleem",  "rehana.s@mail.example",   "0300-" + r.Next(1000000, 9999999)),
                ("Raza Saeed",     "raza.saeed@mail.example", "0345-" + r.Next(1000000, 9999999)),
                ("Rafay Shaikh",   "rafay.sh@mail.example",   "0333-" + r.Next(1000000, 9999999)),
            };
            // the Riddler's true identity is always Rehan Siddiqui; the evidence chain changes every run
            var target = people[0];
            string avatar = Md5Hex("avatar-" + seed);
            string Mask(string email)
            {
                var at = email.IndexOf('@'); var user = email.Substring(0, at);
                var parts = user.Split('.');
                return string.Join(".", parts.Select(x => x[0] + new string('*', x.Length - 1))) + email.Substring(at);
            }
            var leak = new StringBuilder("LEAKED FORUM DATABASE (2024 breach)\n  EMAIL                        PHONE          AVATAR_MD5\n");
            var rows = new List<string>();
            foreach (var pp in people)
            {
                string av = pp.name == target.name ? avatar : Md5Hex("x" + pp.email + seed);
                rows.Add($"  {pp.email,-28} {pp.phone,-14} {av}");
            }
            // a second row matching the same mask pattern but a different avatar & phone
            string twinEmail = "rehan.saif@mail.example";
            rows.Add($"  {twinEmail,-28} {"0312-" + r.Next(1000000, 9999999),-14} {Md5Hex("twin" + seed)}");
            foreach (var row in r.Shuffled(rows)) leak.AppendLine(row);
            var alias = $"puzzle_father_{r.Next(10, 99)}";
            var profile =
$@"FORUM PROFILE: {alias}   (posted Riddle 01 photo 3 hours before it reached police)
Joined: 2019-03-0{1 + r.Next(8)}
Recovery email: {Mask(target.email)}
Avatar MD5: {avatar}
Signature: 'Every why has a where.'
";
            var suspects = new StringBuilder("NADRA-LINKED SUSPECT LIST\n");
            foreach (var pp in r.Shuffled(people)) suspects.AppendLine($"  {pp.name,-16} phone {pp.phone}");
            var p = new PuzzleInstance
            {
                riddle = "\"I have many names. You have only one. Follow my names until they lead you to it.\"",
                briefing = "Whoever first posted the Riddler's photograph online used an alias. Identity correlation links scattered records - a masked recovery email, a profile picture's hash, a leaked database, a phone number - until a single real person remains.",
                question = "What is the real name behind the alias?",
                toolHint = "Match the masked email AND the avatar hash against the leak, then match that row's phone to the suspect list.",
                externalHint = "OSINT practice: the same method is used with tools like Maltego - but only ever on fictional or authorised data.",
                answer = target.name,
                hints = new[]
                {
                    "r****.s****@ matches more than one leaked email. Use a second attribute to decide.",
                    "The avatar hash is unique to one account in the leak.",
                    "That account's phone number appears in the suspect list."
                },
                success = "Rehan Siddiqui. A software engineer. Two years ago his five-year-old son died at a protest outside the Press Club."
            };
            p.accepted.Add("Rehan");
            p.docs.Add(new EvidenceDoc { name = "forum_profile.txt", kind = DocKind.Text, content = profile });
            p.docs.Add(new EvidenceDoc { name = "leaked_db.txt", kind = DocKind.Table, content = leak.ToString() });
            p.docs.Add(new EvidenceDoc { name = "suspects.txt", kind = DocKind.Text, content = suspects.ToString() });
            return p;
        }

        // ------------------------------------------------------------------ R20 Final encryption
        /// <summary>Where the Riddler waits at the end of every run.</summary>
        public const string FinalPlace = "Universal Heights", FinalDistrict = "Gulistan-e-Johar";
        public static readonly string[] FinalAliases =
        {
            "Universal Heights rooftop", "rooftop of Universal Heights", "the rooftop of Universal Heights", "roof of Universal Heights",
            "the roof of Universal Heights", "Universal Heights roof", "Universal Heights Gulistan-e-Johar", "Universal Heights, Gulistan e Johar",
            "Universal Heights building", "Universal Height", "Universal Heights Johar",
        };
        public static PuzzleInstance R20(int seed)
        {
            var r = Rng(seed, 20);
            string key = PuzzleGenB.R06(seed).data["word"];
            // the same place on every run: the roof of Universal Heights in Gulistan-e-Johar (only the key, and so the
            // ciphertext, changes with the seed)
            string plain = $"DETECTIVE, YOU HAVE ALL MY ANSWERS NOW. I AM WAITING FOR YOU ON THE ROOFTOP OF {FinalPlace.ToUpperInvariant()} IN GULISTAN-E-JOHAR. COME ALONE.";
            string cipher = Vigenere(plain, key, false);
            var p = new PuzzleInstance
            {
                riddle = "\"One letter's shift was a child's game. Now every letter moves by a different step - and the steps spell the confession I made in front of the whole city.\"",
                briefing = "The final message is protected by a Vigenère cipher: a Caesar shift that changes for every letter, following a keyword. Without the keyword it resisted codebreakers for three centuries. The Riddler has already given you the keyword - in binary, on a billboard (Riddle 06).",
                question = "Decrypt the message. Where is the Riddler waiting? (Name the building.)",
                toolHint = "Cipher Lab > Vigenère: paste the ciphertext and use the word from Riddle 06 as the key.",
                externalHint = "Export to PC; CyberChef 'Vigenère Decode' with the same key.",
                answer = FinalPlace,
                hints = new[]
                {
                    "The key is the word that followed \"I CONFESS:\" in Riddle 06.",
                    "Punctuation and spaces don't use up key letters.",
                    $"The key starts with '{key[0]}'."
                },
                success = "\"I AM WAITING FOR YOU ON THE ROOFTOP OF UNIVERSAL HEIGHTS.\" Gulistan-e-Johar. Call Bilal - now."
            };
            p.accepted.AddRange(FinalAliases);
            p.docs.Add(new EvidenceDoc { name = "final_message.txt", kind = DocKind.Text, content = cipher + "\n" });
            p.data["location"] = "universal"; p.data["key"] = key;
            return p;
        }
    }
}
