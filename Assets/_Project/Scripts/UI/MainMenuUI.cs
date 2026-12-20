using System;
using System.Linq;
using Riddler.Audio;
using Riddler.Core;
using Riddler.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>Main menu: Continue, New Game, Investigation Archive, Settings, Exit.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        Transform root;
        GameObject menu, sub;
        Text title;
        float glitchT;

        public static MainMenuUI Create()
        {
            var c = UIFactory.Canvas("[MainMenu]", 200);
            var m = c.gameObject.AddComponent<MainMenuUI>();
            m.root = c.transform;
            m.Build();
            return m;
        }

        void Build()
        {
            var shade = UIFactory.Panel(root, "Shade", new Color(0, 0, 0, 0));
            ((RectTransform)shade.transform).Stretch(); shade.raycastTarget = false;
            var leftShade = UIFactory.Panel(root, "LeftShade", new Color(0, 0, 0, 0.55f));
            ((RectTransform)leftShade.transform).Place(Vector2.zero, new Vector2(0.42f, 1), Vector2.zero, Vector2.zero); leftShade.raycastTarget = false;

            var m = UIFactory.Rect("Menu", root).Box(new Vector2(0, 0.5f), new Vector2(120, -20), new Vector2(640, 860));
            menu = m.gameObject;
            var q = UIFactory.Label(m, "?", 150, new Color(0.31f, 0.75f, 0.42f, 0.9f), Fonts.Title, TextAnchor.UpperLeft, FontStyle.Bold);
            ((RectTransform)q.transform).Box(new Vector2(0, 1), new Vector2(-6, 30), new Vector2(120, 190));
            title = UIFactory.Label(m, "THE RIDDLER", 96, UIFactory.OffWhite, Fonts.Title, TextAnchor.UpperLeft);
            ((RectTransform)title.transform).Box(new Vector2(0, 1), new Vector2(80, -30), new Vector2(700, 120));
            var tag = UIFactory.Label(m, "KARACHI  -  EVERY WHY HAS A WHERE", 20, UIFactory.Dim, Fonts.UI, TextAnchor.UpperLeft);
            ((RectTransform)tag.transform).Box(new Vector2(0, 1), new Vector2(86, -150), new Vector2(600, 30));

            float y = -270;
            void B(string label, Action a, bool enabled = true)
            {
                var b = UIFactory.Button(m, label, a, 30, new Color(0, 0, 0, 0), null, TextAnchor.MiddleLeft);
                b.interactable = enabled;
                ((RectTransform)b.transform).Box(new Vector2(0, 1), new Vector2(0, y), new Vector2(520, 62));
                y -= 70;
            }
            var gm = GameManager.Instance;
            bool hasSave = SaveManager.HasRun && gm.Run.openingSeen;
            B("CONTINUE", () => gm.LoadScene(SceneIds.Prologue), hasSave);
            B("NEW GAME", () => { gm.StartNewRun(); gm.LoadScene(SceneIds.Prologue); });
            B("INVESTIGATION ARCHIVE", ShowArchive);
            B("SETTINGS", () => { menu.SetActive(false); sub = SettingsPanel.Build(root, () => { Destroy(sub); menu.SetActive(true); }); });
            if (!WebBridge.IsWeb) B("EXIT", GameManager.Quit);   // a browser tab cannot be quit from inside

            var info = UIFactory.Label(root, $"Run {gm.Run.runNumber}  |  Seed {gm.Run.seed}  |  Riddles solved {gm.Run.solvedRiddles.Count}/20\nPrototype build - character models, voices and many missions are placeholders. See Docs/DEVELOPMENT_PROGRESS.md",
                15, new Color(1, 1, 1, 0.35f), Fonts.UI, TextAnchor.LowerLeft);
            ((RectTransform)info.transform).Box(new Vector2(0, 0), new Vector2(120, 30), new Vector2(1400, 50));
        }

        void ShowArchive()
        {
            menu.SetActive(false);
            var gm = GameManager.Instance;
            var panel = UIFactory.Panel(root, "Archive", new Color(0.03f, 0.03f, 0.04f, 0.97f));
            ((RectTransform)panel.transform).Box(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 900));
            sub = panel.gameObject;
            var t = UIFactory.Label(panel.transform, "INVESTIGATION ARCHIVE", 40, UIFactory.OffWhite, Fonts.Title, TextAnchor.UpperLeft);
            ((RectTransform)t.transform).Box(new Vector2(0, 1), new Vector2(50, -36), new Vector2(900, 60));

            // left: missions
            var missions = UIFactory.ScrollList(panel.transform, out _, 2);
            ((RectTransform)missions.parent.parent).Place(new Vector2(0, 0), new Vector2(0.6f, 1), new Vector2(50, 110), new Vector2(0, -120));
            string lastChapter = null;
            foreach (var mi in MissionCatalog.All)
            {
                if (mi.chapter != lastChapter)
                {
                    lastChapter = mi.chapter;
                    var ch = UIFactory.Label(missions, mi.chapter, 17, UIFactory.MutedRed, Fonts.UI, TextAnchor.LowerLeft, FontStyle.Bold);
                    UIFactory.Height(ch, 40);
                }
                string status = mi.playable ? "<color=#4FBF6A>PLAYABLE</color>" : "<color=#8B8A86>IN DEVELOPMENT</color>";
                string riddle = mi.riddle > 0 ? (gm.Run.IsSolved(mi.riddle) ? $"  <color=#4FBF6A>R{mi.riddle:00} solved</color>" : $"  R{mi.riddle:00}") : "";
                var row = UIFactory.Label(missions, $"<b>{mi.number:00}  {mi.title}</b>   {status}{riddle}\n<color=#8B8A86>{mi.summary}</color>", 17, UIFactory.OffWhite, Fonts.UI);
                UIFactory.Height(row, 50);
            }

            // right: actions
            var right = UIFactory.Rect("Right", panel.transform).Place(new Vector2(0.62f, 0), new Vector2(1, 1), new Vector2(0, 110), new Vector2(-50, -120));
            float y = 0;
            void B(string label, string desc, Action a)
            {
                var b = UIFactory.Button(right, label, a, 22, new Color(1, 1, 1, 0.06f), null, TextAnchor.MiddleLeft);
                ((RectTransform)b.transform).Box(new Vector2(0, 1), new Vector2(0, y), new Vector2(520, 56));
                var d = UIFactory.Label(right, desc, 15, UIFactory.Dim, Fonts.UI, TextAnchor.UpperLeft);
                ((RectTransform)d.transform).Box(new Vector2(0, 1), new Vector2(0, y - 60), new Vector2(520, 50));
                y -= 128;
            }
            B("RIDDLE LAB  (ALL 20 CASES)", $"Every riddle for this run's seed ({gm.Run.seed}), with the full forensic laptop. Solutions count toward your run.", () =>
            {
                var pc = ComputerUI.Create();
                pc.AvailableRiddles = () => Enumerable.Range(1, 20);
                pc.Show(() => { });
            });
            B("CINEMATIC: THE CALL", "Mission 1 opening - Detective and Sub-Inspector Bilal.", () => PlayCinematic(SceneIds.Prologue));
            B("CINEMATIC: THE RIDDLER", "Mission 24 - the confrontation and face reveal.", () => PlayCinematic(SceneIds.Confrontation));
            B("CINEMATIC: THE CARD", "Post-story epilogue - Director Malik and the card.", () => PlayCinematic(SceneIds.JokerEnding));
            var back = UIFactory.Button(panel.transform, "BACK", () => { Destroy(sub); menu.SetActive(true); }, 24, new Color(1, 1, 1, 0.06f));
            ((RectTransform)back.transform).Box(new Vector2(1, 0), new Vector2(-50, 36), new Vector2(200, 56));
        }

        void PlayCinematic(string scene)
        {
            GameManager.Instance.CinematicPreviewRequested = true;
            GameManager.Instance.LoadScene(scene);
        }

        void Update()
        {
            glitchT -= Time.unscaledDeltaTime;
            if (glitchT <= 0)
            {
                bool g = UnityEngine.Random.value < 0.12f;
                title.rectTransform.anchoredPosition = new Vector2(80 + (g ? UnityEngine.Random.Range(-10f, 10f) : 0), -30);
                title.color = g ? (UnityEngine.Random.value < 0.5f ? UIFactory.Green : UIFactory.BrightRed) : UIFactory.OffWhite;
                glitchT = g ? 0.06f : UnityEngine.Random.Range(0.08f, 0.4f);
            }
        }
    }
}
