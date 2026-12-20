using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Riddler.Characters;
using Riddler.Core;
using Riddler.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Riddler.Tests
{
    /// <summary>
    /// Finds props that float: every mesh must be connected (by touching bounds) to something that
    /// stands on the ground or to a big structure (floor, wall, building). Anything not connected is
    /// reported. Run on demand: -testCategory Audit. Report goes to RIDDLER_CAPTURE_DIR or the log.
    /// </summary>
    [Category("Audit"), Explicit]
    public class FloatingPropAudit
    {
        [UnityTest] public IEnumerator MainMenu() => Audit(SceneIds.MainMenu);
        [UnityTest] public IEnumerator Prologue() => Audit(SceneIds.Prologue);
        [UnityTest] public IEnumerator Confrontation() => Audit(SceneIds.Confrontation);
        [UnityTest] public IEnumerator JokerEnding() => Audit(SceneIds.JokerEnding);

        static IEnumerator Audit(string scene)
        {
            GameManager.Instance.StartNewRun();
            SceneManager.LoadScene(scene);
            for (int i = 0; i < 30; i++) yield return null;
            var list = Find(out int total);
            var sb = new StringBuilder();
            sb.AppendLine($"{scene}: {list.Count} floating of {total} meshes");
            foreach (var r in list) sb.AppendLine($"  {Path(r.transform)}  y={r.bounds.min.y:0.00}..{r.bounds.max.y:0.00} at {r.bounds.center}");
            var dir = System.Environment.GetEnvironmentVariable("RIDDLER_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); File.WriteAllText(System.IO.Path.Combine(dir, "floating_" + scene + ".txt"), sb.ToString()); }
            Debug.Log(sb.ToString());
        }

        static string Path(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t && i < 4; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        public static List<Renderer> Find(out int total)
        {
            var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy
                    && !r.GetComponentInParent<HumanoidRig>() && !r.GetComponent<PropFollow>() && !r.GetComponentInParent<PropFollow>())
                .Cast<Renderer>().ToList();
            total = rs.Count;
            var b = rs.Select(r => { var x = r.bounds; x.Expand(0.03f); return x; }).ToArray();
            var reached = new bool[rs.Count];
            var q = new Queue<int>();
            for (int i = 0; i < rs.Count; i++)
            {
                var s = rs[i].bounds.size;
                if (rs[i].bounds.min.y < 0.04f || s.x > 3f || s.z > 3f || s.y > 3f) { reached[i] = true; q.Enqueue(i); }
            }
            while (q.Count > 0)
            {
                int a = q.Dequeue();
                for (int j = 0; j < rs.Count; j++)
                    if (!reached[j] && b[a].Intersects(b[j])) { reached[j] = true; q.Enqueue(j); }
            }
            return Enumerable.Range(0, rs.Count).Where(i => !reached[i]).Select(i => rs[i]).ToList();
        }
    }
}
