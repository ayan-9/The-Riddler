using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Riddler.Puzzles;

namespace Riddler.Tests
{
    public class PuzzleTests
    {
        const int Seeds = 150;

        [Test]
        public void EveryRiddleIsSolvableFromEvidenceAlone([Range(1, 20)] int riddle)
        {
            for (int seed = 100000; seed < 100000 + Seeds; seed++)
            {
                var set = new PuzzleSet(seed);
                var p = set.Get(riddle);
                Assert.IsFalse(string.IsNullOrEmpty(p.answer), $"R{riddle} seed {seed}: empty answer");
                Assert.AreEqual(3, p.hints.Length, $"R{riddle}: needs 3 hints");
                Assert.IsTrue(p.docs.Count > 0, $"R{riddle}: no evidence");
                string solved = PuzzleSolvers.Solve(p, set.Get);
                Assert.IsNotNull(solved, $"R{riddle} seed {seed}: solver found nothing");
                Assert.IsTrue(p.Check(solved), $"R{riddle} seed {seed}: solver derived '{solved}' but answer is '{p.answer}'");
            }
        }

        [Test]
        public void GenerationIsDeterministic([Range(1, 20)] int riddle)
        {
            var a = new PuzzleSet(424242).Get(riddle);
            var b = new PuzzleSet(424242).Get(riddle);
            Assert.AreEqual(a.answer, b.answer);
            Assert.AreEqual(a.docs[0].content, b.docs[0].content);
        }

        [Test]
        public void NewSeedsProduceNewVariants([Range(1, 20)] int riddle)
        {
            if (riddle == 19) Assert.Pass("R19's answer is the Riddler's fixed identity; its evidence chain varies.");
            if (riddle == 20)
            {
                // the place is always the Universal Heights rooftop; the key and so the ciphertext change
                var texts = new HashSet<string>();
                for (int seed = 1; seed <= 40; seed++) { var p20 = new PuzzleSet(seed).Get(20); Assert.AreEqual("Universal Heights", p20.answer); texts.Add(p20.docs[0].content); }
                Assert.Greater(texts.Count, 2, "R20's ciphertext barely varies between runs");
                return;
            }
            var answers = new HashSet<string>();
            for (int seed = 1; seed <= 40; seed++) answers.Add(new PuzzleSet(seed).Get(riddle).answer);
            Assert.Greater(answers.Count, 2, $"R{riddle} barely varies between runs");
        }

        [Test]
        public void WrongAnswersAreRejected([Range(1, 20)] int riddle)
        {
            var p = new PuzzleSet(777).Get(riddle);
            Assert.IsFalse(p.Check(""));
            Assert.IsFalse(p.Check("WRONGANSWER"));
            Assert.IsTrue(p.Check(p.answer));
            if (!p.exactMatch) Assert.IsTrue(p.Check("  " + p.answer.ToLowerInvariant() + " "));
        }

        [Test]
        public void PasswordNeedsExactCase()
        {
            var p = new PuzzleSet(9001).Get(10);
            Assert.IsTrue(p.CheckKey(p.key));
            Assert.IsFalse(p.CheckKey(p.key.ToLowerInvariant()));
            Assert.IsFalse(p.CheckKey(p.key.TrimEnd('#') + "!"));
            Assert.IsNull(PuzzleSolvers.FollowRegister(p, p.key.ToLowerInvariant()), "a wrong-case password still found its register row");
        }

        /// <summary>The trail: every riddle 2-19 ends in a place or a person, consistently, on every seed.</summary>
        [Test]
        public void TheTrailLeadsThroughTheCity()
        {
            for (int seed = 5000; seed < 5300; seed++)
            {
                var set = new PuzzleSet(seed);
                var route = set.Route;
                Assert.AreEqual(set.Get(1).answer, route[1].venue.name, $"seed {seed}: R01 does not lead to its landmark");
                var placeAnswers = new HashSet<string>(); int people = 0;
                var venuesUsed = new HashSet<string> { route[1].venue.id };
                for (int r = CaseRoute.FirstLead; r <= CaseRoute.LastLead; r++)
                {
                    var l = route[r];
                    Assert.AreNotEqual(route[r - 1].venue.id, l.venue.id, $"seed {seed} R{r}: sends the detective where he already is");
                    if (l.kind == LeadKind.Place) Assert.IsTrue(placeAnswers.Add(l.venue.id), $"seed {seed} R{r}: {l.venue.name} answers two riddles");
                    else people++;
                    Assert.IsTrue(venuesUsed.Add(l.venue.id), $"seed {seed} R{r}: {l.venue.name} hands over a second riddle");
                }
                Assert.AreEqual(8, people, $"seed {seed}: expected 7 witnesses plus Rehan Siddiqui");
                Assert.AreEqual("Rehan Siddiqui", route[19].Name);
                // how each riddle is found: walls, envelopes, the room upstairs, at most two bodies, never two in a row
                Assert.AreEqual(Delivery.Envelope, route[1].delivery, $"seed {seed}: the first envelope (with the recorder) is handed over");
                Assert.AreEqual(Delivery.Building, route[19].delivery, $"seed {seed}: R19 leads to the room the Riddler rented");
                var kinds = new HashSet<Delivery>(); int bodies = 0;
                for (int r = CaseRoute.FirstLead; r <= CaseRoute.LastLead; r++)
                {
                    var l = route[r];
                    kinds.Add(l.delivery);
                    if (l.kind == LeadKind.Person && r != CaseRoute.LastLead) Assert.AreEqual(Delivery.Envelope, l.delivery, $"seed {seed} R{r}: a witness hands the envelope over");
                    if (l.delivery == Delivery.Body) { bodies++; Assert.AreNotEqual(Delivery.Body, route[r - 1].delivery, $"seed {seed} R{r}: two bodies in a row"); }
                }
                Assert.LessOrEqual(bodies, 2, $"seed {seed}: too many bodies");
                Assert.AreEqual(4, kinds.Count, $"seed {seed}: not every kind of riddle drop is used ({string.Join(",", kinds)})");
            }
            // only the cheap checks above over 300 seeds; the full puzzles over a few
            for (int seed = 6000; seed < 6012; seed++)
            {
                var set = new PuzzleSet(seed);
                for (int r = CaseRoute.FirstLead; r <= CaseRoute.LastLead; r++)
                {
                    var p = set.Get(r);
                    Assert.AreEqual(set.Route[r].Name, p.answer);
                    Assert.IsNotNull(p.Doc(p.registerDoc), $"seed {seed} R{r}: register missing");
                    if (set.Route[r - 1].kind == LeadKind.Person && r > 2)
                        StringAssert.StartsWith("interview_", p.registerDoc, $"seed {seed} R{r}: the witness's interview should hold the register");
                    if (r != CaseRoute.LastLead)   // R19's value is the Riddler's name, and so is its answer
                        Assert.IsFalse(p.Check(p.key), $"seed {seed} R{r}: the raw value '{p.key}' is accepted as the answer");
                    Assert.IsTrue(p.CheckKey(p.key));
                }
            }
        }

        /// <summary>Every line the investigation writes at run time has its voice file, and nobody calls him "policeman".</summary>
        [Test]
        public void SeededLinesAreVoiced()
        {
            var missing = new List<string>();
            foreach (var l in Riddler.Cinematics.SeededVoice.All())
            {
                string file = System.IO.Path.Combine(UnityEngine.Application.dataPath, "_Project", "Resources", Riddler.Cinematics.SeededVoice.ResourcePath(l.character, l.text) + ".wav");
                if (!System.IO.File.Exists(file)) missing.Add($"{l.character}: {l.text}");
                StringAssert.DoesNotContain("policeman", l.text.ToLowerInvariant());
            }
            Assert.IsEmpty(missing, "run Tools/GenerateSeededVoices.ps1 for:\n" + string.Join("\n", missing));
            foreach (var line in Riddler.Cinematics.DialogueDatabase.All())
            {
                StringAssert.DoesNotContain("policeman", line.text.ToLowerInvariant(), $"{line.id} calls the detective a policeman");
                string file = System.IO.Path.Combine(UnityEngine.Application.dataPath, "_Project", "Resources", line.AudioPath + ".wav");
                Assert.IsTrue(System.IO.File.Exists(file), $"{line.id} has no voice file");
            }
        }

        // ---- the player's real runs: every answer must come from that riddle's own evidence

        [TestCase(926737)]
        [TestCase(931611)]
        [TestCase(195742)]
        public void PlayerSeedsAreSolvableAndLinkedToTheirQuestions(int seed)
        {
            var set = new PuzzleSet(seed);
            for (int r = 1; r <= 20; r++)
            {
                var p = set.Get(r);
                Assert.AreEqual(r, p.index, $"seed {seed}: riddle {r} returned puzzle {p.index}");
                Assert.AreEqual(PuzzleFactory.Titles[r], p.title, $"seed {seed} R{r}: case file shows the wrong title");
                Assert.IsFalse(string.IsNullOrEmpty(p.question), $"seed {seed} R{r}: no question");
                Assert.AreEqual(3, p.hints.Length, $"seed {seed} R{r}: needs 3 hints");
                Assert.IsTrue(p.docs.Count > 0, $"seed {seed} R{r}: no evidence");
                if (p.registerDoc != null)
                {
                    string value = PuzzleSolvers.SolveValue(p, set.Get);
                    Assert.IsTrue(p.CheckKey(value), $"seed {seed} R{r}: the cyber work gives '{value}', expected '{p.key}'");
                }
                string solved = PuzzleSolvers.Solve(p, set.Get);
                Assert.IsNotNull(solved, $"seed {seed} R{r}: the evidence does not lead to an answer");
                Assert.IsTrue(p.Check(solved), $"seed {seed} R{r}: evidence leads to '{solved}' but the game expects '{p.answer}'");
                Assert.IsTrue(p.Check(p.answer), $"seed {seed} R{r}: the game rejects its own answer '{p.answer}'");
            }
            // R01 through the exported file too: the JPEG's EXIF GPS must point at the same landmark
            var r1 = set.Get(1);
            var gps = ExifJpeg.ParseGps(ExifJpeg.BuildExifSegment(r1.docs[0]));
            var nearest = KarachiLocations.All.OrderBy(l => (l.lat - gps.lat) * (l.lat - gps.lat) + (l.lon - gps.lon) * (l.lon - gps.lon)).First();
            Assert.IsTrue(r1.Check(nearest.name), $"seed {seed} R01: exported photo points at {nearest.name}, answer is {r1.answer}");
        }

        /// <summary>The answer sheets given to the player for their runs must match the game exactly.</summary>
        [Test]
        public void AnswerSheetsGivenToThePlayerAreCorrect()
        {
            var sheets = new Dictionary<int, string[]>
            {
                [926737] = new[] { "Burns Road Food Street", "QUARRY", "OBELISK", "203.0.113.24", "crescent-relay.example.net", "SPARROW",
                    "route_obelisk.kml", "a.siddiqui", "statement_final (1).txt", "Sheru2016#", "AE:15:30:F3:AA:2D:93:DA", "mirage-cdn.example.org",
                    "Asif Kazmi", "ADBC", "1,2", "HARBOUR", "LABYRINTH", "UQM5-R86L", "Rehan Siddiqui", "Universal Heights" },
                [931611] = new[] { "Empress Market", "TAMARIND", "VERDICT", "203.0.113.219", "kestrel-relay.example.net", "RICKSHAW",
                    "route_sparrow.kml", "s.ahmed", "statement_signed.txt", "Billo2013#", "AE:55:E6:F3:56:F1:EC:BE", "saffron-cdn.example.org",
                    "Rubina Ghani", "BCDA", "2,5", "RICKSHAW", "SILHOUETTE", "23CL-GDGS", "Rehan Siddiqui", "Universal Heights" },
            };
            foreach (var kv in sheets)
            {
                var set = new PuzzleSet(kv.Key);
                for (int r = 1; r <= 20; r++)
                {
                    var p = set.Get(r);   // those sheets list the cyber values; riddles 2-19 now continue to a place or person
                    bool ok = p.registerDoc != null ? p.CheckKey(kv.Value[r - 1]) : p.Check(kv.Value[r - 1]);
                    Assert.IsTrue(ok, $"seed {kv.Key} R{r}: sheet says '{kv.Value[r - 1]}', game expects '{p.key ?? p.answer}'");
                }
            }
        }

        [Test]
        public void ExifJpegContainsReadableGps()
        {
            var p = new PuzzleSet(31337).Get(1);
            var bytes = ExifJpeg.BuildExifSegment(p.docs[0]);
            Assert.AreEqual(0xFF, bytes[0]); Assert.AreEqual(0xE1, bytes[1]);
            string ascii = new string(bytes.Select(b => b >= 32 && b < 127 ? (char)b : '.').ToArray());
            StringAssert.Contains("Exif", ascii);
            StringAssert.Contains("samsung", ascii);
            var round = ExifJpeg.ParseGps(bytes);
            Assert.AreEqual(double.Parse(p.data["lat"], System.Globalization.CultureInfo.InvariantCulture), round.lat, 0.0001);
            Assert.AreEqual(double.Parse(p.data["lon"], System.Globalization.CultureInfo.InvariantCulture), round.lon, 0.0001);
        }

        [Test]
        public void AnswerFileValidationRejectsWrongSeed()
        {
            var set = new PuzzleSet(5555);
            var p = set.Get(2);
            string good = $"{{\"seed\":5555,\"riddle\":2,\"answer\":\"{p.answer}\"}}";
            string badSeed = $"{{\"seed\":1234,\"riddle\":2,\"answer\":\"{p.answer}\"}}";
            Assert.AreEqual(AnswerFileResult.Correct, AnswerFiles.Validate(good, set, out _));
            Assert.AreEqual(AnswerFileResult.WrongRun, AnswerFiles.Validate(badSeed, set, out _));
            Assert.AreEqual(AnswerFileResult.Invalid, AnswerFiles.Validate("not json", set, out _));
        }
    }
}
