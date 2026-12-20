using System.Collections;
using System.Linq;
using NUnit.Framework;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.Interaction;
using Riddler.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Riddler.Tests
{
    /// <summary>
    /// Loads every scene, lets its cinematic run for a while, skips to the end state and checks
    /// nothing logged an error. The Prologue test also walks the mission chain without input:
    /// photo -> laptop -> riddle 1 -> street -> envelope -> riddle 2.
    /// Any Debug.LogError or exception fails the test automatically.
    /// </summary>
    public class SceneSmokeTests
    {
        [UnitySetUp]
        public IEnumerator FreshRun()
        {
            GameManager.Instance.StartNewRun();
            yield return null;
        }

        static IEnumerator Load(string scene, float seconds)
        {
            SceneManager.LoadScene(scene);
            yield return null; yield return null;
            float t = 0;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        static CinematicRunner Runner() => Object.FindAnyObjectByType<CinematicRunner>();

        [UnityTest]
        public IEnumerator MainMenuLoads()
        {
            yield return Load(SceneIds.MainMenu, 2f);
            Assert.IsNotNull(Object.FindAnyObjectByType<MainMenuUI>(), "menu UI missing");
            Assert.IsNotNull(Camera.main, "no camera");
        }

        [UnityTest]
        public IEnumerator ConfrontationPlaysAndSkips()
        {
            yield return Load(SceneIds.Confrontation, 12f);
            var r = Runner();
            Assert.IsNotNull(r);
            Assert.IsTrue(r.IsPlaying, "confrontation cinematic should still be playing");
            r.Skip();
            yield return new WaitForSeconds(2f);
        }

        [UnityTest]
        public IEnumerator JokerEndingPlaysAndSkips()
        {
            yield return Load(SceneIds.JokerEnding, 14f);
            var r = Runner();
            Assert.IsNotNull(r);
            r.Skip();
            yield return new WaitForSeconds(2f);
        }

        [UnityTest]
        public IEnumerator PrologueMissionChain()
        {
            var gm = GameManager.Instance;
            yield return Load(SceneIds.Prologue, 10f);
            var r = Runner();
            Assert.IsTrue(r.IsPlaying, "opening cinematic should be playing on a new run");
            r.Skip();
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(gm.Run.openingSeen);
            Assert.AreEqual(0, gm.Run.objectiveStep);

            Interact("photograph");
            yield return new WaitForSeconds(2f);
            Runner().Skip();
            yield return null;
            Assert.AreEqual(1, gm.Run.objectiveStep, "photo should advance to the laptop step");

            Interact("laptop");
            yield return new WaitForSeconds(3f);
            Runner().Skip();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2, gm.Run.objectiveStep);
            Assert.IsTrue(ComputerUI.IsOpen, "laptop should open on riddle 1");

            Assert.IsTrue(gm.SubmitAnswer(1, gm.Puzzles.Get(1).answer));
            ComputerUI.Instance.Close();
            yield return null;
            Assert.AreEqual(3, gm.Run.objectiveStep, "solving R1 should send the player to the landmark");

            Interact("street");
            yield return new WaitForSeconds(2.5f);
            // the worker at the landmark hands over the first envelope
            var inv = Riddler.Missions.Investigation.Instance;
            Assert.IsNotNull(inv.Destination, "no destination after riddle 1");
            Assert.AreEqual(gm.Puzzles.Get(1).answer, inv.Destination.venue.name);
            inv.TestTalkToDestination();
            yield return new WaitForSeconds(1f);
            Runner().Skip();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(gm.Run.HasEvidence("R02_letter"), "the worker did not hand over the envelope");
            Assert.AreEqual(4, gm.Run.objectiveStep);

            Assert.IsTrue(gm.SubmitAnswer(2, gm.Puzzles.Get(2).answer));
            yield return new WaitForSeconds(8f);
            Assert.AreEqual(5, gm.Run.objectiveStep, "solving R2 should put the detective on the trail");
            Assert.IsNotNull(inv.Destination, "riddle 2 should point at the next place or person");
        }

        static void Interact(string promptContains)
        {
            var i = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .FirstOrDefault(x => x.prompt.ToLowerInvariant().Contains(promptContains) && x.CanInteract);
            Assert.IsNotNull(i, $"no interactable containing '{promptContains}'");
            var player = GameObject.FindWithTag("Player");
            i.Interact(player);
        }
    }
}
