using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using static Riddler.Puzzles.PuzzleUtil;
using Random = System.Random;

namespace Riddler.Puzzles
{
    /// <summary>Riddles 01-05 (Chapter 1 - The First Message).</summary>
    public static class PuzzleGenA
    {
        // ------------------------------------------------------------------ R01 EXIF
        public static PuzzleInstance R01(int seed)
        {
            var r = Rng(seed, 1);
            var candidates = KarachiLocations.All.Where(l => l.inSaddarBlock).ToList();
            var loc = r.Pick(candidates);
            double lat = loc.lat + (r.NextDouble() - 0.5) * 0.0003;   // ~15 m of GPS error
            double lon = loc.lon + (r.NextDouble() - 0.5) * 0.0003;
            var decoy = r.Pick(KarachiLocations.All.Where(l => !l.inSaddarBlock).ToList());
            var day = new DateTime(2026, 11, 8 + r.Next(5), 19 + r.Next(3), r.Next(60), r.Next(60));
            int w = 192, h = 128;
            var img = new EvidenceDoc
            {
                name = $"IMG_{2000 + r.Next(7999)}.jpg", kind = DocKind.Image,
                width = w, height = h, pixels = PuzzleFactory.NightPhoto(r, w, h),
                content = "A blurred night photograph of a Karachi street. Nothing in the frame identifies the place."
            };
            void M(string k, string v) => img.meta.Add(new KeyValuePair<string, string>(k, v));
            M("Make", "samsung");
            M("Model", r.Pick(new[] { "SM-A546E", "SM-A356E", "SM-S921B" }));
            M("Software", "A546EXXS7CXJ1");
            M("DateTimeOriginal", day.ToString("yyyy:MM:dd HH:mm:ss"));
            M("ImageDescription", $"sunset walk - {decoy.name}");
            M("Artist", "?");
            M("GPSLatitudeRef", "N");
            M("GPSLatitude", ToDms(lat, true));
            M("GPSLongitudeRef", "E");
            M("GPSLongitude", ToDms(lon, false));
            M("GPSAltitude", $"{6 + r.Next(14)} m Above Sea Level");
            var p = new PuzzleInstance
            {
                riddle = "\"A picture is worth a thousand words. Mine is worth only one place. Do not trust what it says about itself - trust what it remembers.\"",
                briefing = "The Riddler's first message to headquarters contained a single photograph. The caption names a famous seafront, but the image itself shows nothing recognisable. Every digital camera silently records where and when a photo was taken in its EXIF metadata.",
                question = "Name the landmark where the photograph was actually taken.",
                toolHint = "EXIF Inspector (read the GPS tags), then City Map (match coordinates). Convert D deg M' S\" to decimal: D + M/60 + S/3600.",
                externalHint = "Export to PC and run: exiftool -gps:all -n <file>.jpg  (or drop the file into CyberChef > 'Extract EXIF').",
                answer = loc.name,
                hints = new[]
                {
                    "The caption (ImageDescription) is a lie the Riddler typed. GPS tags are written by the phone itself.",
                    "Latitude 24 deg 51' 38\" = 24 + 51/60 + 38/3600 = 24.8606. Do the same for longitude.",
                    $"The coordinates fall in {loc.area}. Compare with the City Map's landmark list."
                },
                success = $"The photograph was taken at {loc.name}. The Riddler wants you to go there.",
                nextLocation = loc.name
            };
            p.accepted.AddRange(loc.aliases);
            p.docs.Add(img);
            p.data["location"] = loc.id;
            p.data["lat"] = lat.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture);
            p.data["lon"] = lon.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture);
            p.data["taken"] = day.ToString("yyyy:MM:dd HH:mm:ss");
            return p;
        }

        // ------------------------------------------------------------------ R02 Caesar
        public static PuzzleInstance R02(int seed)
        {
            var r = Rng(seed, 2);
            string word = r.Pick(Words);
            int shift = 1 + r.Next(25); if (shift == 13) shift = 7;
            var r1 = PuzzleSetLookup(seed, 1);
            string plain = $"DETECTIVE. THE PRESIDENT WAS NOT MY FIRST QUESTION. HE WAS MY FIRST ANSWER. THE KEY WORD IS {word}. KEEP IT. YOU WILL NEED IT AT THE END.";
            string cipher = Caesar(plain, shift);
            var p = new PuzzleInstance
            {
                riddle = "\"Rome's greatest general wrote to his men in letters that had stepped aside. Step them back, and I will speak.\"",
                briefing = $"An envelope was taped under the counter at {r1}. Inside: a typed letter of nonsense words. Julius Caesar protected his military messages by shifting every letter a fixed number of places along the alphabet.",
                question = "Decrypt the letter. What is the KEY WORD?",
                toolHint = "Cipher Lab > Caesar. Slide the shift from 1 to 25 until the text becomes English.",
                externalHint = "Export to PC and use CyberChef 'ROT13' with a custom amount, or any Caesar brute-forcer.",
                answer = word,
                hints = new[]
                {
                    "Only 25 shifts are possible. Try them all - this is called a brute-force attack.",
                    "The letter opens by addressing you. A 9-letter word starting the message is probably DETECTIVE.",
                    $"The first cipher letter is '{cipher[0]}', which should be 'D'. Count the distance."
                },
                success = $"Shift {shift}. The key word is {word}. He tells you to keep it.",
            };
            p.docs.Add(new EvidenceDoc { name = "letter.txt", kind = DocKind.Text, content = cipher + "\n\n- ?\n" });
            p.data["shift"] = shift.ToString(); p.data["word"] = word;
            return p;
        }

        /// <summary>Cross-puzzle lookups (always regenerated from the same seed, so links stay consistent).</summary>
        static string PuzzleSetLookup(int seed, int index)
        {
            if (index == 1) return KarachiLocations.Get(R01(seed).data["location"]).name;
            return "";
        }

        // ------------------------------------------------------------------ R03 Steganography
        public static PuzzleInstance R03(int seed)
        {
            var r = Rng(seed, 3);
            string word = r.Pick(Words.Where(x => x != R02(seed).data["word"]).ToList());
            int channel = r.Next(3);
            string channelName = new[] { "Red", "Green", "Blue" }[channel];
            int w = 160, h = 112;
            var px = PuzzleFactory.NightPhoto(r, w, h);
            string message = $"R03:{word}#ALI-LOVED-PUZZLES#";
            StegoCodec.Embed(px, channel, message, r);
            var p = new PuzzleInstance
            {
                riddle = "\"Some truths hide in plain sight. Mine hide in the smallest part of every colour - the part your eye was never built to see.\"",
                briefing = "A second photograph arrived by courier, printed and also on a USB stick. The PNG on the stick looks identical to the print - but it is a few bytes 'heavier' than it should be. Steganography hides data inside ordinary media, often in the least significant bit (LSB) of each pixel's colour.",
                question = "Extract the hidden message. What word follows \"R03:\"?",
                toolHint = "Stego Lab: choose a colour channel and bit plane 0 (the LSB). Only one channel holds readable text.",
                externalHint = "Export to PC and open the PNG in StegOnline / zsteg / CyberChef 'Extract LSB' (row order, MSB-first bytes).",
                answer = word,
                hints = new[]
                {
                    "Changing the last bit of a colour value alters it by 1/255 - invisible to the eye, but enough to store one bit.",
                    "Read bit-plane 0 of each channel in turn: Red, Green, Blue. Random noise means the wrong channel.",
                    $"The message is in the {channelName} channel."
                },
                success = $"Hidden in the {channelName} LSBs: R03:{word}. And a second phrase - ALI LOVED PUZZLES. Who is Ali?"
            };
            p.docs.Add(new EvidenceDoc { name = "courier_photo.png", kind = DocKind.Image, width = w, height = h, pixels = px, content = "A printed photograph of the Saddar skyline at night." });
            p.data["channel"] = channel.ToString(); p.data["word"] = word;
            return p;
        }

        // ------------------------------------------------------------------ R04 Network
        public static PuzzleInstance R04(int seed)
        {
            var r = Rng(seed, 4);
            string evilIp = $"203.0.113.{10 + r.Next(240)}";            // RFC 5737 documentation range
            int evilPort = r.Pick(new[] { 4444, 6667, 31337, 8443 + 1, 1337 });
            string victim = $"10.20.{r.Next(1, 9)}.{r.Next(20, 200)}";
            var rows = new List<(TimeSpan t, string line)>();
            string Row(TimeSpan t, string src, string dst, int port, string proto, long outB, long inB, string app) =>
                $"{t:hh\\:mm\\:ss}  {src,-14} {dst,-16} {port,5}  {proto,-4} {outB,12:N0} {inB,12:N0}  {app}";
            void Add(TimeSpan t, string src, string dst, int port, string proto, long o, long i, string app) => rows.Add((t, Row(t, src, dst, port, proto, o, i, app)));
            string Host() => $"10.20.{r.Next(1, 9)}.{r.Next(20, 200)}";
            for (int i = 0; i < 5; i++) Add(new TimeSpan(r.Next(8, 20), r.Next(60), r.Next(60)), Host(), "142.250.181." + r.Next(1, 250), 443, "TCP", r.Next(2000, 90000), r.Next(20000, 900000), "HTTPS");
            for (int i = 0; i < 3; i++) Add(new TimeSpan(r.Next(0, 24), r.Next(60), r.Next(60)), Host(), "8.8.8.8", 53, "UDP", r.Next(60, 90), r.Next(90, 300), "DNS");
            Add(new TimeSpan(r.Next(0, 24), r.Next(60), r.Next(60)), Host(), "162.159.200.1", 123, "UDP", 76, 76, "NTP");
            Add(new TimeSpan(r.Next(9, 17), r.Next(60), r.Next(60)), Host(), "10.20.0.5", 445, "TCP", r.Next(9000, 50000), r.Next(200000, 2000000), "SMB (file server)");
            Add(new TimeSpan(13, r.Next(60), r.Next(60)), Host(), "52.97.146." + r.Next(1, 250), 443, "TCP", 812_330_112, 3_201_455, "HTTPS (scheduled cloud backup)");
            Add(new TimeSpan(r.Next(9, 18), r.Next(60), r.Next(60)), Host(), "104.16.132." + r.Next(1, 250), 80, "TCP", r.Next(400, 900), r.Next(3000, 40000), "HTTP");
            Add(new TimeSpan(r.Next(8, 18), r.Next(60), r.Next(60)), Host(), "10.20.0.12", 993, "TCP", r.Next(3000, 9000), r.Next(20000, 70000), "IMAPS (mail)");
            Add(new TimeSpan(3, r.Next(5, 40), r.Next(60)), victim, evilIp, evilPort, "TCP", 48_000_000 + r.Next(9_000_000), 18_000 + r.Next(9_000), "unknown");
            rows.Sort((a, b) => a.t.CompareTo(b.t));
            var sb = new StringBuilder();
            sb.AppendLine("# Firewall flow export - Governor House annex - night of the assassination");
            sb.AppendLine("# TIME      SOURCE         DESTINATION       PORT  PROTO    BYTES_OUT     BYTES_IN  APPLICATION");
            foreach (var row in rows) sb.AppendLine(row.line);
            var p = new PuzzleInstance
            {
                riddle = "\"Every whisper leaves the building through a door. Most doors are expected. Find the one that was opened in the dark.\"",
                briefing = "Hours before the shot, someone inside the Governor House annex sent a large amount of data out of the building - probably the President's schedule. The firewall logged every connection (a 'flow'): who talked to whom, on which port, and how many bytes went each way.",
                question = "What is the destination IP address of the exfiltration connection?",
                toolHint = "Read the flow table in the evidence viewer. Compare ports, direction of data and time of day.",
                externalHint = "Export to PC as CSV and sort it in a spreadsheet, or load it into any log viewer.",
                answer = evilIp,
                hints = new[]
                {
                    "Ports 53 (DNS), 80/443 (web), 123 (time), 445 (file sharing) and 993 (mail) are normal for an office.",
                    "Exfiltration means BYTES_OUT is much larger than BYTES_IN. One large upload is a scheduled backup - check its port and time.",
                    $"Look at what happened around 03:00, on port {evilPort}."
                },
                success = $"{victim} pushed {48}+ MB to {evilIp}:{evilPort} at 3 a.m. That server belongs to the Riddler."
            };
            p.docs.Add(new EvidenceDoc { name = "annex_flows.csv", kind = DocKind.Table, content = sb.ToString() });
            p.data["ip"] = evilIp; p.data["port"] = evilPort.ToString();
            return p;
        }

        // ------------------------------------------------------------------ R05 Static malware analysis
        public static PuzzleInstance R05(int seed)
        {
            var r = Rng(seed, 5);
            string word = r.Pick(Words).ToLowerInvariant();
            string host = $"{word}-relay.example.net";
            string url = $"https://{host}/drop";
            string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
            string decoy = "C:\\Users\\Public\\Documents";
            string code =
$@"# svc_update.py  -  recovered from the annex workstation (DEFANGED SAMPLE - static analysis only)
import os, base64, zipfile, time

_CFG = [
    '{B64(ua)}',
    '{B64(decoy)}',
    '{B64(url)}',
]

def _d(i):
    return base64.b64decode(_CFG[i]).decode()

def collect():
    # walks the target folder and zips every document it can find
    out = zipfile.ZipFile('upd.tmp', 'w')
    for root, _, files in os.walk(_d(1)):
        for f in files:
            if f.endswith(('.docx', '.pdf', '.xlsx')):
                out.write(os.path.join(root, f))
    out.close()

def beacon():
    # NOTE: network code removed by the forensics lab; the destination is still in _CFG
    target = _d(2)
    headers = {{'User-Agent': _d(0)}}
    return target, headers

if __name__ == '__main__':
    time.sleep({60 * (5 + r.Next(20))})   # wait before acting, to dodge sandboxes
    collect()
    beacon()
";
            var p = new PuzzleInstance
            {
                riddle = "\"My servant speaks in a language of sixty-four letters. Read its orders without letting it run.\"",
                briefing = "The annex workstation was running a script disguised as a Windows update. Static analysis means reading malicious code without executing it. Malware often hides its configuration - like where it sends stolen files - behind simple encodings such as Base64.",
                question = "Which host name does the implant send stolen documents to?",
                toolHint = "Decoder > Base64. Decode each _CFG string, then follow which index beacon() uses.",
                externalHint = "Export to PC and paste the strings into CyberChef 'From Base64'. Never run the script.",
                answer = host,
                hints = new[]
                {
                    "Base64 strings use A-Z, a-z, 0-9, + and /, and often end with '='.",
                    "beacon() calls _d(2): the third string in _CFG (Python lists start at 0).",
                    "The decoded value is a URL. The host name is the part between https:// and the next '/'."
                },
                success = $"The implant uploads to {host}. One of the Riddler's relays. He is careful, but he is not invisible."
            };
            p.accepted.Add(url);
            p.docs.Add(new EvidenceDoc { name = "svc_update.py", kind = DocKind.Code, content = code });
            p.data["host"] = host;
            return p;
        }
    }

    /// <summary>LSB steganography over one colour channel, MSB-first bytes, top-left row-major order.</summary>
    public static class StegoCodec
    {
        public static void Embed(Color32[] px, int channel, string message, Random noise)
        {
            var bytes = Encoding.ASCII.GetBytes(message);
            int bit = 0, total = bytes.Length * 8;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                for (int ch = 0; ch < 3; ch++)
                {
                    byte v = ch == 0 ? c.r : ch == 1 ? c.g : c.b;
                    int b;
                    if (ch == channel) b = bit < total ? (bytes[bit / 8] >> (7 - bit % 8)) & 1 : noise.Next(2);
                    else b = noise.Next(2);
                    v = (byte)((v & 0xFE) | b);
                    if (ch == 0) c.r = v; else if (ch == 1) c.g = v; else c.b = v;
                }
                if (channel >= 0) bit++;
                px[i] = c;
            }
        }

        /// <summary>Reads bit plane 'plane' of a channel as ASCII. Non-printables become '.'.</summary>
        public static string Extract(Color32[] px, int channel, int plane, int maxChars = 96)
        {
            var sb = new StringBuilder();
            int acc = 0, n = 0;
            for (int i = 0; i < px.Length && sb.Length < maxChars; i++)
            {
                var c = px[i];
                byte v = channel == 0 ? c.r : channel == 1 ? c.g : c.b;
                acc = (acc << 1) | ((v >> plane) & 1); n++;
                if (n == 8)
                {
                    sb.Append(acc >= 32 && acc < 127 ? (char)acc : '.');
                    acc = 0; n = 0;
                }
            }
            return sb.ToString();
        }
    }
}
