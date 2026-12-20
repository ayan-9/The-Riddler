using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Riddler.Characters;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.Missions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Riddler.Tests
{
    /// <summary>
    /// Films the teaser-trailer footage straight out of the game at 24 fps (game time is locked with
    /// Time.captureFramerate, so every frame is exact). Output: RIDDLER_TRAILER_DIR/&lt;shot&gt;/0000.jpg ...
    /// Set RIDDLER_TRAILER_PREVIEW=1 to render only one frame per shot (for checking framing).
    /// Run: -runTests -testPlatform PlayMode -testCategory Trailer (without -nographics).
    /// Tools/make_trailer.py cuts these frames to the music and encodes the MP4.
    /// </summary>
    [Category("Trailer"), Explicit]
    public class TrailerFootage
    {
        const int Fps = 24, W = 1920, H = 1080;
        static string Dir => Environment.GetEnvironmentVariable("RIDDLER_TRAILER_DIR") ?? Path.Combine(Application.temporaryCachePath, "trailer");
        static bool Preview => Environment.GetEnvironmentVariable("RIDDLER_TRAILER_PREVIEW") == "1";

        [UnitySetUp] public IEnumerator Setup() { GameManager.Instance.StartNewRun(); Time.captureFramerate = Fps; yield return null; }
        [UnityTearDown] public IEnumerator Teardown() { Time.captureFramerate = 0; Time.timeScale = 1f; yield return null; }

        static void Render(Camera cam, string shot, int frame)
        {
            var dir = Path.Combine(Dir, shot); Directory.CreateDirectory(dir);
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req))
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
            else { var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev; }
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var active = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(dir, frame.ToString("0000") + ".jpg"), tex.EncodeToJPG(92));
            Object.Destroy(tex);
        }

        /// <summary>Film whatever the game camera shows between two scene times.</summary>
        static IEnumerator Window(string shot, float from, float to)
        {
            while (Time.timeSinceLevelLoad < from) yield return null;
            int n = Mathf.RoundToInt((to - from) * Fps);
            for (int f = 0; f < n; f++)
            {
                if (!Preview || f == n / 2) Render(Camera.main, shot, f);
                yield return null;
            }
        }

        /// <summary>Film a camera move we drive ourselves: drive(u) places the camera for u in 0..1.</summary>
        static IEnumerator Move(string shot, Camera cam, float seconds, Action<float> drive)
        {
            int n = Mathf.RoundToInt(seconds * Fps);
            drive(0f);
            for (int w = 0; w < 6; w++) yield return null;   // let rain and lights settle at the new spot
            for (int f = 0; f < n; f++)
            {
                drive(n > 1 ? f / (float)(n - 1) : 0f);
                if (!Preview || f == n / 2) Render(cam, shot, f);
                yield return null;
            }
        }

        static void Place(Camera cam, Vector3 pos, Vector3 look, float fov)
        {
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            cam.fieldOfView = fov;
        }

        static float Ease(float u) => u * u * (3f - 2f * u);

        static Camera TakeOverMainCamera()
        {
            var cam = Camera.main;
            foreach (var mb in cam.GetComponents<MonoBehaviour>())
                if (mb.GetType().Name == "PlayerCamera" || mb.GetType().Name == "CinematicCamera") mb.enabled = false;
            return cam;
        }

        [UnityTest]
        public IEnumerator A_Opening()
        {
            SceneManager.LoadScene(SceneIds.Prologue);
            yield return null;
            yield return Window("open_window", 0.6f, 3.8f);
            yield return Window("open_lamp", 5.0f, 8.4f);
            yield return Window("open_photo", 12.0f, 15.0f);
            yield return Window("open_face", 18.0f, 21.0f);
            yield return Window("open_door", 22.2f, 25.6f);
            yield return Window("open_bilal", 27.0f, 30.5f);
            yield return Window("open_turn", 57.4f, 60.4f);
            yield return Window("open_eyes", 88.0f, 91.0f);
            yield return Window("open_grief", 104.5f, 107.2f);
        }

        [UnityTest]
        public IEnumerator B_Street()
        {
            SceneManager.LoadScene(SceneIds.Prologue);
            // skip the opening and wait for the player
            for (float w = 0; w < 40f && !Object.FindAnyObjectByType<Riddler.Player.PlayerController>(); w += 0.5f)
            {
                var run = Object.FindAnyObjectByType<CinematicRunner>();
                if (run && run.IsPlaying) run.Skip();
                yield return new WaitForSeconds(0.5f);
            }
            yield return new WaitForSeconds(2f);
            var director = Object.FindAnyObjectByType<PrologueDirector>();
            var cam = TakeOverMainCamera();
            Time.timeScale = 1f;

            // Saddar main road, low and wide in the rain, slow creep forward
            yield return Move("st_saddar", cam, 3.4f, u =>
                Place(cam, new Vector3(-34 + Ease(u) * 3f, 0.55f, -3.5f), new Vector3(10, 3.2f, 1.5f), 46f));
            // Empress Market: look up the clock tower
            yield return Move("st_empress", cam, 3.0f, u =>
                Place(cam, new Vector3(80, 1.5f, -6), Vector3.Lerp(new Vector3(80, 7, 14), new Vector3(80, 25, 13), Ease(u)), 50f));
            // Burns Road string lights: a fast whip pan
            yield return Move("st_burns", cam, 2.0f, u =>
                Place(cam, new Vector3(-1.5f, 1.7f, 14), new Vector3(Mathf.Lerp(-14f, 14f, Ease(u)), 4.2f, 40), 44f));
            // headlights along the main road
            yield return Move("st_traffic", cam, 2.0f, u =>
                Place(cam, new Vector3(14, 0.35f, -4.6f), new Vector3(-30, 1.2f, -2.5f), 38f));
            // Frere Hall: lateral dolly
            yield return Move("st_frere", cam, 2.5f, u =>
                Place(cam, new Vector3(Mathf.Lerp(34, 48, u), 3.2f, 2f), new Vector3(Mathf.Lerp(39, 45, u), 7f, -29), 42f));
            // the envelope and the green ?
            director.GetType().GetMethod("SpawnEnvelope", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(director, null);
            var env = GameObject.Find("Riddler Envelope");
            if (env)
            {
                var p = env.transform.position;
                yield return Move("st_envelope", cam, 3.0f, u =>
                {
                    float d = Mathf.Lerp(1.7f, 0.75f, Ease(u));
                    Place(cam, p + new Vector3(0.9f, 0.75f, -1.2f).normalized * d + Vector3.up * 0.1f, p + new Vector3(0.2f, 0.02f, 0.05f), 40f);
                });
            }
        }

        [UnityTest]
        public IEnumerator C_Menu()
        {
            SceneManager.LoadScene(SceneIds.MainMenu);
            yield return new WaitForSeconds(2f);
            Time.timeScale = 1f;
            yield return Window("menu_sky", Time.timeSinceLevelLoad, Time.timeSinceLevelLoad + 3.0f);
            var drift = Object.FindAnyObjectByType<MainMenuDirector>(); if (drift) drift.enabled = false;
            var cam = Camera.main;
            var det = Object.FindAnyObjectByType<HumanoidRig>();
            Vector3 head = det.head.position;
            Vector3 back = -det.transform.forward;
            yield return Move("menu_parapet", cam, 2.2f, u =>
            {
                float d = Mathf.Lerp(3.2f, 1.2f, Ease(u));
                Place(cam, head + back * d + det.transform.right * 0.5f + Vector3.up * 0.05f, head + det.transform.forward * 6f, 40f);
            });
        }

        [UnityTest]
        public IEnumerator D_Rooftop()
        {
            SceneManager.LoadScene(SceneIds.Confrontation);
            yield return null;
            yield return Window("roof_masked", 1.0f, 3.0f);
            yield return Window("roof_masked2", 5.0f, 8.0f);
        }
    }
}
