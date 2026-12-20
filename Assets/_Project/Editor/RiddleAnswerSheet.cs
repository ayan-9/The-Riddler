using System.IO;
using System.Text;
using Riddler.Core;
using Riddler.Puzzles;
using UnityEditor;
using UnityEngine;

namespace Riddler.EditorTools
{
    /// <summary>
    /// Developer answer sheet: generates all 20 riddles for the saved run's seed and writes the
    /// answers to Docs/ANSWER_SHEET_seed&lt;seed&gt;.md. Answers change with every new run (new seed).
    /// Batch: -executeMethod Riddler.EditorTools.RiddleAnswerSheet.Batch (env RIDDLER_SEED overrides).
    /// </summary>
    public static class RiddleAnswerSheet
    {
        [MenuItem("The Riddler/Answer Sheet (current run)")]
        public static void Menu()
        {
            var path = Write(CurrentSeed());
            EditorUtility.RevealInFinder(path);
        }

        public static void Batch()
        {
            var env = System.Environment.GetEnvironmentVariable("RIDDLER_SEED");
            int seed = int.TryParse(env, out var s) ? s : CurrentSeed();
            Debug.Log("ANSWER SHEET: " + Write(seed));
        }

        static int CurrentSeed()
        {
            var run = SaveManager.LoadRun();
            return run != null ? run.seed : 0;
        }

        static string Write(int seed)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# THE RIDDLER - answer sheet for seed {seed}");
            sb.AppendLine();
            sb.AppendLine("Developer use only. Every new run uses a new seed, so these answers only fit this run.");
            sb.AppendLine();
            sb.AppendLine("Riddles 2-19: the cyber work gives a value; the register file ties it to the place or person you type in and go to.");
            sb.AppendLine();
            sb.AppendLine("| # | Riddle | Value from the evidence | Answer (type this) | Go to | Hands over |");
            sb.AppendLine("|---|---|---|---|---|---|");
            var set = new PuzzleSet(seed);
            for (int i = 1; i <= 20; i++)
            {
                var p = set.Get(i);
                var lead = set.LeadFor(i);
                string value = p.key != null ? $"`{p.key}`" + (p.keyExact ? " (exact)" : "") + $" in {p.registerDoc}" : "-";
                string go = lead == null ? (i == 20 ? "the rooftop (confrontation)" : "-")
                    : $"{lead.venue.name}, {CaseRoute.DistrictById(lead.venue.district).name}";
                string who = lead == null ? "" : lead.kind == LeadKind.Person ? $"{lead.person.name} ({lead.person.job})" : $"{lead.venue.workerName}, {lead.venue.workerRole}";
                sb.AppendLine($"| {p.Code} | {p.title} | {Esc(value)} | `{p.answer}` | {Esc(go)} | {Esc(who)} |");
            }
            sb.AppendLine();
            sb.AppendLine("Finale console (same every run): 4471 (or sig_relay.exe) / THE CITY REMEMBERS / ALI.");
            sb.AppendLine();
            sb.AppendLine("## Questions");
            sb.AppendLine();
            for (int i = 1; i <= 20; i++)
            {
                var p = set.Get(i);
                sb.AppendLine($"**{p.Code} {p.title}**: {Esc(p.question)}  ");
                sb.AppendLine($"Answer: `{p.answer}`");
                sb.AppendLine();
            }
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"ANSWER_SHEET_seed{seed}.md");
            File.WriteAllText(path, sb.ToString());
            return path;
        }

        static string Esc(string s) => (s ?? "").Replace("|", "\\|").Replace("\n", " ");
    }
}
