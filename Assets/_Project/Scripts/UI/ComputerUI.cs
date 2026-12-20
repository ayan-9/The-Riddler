using System;
using System.Collections.Generic;
using System.Linq;
using Riddler.Audio;
using Riddler.Core;
using Riddler.Puzzles;
using Riddler.Util;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>
    /// The detective's laptop: a small desktop OS (wallpaper, icons, taskbar, clock, draggable windows)
    /// hosting the case files and the forensic tools. Every puzzle can be solved entirely in here.
    /// </summary>
    public class ComputerUI : MonoBehaviour
    {
        public static ComputerUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.gameObject.activeSelf && Instance.root.activeSelf;

        public Func<IEnumerable<int>> AvailableRiddles = () => Enumerable.Range(1, 20);
        public string OsTitle = "CCR-OS  |  Sindh Police Cyber Crime Cell";

        internal GameObject root;
        internal RectTransform desktop;
        RectTransform taskbarList;
        Text clock;
        readonly Dictionary<string, AppWindow> windows = new Dictionary<string, AppWindow>();
        Action onClose;

        internal int currentRiddle = 1;
        internal EvidenceDoc currentDoc;
        public PuzzleInstance CurrentPuzzle => GameManager.Instance.Puzzles.Get(currentRiddle);

        public static ComputerUI Create()
        {
            if (Instance) return Instance;
            var c = UIFactory.Canvas("[Computer]", 400);
            var ui = c.gameObject.AddComponent<ComputerUI>();
            Instance = ui;
            ui.Build(c.transform);
            ui.root.SetActive(false);
            return ui;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build(Transform t)
        {
            var bg = UIFactory.Panel(t, "Desktop", Prim.Hex("0B0F12"));
            root = bg.gameObject;
            desktop = (RectTransform)bg.transform; desktop.Stretch();
            // wallpaper: vignette gradient + watermark
            // (a soft full-screen tint: a hard-edged box here looked like a broken window)
            var glow = UIFactory.Panel(desktop, "Glow", new Color(0.12f, 0.22f, 0.16f, 0.10f)); ((RectTransform)glow.transform).Stretch();
            glow.raycastTarget = false;
            var wm = UIFactory.Label(desktop, "?", 620, new Color(0.3f, 0.75f, 0.4f, 0.05f), Fonts.Title, TextAnchor.MiddleCenter);
            ((RectTransform)wm.transform).Stretch();
            var crest = UIFactory.Label(desktop, "SINDH POLICE\nCYBER CRIME CELL - KARACHI\nCASE 11/2026", 22, new Color(1, 1, 1, 0.15f), Fonts.UI, TextAnchor.LowerRight);
            ((RectTransform)crest.transform).Box(new Vector2(1, 0), new Vector2(-40, 70), new Vector2(600, 100));

            // desktop icons
            string[][] icons =
            {
                new[] { "cases", "CASE FILES" }, new[] { "evidence", "EVIDENCE VIEWER" }, new[] { "exif", "EXIF INSPECTOR" },
                new[] { "cipher", "CIPHER LAB" }, new[] { "decoder", "DECODER" }, new[] { "stego", "STEGO LAB" },
                new[] { "hash", "HASH TOOL" }, new[] { "rsa", "RSA CALCULATOR" }, new[] { "time", "TIME CONVERTER" },
                new[] { "map", "CITY MAP" }, new[] { "archive", "ARCHIVE EXPLORER" }
            };
            for (int i = 0; i < icons.Length; i++)
            {
                int col = i / 6, row = i % 6;
                string id = icons[i][0];
                var b = UIFactory.Button(desktop, icons[i][1], () => Open(id), 15, new Color(1, 1, 1, 0.03f));
                ((RectTransform)b.transform).Box(new Vector2(0, 1), new Vector2(24 + col * 150, -88 - row * 128), new Vector2(136, 116));   // below the SETTINGS button
                var lbl = b.GetComponentInChildren<Text>(); lbl.alignment = TextAnchor.LowerCenter;
                ((RectTransform)lbl.transform).Stretch(4, 8, 4, 0);
                var glyph = UIFactory.Label(b.transform, Glyph(id), 40, UIFactory.Green, Fonts.Mono, TextAnchor.MiddleCenter, FontStyle.Bold);
                ((RectTransform)glyph.transform).Stretch(0, 30, 0, 6);
            }

            // taskbar
            var bar = UIFactory.Panel(desktop, "Taskbar", new Color(0.02f, 0.02f, 0.03f, 0.96f));
            ((RectTransform)bar.transform).Place(Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 48));
            var os = UIFactory.Label(bar.transform, OsTitle, 16, UIFactory.Green, Fonts.Mono, TextAnchor.MiddleLeft, FontStyle.Bold);
            ((RectTransform)os.transform).Box(new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(520, 40));
            taskbarList = UIFactory.Rect("Tasks", bar.transform).Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(560, 6), new Vector2(-420, -6));
            var hl = taskbarList.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6; hl.childForceExpandWidth = false; hl.childControlWidth = false; hl.childControlHeight = true;
            clock = UIFactory.Label(bar.transform, "", 18, UIFactory.OffWhite, Fonts.Mono, TextAnchor.MiddleRight);
            ((RectTransform)clock.transform).Box(new Vector2(1, 0.5f), new Vector2(-230, 0), new Vector2(180, 40));
            var close = UIFactory.Button(bar.transform, "CLOSE LAPTOP  [L]", Close, 16, UIFactory.MutedRed);
            ((RectTransform)close.transform).Box(new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(210, 38));
        }

        static string Glyph(string id)
        {
            switch (id)
            {
                case "cases": return "[#]"; case "evidence": return "[=]"; case "exif": return "{i}"; case "cipher": return "A>D";
                case "decoder": return "01"; case "stego": return "RGB"; case "hash": return "#"; case "rsa": return "e^d";
                case "time": return "UTC"; case "map": return "+"; case "archive": return "ZIP";
            }
            return "?";
        }

        int openedFrame = -1;

        public void Show(Action closed = null, int focusRiddle = -1)
        {
            onClose = closed;
            root.SetActive(true);
            openedFrame = Time.frameCount;
            InputLock.Lock("computer", true);
            AudioManager.Instance?.Play2D("notify", 0.4f, 0.8f);
            var avail = AvailableRiddles().ToList();
            if (focusRiddle > 0) currentRiddle = focusRiddle;
            else if (!avail.Contains(currentRiddle) && avail.Count > 0) currentRiddle = avail.Last();
            Open("cases");
        }

        public void Close()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            InputLock.Unlock("computer");
            onClose?.Invoke();
        }

        void Update()
        {
            if (!root.activeSelf) return;
            clock.text = DateTime.Now.ToString("HH:mm") + "  PKT";
            var kb = Keyboard.current;
            if (kb == null || openedFrame == Time.frameCount) return;
            var sel = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            var field = sel ? sel.GetComponent<InputField>() : null;
            bool typing = field != null && field.isFocused && !field.readOnly;
            // TAB always closes (even from the answer box); L closes unless you are typing (it is a letter)
            if (kb.tabKey.wasPressedThisFrame || (kb.lKey.wasPressedThisFrame && !typing))
            {
                if (field) { field.DeactivateInputField(); EventSystem.current.SetSelectedGameObject(null); }
                Close();
            }
        }

        // ------------------------------------------------------------------ windows

        public AppWindow Open(string id)
        {
            if (windows.TryGetValue(id, out var w) && w)
            {
                w.gameObject.SetActive(true);
                w.transform.SetAsLastSibling();
                w.Refresh();
                return w;
            }
            w = AppWindow.Create(this, id);
            windows[id] = w;
            var tb = UIFactory.Button(taskbarList, w.Title, () => { w.gameObject.SetActive(true); w.transform.SetAsLastSibling(); }, 14, new Color(1, 1, 1, 0.06f));
            ((RectTransform)tb.transform).sizeDelta = new Vector2(150, 36);
            w.taskButton = tb.gameObject;
            w.Refresh();
            return w;
        }

        public void RefreshAll() { foreach (var w in windows.Values) if (w && w.gameObject.activeSelf) w.Refresh(); }

        public void SelectRiddle(int r) { currentRiddle = r; currentDoc = null; RefreshAll(); }
        public void SelectDoc(EvidenceDoc d) { currentDoc = d; RefreshAll(); }
    }

    /// <summary>A draggable OS window whose content is rebuilt by its app on Refresh().</summary>
    public class AppWindow : MonoBehaviour, IPointerDownHandler
    {
        public string Id, Title;
        internal ComputerUI os;
        internal RectTransform content;
        internal GameObject taskButton;
        Action<AppWindow> builder;

        static readonly Dictionary<string, (string title, Vector2 size)> Meta = new Dictionary<string, (string, Vector2)>
        {
            { "cases", ("Case Files", new Vector2(1180, 780)) }, { "evidence", ("Evidence Viewer", new Vector2(980, 700)) },
            { "exif", ("EXIF Inspector", new Vector2(760, 560)) }, { "cipher", ("Cipher Lab", new Vector2(900, 640)) },
            { "decoder", ("Decoder", new Vector2(900, 640)) }, { "stego", ("Stego Lab", new Vector2(860, 600)) },
            { "hash", ("Hash Tool", new Vector2(980, 620)) }, { "rsa", ("RSA Calculator", new Vector2(700, 460)) },
            { "time", ("Time Converter", new Vector2(760, 500)) }, { "map", ("City Map", new Vector2(900, 680)) },
            { "archive", ("Archive Explorer", new Vector2(1000, 640)) },
        };

        public static AppWindow Create(ComputerUI os, string id)
        {
            var meta = Meta.TryGetValue(id, out var m) ? m : (id, new Vector2(800, 600));
            var frame = UIFactory.Panel(os.desktop, "Window_" + id, Prim.Hex("15181C"));
            var rt = (RectTransform)frame.transform;
            int n = os.desktop.childCount;
            rt.Box(new Vector2(0.5f, 0.5f), new Vector2(60 + (n % 6) * 26, 20 - (n % 6) * 22), meta.Item2);
            var outline = frame.gameObject.AddComponent<Outline>(); outline.effectColor = UIFactory.Line; outline.effectDistance = new Vector2(1, -1);
            var w = frame.gameObject.AddComponent<AppWindow>();
            w.Id = id; w.Title = meta.Item1; w.os = os;
            var title = UIFactory.Panel(frame.transform, "TitleBar", Prim.Hex("20242A"));
            ((RectTransform)title.transform).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -40), Vector2.zero);
            title.gameObject.AddComponent<WindowDrag>().window = rt;
            var tl = UIFactory.Label(title.transform, meta.Item1.ToUpperInvariant(), 17, UIFactory.OffWhite, Fonts.UI, TextAnchor.MiddleLeft, FontStyle.Bold);
            ((RectTransform)tl.transform).Stretch(16, 0, 60, 0);
            var x = UIFactory.Button(title.transform, "X", () => frame.gameObject.SetActive(false), 18, UIFactory.MutedRed);
            ((RectTransform)x.transform).Box(new Vector2(1, 0.5f), new Vector2(-4, 0), new Vector2(40, 32));
            w.content = UIFactory.Rect("Content", frame.transform).Stretch(14, 14, 14, 52);
            w.builder = ComputerApps.Builder(id);
            return w;
        }

        public void Refresh()
        {
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            try { builder?.Invoke(this); }
            catch (Exception e) { Debug.LogException(e); }
        }

        public void OnPointerDown(PointerEventData e) => transform.SetAsLastSibling();
    }

    public class WindowDrag : MonoBehaviour, IDragHandler, IBeginDragHandler
    {
        public RectTransform window;
        Canvas canvas;
        public void OnBeginDrag(PointerEventData e) { canvas = GetComponentInParent<Canvas>(); window.SetAsLastSibling(); }
        public void OnDrag(PointerEventData e)
        {
            float s = canvas ? canvas.scaleFactor : 1f;
            window.anchoredPosition += e.delta / s;
        }
    }
}
