using System.Collections;
using System.IO;
using NUnit.Framework;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.Missions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Riddler.Tests
{
    /// <summary>
    /// Developer tool: plays mission 25 (the countdown finale) end to end with the bike on autopilot and
    /// films it, once to the winning ending and once to the losing one. Overlay canvases are moved onto
    /// the camera so the countdown and the console appear in the frames.
    /// </summary>
    [Category("Capture"), Explicit("Visual capture - run on demand")]
    public class FinaleCapture
    {
        static string Dir
        {
            get
            {
                var d = System.Environment.GetEnvironmentVariable("RIDDLER_CAPTURE_DIR");
                if (string.IsNullOrEmpty(d)) d = Path.Combine(Application.temporaryCachePath, "RiddlerCaptures");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        [UnitySetUp] public IEnumerator FreshRun() { GameManager.Instance.StartNewRun(); yield return null; }
        [UnityTearDown] public IEnumerator Restore() { Time.timeScale = 1f; yield return null; }

        static IEnumerator Capture(string name)
        {
            yield return null;
            var cam = Camera.main;
            if (!cam) yield break;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.3f + (1000 - c.sortingOrder) * 0.0002f; }
                else if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera != cam) c.worldCamera = cam;
            Canvas.ForceUpdateCanvases();
            var rt = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32);
            var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req))
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
            else { var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev; }
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var active = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        static IEnumerator Play(bool win, string prefix)
        {
            while (GameManager.Instance.IsLoading) yield return null;
            SceneManager.LoadScene(SceneIds.Finale);
            yield return null; yield return null;
            Time.timeScale = 2f;
            var dir = Object.FindAnyObjectByType<FinaleDirector>();
            Assert.IsNotNull(dir, "Finale scene has no director");
            float t = 0, taskTime = -1; int i = 0;
            const float every = 2.5f;
            while (t < 420f)
            {
                yield return new WaitForSeconds(every);
                t += every;
                if (!dir) break;   // scene changed (win -> epilogue)
                string ph = dir.PhaseName;
                if (ph == "Ride") dir.TestAutopilot();
                if (ph == "Task")
                {
                    if (taskTime < 0) taskTime = t;
                    else if (t - taskTime > 6f) { if (win) dir.TestSolve(); else dir.TestExpire(); }
                }
                yield return Capture($"{prefix}_{i++:000}_{t:000}s_{ph}_{dir.TimeLeft:000}");
                if (GameObject.Find("[You Lost]")) { yield return new WaitForSeconds(2f); yield return Capture($"{prefix}_{i++:000}_youlost"); break; }
            }
            Time.timeScale = 1f;
        }

        [UnityTest] public IEnumerator Win() => Play(true, "fin_win");
        [UnityTest] public IEnumerator Lose() => Play(false, "fin_lose");
    }
}
