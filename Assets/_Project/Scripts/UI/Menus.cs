using System;
using Riddler.Audio;
using Riddler.Core;
using Riddler.Util;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>
    /// The one settings panel (main menu, pause menu and the top-left SETTINGS button all open it).
    /// Tabs: AUDIO, LIGHTING, GAME. Every control applies live and is saved.
    /// </summary>
    public static class SettingsPanel
    {
        public static GameObject Build(Transform parent, Action onBack, int startTab = 0)
        {
            var panel = UIFactory.Panel(parent, "Settings", new Color(0.03f, 0.03f, 0.04f, 0.96f));
            ((RectTransform)panel.transform).Box(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 860));
            var s = GameManager.Instance.Settings;
            var title = UIFactory.Label(panel.transform, "SETTINGS", 40, UIFactory.OffWhite, Fonts.Title, TextAnchor.UpperLeft);
            ((RectTransform)title.transform).Box(new Vector2(0, 1), new Vector2(50, -34), new Vector2(600, 60));

            var pages = new GameObject[3];
            var tabs = new Button[3];
            string[] names = { "AUDIO", "LIGHTING", "GAME" };
            void Show(int i)
            {
                for (int k = 0; k < 3; k++)
                {
                    pages[k].SetActive(k == i);
                    tabs[k].GetComponent<Image>().color = k == i ? new Color(0.55f, 0.12f, 0.12f, 0.9f) : new Color(1, 1, 1, 0.06f);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                tabs[i] = UIFactory.Button(panel.transform, names[i], () => Show(k), 22, new Color(1, 1, 1, 0.06f));
                ((RectTransform)tabs[i].transform).Box(new Vector2(0, 1), new Vector2(50 + i * 200, -110), new Vector2(190, 48));
                pages[i] = UIFactory.Rect(names[i], panel.transform).Stretch(0, 0, 0, 180).gameObject;
            }

            float y = 0; Transform page = null;
            void Row(string label, Func<Transform, RectTransform> control)
            {
                var l = UIFactory.Label(page, label, 24, UIFactory.Dim, Fonts.UI);
                ((RectTransform)l.transform).Box(new Vector2(0, 1), new Vector2(50, y), new Vector2(330, 44));
                var holder = UIFactory.Rect("Ctl", page).Box(new Vector2(0, 1), new Vector2(400, y), new Vector2(480, 44));
                var c = control(holder); c.Stretch();
                y -= 62;
            }
            void Note(string text)
            {
                var n = UIFactory.Label(page, text, 18, new Color(1, 1, 1, 0.4f), Fonts.UI, TextAnchor.UpperLeft);
                ((RectTransform)n.transform).Box(new Vector2(0, 1), new Vector2(50, y - 6), new Vector2(860, 80));
            }
            RectTransform Cycle(Transform h, string[] options, int value, Action<int> set)
            {
                int v = value; Button b = null;
                b = UIFactory.Button(h, options[v], () => { v = (v + 1) % options.Length; b.GetComponentInChildren<Text>().text = options[v]; set(v); }, 24, new Color(1, 1, 1, 0.06f));
                return (RectTransform)b.transform;
            }
            RectTransform Slide(Transform h, float min, float max, float v, Action<float> set)
                => (RectTransform)UIFactory.Slider(h, min, max, v, x => { set(x); GameEvents.RaiseSettingsChanged(); }).transform;
            void Apply() => GameManager.Instance.ApplySettings();

            // ---- AUDIO
            page = pages[0].transform; y = 0;
            Row("Master volume", h => Slide(h, 0, 1, s.masterVolume, v => { s.masterVolume = v; AudioListener.volume = v; }));
            Row("Music", h => Slide(h, 0, 1, s.musicVolume, v => s.musicVolume = v));
            Row("Dialogue / voices", h => Slide(h, 0, 1, s.dialogueVolume, v => s.dialogueVolume = v));
            Row("Sound effects", h => Slide(h, 0, 1, s.sfxVolume, v => s.sfxVolume = v));
            Row("Rain, traffic, city", h => Slide(h, 0, 1, s.ambienceVolume, v => s.ambienceVolume = v));
            Row("Subtitles", h => (RectTransform)UIFactory.Toggle(h, s.subtitles, v => { s.subtitles = v; Apply(); }).transform);
            Note("To replace a sound or a voice line with your own recording: in Unity choose\nThe Riddler > Audio Library and drag an audio clip into its slot.");

            // ---- LIGHTING
            page = pages[1].transform; y = 0;
            Slider bright = null, amb = null, lamps = null, vig = null;
            Row("Brightness", h => { var r = Slide(h, -1f, 2f, s.brightness, v => s.brightness = v); bright = r.GetComponent<Slider>(); return r; });
            Row("Room fill light", h => { var r = Slide(h, 0.3f, 3f, s.ambientLight, v => s.ambientLight = v); amb = r.GetComponent<Slider>(); return r; });
            Row("Lamps and lights", h => { var r = Slide(h, 0.2f, 3f, s.lampIntensity, v => s.lampIntensity = v); lamps = r.GetComponent<Slider>(); return r; });
            Row("Dark screen edges", h => { var r = Slide(h, 0f, 0.6f, s.vignette, v => s.vignette = v); vig = r.GetComponent<Slider>(); return r; });
            Row("Film grain", h => (RectTransform)UIFactory.Toggle(h, s.filmGrain, v => { s.filmGrain = v; GameEvents.RaiseSettingsChanged(); }).transform);
            Row("", h =>
            {
                var b = UIFactory.Button(h, "RESET LIGHTING", () =>
                {
                    var d = new GameSettings();
                    bright.value = d.brightness; amb.value = d.ambientLight; lamps.value = d.lampIntensity; vig.value = d.vignette;
                }, 22, new Color(1, 1, 1, 0.06f));
                return (RectTransform)b.transform;
            });
            Note("Changes show immediately: close this panel to look at the scene.\nThe same values are on the [Game Settings] object in the Hierarchy while playing.");

            // ---- GAME
            page = pages[2].transform; y = 0;
            Row("Graphics quality", h => Cycle(h, new[] { "LOW", "MEDIUM", "HIGH" }, (int)s.quality, v => { s.quality = (QualityTier)v; Apply(); }));
            Row("Difficulty", h => Cycle(h, new[] { "STORY (3 hints)", "DETECTIVE (2 hints)", "HARDBOILED (1 hint)" }, (int)s.difficulty, v => { s.difficulty = (Difficulty)v; Apply(); }));
            Row("Mouse sensitivity", h => Slide(h, 0.2f, 3f, s.mouseSensitivity, v => s.mouseSensitivity = v));
            Row("Field of view", h => Slide(h, 50f, 85f, s.fieldOfView, v => s.fieldOfView = v));
            Row("Invert mouse Y", h => (RectTransform)UIFactory.Toggle(h, s.invertY, v => s.invertY = v).transform);

            Show(Mathf.Clamp(startTab, 0, 2));
            var back = UIFactory.Button(panel.transform, "DONE", () => { Apply(); onBack(); }, 26, new Color(1, 1, 1, 0.06f));
            ((RectTransform)back.transform).Box(new Vector2(1, 0), new Vector2(-50, 36), new Vector2(200, 56));
            return panel.gameObject;
        }
    }

    /// <summary>
    /// Always-available SETTINGS button in the top-left corner of every scene (also F1). F10 hides it and the HUD.
    /// Opens the settings panel over the game without leaving the scene.
    /// </summary>
    public class QuickSettings : MonoBehaviour
    {
        GameObject button, overlay;
        public static bool IsOpen { get; private set; }
        public static int ClosedFrame { get; private set; } = -1;
        /// <summary>F10 toggles a clean screen (no HUD, no settings button) for recording trailer footage.</summary>
        public static bool CleanScreen;
        float hudCheck;
        float prevTimeScale = 1f;

        public static QuickSettings Create(Transform persistentParent)
        {
            var c = UIFactory.Canvas("[Settings Button]", 950, persistentParent);
            var q = c.gameObject.AddComponent<QuickSettings>();
            q.Build(c.transform);
            return q;
        }

        void Build(Transform t)
        {
            var b = UIFactory.Button(t, "", Open, 18, new Color(0, 0, 0, 0.45f));
            ((RectTransform)b.transform).Box(new Vector2(0, 1), new Vector2(18, -14), new Vector2(150, 40));
            button = b.gameObject;
            // three-bar icon + label
            for (int i = 0; i < 3; i++)
            {
                var bar = UIFactory.Panel(b.transform, "Icon", UIFactory.OffWhite);
                ((RectTransform)bar.transform).Box(new Vector2(0, 0.5f), new Vector2(12, 7 - i * 7), new Vector2(18, 3));
                bar.raycastTarget = false;
            }
            var l = UIFactory.Label(b.transform, "SETTINGS", 17, UIFactory.OffWhite, Fonts.UI, TextAnchor.MiddleLeft, FontStyle.Bold);
            ((RectTransform)l.transform).Stretch(40, 0, 0, 0); l.raycastTarget = false;
        }

        void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            var bg = UIFactory.Panel(transform, "Dim", new Color(0, 0, 0, 0.55f)); ((RectTransform)bg.transform).Stretch();
            overlay = bg.gameObject;
            SettingsPanel.Build(bg.transform, Close);
            button.SetActive(false);
            InputLock.Lock("quicksettings", true);
            prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (overlay) Destroy(overlay);
            button.SetActive(true);
            InputLock.Unlock("quicksettings");
            Time.timeScale = prevTimeScale;
            ClosedFrame = Time.frameCount;
        }

        void Update()
        {
            var kb = Keyboard.current; if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) { if (IsOpen) Close(); else Open(); }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame) Close();
            // F10: clean screen for recording footage (hides this button, the HUD and the main menu panel)
            if (kb.f10Key.wasPressedThisFrame) { CleanScreen = !CleanScreen; hudCheck = 0f; }
            hudCheck -= Time.unscaledDeltaTime;
            if (hudCheck <= 0f)
            {
                hudCheck = 0.5f;
                foreach (var n in new[] { "[HUD]", "[MainMenu]" })
                {
                    var go = GameObject.Find(n);
                    if (go && go.TryGetComponent<Canvas>(out var hc)) hc.enabled = !CleanScreen;
                }
            }
            // hidden while the screen is faded to black (loading, title cards)
            var gm = GameManager.Exists ? GameManager.Instance : null;
            bool show = !IsOpen && !CleanScreen && !(gm != null && gm.IsLoading);
            if (button.activeSelf != show) button.SetActive(show);
        }
    }

    /// <summary>ESC pause menu during gameplay.</summary>
    public class PauseMenu : MonoBehaviour
    {
        GameObject root, main, settings;
        bool open;

        public static PauseMenu Create()
        {
            var c = UIFactory.Canvas("[Pause]", 300);
            var p = c.gameObject.AddComponent<PauseMenu>();
            p.Build(c.transform);
            return p;
        }

        void Build(Transform t)
        {
            var bg = UIFactory.Panel(t, "Dim", new Color(0, 0, 0, 0.75f)); ((RectTransform)bg.transform).Stretch();
            root = bg.gameObject;
            var m = UIFactory.Rect("Main", bg.transform).Box(new Vector2(0, 0.5f), new Vector2(140, 0), new Vector2(520, 520));
            main = m.gameObject;
            var title = UIFactory.Label(m, "PAUSED", 56, UIFactory.OffWhite, Fonts.Title, TextAnchor.UpperLeft);
            ((RectTransform)title.transform).Box(new Vector2(0, 1), Vector2.zero, new Vector2(500, 80));
            float y = -120;
            void B(string label, Action a) { var b = UIFactory.Button(m, label, a, 28, new Color(0, 0, 0, 0), null, TextAnchor.MiddleLeft); ((RectTransform)b.transform).Box(new Vector2(0, 1), new Vector2(0, y), new Vector2(460, 56)); y -= 64; }
            B("RESUME", () => Toggle(false));
            B("SETTINGS", () => { main.SetActive(false); settings = SettingsPanel.Build(root.transform, () => { Destroy(settings); main.SetActive(true); }); });
            B("MAIN MENU", () => { Toggle(false); GameManager.Instance.SaveRun(); GameManager.Instance.LoadScene(SceneIds.MainMenu); });
            if (!WebBridge.IsWeb) B("QUIT TO DESKTOP", () => { GameManager.Instance.SaveRun(); GameManager.Quit(); });
            root.SetActive(false);
        }

        public void Toggle(bool o)
        {
            open = o;
            root.SetActive(o);
            if (!o && settings) { Destroy(settings); main.SetActive(true); }
            Time.timeScale = o ? 0f : 1f;
            AudioListener.pause = o;
            if (o) InputLock.Lock("pause", true); else InputLock.Unlock("pause");
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !QuickSettings.IsOpen && QuickSettings.ClosedFrame != Time.frameCount)
            {
                if (open) Toggle(false);
                else if (!InputLock.PlayerLocked) Toggle(true);
            }
        }

        void OnDestroy() { Time.timeScale = 1f; AudioListener.pause = false; }
    }

    /// <summary>Permadeath screen with a run summary.</summary>
    public static class DeathScreenUI
    {
        public static void Show(RunState run, string cause, Action newRun, Action menu)
        {
            var c = UIFactory.Canvas("[Death]", 900);
            var bg = UIFactory.Panel(c.transform, "Bg", new Color(0.04f, 0, 0, 0.94f)); ((RectTransform)bg.transform).Stretch();
            var t = UIFactory.Label(bg.transform, "THE INVESTIGATION ENDS HERE", 64, UIFactory.BrightRed, Fonts.Title, TextAnchor.MiddleCenter);
            ((RectTransform)t.transform).Box(new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1600, 100));
            var mins = Mathf.FloorToInt(run.playTimeSeconds / 60f);
            var summary =
$@"Cause: {cause}

RUN {run.runNumber}   -   SEED {run.seed}
Riddles solved: {run.solvedRiddles.Count} / 20
Evidence collected: {run.evidence.Count}
Wrong answers: {run.wrongAnswers}
Time in the field: {mins} min

Every riddle, key, password and location will change in the next run.";
            var s = UIFactory.Label(bg.transform, summary, 28, UIFactory.OffWhite, Fonts.UI, TextAnchor.MiddleCenter);
            ((RectTransform)s.transform).Box(new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1200, 400));
            var b1 = UIFactory.Button(bg.transform, "BEGIN A NEW RUN", () => { UnityEngine.Object.Destroy(c.gameObject); InputLock.Reset(); newRun(); }, 28, new Color(1, 1, 1, 0.07f));
            ((RectTransform)b1.transform).Box(new Vector2(0.5f, 0.5f), new Vector2(-180, -300), new Vector2(330, 64));
            var b2 = UIFactory.Button(bg.transform, "MAIN MENU", () => { UnityEngine.Object.Destroy(c.gameObject); InputLock.Reset(); menu(); }, 28, new Color(1, 1, 1, 0.07f));
            ((RectTransform)b2.transform).Box(new Vector2(0.5f, 0.5f), new Vector2(180, -300), new Vector2(330, 64));
            AudioManager.Instance?.PlayMusic("music_suspense", 0.6f);
            AudioManager.Instance?.Play2D("heartbeat", 1f);
        }
    }
}
