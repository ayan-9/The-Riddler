using System.Collections.Generic;
using NUnit.Framework;
using Riddler.Puzzles;

namespace Riddler.Tests
{
    /// <summary>
    /// Wide sweep over the player seed range (100000-999999). The cheap route rules are checked on
    /// 30,000 seeds; every riddle is fully solved from its evidence on 1,000 seeds spread over the range.
    /// Run with: -runTests -testPlatform EditMode -testCategory SeedSweep (about half an hour).
    /// </summary>
    [Category("SeedSweep"), Explicit("Long: sweeps the whole seed range")]
    public class SeedSweepTests
    {
        const int Min = 100000, Max = 999999;

        static IEnumerable<int> Spread(int count)
        {
            int step = (Max - Min) / count;
            for (int i = 0; i < count; i++) yield return Min + i * step + (i * 7919) % step;   // jittered so it isn't one residue
        }

        [Test, Timeout(3600000)]
        public void RoutesHoldAcrossTheSeedRange()
        {
            foreach (int seed in Spread(30000))
            {
                var route = CaseRoute.Build(seed, new PuzzleSet(seed).Route[1].venue.id);
                var venues = new HashSet<string> { route[1].venue.id }; int people = 0, bodies = 0; var kinds = new HashSet<Delivery>();
                for (int r = CaseRoute.FirstLead; r <= CaseRoute.LastLead; r++)
                {
                    var l = route[r];
                    Assert.IsTrue(venues.Add(l.venue.id), $"seed {seed} R{r}: {l.venue.name} used twice");
                    if (l.kind == LeadKind.Person) people++;
                    kinds.Add(l.delivery);
                    if (l.delivery == Delivery.Body) { bodies++; Assert.AreNotEqual(Delivery.Body, route[r - 1].delivery, $"seed {seed} R{r}: two bodies in a row"); }
                }
                Assert.AreEqual(8, people, $"seed {seed}: people");
                Assert.AreEqual("Rehan Siddiqui", route[19].Name, $"seed {seed}");
                Assert.AreEqual(Delivery.Building, route[19].delivery, $"seed {seed}");
                Assert.LessOrEqual(bodies, 2, $"seed {seed}: bodies");
                Assert.AreEqual(4, kinds.Count, $"seed {seed}: drop kinds");
            }
        }

        [Test, Timeout(7200000)]
        public void EveryRiddleSolvesAcrossTheSeedRange()
        {
            var failures = new List<string>();
            foreach (int seed in Spread(1000))
            {
                var set = new PuzzleSet(seed);
                for (int r = 1; r <= 20; r++)
                {
                    try
                    {
                        var p = set.Get(r);
                        if (string.IsNullOrEmpty(p.answer) || p.docs.Count == 0 || p.hints.Length != 3) { failures.Add($"seed {seed} R{r}: incomplete puzzle"); continue; }
                        string solved = PuzzleSolvers.Solve(p, set.Get);
                        if (solved == null || !p.Check(solved)) failures.Add($"seed {seed} R{r}: solver got '{solved}', answer '{p.answer}'");
                        if (p.Check("WRONGANSWER")) failures.Add($"seed {seed} R{r}: accepts a wrong answer");
                        if (r == 20 && p.answer != PuzzleGenD.FinalPlace) failures.Add($"seed {seed} R20: '{p.answer}'");
                    }
                    catch (System.Exception e) { failures.Add($"seed {seed} R{r}: {e.GetType().Name} {e.Message}"); }
                    if (failures.Count > 25) break;
                }
                if (failures.Count > 25) break;
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
