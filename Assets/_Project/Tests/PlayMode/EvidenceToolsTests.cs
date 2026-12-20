using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Riddler.Tests
{
    /// <summary>
    /// The Evidence Viewer's text can be highlighted, and the COPY / TO DECODER / TO RSA / TO TIME buttons hand the
    /// highlighted value to the right tool, which then produces the riddle's value. Drives the real laptop windows.
    /// </summary>
    public class EvidenceToolsTests
    {
        const int Seed = 926737;
        ComputerUI os;
        int shot;

        [UnitySetUp]
        public IEnumerator OpenLaptop()
        {
            GameManager.Instance.StartRunWithSeed(Seed);
            SceneManager.LoadScene(SceneIds.Prologue);
            yield return null; yield return null;
            for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) yield return null;
            var r = Object.FindAnyObjectByType<CinematicRunner>();
            if (r && r.IsPlaying) r.Skip();
            yield return new WaitForSeconds(1f);
            os = ComputerUI.Instance;
            Assert.IsNotNull(os, "no laptop");
            os.Show(null, 1);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator CloseLaptop() { if (os) os.Close(); yield return null; }

        PuzzleInstanceView Case(int r, System.Func<Riddler.Puzzles.EvidenceDoc, bool> pick = null)
        {
            var p = GameManager.Instance.Puzzles.Get(r);
            os.SelectRiddle(r);
            var doc = p.docs.First(d => d.kind != Riddler.Puzzles.DocKind.Image && d.kind != Riddler.Puzzles.DocKind.Archive && (pick == null || pick(d)));
            os.SelectDoc(doc);
            var ev = os.Open("evidence");
            var sel = ev.GetComponentInChildren<SelectableText>();
            Assert.IsNotNull(sel, $"R{r:00}: evidence text is not selectable");
            return new PuzzleInstanceView { p = p, ev = ev, sel = sel, field = sel.GetComponent<InputField>() };
        }

        class PuzzleInstanceView { public Riddler.Puzzles.PuzzleInstance p; public AppWindow ev; public SelectableText sel; public InputField field; }

        /// <summary>Highlights a value the way the mouse does: focus the field, then move its selection.</summary>
        static IEnumerator Highlight(PuzzleInstanceView v, string value)
        {
            int at = v.field.text.IndexOf(value, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(at, 0, $"'{value}' not in the evidence text");
            EventSystem.current.SetSelectedGameObject(v.field.gameObject);
            v.field.ActivateInputField();
            yield return null; yield return null;
            v.field.selectionAnchorPosition = at;
            v.field.selectionFocusPosition = at + value.Length;
            yield return null; yield return null;
            Assert.AreEqual(value, v.sel.Selected, "the highlight was not picked up");
            EventSystem.current.SetSelectedGameObject(null);   // clicking a button deselects the field...
            yield return null;
            Assert.AreEqual(value, v.sel.Selected, "...and the highlight must survive that");
        }

        static void Press(Component window, string label)
        {
            var b = window.GetComponentsInChildren<Button>().FirstOrDefault(x => x.GetComponentInChildren<Text>()?.text.Contains(label) == true);
            Assert.IsNotNull(b, $"no '{label}' button in {window.name}");
            b.onClick.Invoke();
        }

        static Text Output(Component window) => window.GetComponentsInChildren<ScrollRect>().Last().content.GetComponent<Text>();

        [UnityTest]
        public IEnumerator Base64ConfigGoesToTheDecoder()
        {
            var v = Case(5);
            var strings = Regex.Matches(v.p.docs[0].content, @"'([A-Za-z0-9+/=]{16,})'").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            Assert.GreaterOrEqual(strings.Count, 3);
            yield return Highlight(v, strings[2]);
            yield return Shot("evidence_highlight");
            Press(v.ev, "COPY");
            Assert.AreEqual(strings[2], GUIUtility.systemCopyBuffer, "COPY did not copy the highlight");
            Press(v.ev, "TO DECODER");
            yield return null;
            var dec = os.Open("decoder");
            yield return null;   // the rebuild destroys the old controls at the end of the frame
            Assert.AreEqual(strings[2], dec.GetComponentsInChildren<InputField>()[0].text, "the decoder did not receive the value");
            Press(dec, "BASE64 > TEXT");
            yield return Shot("decoder_base64");
            StringAssert.Contains(v.p.key, Output(dec).text, "decoding the sent value did not give the R05 value");
        }

        [UnityTest]
        public IEnumerator KeyLineFillsTheRsaCalculator()
        {
            var v = Case(13);
            string content = v.field.text;
            string line = content.Split('\n').First(l => l.Contains(v.p.key) && l.Contains("n ="));
            yield return Highlight(v, line);
            Press(v.ev, "TO RSA");
            yield return null;
            var rsa = os.Open("rsa");
            yield return null;   // the rebuild destroys the old controls at the end of the frame
            var f = rsa.GetComponentsInChildren<InputField>();
            Assert.AreEqual(Regex.Match(content, @"Signature s:\s*(\d+)").Groups[1].Value, f[0].text, "s not filled from the file");
            Assert.AreEqual(Regex.Match(line, @"e = (\d+)").Groups[1].Value, f[1].text, "e not filled");
            Assert.AreEqual(Regex.Match(line, @"n = (\d+)").Groups[1].Value, f[2].text, "n not filled");
            Press(rsa, "COMPUTE");
            yield return Shot("rsa_filled");
            string h = Regex.Match(content, @"digest h[^:]*:\s*(\d+)").Groups[1].Value;
            Assert.AreEqual("result = " + h, Output(rsa).text, "the signer's key should verify the signature");
        }

        [UnityTest]
        public IEnumerator XorTableGoesToTheDecoder()
        {
            var v = Case(17);
            string content = v.field.text;
            string table = Regex.Match(content, @"\{\s*(0x[^}]+?)\s*\}").Groups[1].Value;
            string salt = Regex.Match(content, @"SALT\s*=\s*0x([0-9A-Fa-f]+)").Groups[1].Value;
            Assert.IsNotEmpty(table); Assert.IsNotEmpty(salt);
            yield return Highlight(v, table);
            Press(v.ev, "TO DECODER");
            yield return null;
            var dec = os.Open("decoder");
            yield return null;   // the rebuild destroys the old controls at the end of the frame
            var f = dec.GetComponentsInChildren<InputField>();
            Assert.AreEqual(table, f[0].text);
            f[1].text = salt;
            Press(dec, "XOR > TEXT");
            StringAssert.Contains(v.p.key, Output(dec).text, "XOR of the sent table did not give the R17 value");
        }

        [UnityTest]
        public IEnumerator TimeStampGoesToTheTimeConverter()
        {
            var v = Case(7, d => Regex.IsMatch(d.content, @"\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}"));
            string content = v.field.text;
            var m = Regex.Match(content, @"[^\n]*\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}[^\n]*");
            Assert.IsTrue(m.Success, "no time stamp in R07's evidence");
            yield return Highlight(v, m.Value.Trim());
            Press(v.ev, "TO TIME");
            yield return null;
            var tc = os.Open("time");
            yield return null;   // the rebuild destroys the old controls at the end of the frame
            string stamp = Regex.Match(m.Value, @"\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}").Value;
            Assert.AreEqual(stamp, tc.GetComponentsInChildren<InputField>()[0].text, "the converter should get just the stamp");
            Press(tc, "FROM PKT");
            StringAssert.StartsWith("UTC", Output(tc).text);
        }

        [UnityTest]
        public IEnumerator NothingHighlightedSendsTheWholeFile()
        {
            var v = Case(2);
            Assert.IsNull(v.sel.Selected);
            Press(v.ev, "TO CIPHER LAB");
            yield return null;
            var c = os.Open("cipher");
            yield return null;   // the rebuild destroys the old controls at the end of the frame
            Assert.AreEqual(v.p.docs.First(d => d.kind != Riddler.Puzzles.DocKind.Image).content.Trim(), c.GetComponentsInChildren<InputField>()[0].text);
        }

        IEnumerator Shot(string name)
        {
            // render the camera into a texture (WaitForEndOfFrame never fires in batch mode)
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
            File.WriteAllBytes(Path.Combine(dir, $"tools_{shot++:00}_{name}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
