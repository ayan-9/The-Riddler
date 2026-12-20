using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.Interaction;
using Riddler.Missions;
using Riddler.Player;
using Riddler.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Riddler.Tests
{
    /// <summary>
    /// The laptop with real (simulated) key presses: TAB closes it even from the answer box, L opens and closes it,
    /// riddle 1 packs it into the backpack, and L then takes it out onto the desk, or onto his forearm in the street.
    /// </summary>
    public class LaptopCarryTests
    {
        Keyboard kb;
        int shot;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            // batch mode runs unfocused: let keyboard input through anyway
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            kb = InputSystem.AddDevice<Keyboard>("TestKeyboard");
            kb.MakeCurrent();
            GameManager.Instance.StartRunWithSeed(926737);
            SceneManager.LoadScene(SceneIds.Prologue);
            yield return null; yield return null;
            for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) yield return null;
            var r = Object.FindAnyObjectByType<CinematicRunner>();
            if (r && r.IsPlaying) r.Skip();
            yield return new WaitForSeconds(1.5f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (ComputerUI.Instance) ComputerUI.Instance.Close();
            if (kb != null) InputSystem.RemoveDevice(kb);
            InputLock.Reset();
            yield return null;
        }

        IEnumerator Press(Key k)
        {
            InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            yield return null;
            Assert.AreSame(kb, Keyboard.current, "the test keyboard is not the current keyboard");
            Assert.IsTrue(kb[k].isPressed, $"simulated {k} never reached the keyboard (test input problem, not the game)");
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null; yield return null;
        }

        static void Interact(string prompt)
        {
            var i = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).First(x => x.prompt.Contains(prompt) && x.CanInteract);
            i.Interact(GameObject.FindWithTag("Player"));
        }

        static IEnumerator Until(System.Func<bool> c, float timeout, string what)
        {
            for (float t = 0; t < timeout && !c(); t += Time.deltaTime) yield return null;
            Assert.IsTrue(c(), "timed out waiting for: " + what);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator KeysBackpackAndTakingTheLaptopOut()
        {
            var gm = GameManager.Instance;
            var player = Object.FindAnyObjectByType<PlayerController>();
            var carry = player.GetComponent<LaptopCarry>();
            Assert.IsNotNull(carry, "no backpack on the detective");
            Assert.IsNotNull(player.Rig.chest.Find("Backpack"), "backpack model missing");
            var deskLaptop = GameObject.Find("Laptop");
            Assert.IsTrue(deskLaptop && deskLaptop.activeSelf, "the laptop should start on the desk");
            yield return Shot("backpack_in_flat");
            yield return ShotFrom("backpack_close", player.transform.TransformPoint(new Vector3(-0.9f, 1.7f, -1.1f)), player.Rig.chest.position);

            // the photo, then the first message on the desk laptop opens riddle 1
            Interact("photograph");
            yield return new WaitForSeconds(1f);
            Object.FindAnyObjectByType<CinematicRunner>().Skip();
            yield return new WaitForSeconds(0.5f);
            var dl = GameObject.Find("Laptop").transform;
            player.Teleport(dl.position + new Vector3(-0.15f, 0, -0.75f) - Vector3.up * (dl.position.y - player.transform.position.y), 0f);   // in front of the desk, beside the chair
            yield return new WaitForSeconds(0.3f);
            Interact("Use laptop");
            yield return new WaitForSeconds(1f);
            Object.FindAnyObjectByType<CinematicRunner>().Skip();
            yield return Until(() => ComputerUI.IsOpen, 5f, "laptop open after the first message");

            // TAB closes it even while typing in the answer box
            var answer = ComputerUI.Instance.GetComponentsInChildren<InputField>().First(f => !f.readOnly && ((Text)f.placeholder).text.Contains("answer"));
            EventSystem.current.SetSelectedGameObject(answer.gameObject);
            answer.ActivateInputField();
            yield return null; yield return null;
            Assert.IsTrue(answer.isFocused, "answer box not focused");
            yield return Press(Key.Tab);
            Assert.IsFalse(ComputerUI.IsOpen, "TAB did not close the laptop from the answer box");
            Assert.IsFalse(InputLock.PlayerLocked, $"controls still locked after closing: {InputLock.Describe}");

            // L opens it again (still on the desk), L closes it, TAB opens it too
            yield return Press(Key.L);
            Assert.IsTrue(ComputerUI.IsOpen, "L did not open the laptop");
            yield return Press(Key.L);
            Assert.IsFalse(ComputerUI.IsOpen, "L did not close the laptop");
            yield return Press(Key.Tab);
            Assert.IsTrue(ComputerUI.IsOpen, "TAB did not reopen the laptop");

            // solving riddle 1 sends the laptop into the backpack once the screen closes
            Assert.IsTrue(gm.SubmitAnswer(1, gm.Puzzles.Get(1).answer));
            yield return Press(Key.Tab);
            Assert.IsFalse(ComputerUI.IsOpen);
            yield return Until(() => carry.Busy, 2f, "packing to start");
            yield return new WaitForSeconds(1.2f);
            yield return Shot("packing_reach_back");
            yield return Until(() => !carry.Busy, 6f, "packing to finish");
            var top = GameObject.Find("Desk").transform.Find("Top");
            Debug.Log($"[LaptopCarryTests] layout: desk laptop {deskLaptop.transform.position} fwd {deskLaptop.transform.forward}, desk top {top.position} rot {top.eulerAngles} bounds {top.GetComponent<Collider>().bounds}, chair seat {GameObject.Find("Chair").transform.position}, player {player.transform.position}");
            Assert.IsFalse(deskLaptop.activeSelf, "the desk laptop should be in the backpack now");
            Assert.IsFalse(InputLock.PlayerLocked, $"controls still locked after packing: {InputLock.Describe}");

            // L at the desk: taken out and set on the desk
            yield return Press(Key.L);
            Assert.IsTrue(carry.Busy, "L did not start taking the laptop out");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("taking_out");
            yield return Until(() => ComputerUI.IsOpen, 4f, "laptop screen after taking it out");
            var camT = Camera.main.transform;
            Debug.Log($"[LaptopCarryTests] desk: surface {carry.LastSurfaceName} at {carry.LastSurfacePoint}, player {player.transform.position} yaw {player.transform.eulerAngles.y:0}, camera {camT.position} fwd {camT.forward}, cam enabled {Camera.main.GetComponent<PlayerCamera>().enabled}\n  rejected: {carry.Why}");
            Assert.IsNotNull(carry.LastSurfacePoint, "the desk should be used as the surface");
            Assert.AreEqual("home", carry.LastSurfaceName, "at home it goes back to its spot on the desk");
            Assert.IsTrue(carry.Laptop.gameObject.activeSelf);
            ComputerUI.Instance.Close();   // look at the set-up laptop before the lid closes
            yield return null;
            yield return ShotFrom("laptop_on_desk", player.transform.TransformPoint(new Vector3(1.1f, 1.55f, 0.2f)), carry.Laptop.position);
            yield return Until(() => !carry.Busy, 4f, "putting it away");
            Assert.IsFalse(carry.Laptop.gameObject.activeSelf, "the laptop should be back in the bag");
            Assert.IsFalse(InputLock.PlayerLocked, $"controls still locked: {InputLock.Describe}");

            // out in the middle of the street: nothing to put it on, so he holds it
            player.Teleport(new Vector3(20f, 0.05f, -1.5f), 0f);
            yield return new WaitForSeconds(0.5f);
            yield return Press(Key.L);
            yield return Until(() => ComputerUI.IsOpen, 4f, "laptop screen in the street");
            Assert.IsNull(carry.LastSurfacePoint, "nothing in reach: he should hold it");
            Assert.IsTrue(carry.Laptop.IsChildOf(player.transform), "a held laptop moves with him");
            ComputerUI.Instance.Close();
            yield return null;
            yield return ShotFrom("holding_side", player.transform.TransformPoint(new Vector3(1.3f, 1.5f, 0.9f)), carry.Laptop.position);
            yield return Until(() => !carry.Busy, 4f, "putting it away in the street");
            yield return Press(Key.L);
            yield return Until(() => ComputerUI.IsOpen, 4f, "laptop screen again");
            yield return Press(Key.L);
            yield return null;
            yield return Shot("holding_closing");
            yield return Until(() => !carry.Busy, 4f, "putting it away in the street");
            Assert.IsFalse(InputLock.PlayerLocked, $"controls still locked: {InputLock.Describe}");

            // at a venue counter
            var inv = Investigation.Instance;
            inv.SetDestination(gm.Puzzles.LeadFor(1));
            Assert.IsTrue(inv.DestinationSpot(out var spot), "no destination spot");
            Vector3 toStreet = new Vector3(0, 0, -Mathf.Sign(spot.z));   // riddle 1 is in Saddar, whose road runs along z = 0
            player.Teleport(spot + toStreet * 0.95f, Quaternion.LookRotation(-toStreet).eulerAngles.y);
            yield return new WaitForSeconds(0.5f);
            bool found = carry.FindSurface(out var p, out _);
            Debug.Log($"[LaptopCarryTests] surface at {gm.Puzzles.LeadFor(1).venue.name}: {(found ? p.ToString() : "none, held")}");
            yield return Press(Key.L);
            yield return Until(() => ComputerUI.IsOpen, 4f, "laptop screen at the venue");
            ComputerUI.Instance.Close();
            yield return null;
            yield return Shot("at_venue");
            yield return Until(() => !carry.Busy, 4f, "putting it away at the venue");
        }

        /// <summary>A screenshot from a chosen viewpoint (the gameplay camera is put back afterwards).</summary>
        IEnumerator ShotFrom(string name, Vector3 pos, Vector3 look)
        {
            var cam = Camera.main;
            var pc = cam.GetComponent<PlayerCamera>();
            bool was = pc.enabled; pc.enabled = false;
            var oldP = cam.transform.position; var oldR = cam.transform.rotation;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            yield return Shot(name);
            cam.transform.SetPositionAndRotation(oldP, oldR);
            pc.enabled = was;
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
            Canvas.ForceUpdateCanvases();
            var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var active = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, $"laptop_{shot++:00}_{name}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
