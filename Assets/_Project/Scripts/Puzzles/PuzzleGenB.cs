using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static Riddler.Puzzles.PuzzleUtil;

namespace Riddler.Puzzles
{
    /// <summary>Riddles 06-10 (Chapter 2 - The Digital Trail).</summary>
    public static class PuzzleGenB
    {
        // ------------------------------------------------------------------ R06 Binary
        public static PuzzleInstance R06(int seed)
        {
            var r = Rng(seed, 6);
            var used = new HashSet<string> { PuzzleGenA.R02(seed).data["word"] };
            string word = r.Pick(Words.Where(w => !used.Contains(w)).ToList());
            string msg = $"I CONFESS: {word}";
            string bits = ToBinary(msg);
            var p = new PuzzleInstance
            {
                riddle = "\"I speak with only two words, yet I can say anything. On. Off. Yes. No. Listen.\"",
                briefing = "A digital billboard on Shahrah-e-Faisal glitched for nine seconds last night, flashing rows of ones and zeros. Traffic cameras recorded it. Computers store every character as a number - in ASCII, 'A' is 65, or 01000001 in 8-bit binary.",
                question = "Convert the binary to text. What word follows \"I CONFESS:\"?",
                toolHint = "Decoder > Binary to ASCII. Each group of 8 bits is one character.",
                externalHint = "Export to PC and use CyberChef 'From Binary' (delimiter: space).",
                answer = word,
                hints = new[]
                {
                    "Each 8-bit group is one character. Bit values from left to right are 128 64 32 16 8 4 2 1.",
                    "01001001 = 64 + 8 + 1 = 73 = 'I'. 00100000 is a space.",
                    "Capital letters A-Z are 65-90 (01000001 - 01011010)."
                },
                success = $"\"I CONFESS: {word}\". A confession, or a key? He wants you to remember it."
            };
            p.docs.Add(new EvidenceDoc { name = "billboard_capture.txt", kind = DocKind.Text, content = bits + "\n" });
            p.data["word"] = word;
            return p;
        }

        // ------------------------------------------------------------------ R07 Deleted files
        public static PuzzleInstance R07(int seed)
        {
            var r = Rng(seed, 7);
            var shotPkt = new DateTime(2026, 11, 14, 21, 30 + r.Next(25), r.Next(60));
            var shotUtc = shotPkt - PKT;
            string word = r.Pick(Words).ToLowerInvariant();
            string target = $"route_{word}.kml";
            var names = new List<string> { "invoice_0441.pdf", "family_trip.jpg", "draft_speech_v3.docx", "chai_order.xlsx", "backup.log",
                "motorcade_notes.txt", "cctv_index.db", "scan_0032.pdf", "playlist.m3u", "governor_seating.png" };
            names = r.Shuffled(names);
            var rows = new List<(int inode, string name, long size, DateTime cr, DateTime mod, DateTime? del)>();
            DateTime Rand(DateTime around, int minutesSpread) => around.AddMinutes(r.Next(-minutesSpread, minutesSpread)).AddSeconds(r.Next(60));
            int inode = 1100 + r.Next(300);
            foreach (var n in names.Take(7))
            {
                var cr = Rand(shotUtc.AddDays(-3), 3000);
                rows.Add((inode += r.Next(1, 40), n, r.Next(2_000, 4_000_000), cr, cr.AddMinutes(r.Next(5, 900)), null));
            }
            // deleted entries
            var delTarget = shotUtc.AddMinutes(3).AddSeconds(r.Next(5, 50));
            var crT = shotUtc.AddHours(-6).AddMinutes(-r.Next(10, 50));
            rows.Add((inode += 7, target, 18_000 + r.Next(30_000), crT, crT.AddMinutes(r.Next(20, 200)), delTarget));
            // decoy: deleted at the PKT wall-clock time interpreted as UTC (timezone trap)
            var trap = new DateTime(shotPkt.Year, shotPkt.Month, shotPkt.Day, shotPkt.Hour, shotPkt.Minute, 0).AddMinutes(3).AddSeconds(r.Next(5, 50));
            var crD = trap.AddHours(-2);
            rows.Add((inode += 11, names[7], 40_000 + r.Next(90_000), crD, crD.AddMinutes(30), trap));
            var crD2 = shotUtc.AddDays(-1);
            rows.Add((inode += 5, names[8], 3_000 + r.Next(9_000), crD2, crD2.AddMinutes(2), shotUtc.AddHours(-20)));
            rows = r.Shuffled(rows).OrderBy(x => x.inode).ToList();
            var sb = new StringBuilder();
            sb.AppendLine("# $MFT parse - seized USB drive 'KINGSTON 32GB' - all timestamps UTC");
            sb.AppendLine("# INODE  STATUS     SIZE        CREATED (UTC)        MODIFIED (UTC)       DELETED (UTC)        NAME");
            foreach (var x in rows)
                sb.AppendLine($"  {x.inode,-6} {(x.del.HasValue ? "DELETED" : "active"),-8} {x.size.ToString("N0", System.Globalization.CultureInfo.InvariantCulture),10}  {x.cr:yyyy-MM-dd HH:mm:ss}  {x.mod:yyyy-MM-dd HH:mm:ss}  {(x.del.HasValue ? x.del.Value.ToString("yyyy-MM-dd HH:mm:ss") : "-                  ")}  {x.name}");
            var p = new PuzzleInstance
            {
                riddle = "\"Deleting is not destroying. The drive forgets the name, but the table remembers. And clocks do not all live in Karachi.\"",
                briefing = $"A USB drive was found in the sniper's rented room. The shot was fired at {shotPkt:HH:mm:ss} Pakistan Standard Time (PKT = UTC+5). The Riddler's notes say: 'three minutes after the shot, I erased the road.' When a file is deleted, its record often survives in the file system's Master File Table ($MFT) with a deletion time.",
                question = "Which file was deleted three minutes after the shot? (file name)",
                toolHint = "Time Converter: convert the shot time from PKT to UTC, then read the DELETED column.",
                externalHint = "Export to PC and sort the table in a spreadsheet. Real tools: MFTECmd, Autopsy, The Sleuth Kit.",
                answer = target,
                hints = new[]
                {
                    "Forensic timestamps are stored in UTC. Pakistan is UTC+5, so subtract five hours from PKT.",
                    "One deleted file matches the PKT clock reading. That is a trap: the table is in UTC.",
                    $"Look for a deletion at about {shotUtc.AddMinutes(3):HH:mm} UTC."
                },
                success = $"{target} - the motorcade's route, deleted at {delTarget:HH:mm:ss} UTC. The Riddler knew the route in advance."
            };
            p.docs.Add(new EvidenceDoc { name = "usb_mft.csv", kind = DocKind.Table, content = sb.ToString() });
            p.data["shotPkt"] = shotPkt.ToString("HH:mm:ss");
            return p;
        }

        // ------------------------------------------------------------------ R08 Auth logs
        public static readonly string[][] Staff =
        {
            new[] { "s.ahmed", "Sadia Ahmed", "Protocol Officer" }, new[] { "f.khan", "Faisal Khan", "IT Administrator" },
            new[] { "n.baloch", "Nadia Baloch", "Records Clerk" }, new[] { "u.memon", "Usman Memon", "Security Supervisor" },
            new[] { "h.raza", "Hamza Raza", "Press Liaison" }, new[] { "a.siddiqui", "Ayesha Siddiqui", "Scheduler" },
            new[] { "k.shah", "Kamran Shah", "Driver Coordinator" }, new[] { "m.javed", "Maria Javed", "Legal Advisor" },
        };

        public static PuzzleInstance R08(int seed)
        {
            var r = Rng(seed, 8);
            var staff = r.Shuffled(Staff);
            var insider = staff[0]; var typo = staff[1];
            string attackerIp = $"198.51.100.{r.Next(2, 250)}";
            var lines = new List<(DateTime t, string s)>();
            var day = new DateTime(2026, 11, 13);
            string Ip() => $"10.20.{r.Next(1, 9)}.{r.Next(20, 200)}";
            int pid = 2000;
            void L(DateTime t, string msg) => lines.Add((t, $"{t:MMM dd HH:mm:ss} archive-srv sshd[{pid += r.Next(1, 90)}]: {msg}"));
            foreach (var s in staff.Skip(2))
            {
                var t = day.AddHours(r.Next(8, 18)).AddMinutes(r.Next(60)).AddSeconds(r.Next(60));
                L(t, $"Accepted password for {s[0]} from {Ip()} port {r.Next(40000, 65000)} ssh2");
                L(t.AddMinutes(r.Next(20, 200)), $"pam_unix(sshd:session): session closed for user {s[0]}");
            }
            // typo user: two failures then success, internal IP, office hours (benign)
            var tt = day.AddHours(10).AddMinutes(r.Next(60));
            string tip = Ip();
            L(tt, $"Failed password for {typo[0]} from {tip} port {r.Next(40000, 65000)} ssh2");
            L(tt.AddSeconds(9), $"Failed password for {typo[0]} from {tip} port {r.Next(40000, 65000)} ssh2");
            L(tt.AddSeconds(21), $"Accepted password for {typo[0]} from {tip} port {r.Next(40000, 65000)} ssh2");
            // backup service account, nightly, key-based (benign)
            L(day.AddHours(1).AddMinutes(0).AddSeconds(2), $"Accepted publickey for svc_backup from 10.20.0.9 port 51544 ssh2");
            // attack: burst of failures from an external address at night, then success, then restricted access
            var at = day.AddHours(2).AddMinutes(r.Next(5, 40));
            int fails = 6 + r.Next(5);
            for (int i = 0; i < fails; i++) L(at.AddSeconds(i * (3 + r.Next(3))), $"Failed password for {insider[0]} from {attackerIp} port {r.Next(40000, 65000)} ssh2");
            var ok = at.AddSeconds(fails * 6 + 4);
            L(ok, $"Accepted password for {insider[0]} from {attackerIp} port {r.Next(40000, 65000)} ssh2");
            lines.Add((ok.AddSeconds(40), $"{ok.AddSeconds(40):MMM dd HH:mm:ss} archive-srv sudo: {insider[0]} : TTY=pts/1 ; PWD=/home/{insider[0]} ; USER=root ; COMMAND=/usr/bin/tar czf /tmp/.c.tgz /srv/restricted/presidential_schedule"));
            L(ok.AddMinutes(7), $"pam_unix(sshd:session): session closed for user {insider[0]}");
            lines.Sort((a, b) => a.t.CompareTo(b.t));
            var roster = new StringBuilder("# Staff roster - Governor House\n");
            foreach (var s in Staff) roster.AppendLine($"{s[0],-12} {s[1],-18} {s[2]}");
            var p = new PuzzleInstance
            {
                riddle = "\"A door that is knocked on ten times and then opens is not a door that was forgotten. It is a door that was broken.\"",
                briefing = "The President's schedule was stolen from ARCHIVE-SRV, a restricted server. Its SSH authentication log (auth.log) records every login attempt: failures, successes, the account and the source IP address.",
                question = "Whose account was used to access the restricted folder? (username or full name)",
                toolHint = "Read auth.log. Look for a burst of failures followed by a success from the same address, then what that session did.",
                externalHint = "Export to PC; try: grep \"Failed\\|Accepted\" auth.log  or open it in any text editor.",
                answer = insider[0],
                hints = new[]
                {
                    "Office IPs start with 10.20. Addresses outside that range come from the internet.",
                    "Two typos at 10 a.m. from an office PC is normal. Many failures at 2 a.m. from outside is a password-guessing attack.",
                    "Find the 'sudo' line that touches /srv/restricted. Which user ran it?"
                },
                success = $"{insider[1]} ({insider[0]}), {insider[2]}. Either a traitor, or a victim of a stolen password. The Riddler's people are inside the building."
            };
            p.accepted.Add(insider[1]);
            p.docs.Add(new EvidenceDoc { name = "auth.log", kind = DocKind.Log, content = string.Join("\n", lines.Select(x => x.s)) + "\n" });
            p.docs.Add(new EvidenceDoc { name = "staff_roster.txt", kind = DocKind.Text, content = roster.ToString() });
            p.data["user"] = insider[0];
            return p;
        }

        // ------------------------------------------------------------------ R09 Hashing
        public static PuzzleInstance R09(int seed)
        {
            var r = Rng(seed, 9);
            string witness = r.Pick(new[] { "Rashid Ali", "Saima Noor", "Imran Qadir", "Bushra Hanif" });
            int minute = 41 + r.Next(10);
            string Statement(string time, string car, string extra) =>
$@"WITNESS STATEMENT - Case 11/2026 (Governor House)
Witness: {witness}
I was standing near the east gate at approximately {time}.
I saw a white {car} stop without lights. A man in a grey shalwar kameez stepped out.
He looked up at the roof of the annex before the shot.
{extra}
Signed: {witness}
";
            var variants = new List<(string name, string body)>
            {
                ("statement_v1.txt",            Statement($"21:{minute}", "Toyota Corolla", "I did not see his face.")),
                ("statement_final.txt",          Statement($"21:{minute}", "Suzuki Mehran", "I did not see his face.")),
                ("statement_final (1).txt",      Statement($"21:{minute - 6}", "Toyota Corolla", "I did not see his face.")),
                ("statement_signed.txt",         Statement($"21:{minute}", "Toyota Corolla", "I did not see his face clearly.")),
            };
            variants = r.Shuffled(variants);
            var genuine = variants[r.Next(variants.Count)];
            string hash = Sha256Hex(genuine.body);
            var custody = $"CHAIN OF CUSTODY - Item 7 (witness statement, digital copy)\nCollected by: SI Bilal Qureshi\nAlgorithm: SHA-256\nDigest at collection:\n{hash}\n\nNote: four copies were later found on the shared drive. Only one is untouched.\n";
            var p = new PuzzleInstance
            {
                riddle = "\"Four copies, one truth. Change a single letter, and the fingerprint changes completely.\"",
                briefing = "Someone edited the eyewitness statement on the police shared drive. A cryptographic hash (here SHA-256) is a fingerprint of a file: any change - even one character - produces a completely different digest. The digest recorded when the evidence was collected tells you which copy is authentic.",
                question = "Which file is the authentic statement? (file name)",
                toolHint = "Hash Tool: select each statement and compare its SHA-256 with the chain-of-custody digest.",
                externalHint = "Export to PC and run: certutil -hashfile <file> SHA256   (or Get-FileHash in PowerShell, or CyberChef 'SHA2').",
                answer = genuine.name,
                hints = new[]
                {
                    "Don't compare the text by eye. Compare the hashes.",
                    "Matching the first and last 6 characters of a SHA-256 digest is enough for a quick check.",
                    $"The authentic digest starts with {hash.Substring(0, 6)}."
                },
                success = $"{genuine.name} is untouched. The other three were altered to protect someone."
            };
            p.docs.Add(new EvidenceDoc { name = "chain_of_custody.txt", kind = DocKind.Text, content = custody });
            foreach (var v in variants) p.docs.Add(new EvidenceDoc { name = v.name, kind = DocKind.Text, content = v.body });
            p.accepted.Add(genuine.name.Replace(".txt", ""));
            p.data["hash"] = hash;
            return p;
        }

        // ------------------------------------------------------------------ R10 Password
        public static PuzzleInstance R10(int seed)
        {
            var r = Rng(seed, 10);
            string pet = r.Pick(new[] { "Billo", "Sheru", "Moti", "Kaalu", "Mithu", "Tiger" });
            string child = r.Pick(new[] { "Mahnoor", "Ayaan", "Zoya", "Rayyan", "Hoorain" });
            int childYear = 2010 + r.Next(8), ownYear = 1978 + r.Next(15);
            string team = r.Pick(new[] { "KarachiKings", "Kings", "Qalandars" });
            int jersey = 10 + r.Next(80);
            string[] symbols = { "!", "@", "#", "$" };
            // the real rule (from the sticky note): cat + child's birth year + the symbol on the 3 key
            string password = pet + childYear + "#";
            var cands = new HashSet<string>();
            void C(string s) { if (s != password) cands.Add(s); }
            C(pet + ownYear + "#"); C(child + childYear + "#"); C(pet + childYear); C(pet + (childYear + 1) + "#");
            C(child + ownYear + "!"); C(team + jersey); C(team + childYear + "#"); C(pet + jersey + "#"); C(child + pet + childYear);
            C(pet.ToLowerInvariant() + childYear + "#"); C(team + "@" + ownYear); C(child + jersey + "$"); C(pet + (childYear - 1) + "#");
            C(pet + childYear + "!"); C(pet + childYear + "@"); C(pet + childYear + "$"); C(pet + "3" + childYear);
            var list = r.Shuffled(cands.Concat(new[] { password })).ToList();
            string hash = Sha256Hex(password);
            var profile =
$@"SUBJECT PROFILE - Junaid 'JD' Durrani (suspected courier for the Riddler)
Pet cat: {pet}
Children: {child} (born {childYear})
Own birth year: {ownYear}
Cricket: {team} supporter, favourite shirt number {jersey}

Sticky note found on his monitor:
   'new pass = Cat + baby's year + the symbol on key 3'   (US keyboard)
";
            var leak = $@"Leaked credential row (hashing: unsalted SHA-256):
jd.durrani | {hash}
";
            var p = new PuzzleInstance
            {
                riddle = "\"Men lock their secrets with the things they love. Love is very easy to guess.\"",
                briefing = "Junaid Durrani's encrypted phone holds the courier schedule. A data leak contains his password hash - not the password itself. Hashes cannot be reversed, but every guess can be hashed and compared. People build passwords from personal facts, which is why targeted wordlists work.",
                question = "Recover Junaid's password exactly (case and symbols matter).",
                toolHint = "Hash Tool > text mode: hash candidates from the wordlist and compare with the leaked digest. The sticky note narrows it down.",
                externalHint = "Export the wordlist and hash: hashcat -m 1400 hash.txt wordlist.txt (fictional data - safe to practise on).",
                answer = password,
                exactMatch = true,
                hints = new[]
                {
                    "On a US keyboard, the symbols above the number keys are 1=!  2=@  3=#  4=$.",
                    "'Cat' is the pet's name with a capital letter, and 'baby's year' is his child's birth year - not his own.",
                    $"Hash {pet}{childYear}# and compare."
                },
                success = "Password cracked. The phone opens. The courier schedule leads deeper into the network."
            };
            p.docs.Add(new EvidenceDoc { name = "subject_profile.txt", kind = DocKind.Text, content = profile });
            p.docs.Add(new EvidenceDoc { name = "leak_row.txt", kind = DocKind.Text, content = leak });
            p.docs.Add(new EvidenceDoc { name = "wordlist.txt", kind = DocKind.Text, content = string.Join("\n", list) + "\n" });
            p.data["hash"] = hash;
            return p;
        }
    }
}
