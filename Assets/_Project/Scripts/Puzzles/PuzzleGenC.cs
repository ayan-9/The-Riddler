using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static Riddler.Puzzles.PuzzleUtil;

namespace Riddler.Puzzles
{
    /// <summary>Riddles 11-15 (Chapter 3 - The Network).</summary>
    public static class PuzzleGenC
    {
        public static readonly string[] TrustedRoots = { "PakTrust Root CA G2", "Indus Global Root R1", "Clifton Secure Root 2020" };
        public static readonly DateTime InvestigationDate = new DateTime(2026, 11, 20);

        // ------------------------------------------------------------------ R11 Certificates
        public static PuzzleInstance R11(int seed)
        {
            var r = Rng(seed, 11);
            string[] sites = { "portal.kpt-ops.example", "mail.sindh-police.example", "pay.karachi-utility.example", "vpn.governor-house.example" };
            int bad = r.Next(sites.Length);
            int fault = r.Next(4); // 0 self-signed, 1 expired, 2 name mismatch, 3 lookalike issuer
            var sb = new StringBuilder();
            sb.AppendLine("TRUSTED ROOT STORE (investigation laptop):");
            foreach (var t in TrustedRoots) sb.AppendLine("  - " + t);
            sb.AppendLine($"Investigation date: {InvestigationDate:yyyy-MM-dd}");
            sb.AppendLine();
            string badSerial = null;
            for (int i = 0; i < sites.Length; i++)
            {
                string cn = sites[i], san = sites[i], issuer = r.Pick(TrustedRoots);
                var from = InvestigationDate.AddDays(-r.Next(60, 300));
                var to = from.AddDays(365 + r.Next(0, 30));
                string serial = RandHex(r, 8, ":");
                if (i == bad)
                {
                    badSerial = serial;
                    switch (fault)
                    {
                        case 0: issuer = cn; break;
                        case 1: from = InvestigationDate.AddDays(-420); to = InvestigationDate.AddDays(-r.Next(5, 40)); break;
                        case 2: san = cn.Replace(cn.Split('.')[0], cn.Split('.')[0] + "-secure").Replace(".example", "-login.example"); cn = san; break;
                        case 3: issuer = issuer.Replace("Root", "Rooot"); break;
                    }
                }
                sb.AppendLine($"=== Certificate presented by https://{sites[i]} ===");
                sb.AppendLine($"Subject:        CN={cn}");
                sb.AppendLine($"SubjectAltName: DNS:{san}");
                sb.AppendLine($"Issuer:         CN={issuer}");
                sb.AppendLine($"Serial:         {serial}");
                sb.AppendLine($"Valid from:     {from:yyyy-MM-dd}");
                sb.AppendLine($"Valid to:       {to:yyyy-MM-dd}");
                sb.AppendLine($"Signature:      sha256WithRSAEncryption, RSA 2048");
                sb.AppendLine($"SHA-256 FP:     {RandHex(r, 16, ":")}...");
                sb.AppendLine();
            }
            string[] faultNames = { "self-signed (issuer = subject, not in the trust store)", "expired before the investigation date", "issued for a different host name than the site", "issued by a look-alike CA not in the trust store" };
            var p = new PuzzleInstance
            {
                riddle = "\"Every lock shows you a key it claims was cut by a locksmith you trust. One of them is lying about its locksmith.\"",
                briefing = "Officers logging into four government portals were silently redirected through a Riddler machine. HTTPS certificates prove a site's identity: they must be issued by a trusted Certificate Authority, be within their validity dates, and name the exact host being visited.",
                question = "Give the serial number of the certificate your browser must NOT trust.",
                toolHint = "Read each certificate: issuer in the trust store? dates valid on the investigation date? name equals the site?",
                externalHint = "Real-world: openssl x509 -in cert.pem -noout -text  shows the same fields.",
                answer = badSerial,
                hints = new[]
                {
                    "Check three things for each certificate: who issued it, when it is valid, and which name it covers.",
                    "Compare issuer names letter by letter with the trust store.",
                    $"The bad certificate is {faultNames[fault]}."
                },
                success = $"The certificate for {sites[bad]} is forged ({faultNames[fault]}). The Riddler was reading police logins in transit."
            };
            p.docs.Add(new EvidenceDoc { name = "intercepted_certs.txt", kind = DocKind.Text, content = sb.ToString() });
            p.data["site"] = sites[bad]; p.data["fault"] = fault.ToString();
            return p;
        }

        // ------------------------------------------------------------------ R12 DNS
        public static PuzzleInstance R12(int seed)
        {
            var r = Rng(seed, 12);
            string ip = PuzzleGenA.R04(seed).data["ip"];
            string word = r.Pick(Words).ToLowerInvariant();
            string evil = $"{word}-cdn.example.org";
            var rows = new List<(TimeSpan t, string line)>();
            string Client() => $"10.20.{r.Next(1, 9)}.{r.Next(20, 200)}";
            void Q(TimeSpan t, string client, string name, string type, string ans) => rows.Add((t, $"{t:hh\\:mm\\:ss}  {client,-14} {type,-5} {name,-52} -> {ans}"));
            var normal = new (string n, string a)[]
            {
                ("www.google.com", "142.250.181.4"), ("web.whatsapp.com", "157.240.227.60"), ("login.microsoftonline.com", "20.190.159.2"),
                ("www.dawn.com", "104.18.12.99"), ("update.windows.com", "13.107.4.50"), ("cdn.jsdelivr.net", "151.101.1.229"),
                ("mail.sindh-police.example", "10.20.0.12"), ("time.windows.com", "162.159.200.1")
            };
            foreach (var n in normal) Q(new TimeSpan(r.Next(8, 23), r.Next(60), r.Next(60)), Client(), n.n, "A", n.a);
            // decoy: an odd-looking but benign CDN name resolving elsewhere
            Q(new TimeSpan(r.Next(8, 20), r.Next(60), r.Next(60)), Client(), $"{r.Pick(Words).ToLowerInvariant()}-cdn.example.com", "A", "93.184.216.34");
            // tunnelling: long encoded labels, TXT queries, same infected host, same minute window at night
            string host = Client();
            var t0 = new TimeSpan(2, r.Next(10, 50), 0);
            Q(t0, host, evil, "A", ip);
            for (int i = 0; i < 6; i++)
            {
                string chunk = RandHex(r, 14).ToLowerInvariant();
                Q(t0.Add(TimeSpan.FromSeconds(4 + i * 3)), host, $"{chunk}.{i:00}.{evil}", "TXT", "\"ack\"");
            }
            rows.Sort((a, b) => a.t.CompareTo(b.t));
            var sb = new StringBuilder("# DNS resolver log - Governor House annex\n# TIME      CLIENT         TYPE  QUERY NAME                                           ANSWER\n");
            foreach (var row in rows) sb.AppendLine(row.line);
            var p = new PuzzleInstance
            {
                riddle = "\"Before every letter is sent, the postman must ask for an address. Ask the postman who he has been visiting at night.\"",
                briefing = $"Every connection starts with a DNS lookup that turns a name into an IP. The exfiltration server you found ({ip}) must have been looked up by name. Malware can also smuggle data out inside DNS queries themselves - 'DNS tunnelling' - using long random-looking sub-domains.",
                question = "Which domain is the Riddler using for DNS tunnelling? (the base domain, e.g. name.example.org)",
                toolHint = "Search the resolver log for the IP from Riddle 04, and for repeated TXT queries with random labels.",
                externalHint = "Export to PC; real analysts use Wireshark's DNS filter (dns.qry.type == 16) or Zeek dns.log.",
                answer = evil,
                hints = new[]
                {
                    $"Find which name resolved to {ip}.",
                    "Normal browsing uses short, readable names. Hex-looking labels and TXT records at 2 a.m. are a red flag.",
                    "Strip the random chunks from the front: the base domain is what's left at the end."
                },
                success = $"{evil}. Every TXT query carried a stolen chunk out of the building."
            };
            p.docs.Add(new EvidenceDoc { name = "dns_resolver.log", kind = DocKind.Log, content = sb.ToString() });
            p.data["domain"] = evil;
            return p;
        }

        // ------------------------------------------------------------------ R13 Public-key signatures
        public static PuzzleInstance R13(int seed)
        {
            var r = Rng(seed, 13);
            string[] names = { "Tariq Lodhi", "Rubina Ghani", "Asif Kazmi" };
            int signer = r.Next(3);
            long h = 10000 + r.Next(80000);
            int e = 17;
            var keys = new List<(long n, long d)>();
            for (int i = 0; i < 3; i++)
            {
                while (true)
                {
                    int p1 = NextPrime(r, 1100, 3000), p2 = NextPrime(r, 1100, 3000);
                    if (p1 == p2) continue;
                    long n = (long)p1 * p2, phi = (long)(p1 - 1) * (p2 - 1);
                    if (Gcd(e, phi) != 1 || n <= h) continue;
                    keys.Add((n, ModInverse(e, phi)));
                    break;
                }
            }
            long sig = (long)ModPow(h, keys[signer].d, keys[signer].n);
            // make sure the signature does NOT verify under the other keys
            for (int i = 0; i < 3; i++)
                if (i != signer && (long)ModPow(sig % keys[i].n, e, keys[i].n) == h)
                    return R13(seed + 7919);   // astronomically unlikely; regenerate deterministically
            var sb = new StringBuilder();
            sb.AppendLine("SIGNED ORDER recovered from the courier's phone");
            sb.AppendLine("Message: \"Phase two approved. Move the packages on the 21st.\"");
            sb.AppendLine($"Message digest h (toy hash, mod 100000): {h}");
            sb.AppendLine($"Signature s: {sig}");
            sb.AppendLine();
            sb.AppendLine("PUBLIC KEYS of the three lieutenants (from their seized laptops):");
            for (int i = 0; i < 3; i++) sb.AppendLine($"  {names[i],-14}  n = {keys[i].n,-10}  e = {e}");
            sb.AppendLine();
            sb.AppendLine("RSA verification: compute s^e mod n. If the result equals h, the owner of that key signed the message.");
            var p = new PuzzleInstance
            {
                riddle = "\"Three men hold three locks. Only one of them could have turned my key. Ask each lock if it recognises the signature.\"",
                briefing = "The order to move 'packages' was digitally signed. In public-key cryptography a message is signed with a private key; anyone can verify it with the matching public key (n, e). Only the true signer's public key turns the signature back into the message digest.",
                question = "Who signed the order? (full name)",
                toolHint = "RSA Calculator: enter base = s, exponent = e, modulus = n for each lieutenant.",
                externalHint = "Python: pow(s, e, n) - or CyberChef has no RSA modpow; any calculator with modular exponentiation works.",
                answer = names[signer],
                hints = new[]
                {
                    "Verification uses the PUBLIC key: result = s^e mod n.",
                    "Only one of the three results will equal the digest h.",
                    $"Try {names[signer].Split(' ')[0]}'s key."
                },
                success = $"{names[signer]} signed the order. A lieutenant, not the Riddler - he never signs anything himself."
            };
            p.accepted.Add(names[signer].Split(' ')[1]);
            p.docs.Add(new EvidenceDoc { name = "signed_order.txt", kind = DocKind.Text, content = sb.ToString() });
            p.data["h"] = h.ToString(); p.data["s"] = sig.ToString();
            return p;
        }

        static int NextPrime(Random r, int lo, int hi)
        {
            int x = lo + r.Next(hi - lo);
            while (!IsPrime(x)) x++;
            return x;
        }

        // ------------------------------------------------------------------ R14 Timeline
        public static PuzzleInstance R14(int seed)
        {
            var r = Rng(seed, 14);
            var baseUtc = new DateTime(2026, 11, 14, 16, 30, 0, DateTimeKind.Utc).AddMinutes(r.Next(0, 20));
            // four events at distinct times, >= 40 s apart
            var offsets = new List<int>();
            while (offsets.Count < 4) { int o = r.Next(0, 600); if (offsets.All(x => Math.Abs(x - o) >= 40)) offsets.Add(o); }
            string[] what = { "CCTV: grey kameez man enters annex stairwell", "Badge reader: roof door opened with card #4471", "Phone: SMS 'now' received by burner 0333-xxx-1290", "Car tracker: white Corolla engine started at east gate" };
            string[] formats = { "PKT", "UTC", "EPOCH", "GST" };   // GST = Gulf Standard Time, UTC+4 (tracker server in Dubai)
            var fmtOrder = r.Shuffled(formats);
            var labels = new[] { 'A', 'B', 'C', 'D' };
            var events = new List<(char label, DateTime utc, string text)>();
            for (int i = 0; i < 4; i++)
            {
                var utc = baseUtc.AddSeconds(offsets[i]);
                string stamp;
                switch (fmtOrder[i])
                {
                    case "PKT": stamp = $"{utc + PKT:yyyy-MM-dd HH:mm:ss} PKT"; break;
                    case "UTC": stamp = $"{utc:yyyy-MM-ddTHH:mm:ssZ}"; break;
                    case "EPOCH": stamp = $"unix {ToEpoch(utc)}"; break;
                    default: stamp = $"{utc.AddHours(4):yyyy-MM-dd HH:mm:ss} GST(UTC+4)"; break;
                }
                events.Add((labels[i], utc, $"[{labels[i]}] {stamp,-32}  {what[i]}"));
            }
            string answer = new string(events.OrderBy(x => x.utc).Select(x => x.label).ToArray());
            var sb = new StringBuilder("Four systems, four clocks. Reconstruct the true order.\n\n");
            foreach (var ev in r.Shuffled(events)) sb.AppendLine(ev.text);
            sb.AppendLine("\nPKT = UTC+5   GST = UTC+4   unix = seconds since 1970-01-01 00:00:00 UTC");
            var p = new PuzzleInstance
            {
                riddle = "\"Four clocks swear they saw the truth. Each one speaks a different language. Translate them, and they will finally agree.\"",
                briefing = "The prosecution's timeline of the assassination is wrong because each system logged time differently: local Pakistan time, UTC, a Dubai-hosted tracker and a raw Unix timestamp. Event correlation means converting every record to one time zone before ordering them.",
                question = "List the four event letters in the order they really happened (e.g. CADB).",
                toolHint = "Time Converter: turn every stamp into UTC, then sort.",
                externalHint = "Export to PC; CyberChef 'From UNIX Timestamp' and 'Translate DateTime Format' handle all four formats.",
                answer = answer,
                hints = new[]
                {
                    "Convert everything to UTC first: PKT minus 5 h, GST minus 4 h, unix via the converter.",
                    "All four events happen within ten minutes - only minutes and seconds really matter after conversion.",
                    $"The first event is {answer[0]}."
                },
                success = $"True order: {string.Join(" -> ", answer.ToCharArray())}. The shooter was given the signal before the roof door opened - someone inside unlocked it."
            };
            p.docs.Add(new EvidenceDoc { name = "four_clocks.txt", kind = DocKind.Text, content = sb.ToString() });
            return p;
        }

        // ------------------------------------------------------------------ R15 Phishing
        public static PuzzleInstance R15(int seed)
        {
            var r = Rng(seed, 15);
            var mails = new List<(bool phish, string text)>();
            string Legit(string fromName, string addr, string subject, string link, string body) =>
$@"From: {fromName} <{addr}>
Reply-To: {addr}
Return-Path: <{addr}>
Authentication-Results: spf=pass; dkim=pass; dmarc=pass
Subject: {subject}
Link: [{link}] -> {link}

{body}";
            mails.Add((false, Legit("Sindh Police HR", "hr@sindh-police.example", "Revised duty roster - December", "https://portal.sindh-police.example/roster", "Please review the revised duty roster before Friday.")));
            mails.Add((false, Legit("IG Office", "ig.office@sindh-police.example", "Briefing moved to 10:00", "https://portal.sindh-police.example/calendar", "Tomorrow's briefing has moved to 10:00 in Conference Room 2.")));
            mails.Add((false, Legit("Karachi Utility", "billing@karachi-utility.example", "Your November bill", "https://pay.karachi-utility.example/bill", "Your bill for November is ready.")));
            int kind1 = r.Next(2);
            mails.Add((true,
$@"From: Sindh Police IT Helpdesk <helpdesk@sindh-po1ice.example>
Reply-To: {(kind1 == 0 ? "support.desk.pk@freemail.example" : "helpdesk@sindh-po1ice.example")}
Return-Path: <bounce@mailer-{r.Next(100, 999)}.example>
Authentication-Results: spf=fail; dkim=none; dmarc=fail
Subject: URGENT: your account will be suspended in 2 hours
Link: [https://portal.sindh-police.example/verify] -> http://203.0.113.{r.Next(2, 250)}/sp/verify.php

Dear officer, unusual activity was detected. Verify your password immediately or lose access."));
            mails.Add((true,
$@"From: IG Office <ig.office@sindh-police.example>
Reply-To: ig.office.private@freemail.example
Return-Path: <ig@sindh-police.example.secure-mail.example>
Authentication-Results: spf=softfail; dkim=fail; dmarc=fail
Subject: Confidential - motorcade plan for your eyes only
Link: [motorcade_plan.pdf] -> https://drive-share.example/dl?f=motorcade_plan.pdf.exe

Open the attached plan tonight. Do not discuss it with anyone."));
            var shuffled = r.Shuffled(mails);
            var sb = new StringBuilder();
            var ids = new List<int>();
            for (int i = 0; i < shuffled.Count; i++)
            {
                sb.AppendLine($"################ EMAIL {i + 1} ################");
                sb.AppendLine(shuffled[i].text);
                sb.AppendLine();
                if (shuffled[i].phish) ids.Add(i + 1);
            }
            string answer = string.Join(",", ids);
            var p = new PuzzleInstance
            {
                riddle = "\"A wolf can wear the shepherd's name, but never the shepherd's shoes. Look at their feet.\"",
                briefing = "Two officers on the motorcade detail clicked links in emails the day before the assassination. Phishing emails imitate trusted senders. The display name is easy to fake; the real tells are in the headers (sender domain, Reply-To, SPF/DKIM/DMARC results) and in where links actually point.",
                question = "Which emails are phishing? Give their numbers in ascending order (e.g. 2,5).",
                toolHint = "For each email compare: the sender's real domain, Reply-To, authentication results, and the link's true destination.",
                externalHint = "Real mail clients: 'Show original' / 'View message source' reveals the same headers.",
                answer = answer,
                hints = new[]
                {
                    "spf=fail or dkim=fail means the sending server was not authorised for that domain.",
                    "Read domains slowly: 'po1ice' uses the digit 1. A Reply-To on a free-mail service is suspicious.",
                    "A link whose visible text differs from its real destination (or ends in .exe) is a trap."
                },
                success = $"Emails {answer} are phishing. One harvested a password; the other planted the implant you found in Riddle 05."
            };
            p.accepted.Add(string.Join("", ids));
            p.accepted.Add(string.Join("", ids.AsEnumerable().Reverse()));
            p.docs.Add(new EvidenceDoc { name = "inbox_export.eml.txt", kind = DocKind.Email, content = sb.ToString() });
            return p;
        }
    }
}
