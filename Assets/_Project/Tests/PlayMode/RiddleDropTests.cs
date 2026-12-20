using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.Missions;
using Riddler.Player;
using Riddler.Puzzles;
using Riddler.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Riddler.Tests
{
    /// <summary>
    /// How the next riddle is found, played for real on seed 926737: an envelope with the riddle written on it
    /// (from a worker and from a witness), the riddle painted on a wall, a dead man's letter, the storeroom upstairs,
    /// the room Rehan Siddiqui rented, then riddle 20: the call to Bilal and his rush to Universal Heights.
    /// With RIDDLER_CAPTURE_DIR set, frames of every scene are saved.
    /// </summary>
    public class RiddleDropTests
    {
        int shot;
        GameManager gm;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            gm = GameManager.Instance;
            gm.StartRunWithSeed(926737);
            SceneManager.LoadScene(SceneIds.Prologue);
            yield return null; yield return null;
            for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) yield return null;
            var r = Object.FindAnyObjectByType<CinematicRunner>();
            if (r && r.IsPlaying) r.Skip();
            yield return new WaitForSeconds(1.5f);
        }

        [UnityTearDown]
        public IEnumerator TearDown() { InputLock.Reset(); yield return null; }

        [UnityTest, Timeout(900000)]
        public IEnumerator EveryKindOfDropAndThePoliceRush()
        {
            var inv = Investigation.Instance;
            var runner = Object.FindAnyObjectByType<CinematicRunner>();
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var route = gm.Puzzles.Route;
            Assert.IsNotNull(inv);

            var cases = new List<(string name, int n)>();
            int First(System.Func<Lead, bool> f) { for (int n = CaseRoute.FirstLead; n <= CaseRoute.LastLead; n++) if (f(route[n])) return n; return -1; }
            cases.Add(("envelope_worker", First(l => l.kind == LeadKind.Place && l.delivery == Delivery.Envelope)));
            cases.Add(("envelope_witness", First(l => l.kind == LeadKind.Person && l.riddle != CaseRoute.LastLead)));
            cases.Add(("wall", First(l => l.delivery == Delivery.Wall)));
            cases.Add(("body", First(l => l.delivery == Delivery.Body)));
            cases.Add(("storeroom", First(l => l.delivery == Delivery.Building && l.riddle != CaseRoute.LastLead)));
            cases.Add(("rehans_room", CaseRoute.LastLead));

            foreach (var (name, n) in cases)
            {
                Assert.Greater(n, 0, $"seed 926737 has no {name} lead");
                var lead = route[n];
                Debug.Log($"[RiddleDropTests] {name}: R{n} -> {lead.Describe} ({lead.delivery}, {lead.venue.district})");
                inv.JumpTo(lead.venue.district);
                inv.SetDestination(lead);
                yield return new WaitForSeconds(0.5f);
                Assert.IsTrue(inv.DestinationSpot(out var spot), $"{name}: no spot");
                var roadZ = CityBuilder.OriginOf(lead.venue.district == "saddar" ? null : CaseRoute.DistrictById(lead.venue.district)).z;
                pc.Teleport(spot + (spot.z > roadZ ? Vector3.back : Vector3.forward) * 2.2f, 0f);
                yield return new WaitForSeconds(0.8f);
                if (name == "wall" || name == "body") yield return Shot($"{name}_arrive");
                inv.TestTalkToDestination();
                yield return null;
                Assert.IsTrue(runner.IsPlaying, $"{name}: the handoff scene did not start");
                float t0 = Time.time, next = 1.5f;
                while (runner.IsPlaying && Time.time - t0 < 120f)
                {
                    if (Time.time - t0 > next) { next += 2.6f; yield return Shot($"{name}_{Time.time - t0:00}s"); }
                    yield return null;
                }
                Assert.IsFalse(runner.IsPlaying, $"{name}: the scene never ended");
                yield return new WaitForSeconds(0.3f);
                string key = n + 1 == 2 ? "R02_letter" : $"R{n + 1:00}_envelope";
                Assert.IsTrue(gm.Run.HasEvidence(key), $"{name}: riddle {n + 1} was not handed over");
                Assert.Less(pc.transform.position.y, 20f, $"{name}: the detective was left in the room upstairs");
                Assert.IsFalse(Object.FindAnyObjectByType<PlayerHealth>().Dead, $"{name}: the detective died");
                Assert.IsNull(GameObject.Find("Storeroom"), $"{name}: the storeroom set was not removed");
                Assert.IsNull(GameObject.Find("RiddlersRoom"), $"{name}: Rehan's room set was not removed");
                Assert.IsFalse(InputLock.PlayerLocked, $"{name}: still locked ({InputLock.Describe})");
                yield return Shot($"{name}_after");
            }

            // ---- riddle 20: Universal Heights, the call, the police car, then the rooftop
            for (int r = 1; r <= 20; r++) if (!gm.Run.solvedRiddles.Contains(r)) gm.Run.solvedRiddles.Add(r);
            GameEvents.RaiseRiddleSolved(20);
            for (float t = 0; t < 10f && !runner.IsPlaying; t += Time.deltaTime) yield return null;
            Assert.IsTrue(runner.IsPlaying, "the call to Bilal did not start");
            float c0 = Time.time, cn = 1f; bool sawCar = false;
            while (SceneManager.GetActiveScene().name == SceneIds.Prologue && Time.time - c0 < 150f)
            {
                if (runner.IsPlaying && Time.time - c0 > cn) { cn += 2.2f; yield return Shot($"rush_{Time.time - c0:00}s"); }
                if (PrologueDirector.PoliceCar) sawCar = true;
                yield return null;
            }
            Assert.IsTrue(sawCar, "no police car in the rush to Universal Heights");
            for (float t = 0; t < 30f && SceneManager.GetActiveScene().name != SceneIds.Confrontation; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(SceneIds.Confrontation, SceneManager.GetActiveScene().name, "the rooftop confrontation did not start");
            for (int i = 0; i < 5; i++) { yield return new WaitForSeconds(3f); yield return Shot($"roof_{i}"); }
        }

        IEnumerator Shot(string name)
        {
            string dir = System.Environment.GetEnvironmentVariable("RIDDLER_CAPTURE_DIR");
            yield return null;
            var cam = Camera.main;
            if (string.IsNullOrEmpty(dir) || !cam) yield break;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.3f + (1100 - c.sortingOrder) * 0.0002f; }
                else if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceCamera) c.worldCamera = cam;
            Canvas.ForceUpdateCanvases();
            var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var active = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, $"drop_{shot++:000}_{name}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
