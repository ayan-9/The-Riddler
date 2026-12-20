using System.Collections;
using System.IO;
using NUnit.Framework;
using Riddler.Cinematics;
using Riddler.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Riddler.Tests
{
    /// <summary>
    /// Developer tool, not part of the normal test run: plays each cinematic at double speed and saves
    /// a frame every few seconds to RIDDLER_CAPTURE_DIR (or Temp/RiddlerCaptures) for visual review.
    /// Run with: -runTests -testPlatform PlayMode -testCategory Capture (without -nographics).
    /// </summary>
    [Category("Capture"), Explicit("Visual capture - run on demand")]
    public class CinematicCaptureTests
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

        [UnitySetUp]
        public IEnumerator FreshRun() { GameManager.Instance.StartNewRun(); yield return null; }

        [UnityTearDown]
        public IEnumerator Restore() { Time.timeScale = 1f; yield return null; }

        // Batch mode never reaches WaitForEndOfFrame, so frames are rendered with an explicit
        // render request (the full URP stack including post-processing) into a texture.
        static IEnumerator Capture(string name)
        {
            yield return null;
            var cam = Camera.main;
            if (!cam) yield break;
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

        static IEnumerator Film(string scene, string prefix, float maxSeconds, float every)
        {
            // a previous scene may still be fading back to the menu: let that finish first
            while (Riddler.Core.GameManager.Instance.IsLoading) yield return null;
            yield return new WaitForSeconds(0.5f);
            SceneManager.LoadScene(scene);
            yield return null; yield return null;
            Time.timeScale = 2f;
            var runner = Object.FindAnyObjectByType<CinematicRunner>();
            float t = 0; int i = 0;
            while (t < maxSeconds && runner && runner.IsPlaying)
            {
                yield return new WaitForSeconds(every);
                t += every;
                yield return Capture($"{prefix}_{i++:00}_{t:000}s");
            }
            Time.timeScale = 1f;
        }

        [UnityTest] public IEnumerator Menu() { SceneManager.LoadScene(SceneIds.MainMenu); yield return new WaitForSeconds(3f); yield return Capture("menu"); }
        [UnityTest] public IEnumerator Opening() => Film(SceneIds.Prologue, "opening", 400, 5f);
        [UnityTest] public IEnumerator Confrontation() => Film(SceneIds.Confrontation, "riddler", 400, 5f);
        [UnityTest] public IEnumerator Card() => Film(SceneIds.JokerEnding, "card", 300, 4f);

        /// <summary>The flat's way out: the landing, the stairwell, and walking down to the street.</summary>
        [UnityTest]
        public IEnumerator Stairs()
        {
            Riddler.Core.GameManager.Instance.StartNewRun();
            SceneManager.LoadScene(SceneIds.Prologue);
            yield return new WaitForSeconds(2f);
            // the player exists before the opening starts: skip until the film has actually finished
            for (float w = 0; w < 30f; w += 0.5f)
            {
                var run = Object.FindAnyObjectByType<CinematicRunner>();
                if (Object.FindAnyObjectByType<Riddler.Player.PlayerController>() && run && !run.IsPlaying && w > 1f) break;
                if (run && run.IsPlaying) run.Skip();
                yield return new WaitForSeconds(0.5f);
            }
            yield return new WaitForSeconds(2f);
            var pc = Object.FindAnyObjectByType<Riddler.Player.PlayerController>();
            var apt = GameObject.Find("Apartment (Mehran Heights 4-B)").transform;
            // stand on the landing looking at the stairwell
            pc.Teleport(apt.TransformPoint(new Vector3(1.7f, 0.05f, -5.3f)), 180f);
            yield return new WaitForSeconds(1.5f);
            yield return Capture("stairs_landing");
            // top of the stairs, looking down
            pc.Teleport(apt.TransformPoint(new Vector3(1.7f, 0.05f, -7.1f)), 180f);
            yield return new WaitForSeconds(1.5f);
            yield return Capture("stairs_top");
            // walk down the flight with the character controller
            var cc = pc.GetComponent<CharacterController>();
            for (float t = 0; t < 4.5f && pc.transform.position.z < -150f; t += Time.deltaTime)
            {
                cc.Move((Vector3.back * 2.2f + Vector3.down * 3f) * Time.deltaTime);
                if (t > 1.2f && t < 1.3f) yield return Capture("stairs_mid");
                yield return null;
            }
            yield return new WaitForSeconds(2.5f);
            yield return Capture("stairs_street");
            Assert.Greater(pc.transform.position.z, -150f, $"walking down the stairs did not reach the street (player at {pc.transform.position})");
        }

        [UnityTest]
        public IEnumerator Gameplay()
        {
            Riddler.Core.GameManager.Instance.StartNewRun();   // the opening only plays on a fresh run
            SceneManager.LoadScene(SceneIds.Prologue);
            yield return new WaitForSeconds(2f);
            // skip the opening and wait until the player has control
            for (float w = 0; w < 30f && !Object.FindAnyObjectByType<Riddler.Player.PlayerController>(); w += 0.5f)
            {
                var run = Object.FindAnyObjectByType<CinematicRunner>();
                if (run && run.IsPlaying) run.Skip();
                yield return new WaitForSeconds(0.5f);
            }
            yield return new WaitForSeconds(2f);
            yield return Capture("game_apartment");
            var pc = Object.FindAnyObjectByType<Riddler.Player.PlayerController>();
            var city = GameObject.Find("Mehran Heights (Detective)");
            pc.Teleport(city.transform.position + city.transform.forward * -3f + Vector3.up * 0.2f, city.transform.eulerAngles.y + 180f);
            yield return new WaitForSeconds(2f);
            yield return Capture("game_street_a");
            pc.Teleport(new Vector3(-20, 0.2f, -7.5f), 90f);
            yield return new WaitForSeconds(2f);
            yield return Capture("game_street_b");
            pc.Teleport(new Vector3(55, 0.2f, 7.5f), 60f);
            yield return new WaitForSeconds(2f);
            yield return Capture("game_street_empress");
        }
    }
}
