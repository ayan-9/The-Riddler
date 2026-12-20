using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using System.Text;
using Riddler.Audio;
using Riddler.Core;
using Riddler.Puzzles;
using Riddler.Util;
using UnityEngine;
using UnityEngine.UI;
using Vector2 = UnityEngine.Vector2;

namespace Riddler.UI
{
    /// <summary>Content builders for each laptop app. All tools are real implementations.</summary>
    public static class ComputerApps
    {
        public static Action<AppWindow> Builder(string id)
        {
            switch (id)
            {
                case "cases": return Cases;
                case "evidence": return Evidence;
                case "exif": return Exif;
                case "cipher": return Cipher;
                case "decoder": return Decoder;
                case "stego": return Stego;
                case "hash": return Hash;
                case "rsa": return Rsa;
                case "time": return TimeConv;
                case "map": return Map;
                case "archive": return Archive;
            }
            return null;
        }

        // ---------------------------------------------------------------- layout helpers

        static RectTransform Area(AppWindow w, float x0, float y0, float x1, float y1)
            => UIFactory.Rect("Area", w.content).Place(new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero);

        static Text Lbl(Transform parent, string s, int size = 18, Color? c = null, Font f = null, TextAnchor a = TextAnchor.UpperLeft)
        {
            var t = UIFactory.Label(parent, s, size, c ?? UIFactory.OffWhite, f ?? Fonts.UI, a);
            ((RectTransform)t.transform).Stretch();
            return t;
        }

        static Button Btn(Transform parent, string s, Action a, Color? bg = null, int size = 16)
        {
            var b = UIFactory.Button(parent, s, a, size, bg ?? new Color(1, 1, 1, 0.07f));
            ((RectTransform)b.transform).Stretch();
            return b;
        }

        static InputField Field(Transform parent, string placeholder, string value = "", bool multi = false, int size = 17)
        {
            var f = UIFactory.Input(parent, placeholder, size);
            ((RectTransform)f.transform).Stretch();
            if (multi)
            {
                f.lineType = InputField.LineType.MultiLineNewline;
                f.textComponent.alignment = TextAnchor.UpperLeft;
                f.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
                ((Text)f.placeholder).alignment = TextAnchor.UpperLeft;
            }
            f.text = value ?? "";
            return f;
        }

        static Text Output(Transform parent, int size = 17)
        {
            var t = UIFactory.ScrollText(parent, size, Fonts.Mono, out _);
            ((RectTransform)t.transform.parent.parent).Stretch();
            return t;
        }

        static string Esc(string s) => s?.Replace("<", "‹").Replace(">", "›") ?? "";

        static PuzzleInstance P(AppWindow w) => w.os.CurrentPuzzle;

        static string DocText(AppWindow w)
        {
            var d = w.os.currentDoc ?? P(w).docs.FirstOrDefault(x => x.kind != DocKind.Image && x.kind != DocKind.Archive);
            return d?.content ?? "";
        }

        // ---------------------------------------------------------------- Case Files

        static void Cases(AppWindow w)
        {
            var gm = GameManager.Instance;
            var avail = w.os.AvailableRiddles().ToList();
            var listArea = Area(w, 0, 0, 0.27f, 1);
            var list = UIFactory.ScrollList(listArea, out _, 4);
            ((RectTransform)list.parent.parent).Stretch();
            foreach (int i in avail)
            {
                int idx = i;
                bool solved = gm.Run.IsSolved(i);
                bool current = i == w.os.currentRiddle;
                string label = $"{(solved ? "<color=#4FBF6A><b>SOLVED</b></color>" : "<color=#E8B04A><b>OPEN</b></color>")}  <b>R{i:00}</b>\n{PuzzleFactory.Titles[i]}";
                // dark tints: buttons are drawn at double brightness, so a strong red became coral and hid the OPEN tag
                var b = UIFactory.Button(list, label, () => w.os.SelectRiddle(idx), 16, current ? new Color(0.30f, 0.07f, 0.07f, 0.55f) : new Color(1, 1, 1, 0.04f), null, TextAnchor.MiddleLeft);
                if (current) { var edge = UIFactory.Panel(b.transform, "Current", UIFactory.Green); ((RectTransform)edge.transform).Place(Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(5, 0)); edge.raycastTarget = false; }
                b.GetComponentInChildren<Text>().supportRichText = true;
                UIFactory.Height(b, 58);
            }
            if (avail.Count == 0) { Lbl(Area(w, 0.29f, 0, 1, 1), "No case files yet.", 22, UIFactory.Dim); return; }

            var p = P(w);
            var right = Area(w, 0.285f, 0, 1, 1);
            var header = UIFactory.Rect("Header", right).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), Vector2.zero);
            Lbl(header, $"<b>R{p.index:00}  {p.title.ToUpperInvariant()}</b>\n<color=#8B8A86>{p.topic}</color>", 22);

            var body = UIFactory.Rect("Body", right).Place(new Vector2(0, 0.42f), new Vector2(1, 1), Vector2.zero, new Vector2(0, -70));
            var hintsUsed = gm.Run.hintsUsed.Count(x => x == p.index);
            var sb = new StringBuilder();
            sb.AppendLine($"<i><color=#4FBF6A>{Esc(p.riddle)}</color></i>\n");
            sb.AppendLine(Esc(p.briefing) + "\n");
            sb.AppendLine($"<b>QUESTION:</b> {Esc(p.question)}\n");
            sb.AppendLine($"<color=#D9A441>TOOLS:</color> {Esc(p.toolHint)}");
            sb.AppendLine($"<color=#8B8A86>ON YOUR PC:</color> {Esc(p.externalHint)}\n");
            for (int h = 0; h < hintsUsed && h < p.hints.Length; h++) sb.AppendLine($"<color=#D9A441>HINT {h + 1}:</color> {Esc(p.hints[h])}");
            if (gm.Run.IsSolved(p.index)) sb.AppendLine($"\n<color=#4FBF6A><b>SOLVED:</b> {Esc(p.answer)}</color>\n{Esc(p.success)}");
            var txt = UIFactory.ScrollText(body, 18, Fonts.UI, out _);
            ((RectTransform)txt.transform.parent.parent).Stretch();
            txt.text = sb.ToString();

            // evidence buttons
            var ev = UIFactory.Rect("Evidence", right).Place(new Vector2(0, 0.3f), new Vector2(1, 0.42f), new Vector2(0, 6), new Vector2(0, -6));
            var hl = ev.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childForceExpandWidth = true; hl.childControlWidth = true; hl.childControlHeight = true;
            foreach (var d in p.docs)
            {
                var doc = d;
                UIFactory.Button(ev, "<b>OPEN EVIDENCE</b>\n" + d.name, () => { w.os.SelectDoc(doc); w.os.Open(doc.kind == DocKind.Archive ? "archive" : "evidence"); }, 17, new Color(0.10f, 0.28f, 0.16f, 0.6f))
                    .GetComponentInChildren<Text>().supportRichText = true;
            }

            // answer row
            var ans = UIFactory.Rect("Answer", right).Place(new Vector2(0, 0.15f), new Vector2(1, 0.3f), new Vector2(0, 6), new Vector2(0, -6));
            var input = Field(UIFactory.Rect("In", ans).Place(Vector2.zero, new Vector2(0.72f, 1), Vector2.zero, Vector2.zero), "Type your answer...", "", false, 22);
            var status = UIFactory.Label(right, carriedStatus ?? "", 17, UIFactory.Dim, Fonts.UI, TextAnchor.MiddleLeft);
            carriedStatus = null;
            ((RectTransform)status.transform).Place(new Vector2(0, 0.08f), new Vector2(1, 0.15f), Vector2.zero, Vector2.zero);
            void Submit()
            {
                if (gm.SubmitAnswer(p.index, input.text))
                {
                    AudioManager.Instance?.Play2D("success", 0.9f);
                    status.text = $"<color=#4FBF6A>CORRECT.</color> {Esc(p.success)}";
                    w.os.RefreshAll();
                }
                else if (p.CheckKey(input.text))
                {
                    // the right value, one step short: it has to be followed to a place or a person
                    AudioManager.Instance?.Play2D("notify", 0.6f);
                    status.text = $"<color=#D9A441>RIGHT TRAIL.</color> {Esc(input.text.Trim())} is the value - now find it in {Esc(p.registerDoc)} and answer with the place or person it points to.";
                }
                else
                {
                    AudioManager.Instance?.Play2D("error", 0.8f);
                    status.text = "<color=#C23B32>INCORRECT.</color> The Riddler is laughing at you. Re-examine the evidence or use a hint.";
                }
            }
            input.onEndEdit.AddListener(s => { if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame) Submit(); });
            var sub = Btn(UIFactory.Rect("Sub", ans).Place(new Vector2(0.735f, 0), Vector2.one, Vector2.zero, Vector2.zero), "SUBMIT", Submit, UIFactory.MutedRed, 20);

            // actions row
            var act = UIFactory.Rect("Actions", right).Place(Vector2.zero, new Vector2(1, 0.08f), Vector2.zero, Vector2.zero);
            var ah = act.gameObject.AddComponent<HorizontalLayoutGroup>(); ah.spacing = 6; ah.childForceExpandWidth = true; ah.childControlWidth = true; ah.childControlHeight = true;
            int allowed = gm.Settings.HintsPerRiddle;
            UIFactory.Button(act, $"HINT ({Mathf.Max(0, allowed - hintsUsed)} left)", () =>
            {
                if (hintsUsed < allowed && !gm.Run.IsSolved(p.index)) { gm.Run.hintsUsed.Add(p.index); gm.SaveRun(); }
                w.Refresh();
            }, 15);
            UIFactory.Button(act, WebBridge.IsWeb ? "DOWNLOAD EVIDENCE (.ZIP)" : "EXPORT EVIDENCE TO PC", () =>
            {
                try
                {
                    if (WebBridge.IsWeb)
                    {
                        var zip = EvidenceExporter.ExportZip(p, gm.Run.seed, out var zipName);
                        WebBridge.Download(zipName, zip, "application/zip");
                        status.text = $"<color=#4FBF6A>Downloading</color> {zipName}  - unzip it and use any tool on the files.";
                        return;
                    }
                    var dir = EvidenceExporter.Export(p, gm.Run.seed);
                    status.text = $"<color=#4FBF6A>Exported to</color> {dir}";
                    EvidenceExporter.OpenFolder(dir);
                }
                catch (Exception e) { status.text = "<color=#C23B32>Export failed:</color> " + e.Message; }
            }, 15);
            UIFactory.Button(act, WebBridge.IsWeb ? "UPLOAD ANSWER FILES" : "IMPORT ANSWER FILES", () =>
            {
                if (!WebBridge.IsWeb) { status.text = ImportAnswers(w); return; }
                status.text = "Choose your answer .json files...";
                WebBridge.PickJsonFiles(texts => { if (status) status.text = texts.Count == 0 ? "No files chosen." : ImportAnswerTexts(w, texts); });
            }, 15);
        }

        static string ImportAnswers(AppWindow w)
        {
            var gm = GameManager.Instance;
            string inbox = EvidenceExporter.InboxFolder(gm.Run.seed);
            if (!Directory.Exists(inbox)) { Directory.CreateDirectory(inbox); return $"Inbox is empty: {inbox}"; }
            var files = Directory.GetFiles(inbox, "*.json").Take(40).ToList();
            if (files.Count == 0) return $"No .json files in {inbox}";
            var texts = new System.Collections.Generic.List<string>();
            foreach (var f in files)
            {
                try { var info = new FileInfo(f); texts.Add(info.Length > 4096 ? "\u0001invalid" : File.ReadAllText(f)); }
                catch { texts.Add("\u0001invalid"); }
            }
            return ImportAnswerTexts(w, texts);
        }

        static string carriedStatus;

        static string ImportAnswerTexts(AppWindow w, System.Collections.Generic.List<string> texts)
        {
            var gm = GameManager.Instance;
            int ok = 0, bad = 0, wrongRun = 0, invalid = 0;
            foreach (var json in texts.Take(40))
            {
                if (string.IsNullOrEmpty(json) || json.StartsWith("\u0001")) { invalid++; continue; }
                var res = AnswerFiles.Validate(json, gm.Puzzles, out var parsed);
                switch (res)
                {
                    case AnswerFileResult.Correct: gm.SubmitAnswer(parsed.riddle, parsed.answer); ok++; break;
                    case AnswerFileResult.Wrong: gm.SubmitAnswer(parsed.riddle, parsed.answer); bad++; break;
                    case AnswerFileResult.WrongRun: wrongRun++; break;
                    default: invalid++; break;
                }
            }
            AudioManager.Instance?.Play2D(ok > 0 ? "success" : "error", 0.8f);
            string msg = $"Imported {Math.Min(texts.Count, 40)} file(s): <color=#4FBF6A>{ok} correct</color>, <color=#C23B32>{bad} wrong</color>, {wrongRun} from another run (ignored), {invalid} invalid.";
            carriedStatus = msg;   // the refresh rebuilds this window, and its status line with it
            w.os.RefreshAll();
            return msg;
        }

        // ---------------------------------------------------------------- Evidence viewer

        static void Evidence(AppWindow w)
        {
            var p = P(w);
            var d = w.os.currentDoc ?? p.docs[0];
            var tabs = Area(w, 0, 0.92f, 1, 1);
            var hl = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 4; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
            foreach (var doc in p.docs) { var dd = doc; UIFactory.Button(tabs, doc.name, () => w.os.SelectDoc(dd), 13, dd == d ? new Color(0.55f, 0.16f, 0.16f, 0.6f) : new Color(1, 1, 1, 0.05f)); }
            bool isText = d.kind != DocKind.Image;
            var body = Area(w, 0, isText ? 0.135f : 0, 1, 0.9f);
            if (d.kind == DocKind.Image)
            {
                var img = UIFactory.Rect("Image", body).Place(new Vector2(0.05f, 0.18f), new Vector2(0.95f, 1), Vector2.zero, Vector2.zero);
                var raw = img.gameObject.AddComponent<RawImage>();
                raw.texture = EvidenceExporter.ToTexture(d);
                var fit = img.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = d.width / (float)d.height;
                var row = UIFactory.Rect("Row", body).Place(Vector2.zero, new Vector2(1, 0.14f), Vector2.zero, Vector2.zero);
                var h2 = row.gameObject.AddComponent<HorizontalLayoutGroup>(); h2.spacing = 6; h2.childControlWidth = true; h2.childForceExpandWidth = true; h2.childControlHeight = true;
                UIFactory.Button(row, "OPEN IN EXIF INSPECTOR", () => w.os.Open("exif"), 15);
                UIFactory.Button(row, "OPEN IN STEGO LAB", () => w.os.Open("stego"), 15);
                return;
            }
            var t = Output(body, 16);
            t.text = Esc(d.content);
            var sel = SelectableText.Attach(t);

            // copy / send-to-tool: works on the highlighted text, or the whole file when nothing is highlighted
            var hint = UIFactory.Label(Area(w, 0, 0.085f, 1, 0.13f), "", 14, UIFactory.Amber, Fonts.UI, TextAnchor.MiddleLeft);
            ((RectTransform)hint.transform).Stretch();
            void Hint() => hint.text = sel.Selected != null
                ? $"Selected: \"{Short(sel.Selected)}\"  - the buttons below use the selection."
                : "Drag over the text to highlight a value (Ctrl+C copies it). With nothing highlighted, the buttons use the whole file.";
            Hint(); sel.onChanged = Hint;
            string Pick() => sel.Selected ?? d.content;
            var actions = Area(w, 0, 0, 1, 0.075f);
            var hl2 = actions.gameObject.AddComponent<HorizontalLayoutGroup>(); hl2.spacing = 5; hl2.childControlWidth = true; hl2.childForceExpandWidth = true; hl2.childControlHeight = true;
            var send = new Color(0.10f, 0.28f, 0.16f, 0.9f);
            UIFactory.Button(actions, "COPY", () =>
            {
                WebBridge.CopyText(Pick());
                hint.text = sel.Selected != null ? "Copied the selection. Paste it into any tool with Ctrl+V." : "Copied the whole file. Paste it into any tool with Ctrl+V.";
            }, 14, new Color(1, 1, 1, 0.08f));
            UIFactory.Button(actions, "TO DECODER", () => SendTo(w, "decoder", Pick()), 14, send);
            UIFactory.Button(actions, "TO CIPHER LAB", () => SendTo(w, "cipher", Pick()), 14, send);
            UIFactory.Button(actions, "TO HASH TOOL", () => SendTo(w, "hash", Pick()), 14, send);
            UIFactory.Button(actions, "TO RSA", () => SendTo(w, "rsa", Pick()), 14, send);
            UIFactory.Button(actions, "TO TIME", () => SendTo(w, "time", Pick()), 14, send);
        }

        static string Short(string s) { s = s.Replace("\n", " ").Trim(); return Esc(s.Length > 48 ? s.Substring(0, 45) + "..." : s); }

        // text handed from the Evidence Viewer to a tool; kept per tool (and per case) so a window refresh does not lose it
        static readonly System.Collections.Generic.Dictionary<string, (int riddle, string text)> sent = new System.Collections.Generic.Dictionary<string, (int, string)>();

        internal static void SendTo(AppWindow w, string tool, string text)
        {
            sent[tool] = (w.os.currentRiddle, text?.Trim() ?? "");
            AudioManager.Instance?.Play2D("click", 0.5f);
            w.os.Open(tool);
        }

        internal static string Sent(AppWindow w, string tool)
            => sent.TryGetValue(tool, out var v) && v.riddle == w.os.currentRiddle ? v.text : null;

        // ---------------------------------------------------------------- EXIF

        static void Exif(AppWindow w)
        {
            var p = P(w);
            var img = (w.os.currentDoc != null && w.os.currentDoc.kind == DocKind.Image) ? w.os.currentDoc : p.docs.FirstOrDefault(d => d.kind == DocKind.Image);
            var t = Output(Area(w, 0, 0, 1, 1), 18);
            if (img == null) { t.text = "No image evidence in this case. Open an image in the Evidence Viewer first."; return; }
            var sb = new StringBuilder($"File: {img.name}\nDimensions: {img.width} x {img.height}\n\n");
            if (img.meta.Count == 0) sb.AppendLine("No EXIF metadata found (stripped, or never written).");
            foreach (var kv in img.meta) sb.AppendLine($"{kv.Key,-20} : {Esc(kv.Value)}");
            t.text = sb.ToString();
        }

        // ---------------------------------------------------------------- Cipher lab

        static void Cipher(AppWindow w)
        {
            var input = Field(Area(w, 0, 0.56f, 1, 1), "Ciphertext...", Sent(w, "cipher") ?? DocText(w), true, 16);
            var ctl = Area(w, 0, 0.44f, 1, 0.54f);
            var output = Output(Area(w, 0, 0, 1, 0.42f), 17);
            int shift = 0;
            var shiftLabel = UIFactory.Label(ctl, "", 18, UIFactory.Amber, Fonts.Mono, TextAnchor.MiddleCenter);
            ((RectTransform)shiftLabel.transform).Place(new Vector2(0.1f, 0), new Vector2(0.24f, 1), Vector2.zero, Vector2.zero);
            void Caesar() { shiftLabel.text = $"shift {shift}"; output.text = Esc(PuzzleUtil.Caesar(input.text, -shift)); }
            Btn(UIFactory.Rect("m", ctl).Place(Vector2.zero, new Vector2(0.09f, 1), Vector2.zero, Vector2.zero), "-", () => { shift = (shift + 25) % 26; Caesar(); });
            Btn(UIFactory.Rect("p", ctl).Place(new Vector2(0.25f, 0), new Vector2(0.34f, 1), Vector2.zero, Vector2.zero), "+", () => { shift = (shift + 1) % 26; Caesar(); });
            var key = Field(UIFactory.Rect("k", ctl).Place(new Vector2(0.38f, 0), new Vector2(0.72f, 1), Vector2.zero, Vector2.zero), "Vigenere key", "");
            Btn(UIFactory.Rect("v", ctl).Place(new Vector2(0.73f, 0), Vector2.one, Vector2.zero, Vector2.zero), "VIGENERE DECRYPT", () => output.text = Esc(PuzzleUtil.Vigenere(input.text, key.text, true)), new Color(0.3f, 0.75f, 0.4f, 0.15f));
            output.text = "Caesar: use - / + to shift every letter back.\nVigenere: enter a keyword and decrypt.";
        }

        // ---------------------------------------------------------------- Decoder

        static void Decoder(AppWindow w)
        {
            var input = Field(Area(w, 0, 0.56f, 1, 1), "Paste encoded text, or highlight it in the Evidence Viewer and press TO DECODER...", Sent(w, "decoder") ?? "", true, 16);
            var ctl = Area(w, 0, 0.44f, 1, 0.54f);
            var output = Output(Area(w, 0, 0, 1, 0.42f), 17);
            var hl = ctl.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
            UIFactory.Button(ctl, "BASE64 > TEXT", () => output.text = Esc(PuzzleUtil.FromB64(input.text) ?? "(not valid Base64)"), 14);
            UIFactory.Button(ctl, "BINARY > TEXT", () => output.text = Esc(PuzzleUtil.FromBinary(input.text)), 14);
            UIFactory.Button(ctl, "HEX > TEXT", () => output.text = Esc(FromHex(input.text)), 14);
            UIFactory.Button(ctl, "TEXT > BASE64", () => output.text = PuzzleUtil.B64(input.text), 14);
            var keyF = UIFactory.Input(ctl, "XOR key (hex)", 15);
            bool inc = true;
            Button incB = null;
            incB = UIFactory.Button(ctl, "KEY +1/BYTE: ON", () => { inc = !inc; incB.GetComponentInChildren<Text>().text = "KEY +1/BYTE: " + (inc ? "ON" : "OFF"); }, 13);
            UIFactory.Button(ctl, "XOR > TEXT", () => output.text = Esc(Xor(input.text, keyF.text, inc)), 14);
            output.text = "Tip: the XOR tool reads bytes like 0x4A, 4A or 74 (decimal not supported), separated by commas or spaces.";
        }

        static string FromHex(string s)
        {
            var parts = s.Replace("0x", " ").Replace(",", " ").Replace(":", " ").Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var sb = new StringBuilder();
            foreach (var p in parts) { try { sb.Append((char)Convert.ToByte(p, 16)); } catch { sb.Append('?'); } }
            return sb.ToString();
        }

        static string Xor(string data, string keyHex, bool increment)
        {
            int key;
            try { key = Convert.ToInt32(keyHex.Replace("0x", "").Trim(), 16); } catch { return "(enter the key in hex, e.g. 3A)"; }
            var parts = data.Replace("0x", " ").Replace(",", " ").Replace("{", " ").Replace("}", " ").Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var sb = new StringBuilder(); int i = 0;
            foreach (var p in parts)
            {
                int b; try { b = Convert.ToInt32(p, 16); } catch { continue; }
                int k = increment ? key + i : key;
                sb.Append((char)((b ^ k) & 0xFF)); i++;
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- Stego lab

        static void Stego(AppWindow w)
        {
            var p = P(w);
            var img = (w.os.currentDoc != null && w.os.currentDoc.kind == DocKind.Image) ? w.os.currentDoc : p.docs.FirstOrDefault(d => d.kind == DocKind.Image);
            if (img == null) { Lbl(Area(w, 0, 0, 1, 1), "No image evidence in this case.", 20, UIFactory.Dim); return; }
            var prev = UIFactory.Rect("Prev", Area(w, 0, 0.5f, 0.45f, 1)).Stretch();
            var raw = prev.gameObject.AddComponent<RawImage>(); raw.texture = EvidenceExporter.ToTexture(img);
            var fit = prev.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = img.width / (float)img.height;
            var ctl = Area(w, 0.48f, 0.5f, 1, 1);
            var vl = ctl.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 6; vl.childControlHeight = true; vl.childForceExpandHeight = true; vl.childControlWidth = true;
            var output = Output(Area(w, 0, 0, 1, 0.47f), 18);
            int channel = 0, plane = 0;
            Text state = null;
            void Run()
            {
                state.text = $"Channel: {new[] { "RED", "GREEN", "BLUE" }[channel]}   Bit plane: {plane}{(plane == 0 ? " (LSB)" : "")}";
                output.text = "Extracted (8 bits per character, MSB first, rows from the top):\n\n" + Esc(StegoCodec.Extract(img.pixels, channel, plane, 120));
            }
            state = UIFactory.Label(ctl, "", 18, UIFactory.Amber, Fonts.Mono, TextAnchor.MiddleLeft);
            UIFactory.Button(ctl, "RED", () => { channel = 0; Run(); }, 16, new Color(0.8f, 0.2f, 0.2f, 0.3f));
            UIFactory.Button(ctl, "GREEN", () => { channel = 1; Run(); }, 16, new Color(0.2f, 0.8f, 0.3f, 0.3f));
            UIFactory.Button(ctl, "BLUE", () => { channel = 2; Run(); }, 16, new Color(0.2f, 0.4f, 0.9f, 0.3f));
            UIFactory.Button(ctl, "NEXT BIT PLANE", () => { plane = (plane + 1) % 3; Run(); }, 16);
            Run();
        }

        // ---------------------------------------------------------------- Hash tool

        static void Hash(AppWindow w)
        {
            var p = P(w);
            var list = UIFactory.ScrollList(Area(w, 0, 0.36f, 1, 1), out _, 4);
            ((RectTransform)list.parent.parent).Stretch();
            var output = Output(Area(w, 0, 0, 1, 0.14f), 16);
            foreach (var d in p.docs.Where(x => x.kind != DocKind.Archive))
            {
                var doc = d;
                var b = UIFactory.Button(list, $"SHA-256  {d.name}", () =>
                {
                    byte[] bytes = doc.kind == DocKind.Image ? EvidenceExporter.EncodeImage(doc, doc.name.EndsWith(".jpg")) : doc.Bytes;
                    output.text = $"{doc.name}\n{PuzzleUtil.Sha256Hex(bytes)}";
                }, 15, new Color(1, 1, 1, 0.04f), null, TextAnchor.MiddleLeft);
                UIFactory.Height(b, 40);
            }
            var txtRow = Area(w, 0, 0.16f, 1, 0.34f);
            var input = Field(UIFactory.Rect("i", txtRow).Place(Vector2.zero, new Vector2(0.62f, 1), new Vector2(0, 8), new Vector2(0, -8)), "Text mode: type a guess (exact, case-sensitive)", Sent(w, "hash") ?? "");
            Btn(UIFactory.Rect("b1", txtRow).Place(new Vector2(0.63f, 0), new Vector2(0.81f, 1), new Vector2(0, 8), new Vector2(0, -8)), "SHA-256 TEXT", () => output.text = $"\"{Esc(input.text)}\"\n{PuzzleUtil.Sha256Hex(input.text)}");
            Btn(UIFactory.Rect("b2", txtRow).Place(new Vector2(0.82f, 0), Vector2.one, new Vector2(0, 8), new Vector2(0, -8)), "MD5 TEXT", () => output.text = $"\"{Esc(input.text)}\"\n{PuzzleUtil.Md5Hex(input.text)}");
            output.text = "Select a file to fingerprint it, or hash typed text.";
        }

        // ---------------------------------------------------------------- RSA

        static void Rsa(AppWindow w)
        {
            var area = Area(w, 0, 0, 1, 1);
            InputField F(string ph, float y) => Field(UIFactory.Rect("f", area).Place(new Vector2(0, y), new Vector2(1, y + 0.16f), Vector2.zero, Vector2.zero), ph);
            var b = F("base (signature s or message m)", 0.82f);
            var e = F("exponent (e to verify / encrypt)", 0.63f);
            var n = F("modulus n", 0.44f);
            var got = Sent(w, "rsa");
            if (got != null) FillRsa(got, DocText(w), b, e, n);
            var output = Output(UIFactory.Rect("o", area).Place(Vector2.zero, new Vector2(1, 0.22f), Vector2.zero, Vector2.zero), 20);
            Btn(UIFactory.Rect("go", area).Place(new Vector2(0, 0.25f), new Vector2(1, 0.4f), Vector2.zero, Vector2.zero), "COMPUTE  base ^ exponent  mod  n", () =>
            {
                if (BigInteger.TryParse(b.text.Trim(), out var B) && BigInteger.TryParse(e.text.Trim(), out var E) && BigInteger.TryParse(n.text.Trim(), out var N) && N > 1 && E >= 0)
                    output.text = "result = " + BigInteger.ModPow(B, E, N);
                else output.text = "Enter whole numbers (n > 1).";
            }, UIFactory.MutedRed, 18);
        }

        /// <summary>Fills the RSA fields from evidence text: "n = .. e = .." for the key, and the signature s from the
        /// selection or, when the selection is just a key line, from the rest of the file.</summary>
        static void FillRsa(string text, string doc, InputField b, InputField e, InputField n)
        {
            var mn = Regex.Match(text, @"\bn\s*[=:]\s*(\d+)"); var me = Regex.Match(text, @"\be\s*[=:]\s*(\d+)");
            var ms = Regex.Match(text, @"(?:Signature\s+s|\bs)\s*[=:]\s*(\d+)", RegexOptions.IgnoreCase);
            if (!ms.Success && (mn.Success || me.Success)) ms = Regex.Match(doc ?? "", @"(?:Signature\s+s|\bs)\s*[=:]\s*(\d+)", RegexOptions.IgnoreCase);
            if (mn.Success || me.Success || ms.Success)
            {
                if (ms.Success) b.text = ms.Groups[1].Value;
                if (me.Success) e.text = me.Groups[1].Value;
                if (mn.Success) n.text = mn.Groups[1].Value;
                return;
            }
            // plain numbers: fill base, exponent, modulus in order
            var nums = Regex.Matches(text, @"\d+").Cast<Match>().Select(m => m.Value).ToList();
            if (nums.Count > 0) b.text = nums[0];
            if (nums.Count > 1) e.text = nums[1];
            if (nums.Count > 2) n.text = nums[2];
        }

        /// <summary>Picks the first date-time or Unix stamp out of pasted evidence text.</summary>
        internal static string FirstStamp(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var m = Regex.Match(s, @"\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}");
            if (m.Success) return m.Value;
            m = Regex.Match(s, @"\b\d{9,10}\b");
            return m.Success ? m.Value : s;
        }

        // ---------------------------------------------------------------- Time converter

        static void TimeConv(AppWindow w)
        {
            var area = Area(w, 0, 0, 1, 1);
            var input = Field(UIFactory.Rect("i", area).Place(new Vector2(0, 0.84f), Vector2.one, Vector2.zero, Vector2.zero), "e.g. 1794680000   or   2026-11-14 21:43:10");
            var gotTime = Sent(w, "time"); if (gotTime != null) input.text = FirstStamp(gotTime);
            var row = UIFactory.Rect("r", area).Place(new Vector2(0, 0.68f), new Vector2(1, 0.82f), Vector2.zero, Vector2.zero);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
            var output = Output(UIFactory.Rect("o", area).Place(Vector2.zero, new Vector2(1, 0.66f), Vector2.zero, Vector2.zero), 20);
            void Conv(double offsetHours, bool epoch)
            {
                DateTime utc;
                var s = FirstStamp(input.text.Trim());
                if (epoch) { if (!long.TryParse(s.Replace("unix", "").Trim(), out var sec)) { output.text = "Not a Unix timestamp."; return; } utc = PuzzleUtil.FromEpoch(sec); }
                else
                {
                    s = s.Replace("T", " ").Replace("Z", "");
                    if (!DateTime.TryParse(s.Length >= 19 ? s.Substring(0, 19) : s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local)) { output.text = "Use yyyy-MM-dd HH:mm:ss"; return; }
                    utc = local.AddHours(-offsetHours);
                }
                output.text = $"UTC   {utc:yyyy-MM-dd HH:mm:ss}\nPKT   {utc.AddHours(5):yyyy-MM-dd HH:mm:ss}   (UTC+5, Karachi)\nGST   {utc.AddHours(4):yyyy-MM-dd HH:mm:ss}   (UTC+4, Dubai)\nUnix  {PuzzleUtil.ToEpoch(DateTime.SpecifyKind(utc, DateTimeKind.Utc))}";
            }
            UIFactory.Button(row, "FROM UNIX", () => Conv(0, true), 15);
            UIFactory.Button(row, "FROM UTC", () => Conv(0, false), 15);
            UIFactory.Button(row, "FROM PKT (+5)", () => Conv(5, false), 15);
            UIFactory.Button(row, "FROM GST (+4)", () => Conv(4, false), 15);
            output.text = "Enter a time and choose what zone it is in.";
        }

        // ---------------------------------------------------------------- City map

        static void Map(AppWindow w)
        {
            var plot = Area(w, 0, 0, 0.55f, 1);
            UIFactory.Panel(plot, "Sea", new Color(0.05f, 0.1f, 0.14f, 1)).rectTransform.Stretch();
            double minLat = 24.79, maxLat = 24.885, minLon = 66.975, maxLon = 67.075;
            foreach (var l in KarachiLocations.All)
            {
                float x = (float)((l.lon - minLon) / (maxLon - minLon)), y = (float)((l.lat - minLat) / (maxLat - minLat));
                var dot = UIFactory.Panel(plot, l.id, l.inSaddarBlock ? UIFactory.Amber : UIFactory.Green);
                var rt = (RectTransform)dot.transform; rt.anchorMin = rt.anchorMax = new Vector2(x, y); rt.sizeDelta = new Vector2(10, 10);
                var t = UIFactory.Label(plot, l.name, 12, UIFactory.OffWhite, Fonts.UI, TextAnchor.MiddleLeft);
                var trt = (RectTransform)t.transform; trt.anchorMin = trt.anchorMax = new Vector2(x, y); trt.pivot = new Vector2(0, 0.5f); trt.anchoredPosition = new Vector2(8, 0); trt.sizeDelta = new Vector2(200, 20);
            }
            var output = Output(Area(w, 0.57f, 0, 1, 1), 15);
            var sb = new StringBuilder("LANDMARK               LAT        LON\n");
            foreach (var l in KarachiLocations.All) sb.AppendLine($"{l.name,-22} {l.lat:0.00000}  {l.lon:0.00000}");
            sb.AppendLine("\nDecimal = deg + min/60 + sec/3600\nAmber = within your patrol area tonight.");
            output.text = sb.ToString();
        }

        // ---------------------------------------------------------------- Archive explorer

        static readonly string[] Types = { "ZIP", "PNG", "JPEG", "PDF", "PE", "MP3", "TEXT" };

        static void Archive(AppWindow w)
        {
            var p = P(w);
            var doc = p.docs.FirstOrDefault(d => d.kind == DocKind.Archive);
            if (doc == null) { Lbl(Area(w, 0, 0, 1, 1), "This case has no archive evidence.", 20, UIFactory.Dim); return; }
            var list = UIFactory.ScrollList(Area(w, 0, 0.3f, 1, 1), out _, 4);
            ((RectTransform)list.parent.parent).Stretch();
            var output = Output(Area(w, 0, 0, 1, 0.28f), 16);
            output.text = "Pick a file, then OPEN AS the type its first bytes really indicate.\n" + Esc(doc.content.Split('\n').Last(x => x.StartsWith("Known")));
            foreach (var e in doc.archive)
            {
                var entry = e;
                var row = UIFactory.Rect("Row", list); UIFactory.Height(row, 44);
                var name = UIFactory.Label(row, $"{e.path}", 15, UIFactory.OffWhite, Fonts.Mono); ((RectTransform)name.transform).Place(Vector2.zero, new Vector2(0.36f, 1), new Vector2(6, 0), Vector2.zero);
                var hex = UIFactory.Label(row, PuzzleUtil.Hex(e.header), 15, UIFactory.Amber, Fonts.Mono); ((RectTransform)hex.transform).Place(new Vector2(0.36f, 0), new Vector2(0.68f, 1), Vector2.zero, Vector2.zero);
                int ti = 0;
                Button typeB = null;
                typeB = UIFactory.Button(row, "AS " + Types[0], () => { ti = (ti + 1) % Types.Length; typeB.GetComponentInChildren<Text>().text = "AS " + Types[ti]; }, 13);
                ((RectTransform)typeB.transform).Place(new Vector2(0.69f, 0), new Vector2(0.84f, 1), new Vector2(0, 3), new Vector2(0, -3));
                var open = UIFactory.Button(row, "OPEN", () =>
                {
                    string real = PuzzleGenD.TypeForHeader(entry.header);
                    if (Types[ti] == real) { output.text = $"{entry.path} opened as {real}:\n\n{Esc(entry.openedContent)}"; AudioManager.Instance?.Play2D("notify", 0.5f); }
                    else output.text = $"{entry.path}: cannot be parsed as {Types[ti]} - the header does not match that format.";
                }, 14, new Color(0.3f, 0.75f, 0.4f, 0.15f));
                ((RectTransform)open.transform).Place(new Vector2(0.85f, 0), Vector2.one, new Vector2(0, 3), new Vector2(0, -3));
            }
        }
    }
}
