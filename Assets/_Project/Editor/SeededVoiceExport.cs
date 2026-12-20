using System.IO;
using System.Linq;
using System.Text;
using Riddler.Cinematics;
using UnityEditor;
using UnityEngine;

namespace Riddler.EditorTools
{
    /// <summary>
    /// Writes Tools/seeded_lines.json: every line the investigation writes at run time (names, shops, what a witness
    /// was told), with its voice. Tools/GenerateSeededVoices.ps1 renders them to Resources/Dialogue/Seeded.
    /// Batch: Unity -batchmode -executeMethod Riddler.EditorTools.SeededVoiceExport.Export -quit
    /// </summary>
    public static class SeededVoiceExport
    {
        [MenuItem("The Riddler/Export seeded voice lines", priority = 21)]
        public static void Export()
        {
            var lines = SeededVoice.All().GroupBy(l => l.Key).Select(g => g.First()).ToList();
            var sb = new StringBuilder("[\n");
            for (int i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                sb.Append($"  {{\"id\": \"{l.Key}\", \"character\": \"{l.character}\", \"expression\": \"{l.expression}\", \"text\": \"{Esc(l.text)}\"}}");
                sb.Append(i < lines.Count - 1 ? ",\n" : "\n");
            }
            sb.Append("]\n");
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "seeded_lines.json"));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            Debug.Log($"[SeededVoiceExport] {lines.Count} lines -> {path}");
        }

        static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
