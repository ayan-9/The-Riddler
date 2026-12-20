using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.Interaction;
using Riddler.Missions;
using Riddler.Player;
using Riddler.Puzzles;
using Riddler.UI;
using Riddler.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Riddler.Tests
{
    /// <summary>
    /// Plays the whole game from the main menu, the way a player would: NEW GAME, the opening, the
    /// photograph, the laptop, riddle 1, the stairs, the landmark envelope, riddle 2, riddles 3-20 one
    /// by one (each answer derived from that riddle's own evidence), the rooftop confrontation, the
    /// countdown finale (ride, console locks typed into the real terminal), the win ending, Director
    /// Malik's epilogue, and back to the main menu with the case closed. Every error, exception and
    /// warning logged on the way is recorded; errors and exceptions fail the run.
    /// Run with: -runTests -testPlatform PlayMode -testCategory Playthrough (without -nographics).
    /// </summary>
    [Category("Playthrough"), Explicit("Full game run - minutes long")]
    public class FullPlaythrough
    {
        readonly List<string> errors = new List<string>(), warnings = new List<string>();
        readonly List<string> steps = new List<string>();
        string prefix;
        int shot, shotsOfPeople;
        bool travelledOnce;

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

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {msg}\n{stack}");
            else if (type == LogType.Warning)
                warnings.Add(msg);
        }

        void Step(string s) { steps.Add($"{Time.realtimeSinceStartup:0}s  {SceneManager.GetActiveScene().name}  {s}"); Debug.Log("[Playthrough] " + s); }

        [UnitySetUp] public IEnumerator Setup() { errors.Clear(); warnings.Clear(); steps.Clear(); shot = 0; shotsOfPeople = 0; travelledOnce = false; Application.logMessageReceived += OnLog; yield return null; }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
            File.WriteAllText(Path.Combine(Dir, $"{prefix}_report.txt"),
                "STEPS\n" + string.Join("\n", steps) +
                $"\n\nERRORS ({errors.Count})\n" + string.Join("\n", errors) +
                $"\n\nWARNINGS ({warnings.Count}, distinct {warnings.Distinct().Count()})\n" + string.Join("\n", warnings.GroupBy(w => w).Select(g => $"{g.Count()}x  {g.Key}")));
            yield return null;
        }

        [UnityTest, Timeout(1800000)] public IEnumerator Seed926737() => Play(926737);
        [UnityTest, Timeout(1800000)] public IEnumerator Seed931611() => Play(931611);
        [UnityTest, Timeout(1800000)] public IEnumerator Seed482913() => Play(482913);
        [UnityTest, Timeout(1800000)] public IEnumerator Seed777031() => Play(777031);

        // ------------------------------------------------------------------ helpers

        IEnumerator Shot(string name)
        {
            yield return null;
            var cam = Camera.main;
            if (!cam) yield break;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.3f + (1100 - c.sortingOrder) * 0.0002f; }
                else if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera != cam) c.worldCamera = cam;
            Canvas.ForceUpdateCanvases();
            var rt = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32);
            var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
            else { var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev; }
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var active = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
            RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(Dir, $"{prefix}_{shot++:000}_{name}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        static IEnumerator WaitScene(string scene, float max)
        {
            for (float t = 0; t < max && (SceneManager.GetActiveScene().name != scene || GameManager.Instance.IsLoading); t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name, $"scene {scene} never loaded");
            yield return null; yield return null;
        }

        static IEnumerator SkipCinematic(float max = 20f)
        {
            yield return null;
            for (float t = 0; t < max; t += Time.unscaledDeltaTime)
            {
                var run = Object.FindAnyObjectByType<CinematicRunner>();
                if (!run || !run.IsPlaying) yield break;
                run.Skip();
                yield return null;
            }
        }

        static Interactable Find(string prompt)
        {
            var i = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).FirstOrDefault(x => x.prompt == prompt);
            Assert.IsNotNull(i, $"no interactable '{prompt}'");
            return i;
        }

        static void Click(string label, Transform under = null)
        {
            var buttons = under ? under.GetComponentsInChildren<Button>(true) : Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            var b = buttons.FirstOrDefault(x => x.GetComponentInChildren<Text>() && x.GetComponentInChildren<Text>().text.Trim() == label);
            Assert.IsNotNull(b, $"no button '{label}'");
            Assert.IsTrue(b.interactable, $"button '{label}' is disabled");
            b.onClick.Invoke();
        }

        static RunState Run => GameManager.Instance.Run;

        /// <summary>What a player would submit: derived from the riddle's own evidence, not read from the answer.</summary>
        static string Derive(int r)
        {
            var set = GameManager.Instance.Puzzles;
            var a = PuzzleSolvers.Solve(set.Get(r), set.Get);
            Assert.IsNotNull(a, $"R{r}: the evidence leads nowhere");
            return a;
        }

        // ------------------------------------------------------------------ the run

        IEnumerator Play(int seed)
        {
            prefix = $"play_{seed}";
            var gm = GameManager.Instance;
            while (gm.IsLoading) yield return null;

            // ---- 1. Main menu: NEW GAME (a new run gets a new seed), then switch to the seed under test
            SceneManager.LoadScene(SceneIds.MainMenu);
            yield return new WaitForSeconds(2f);
            yield return Shot("menu");
            int before = Run != null ? Run.seed : -1;
            Click("NEW GAME");
            Assert.AreNotEqual(before, Run.seed, "NEW GAME did not start a new seed");
            gm.StartRunWithSeed(seed);
            Step($"NEW GAME, run on seed {seed}");
            yield return WaitScene(SceneIds.Prologue, 20f);
            Time.timeScale = 3f;

            // ---- 2. The opening (watched briefly, then skipped)
            yield return new WaitForSeconds(6f);
            yield return Shot("opening");
            yield return SkipCinematic();
            for (float t = 0; t < 10f && !Object.FindAnyObjectByType<PlayerController>(); t += Time.unscaledDeltaTime) yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(pc, "no player after the opening");
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(Run.openingSeen);
            yield return Shot("apartment");
            Step("opening done, player in the flat");

            // ---- 3. The photograph, the laptop, riddle 1
            Find("Look at the photograph").Interact(pc.gameObject);
            yield return new WaitForSeconds(1f);
            yield return SkipCinematic();
            yield return new WaitForSeconds(1f);
            Find("Use laptop").Interact(pc.gameObject);
            yield return new WaitForSeconds(1f);
            yield return SkipCinematic();
            yield return new WaitForSeconds(1f);
            Assert.GreaterOrEqual(Run.objectiveStep, 2, "riddle 1 was not unlocked by the laptop message");
            var laptop = ComputerUI.Instance;
            Assert.IsTrue(laptop.AvailableRiddles().Contains(1), "R01 not on the laptop");
            laptop.Show(null, 1);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("laptop_r01");
            Assert.IsFalse(gm.SubmitAnswer(1, "definitely wrong"), "a wrong answer was accepted");
            laptop.Close();
            yield return new WaitForSeconds(1f);

            // ---- 4. Out of the flat: down the stairs on foot
            var apt = GameObject.Find("Apartment (Mehran Heights 4-B)").transform;
            pc.Teleport(apt.TransformPoint(new Vector3(1.7f, 0.05f, -6.9f)), 180f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("stairs");
            var cc = pc.GetComponent<CharacterController>();
            for (float t = 0; t < 6f && pc.transform.position.z < -150f; t += Time.deltaTime)
            {
                cc.Move((Vector3.back * 2.0f + Vector3.down * 2f) * Time.deltaTime);
                yield return null;
            }
            yield return new WaitForSeconds(2f);
            Assert.Greater(pc.transform.position.z, -150f, "walking down the stairs did not reach the street");
            yield return Shot("street");
            Step("down the stairs to the street");

            var inv = Investigation.Instance;
            Assert.IsNotNull(inv, "no investigation in the city");

            // ---- 5. The bike: get on, ride a little, get off
            var bike = inv.Bike;
            Assert.IsNotNull(bike, "no motorbike outside the flat");
            pc.Teleport(bike.transform.position + Vector3.left * 1.2f, 90f);
            yield return null;
            inv.Mount();
            Assert.IsTrue(inv.Riding, "could not get on the bike");
            // ride east for a moment (traffic may be ahead: a crash bounce is fine, so measure the path and top speed)
            bike.autopilot = true; bike.autopilotEast = true;
            float path = 0, top = 0; var last = bike.transform.position;
            for (float t = 0; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                path += Vector3.Distance(last, bike.transform.position); last = bike.transform.position;
                top = Mathf.Max(top, bike.speed);
            }
            yield return Shot("riding");
            bike.autopilot = false;
            Assert.Greater(path, 5f, $"the bike barely moved (path {path:0.0} m, top speed {top:0.0}, locks '{InputLock.Describe}')");
            Assert.Greater(top, 6f, "the bike never picked up speed");
            yield return bike.Brake(0.6f);
            inv.Dismount();
            Assert.IsFalse(inv.Riding);
            Assert.IsTrue(pc.enabled && pc.GetComponent<CharacterController>().enabled, "the detective is stuck after getting off");
            Step("rode the motorbike and got off");

            // ---- 6. The trail: each riddle sends the detective to a place or a person, who hands over the next
            for (int r = 1; r <= 20; r++)
            {
                var avail = laptop.AvailableRiddles().ToList();
                Assert.IsTrue(avail.Contains(r), $"R{r} is not on the laptop (has {string.Join(",", avail)})");
                if (r < 20) Assert.IsFalse(avail.Contains(r + 1), $"R{r + 1} unlocked before its envelope");
                if (r == 2 || r == 7 || r == 19) { laptop.Show(null, r); yield return new WaitForSeconds(0.4f); yield return Shot($"laptop_r{r:00}"); laptop.Close(); }
                var p = gm.Puzzles.Get(r);
                if (p.key != null && r != 19)
                {
                    Assert.IsFalse(gm.SubmitAnswer(r, p.key), $"R{r}: the raw value was accepted instead of the place/person");
                }
                string answer = Derive(r);
                Assert.IsTrue(gm.SubmitAnswer(r, answer), $"R{r}: the evidence answer '{answer}' was rejected (expects '{p.answer}')");
                Step($"R{r:00} solved: {answer}" + (p.key != null ? $"   (value {p.key})" : ""));
                yield return new WaitForSeconds(0.3f);
                if (r == 20) break;

                // follow the lead
                var lead = gm.Puzzles.LeadFor(r);
                Assert.IsNotNull(inv.Destination, $"R{r}: no destination after solving");
                Assert.AreEqual(lead.Name, inv.Destination.Name, $"R{r}: heading to the wrong place");
                if (lead.venue.district != inv.CurrentDistrict)
                {
                    if (r == 3 || !travelledOnce)
                    {
                        // ride the highway for real once: on the bike to the east end, through the travel menu
                        travelledOnce = true;
                        inv.Mount();
                        yield return inv.TravelTo(lead.venue.district);
                        Assert.AreEqual(lead.venue.district, inv.CurrentDistrict);
                        yield return new WaitForSeconds(1f);
                        yield return Shot("arrive_" + lead.venue.district);
                        yield return bike.Brake(0.4f);
                        inv.Dismount();
                    }
                    else inv.JumpTo(lead.venue.district);
                    Step($"travelled to {CaseRoute.DistrictById(lead.venue.district).name}");
                }
                Assert.IsTrue(inv.DestinationSpot(out var spot), $"R{r}: no spot for {lead.Describe}");
                var giverFwd = spot.z > (CityBuilder.OriginOf(lead.venue.district == "saddar" ? null : CaseRoute.DistrictById(lead.venue.district)).z) ? Vector3.back : Vector3.forward;
                pc.Teleport(spot + giverFwd * 1.6f, 0f);
                yield return new WaitForSeconds(0.6f);
                if (r <= 3 || lead.kind == LeadKind.Person && shotsOfPeople++ < 2) yield return Shot($"destination_r{r:00}");
                inv.TestTalkToDestination();
                yield return new WaitForSeconds(r <= 2 ? 4f : 0.5f);
                if (r <= 2) yield return Shot($"handoff_r{r:00}");
                yield return SkipCinematic();
                for (float t = 0; t < 10f && !laptop.AvailableRiddles().Contains(r + 1); t += Time.unscaledDeltaTime) yield return null;
                Assert.IsTrue(laptop.AvailableRiddles().Contains(r + 1), $"R{r}: talking to {lead.Describe} did not hand over riddle {r + 1}");
                Assert.IsNull(inv.Destination, "the destination stayed after the handoff");
                Step($"envelope for R{r + 1:00} from {lead.Describe} ({CaseRoute.DistrictById(lead.venue.district).name})");
                if (r == 1) yield return new WaitForSeconds(6f);   // the voice recorder in the first envelope
            }
            Assert.AreEqual(20, Run.solvedRiddles.Count);

            // ---- 8. The rooftop confrontation (played, not skipped)
            yield return WaitScene(SceneIds.Confrontation, 150f);   // after the call to Bilal and his rush to Universal Heights
            Step("confrontation");
            for (float t = 0; t < 400f && SceneManager.GetActiveScene().name == SceneIds.Confrontation; t += 8f)
            {
                yield return new WaitForSeconds(8f);
                if (SceneManager.GetActiveScene().name == SceneIds.Confrontation && !gm.IsLoading) yield return Shot("confrontation");
            }

            // ---- 9. The finale: ride, then the three locks typed into the terminal
            yield return WaitScene(SceneIds.Finale, 30f);
            Step("finale");
            var dir = Object.FindAnyObjectByType<FinaleDirector>();
            for (float t = 0; t < 200f && dir.PhaseName != "Task"; t += 1f)
            {
                if (dir.PhaseName == "Ride") dir.TestAutopilot();
                yield return new WaitForSeconds(1f);
                if (((int)t) % 6 == 0) yield return Shot("finale_" + dir.PhaseName);
            }
            Assert.AreEqual("Task", dir.PhaseName, "never reached the control room");
            var console = GameObject.Find("[Detonator Console]");
            Assert.IsNotNull(console, "no detonator console");
            var input = console.GetComponentInChildren<InputField>();
            float tBefore = dir.TimeLeft;
            input.text = "1234"; Click("SUBMIT", console.transform);
            yield return null;
            Assert.Less(dir.TimeLeft, tBefore - 25f, "a wrong console answer cost no time");
            foreach (var a in new[] { "4471", "the city remembers", "Ali" })
            {
                input.text = a; Click("SUBMIT", console.transform);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("console");
            }
            for (float t = 0; t < 10f && dir && dir.PhaseName != "Won"; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual("Won", dir.PhaseName, "solving the three locks did not win");
            Step("finale won");
            for (float t = 0; t < 300f && SceneManager.GetActiveScene().name == SceneIds.Finale; t += 6f)
            {
                yield return new WaitForSeconds(6f);
                if (SceneManager.GetActiveScene().name == SceneIds.Finale && !gm.IsLoading) yield return Shot("win");
            }

            // ---- 10. Director Malik's epilogue, then the main menu
            yield return WaitScene(SceneIds.JokerEnding, 30f);
            Step("epilogue");
            for (float t = 0; t < 400f && SceneManager.GetActiveScene().name == SceneIds.JokerEnding; t += 10f)
            {
                yield return new WaitForSeconds(10f);
                if (SceneManager.GetActiveScene().name == SceneIds.JokerEnding && !gm.IsLoading) yield return Shot("epilogue");
            }
            yield return WaitScene(SceneIds.MainMenu, 30f);
            Assert.AreEqual(7, Run.objectiveStep, "the run was not marked case closed");
            Step("back at the main menu, case closed");

            // ---- 11. CONTINUE on a closed case: the flat, no loop back to the rooftop
            Time.timeScale = 1f;
            yield return new WaitForSeconds(1f);
            Click("CONTINUE");
            yield return WaitScene(SceneIds.Prologue, 20f);
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(SceneIds.Prologue, SceneManager.GetActiveScene().name, "a closed case looped back into the story");
            yield return Shot("case_closed");
            Step("continue after the ending: case closed in the flat");

            Assert.IsEmpty(errors, $"{errors.Count} error(s) during the playthrough:\n" + string.Join("\n---\n", errors.Take(10)));
        }
    }
}
