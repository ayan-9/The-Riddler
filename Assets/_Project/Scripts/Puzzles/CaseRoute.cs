using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Riddler.Puzzles
{
    /// <summary>A place in Saddar the detective can ride to: a shop with a worker, or a real landmark.</summary>
    public class Venue
    {
        public string id, name, kind, verse, workerName, workerRole;
        public string district = "saddar";
        public bool female, landmark;
        public string[] aliases;
        public Venue(string id, string name, string kind, string worker, string role, bool female, string verse, params string[] aliases)
        { this.id = id; this.name = name; this.kind = kind; workerName = worker; workerRole = role; this.female = female; this.verse = verse; this.aliases = aliases; }
    }

    /// <summary>Someone the trail points at. They are found working at a venue, and they know the next step.</summary>
    public class Person
    {
        public string name, job, verse; public bool female; public string[] aliases;
        public Person(string name, string job, bool female, string verse, params string[] aliases)
        { this.name = name; this.job = job; this.female = female; this.verse = verse; this.aliases = aliases; }
    }

    public enum LeadKind { Place, Person }

    /// <summary>
    /// How the next riddle is waiting at a lead: an envelope handed over (the riddle written on it), painted on a
    /// wall, in a letter on a dead man in the lane behind the place, or left inside the building upstairs.
    /// </summary>
    public enum Delivery { Envelope, Wall, Body, Building }

    /// <summary>A part of Karachi with its own street block. Saddar has the detective's flat and four landmarks.</summary>
    public class District
    {
        public string id, name, road, landmark;
        public int index;   // block position in the scene (0 = Saddar)
        public District(int index, string id, string name, string road, string landmark)
        { this.index = index; this.id = id; this.name = name; this.road = road; this.landmark = landmark; }
    }

    /// <summary>Where the answer to riddle n sends the detective, and who hands over riddle n + 1 there.</summary>
    public class Lead
    {
        public int riddle;            // the riddle whose answer this is
        public LeadKind kind;
        public Venue venue;           // where to go (a person is found at their workplace)
        public Person person;         // set for Person leads
        public Delivery delivery;     // how the next riddle is found there
        public string Name => kind == LeadKind.Person ? person.name : venue.name;
        public string Verse => kind == LeadKind.Person ? person.verse : venue.verse;
        public IEnumerable<string> Aliases => kind == LeadKind.Person ? person.aliases : venue.aliases;
        public string Describe => kind == LeadKind.Person ? $"{person.name}, {person.job} at {venue.name}" : venue.name;
    }

    /// <summary>
    /// The seeded trail through the city. Riddle 1 points at a real landmark (EXIF GPS), riddle 20 at the
    /// place the Riddler waits. Riddles 2-19 each end in a place or a person: the cyber work produces a
    /// value (an IP, a hash, a codeword...), and a register in the evidence says which place or person that
    /// value belongs to. At the place, a worker hands over the envelope with the next riddle; a person
    /// hands it over too, and what they tell the detective is the register the next riddle needs.
    /// </summary>
    public static class CaseRoute
    {
        public const int FirstLead = 2, LastLead = 19;

        public static readonly District[] Districts =
        {
            new District(0, "saddar", "Saddar", "the main road", "Empress Market"),
            new District(1, "johar", "Gulistan-e-Johar", "University Road", "Johar Chowrangi"),
            new District(2, "gulshan", "Gulshan-e-Iqbal", "Rashid Minhas Road", "Maskan Chowrangi"),
            new District(3, "nazimabad", "Nazimabad", "Nazimabad Road No. 2", "Nazimabad Chowrangi"),
            new District(4, "defence", "Defence", "Khayaban-e-Ittehad", "the seafront"),
        };

        public static District DistrictById(string id) => Districts.First(d => d.id == id);

        public static readonly Venue[] Venues =
        {
            new Venue("kabab", "Kabab Junction", "barbecue restaurant", "Shafiq", "the grill master", false,
                "Where skewers sleep on glowing coal and smoke writes poems in the air.", "Kabab Junction Restaurant"),
            new Venue("chai", "Chai Wala Corner", "tea stall", "Rafiq", "the tea maker", false,
                "Where the kettle never sleeps and the city pours its gossip into small glass cups.", "Chaiwala Corner", "Chai Wala"),
            new Venue("nihari", "Nalli Nihari House", "nihari restaurant", "Ustad Jamil", "the cook", false,
                "Where breakfast simmers all night and the marrow tells the time.", "Nihari House", "Nalli Nihari"),
            new Venue("cyber", "Byte Point Cyber Cafe", "internet cafe", "Faizan", "the night attendant", false,
                "Where strangers rent a screen by the hour and leave their secrets in the cache.", "Byte Point", "Byte Point Cafe") { district = "gulshan" },
            new Venue("tailor", "Stitch Master Tailors", "tailor shop", "Master Ghafoor", "the head tailor", false,
                "Where every man is measured and every thread keeps a record.", "Stitch Master"),
            new Venue("pharmacy", "Shifa Medical Store", "pharmacy", "Mrs. Rehana", "the pharmacist", true,
                "Where every pain has a shelf and every shelf has a name.", "Shifa Medical", "Shifa Medicos"),
            new Venue("sweets", "Mithai Mahal Sweets", "sweet shop", "Babar", "the counter boy", false,
                "Where silver leaf hides the sugar and every celebration begins.", "Mithai Mahal"),
            new Venue("photostat", "Copy Kingdom Photostat", "photocopy shop", "Naveed", "the machine operator", false,
                "Where every page is born twice and the machine remembers the last one.", "Copy Kingdom"),
            new Venue("mobile", "Signal Plus Mobiles", "mobile repair shop", "Adeel", "the repair technician", false,
                "Where broken phones confess everything to a man with a tiny screwdriver.", "Signal Plus") { district = "gulshan" },
            new Venue("juice", "Fresh Squeeze Juice Centre", "juice shop", "Saleem", "the juice maker", false,
                "Where mangoes surrender and sugarcane screams through steel.", "Fresh Squeeze", "Fresh Squeeze Juice") { district = "johar" },
            new Venue("books", "Old Pages Book Stall", "second-hand bookshop", "Mr. Siddiqui", "the old bookseller", false,
                "Where poets and spy novels share one shelf and one layer of dust.", "Old Pages") { district = "nazimabad" },
            new Venue("paan", "Banarsi Paan Shop", "paan shop", "Chacha Anwar", "the paan maker", false,
                "Where red stains are a signature and leaves are folded like secrets.", "Banarsi Paan"),
            new Venue("biryani", "Degh Biryani Point", "biryani shop", "Waqas", "the server", false,
                "Where rice is cooked in brass pots and the smell leads the hungry home.", "Degh Biryani"),
            new Venue("press", "Lucky Star Printing Press", "printing press", "Mrs. Shabnam", "the press manager", true,
                "Where posters, wedding cards and ransom notes are all just ink.", "Lucky Star Printing", "Lucky Star Press") { district = "nazimabad" },
            // the other districts
            new Venue("broast", "Johar Broast Point", "fried chicken shop", "Kashif", "the fry cook", false,
                "Where chicken wears a golden coat and the oil sings all night.", "Johar Broast") { district = "johar" },
            new Venue("snooker", "Rafi Snooker Club", "snooker club", "Rafi", "the club owner", false,
                "Where green tables hold quiet wars and every ball knows its pocket.", "Rafi Snooker") { district = "johar" },
            new Venue("bakery", "Maskan Bakers", "bakery", "Mrs. Nasreen", "the baker", true,
                "Where the ovens wake before the azaan and the city queues for warm bread.", "Maskan Bakery") { district = "gulshan" },
            new Venue("paya", "Nazimabad Paya House", "paya restaurant", "Ustad Rasheed", "the cook", false,
                "Where trotters stew until midnight and the bowls are wiped with naan.", "Paya House") { district = "nazimabad" },
            new Venue("coffee", "Seaside Coffee House", "coffee shop", "Hira", "the barista", true,
                "Where the sea wind meets the espresso machine and nobody pays in cash.", "Seaside Coffee") { district = "defence" },
            new Venue("fish", "Sea Breeze Fish Point", "seafood grill", "Jumma", "the fish grill man", false,
                "Where the day's catch turns on the coals within sight of the waves.", "Sea Breeze", "Sea Breeze Fish") { district = "defence" },
            new Venue("florist", "Khayaban Florist", "flower shop", "Maria", "the florist", true,
                "Where roses are sold by the dozen and every bouquet carries a message.", "Khayaban Flowers") { district = "defence" },
            // the real landmarks built in the street
            new Venue("empress", "Empress Market", "market", "Karim", "the fruit seller", false,
                "Where a Victorian clock watches the fruit and the fish argue below it.", "Empress") { landmark = true },
            new Venue("bolton", "Bolton Market", "market", "Gul Khan", "the porter", false,
                "Where the old traders' arcade still shades the crates of the old city.", "Bolton") { landmark = true },
            new Venue("frere", "Frere Hall", "hall and garden", "Baba Noor", "the gardener", false,
                "Where gothic windows look over a lawn and painted ceilings keep quiet.", "Frere") { landmark = true },
            new Venue("burns", "Burns Road Food Street", "food street", "Waheed", "the kabab stall owner", false,
                "Where a whole street eats after midnight and the stalls never close.", "Burns Road", "Burns Road Food St") { landmark = true },
        };

        public static readonly Person[] People =
        {
            new Person("Imran Qureshi", "a rickshaw driver who waits outside", false, "A man whose three wheels know every lane in Saddar.", "Imran"),
            new Person("Nadia Hussain", "a night-shift cashier", true, "A woman who counts other people's money until dawn.", "Nadia"),
            new Person("Bilawal Soomro", "a delivery rider", false, "A man who carries other people's dinners and never asks what is inside.", "Bilawal"),
            new Person("Zubair Memon", "a stall helper", false, "A boy who sweeps the floor and hears every word spoken above it.", "Zubair"),
            new Person("Farah Naqvi", "a part-time accountant", true, "A woman whose ledgers balance, except for one page.", "Farah"),
            new Person("Owais Chandio", "a night watchman", false, "A man paid to stay awake while the street sleeps.", "Owais"),
            new Person("Saima Rizvi", "a schoolteacher who tutors there in the evenings", true, "A teacher who marks every mistake in red.", "Saima"),
            new Person("Danish Abbasi", "a university student who works the evening shift", false, "A student who studies code by day and sells chai by night.", "Danish"),
            new Person("Rukhsana Baloch", "a cleaner", true, "A woman who empties every bin and reads every crumpled note.", "Rukhsana"),
            new Person("Tariq Jamali", "a sign painter", false, "A man who writes the street's names in letters three feet tall.", "Tariq"),
        };

        public static Venue VenueById(string id) => Venues.First(v => v.id == id);

        /// <summary>The trail for one run: leads[n] for riddles 1..19 (leads[1] is the riddle-1 landmark).</summary>
        public static Lead[] Build(int seed, string r01LandmarkId)
        {
            var rng = new Random(seed * 31 + 0x51DD);
            var leads = new Lead[21];
            leads[1] = new Lead { riddle = 1, kind = LeadKind.Place, venue = VenueById(r01LandmarkId) };

            // 7 of the 18 middle leads are people; never the first one, never two in a row, never riddle 19
            // (riddle 19's answer is always the Riddler's own name)
            var personSlots = new HashSet<int>();
            for (int tries = 0; personSlots.Count < 7; tries++)
            {
                if (tries % 200 == 199) personSlots.Clear();   // painted into a corner: start again
                int s = rng.Next(3, 19);
                if (!personSlots.Contains(s - 1) && !personSlots.Contains(s + 1)) personSlots.Add(s);
            }
            var venues = Venues.Where(v => v.id != r01LandmarkId).OrderBy(_ => rng.Next()).ToList();
            var people = People.OrderBy(_ => rng.Next()).ToList();
            int pi = 0;
            var used = new HashSet<string> { r01LandmarkId };
            for (int n = FirstLead; n <= LastLead; n++)
            {
                var l = new Lead { riddle = n };
                if (n == LastLead)
                {
                    l.kind = LeadKind.Person;
                    l.person = new Person("Rehan Siddiqui", "the man behind the mask, who once rented a room upstairs", false,
                        "A father who forgot nothing.", "Rehan", "Siddiqui");
                }
                else if (personSlots.Contains(n)) { l.kind = LeadKind.Person; l.person = people[pi++ % people.Count]; }
                else l.kind = LeadKind.Place;
                // one riddle per venue: every lead (place or person) is at a venue the trail has not used yet
                Venue v = venues.First(x => !used.Contains(x.id));
                used.Add(v.id);
                l.venue = v;
                leads[n] = l;
            }
            AssignDeliveries(seed, leads);
            return leads;
        }

        /// <summary>
        /// The first envelope (with the voice recorder) and every witness are handed over in person; riddle 19's lead
        /// is the room the Riddler rented upstairs. The other places mix walls, envelopes, the building and (twice
        /// at most, never back to back) a body in the lane. Its own random stream, so the trail itself is unchanged.
        /// </summary>
        static void AssignDeliveries(int seed, Lead[] leads)
        {
            var rng = new Random(seed * 17 + 0xDE1);
            leads[1].delivery = Delivery.Envelope;
            var places = new List<int>();
            for (int n = FirstLead; n <= LastLead; n++)
            {
                if (n == LastLead) leads[n].delivery = Delivery.Building;
                else if (leads[n].kind == LeadKind.Person) leads[n].delivery = Delivery.Envelope;
                else places.Add(n);
            }
            var bag = new List<Delivery> { Delivery.Body, Delivery.Body, Delivery.Wall, Delivery.Wall, Delivery.Wall, Delivery.Building, Delivery.Building };
            while (bag.Count < places.Count) bag.Add(Delivery.Envelope);
            for (int tries = 0; ; tries++)
            {
                var order = bag.OrderBy(_ => rng.Next()).ToList();
                bool adjacentBodies = false;
                for (int i = 1; i < places.Count; i++)
                    if (order[i] == Delivery.Body && order[i - 1] == Delivery.Body && places[i] == places[i - 1] + 1) adjacentBodies = true;
                if (adjacentBodies && tries < 50) continue;
                for (int i = 0; i < places.Count; i++) leads[places[i]].delivery = order[i];
                break;
            }
        }

        // ------------------------------------------------------------------ registers

        /// <summary>How each riddle's cyber value is tied to a place or person: (register name, what a row means).</summary>
        static readonly (string doc, string intro, string place, string person)[] Registers =
        {
            default, default,
            /*2*/  ("courier_codebook.txt", "Seized courier codebook. Each codeword names a pickup point or a contact.", "pickup at", "contact"),
            /*3*/  ("courier_codebook_2.txt", "Second page of the courier codebook. Codeword -> where the courier collects.", "collect at", "contact"),
            /*4*/  ("ptcl_subscriber_register.txt", "PTCL subscriber register: public IP -> who pays for the connection.", "business line of", "home line of"),
            /*5*/  ("whois_registrants.txt", "WHOIS records for domains seen on the annex network: domain -> registrant.", "registered by business", "registered by"),
            /*6*/  ("billboard_contracts.txt", "Billboard agency contracts: the codeword printed in each ad's fine print -> the client.", "client", "client"),
            /*7*/  ("print_shop_job_log.txt", "Print job log recovered with the file: file name -> who printed it, and where.", "printed at", "printed by"),
            /*8*/  ("staff_directory.txt", "Archive staff directory: login -> where the account holder can be found.", "posted at", "staff member"),
            /*9*/  ("courier_receipts.txt", "Courier receipts: file sent -> who signed for it.", "delivered to", "signed for by"),
            /*10*/ ("saved_wifi_networks.txt", "Saved Wi-Fi networks on the courier's phone: password -> whose network it is.", "network of", "network of"),
            /*11*/ ("certificate_requests.txt", "Certificate signing requests: fingerprint -> who requested it.", "requested from", "requested by"),
            /*12*/ ("cdn_billing.txt", "CDN billing accounts: domain -> who pays the bill.", "billed to business", "billed to"),
            /*13*/ ("lieutenant_meeting_points.txt", "Lieutenants' meeting points: signer -> where they meet, or who they meet.", "meets at", "meets"),
            /*14*/ ("clock_owners.txt", "Each clock in the evidence belongs to someone: the true event order -> its owner.", "clocks of", "clocks of"),
            /*15*/ ("mail_relay_owners.txt", "Mail relay ownership: the phishing email numbers -> whose relay sent them.", "relay at", "relay run by"),
            /*16*/ ("archive_owners.txt", "Archive owners: the password that opens it -> who made it.", "made at", "made by"),
            /*17*/ ("firmware_signers.txt", "Firmware build signers: the logic-bomb trigger word -> who built that firmware.", "built at", "built by"),
            /*18*/ ("licence_registry.txt", "Software licence registry: the licence key -> who it was sold to.", "sold to business", "sold to"),
            /*19*/ ("property_records.txt", "Property records: tenant name -> the address on the lease.", "tenant at", "tenant at"),
        };

        /// <summary>What every register says it is (a witness repeats one of these word for word).</summary>
        public static IEnumerable<string> RegisterIntros => Registers.Where(r => r.intro != null).Select(r => r.intro);

        /// <summary>Turn a generated riddle (whose answer is a cyber value) into one whose answer is the lead.</summary>
        public static void Apply(PuzzleInstance p, Lead lead, Lead previous, Func<int, string> decoyKey, Random rng)
        {
            var reg = Registers[p.index];
            string key = p.answer;
            p.key = key; p.keyExact = p.exactMatch; p.keyAccepted = new List<string>(p.accepted);
            p.lead = lead;

            // rows: the true value plus four values of the same kind (from other seeds), each tied to someone
            var keys = new List<string> { key };
            for (int k = 1; keys.Count < 5 && k < 12 && p.index != LastLead; k++)
            {
                string d = decoyKey(k);
                if (d != null && keys.All(x => PuzzleInstance.Normalize(x) != PuzzleInstance.Normalize(d))) keys.Add(d);
            }
            if (p.index == LastLead)   // the Riddler's name is fixed: the other rows are other tenants
                foreach (var pp in People.OrderBy(_ => rng.Next()).Take(4)) keys.Add(pp.name);
            var targets = new List<string> { Row(lead, reg) };
            var others = Venues.Where(v => v != lead.venue).OrderBy(_ => rng.Next()).ToList();
            var otherPeople = People.Where(x => lead.person == null || x.name != lead.person.name).OrderBy(_ => rng.Next()).ToList();
            for (int i = 1; i < keys.Count; i++)
            {
                bool asPerson = rng.NextDouble() < 0.4;
                var fake = new Lead { kind = asPerson ? LeadKind.Person : LeadKind.Place, venue = others[i % others.Count], person = asPerson ? otherPeople[i % otherPeople.Count] : null };
                targets.Add(Row(fake, reg));
            }
            var order = Enumerable.Range(0, keys.Count).OrderBy(_ => rng.Next()).ToList();

            var sb = new StringBuilder();
            string docName = reg.doc;
            if (previous != null && previous.kind == LeadKind.Person)
            {
                // the person the detective just met told him this: their interview is the register
                docName = $"interview_{previous.person.name.Split(' ')[0].ToLowerInvariant()}.txt";
                sb.AppendLine($"INTERVIEW NOTES - {previous.person.name.ToUpperInvariant()} ({previous.person.job}, {previous.venue.name})");
                sb.AppendLine("Taken by Det. Arsalan. The witness says the masked man made them memorise this list:");
                sb.AppendLine($"\"{reg.intro}\"");
            }
            else
            {
                sb.AppendLine(reg.intro);
                sb.AppendLine("Source: obtained by the Cyber Crime Cell for this case.");
            }
            sb.AppendLine();
            foreach (int i in order) sb.AppendLine($"{keys[i]}  =>  {targets[i]}");
            p.docs.Add(new EvidenceDoc { name = docName, kind = DocKind.Table, content = sb.ToString().Replace("\r", "") });
            p.registerDoc = docName;

            // the answer is the place or the person
            p.answer = lead.Name;
            p.accepted = lead.Aliases.ToList();
            p.exactMatch = false;
            string what = lead.kind == LeadKind.Person ? "person" : "place";
            p.question = $"{p.question}\nTHEN: find that value in {docName}. Your answer is the place or person it points to - that is where the trail goes next.";
            p.hints[2] = $"{p.hints[2]} Then look the value up in {docName}: its row names a {what}.";
            p.riddle = $"{p.riddle}\n\nAnd a riddle for the road: {lead.Verse}";
            p.success = lead.kind == LeadKind.Person
                ? $"{p.success}\nThe trail leads to {lead.person.name}, {lead.person.job} at {lead.venue.name}. Go and find them."
                : $"{p.success}\nThe trail leads to {lead.venue.name}. Ride there and ask {lead.venue.workerRole}.";
            p.data["lead_kind"] = lead.kind.ToString();
            p.data["lead_venue"] = lead.venue.id;
            p.data["key"] = key;
        }

        static string Row(Lead l, (string doc, string intro, string place, string person) reg)
            => l.kind == LeadKind.Person ? $"{reg.person} {l.person.name} ({l.person.job}, {l.venue.name})" : $"{reg.place} {l.venue.name}";

        /// <summary>Read the lead from a register row: "contact Imran Qureshi (...)" -> "Imran Qureshi"; "pickup at X" -> "X".</summary>
        public static string ParseTarget(string target)
        {
            foreach (var name in People.Select(x => x.name).Concat(new[] { "Rehan Siddiqui" }))
                if (target.Contains(" " + name + " (")) return name;
            foreach (var v in Venues.OrderByDescending(v => v.name.Length))
                if (target.EndsWith(" " + v.name)) return v.name;
            return null;
        }
    }
}
