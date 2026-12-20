using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Riddler.EditorTools
{
    /// <summary>
    /// Reads the trailer theme (Resources/Audio/trailer_theme) and reports its loudness curve and
    /// the strongest hits, so trailer cuts can be placed on the music.
    /// Menu: The Riddler > Analyze Trailer Music. Batch: -executeMethod Riddler.EditorTools.TrailerAudioAnalysis.Run
    /// </summary>
    public static class TrailerAudioAnalysis
    {
        const string ClipPath = "Assets/_Project/Resources/Audio/trailer_theme.mp3";

        [MenuItem("The Riddler/Analyze Trailer Music", priority = 40)]
        public static void Run()
        {
            var imp = AssetImporter.GetAtPath(ClipPath) as AudioImporter;
            if (imp != null)
            {
                var s = imp.defaultSampleSettings;
                if (s.loadType != AudioClipLoadType.DecompressOnLoad) { s.loadType = AudioClipLoadType.DecompressOnLoad; imp.defaultSampleSettings = s; imp.SaveAndReimport(); }
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath);
            if (clip == null) { Debug.LogError("[Trailer] music not found at " + ClipPath); return; }
            clip.LoadAudioData();
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            int hop = clip.frequency / 10;   // 100 ms windows
            int n = clip.samples / hop;
            var rms = new float[n];
            for (int w = 0; w < n; w++)
            {
                double sum = 0;
                for (int i = w * hop; i < (w + 1) * hop; i++)
                    for (int c = 0; c < clip.channels; c++) { float v = data[i * clip.channels + c]; sum += v * v; }
                rms[w] = Mathf.Sqrt((float)(sum / (hop * clip.channels)));
            }
            float peak = rms.Max();
            var sb = new StringBuilder();
            sb.AppendLine($"duration {clip.length:0.00}s  rate {clip.frequency}  channels {clip.channels}");
            sb.AppendLine("loudness per second (0-100):");
            for (int sec = 0; sec * 10 < n; sec++)
            {
                float avg = 0; int k = 0;
                for (int w = sec * 10; w < Mathf.Min(n, sec * 10 + 10); w++) { avg += rms[w]; k++; }
                avg /= Mathf.Max(1, k);
                int v = Mathf.RoundToInt(avg / peak * 100);
                sb.AppendLine($"  {sec,3}s {v,3} {new string('#', v / 3)}");
            }
            // onsets: big jumps over the local average
            sb.AppendLine("hits (time, strength):");
            for (int w = 3; w < n - 1; w++)
            {
                float prev = (rms[w - 1] + rms[w - 2] + rms[w - 3]) / 3f;
                float jump = rms[w] - prev;
                if (jump > peak * 0.12f && rms[w] >= rms[w + 1] * 0.9f && rms[w] > rms[w - 1])
                    sb.AppendLine($"  {w * 0.1f:0.0}s  {jump / peak * 100:0}");
            }
            var outDir = System.Environment.GetEnvironmentVariable("RIDDLER_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(outDir)) File.WriteAllText(Path.Combine(outDir, "trailer_music.txt"), sb.ToString());
            Debug.Log("[Trailer]\n" + sb);
        }
    }
}
