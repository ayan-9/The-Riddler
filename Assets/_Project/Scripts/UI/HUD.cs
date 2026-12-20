using System.Collections.Generic;
using Riddler.Audio;
using Riddler.Core;
using Riddler.Player;
using Riddler.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>In-game HUD: objective, interaction prompt, health, crosshair, evidence notifications, case progress.</summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        Text objective, objectiveTitle, prompt, progress, mode, controls;
        Image healthFill, damageFlash, crosshair;
        CanvasGroup promptGroup, rootGroup;
        RectTransform toastRoot;
        PlayerController player;
        float flash;
        readonly Queue<(string, string)> toasts = new Queue<(string, string)>();
        float toastTimer;
        CanvasGroup toastGroup; Text toastTitle, toastBody;

        public static HUD Create(PlayerController pc)
        {
            var c = UIFactory.Canvas("[HUD]", 100);
            var h = c.gameObject.AddComponent<HUD>();
            h.player = pc;
            h.Build(c.transform);
            return h;
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; GameEvents.ObjectiveChanged -= SetObjective; GameEvents.Notification -= Toast; }

        void Build(Transform root)
        {
            rootGroup = root.gameObject.AddComponent<CanvasGroup>();
            rootGroup.interactable = false; rootGroup.blocksRaycasts = false;

            // objective (top-left)
            var obj = UIFactory.Rect("Objective", root).Box(new Vector2(0, 1), new Vector2(48, -76), new Vector2(620, 120));   // below the SETTINGS button
            var bar = UIFactory.Panel(obj, "Bar", UIFactory.MutedRed); ((RectTransform)bar.transform).Place(new Vector2(0, 0.25f), new Vector2(0, 1), Vector2.zero, new Vector2(3, 0));
            objectiveTitle = UIFactory.Label(obj, "OBJECTIVE", 16, UIFactory.Dim, Fonts.UI, TextAnchor.UpperLeft, FontStyle.Bold);
            ((RectTransform)objectiveTitle.transform).Stretch(16, 0, 0, 0);
            objective = UIFactory.Label(obj, "", 25, UIFactory.OffWhite, Fonts.UI, TextAnchor.UpperLeft);
            ((RectTransform)objective.transform).Stretch(16, 0, 0, 24);
            objective.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);

            // case progress (top-right)
            progress = UIFactory.Label(root, "", 18, UIFactory.Dim, Fonts.Mono, TextAnchor.UpperRight);
            ((RectTransform)progress.transform).Box(new Vector2(1, 1), new Vector2(-44, -44), new Vector2(520, 80));

            // health (bottom-left)
            var hp = UIFactory.Rect("Health", root).Box(new Vector2(0, 0), new Vector2(48, 52), new Vector2(300, 34));
            var hpLabel = UIFactory.Label(hp, "HEALTH", 14, UIFactory.Dim, Fonts.UI, TextAnchor.UpperLeft, FontStyle.Bold);
            ((RectTransform)hpLabel.transform).Stretch(0, 14, 0, 0);
            var hpBg = UIFactory.Panel(hp, "Bg", new Color(1, 1, 1, 0.1f)); ((RectTransform)hpBg.transform).Place(Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 6));
            healthFill = UIFactory.Panel(hpBg.transform, "Fill", UIFactory.OffWhite); ((RectTransform)healthFill.transform).Stretch();
            mode = UIFactory.Label(root, "", 15, UIFactory.Dim, Fonts.Mono, TextAnchor.LowerLeft);
            ((RectTransform)mode.transform).Box(new Vector2(0, 0), new Vector2(48, 18), new Vector2(600, 24));

            controls = UIFactory.Label(root, "WASD move  SHIFT sprint  C crouch  SPACE jump  E interact  V first/third person  L laptop  ESC pause", 15, new Color(1, 1, 1, 0.35f), Fonts.UI, TextAnchor.LowerRight);
            ((RectTransform)controls.transform).Box(new Vector2(1, 0), new Vector2(-44, 18), new Vector2(1100, 24));

            // crosshair
            crosshair = UIFactory.Panel(root, "Crosshair", new Color(1, 1, 1, 0.75f));
            ((RectTransform)crosshair.transform).Box(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5, 5));

            // prompt
            var pr = UIFactory.Rect("Prompt", root).Box(new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(700, 50));
            promptGroup = pr.gameObject.AddComponent<CanvasGroup>(); promptGroup.alpha = 0;
            var key = UIFactory.Panel(pr, "Key", UIFactory.OffWhite); ((RectTransform)key.transform).Box(new Vector2(0.5f, 0.5f), new Vector2(-150, 0), new Vector2(36, 36));
            var kt = UIFactory.Label(key.transform, "E", 22, UIFactory.Charcoal, Fonts.UI, TextAnchor.MiddleCenter, FontStyle.Bold); ((RectTransform)kt.transform).Stretch();
            prompt = UIFactory.Label(pr, "", 24, UIFactory.OffWhite, Fonts.UI, TextAnchor.MiddleLeft);
            ((RectTransform)prompt.transform).Box(new Vector2(0.5f, 0.5f), new Vector2(-122 + 260, 0), new Vector2(520, 44));
            prompt.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);

            // toast (right)
            var toast = UIFactory.Panel(root, "Toast", new Color(0.05f, 0.05f, 0.06f, 0.88f));
            ((RectTransform)toast.transform).Box(new Vector2(1, 0.5f), new Vector2(-44, 120), new Vector2(440, 100));
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>(); toastGroup.alpha = 0;
            var tb = UIFactory.Panel(toast.transform, "Accent", UIFactory.Green); ((RectTransform)tb.transform).Place(Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
            toastTitle = UIFactory.Label(toast.transform, "", 16, UIFactory.Green, Fonts.UI, TextAnchor.UpperLeft, FontStyle.Bold);
            ((RectTransform)toastTitle.transform).Stretch(20, 0, 14, 12);
            toastBody = UIFactory.Label(toast.transform, "", 22, UIFactory.OffWhite, Fonts.UI, TextAnchor.UpperLeft);
            ((RectTransform)toastBody.transform).Stretch(20, 8, 14, 38);

            damageFlash = UIFactory.Panel(root, "Damage", new Color(0.6f, 0, 0, 0)); ((RectTransform)damageFlash.transform).Stretch();
            damageFlash.raycastTarget = false;

            GameEvents.ObjectiveChanged += SetObjective;
            GameEvents.Notification += Toast;
        }

        public void SetObjective(string text)
        {
            objective.text = text;
            objectiveTitle.text = string.IsNullOrEmpty(text) ? "" : "OBJECTIVE";
        }

        public void SetPrompt(string text)
        {
            if (!string.IsNullOrEmpty(text)) prompt.text = text;
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, string.IsNullOrEmpty(text) ? 0 : 1, Time.unscaledDeltaTime * 10f);
        }

        public void Toast(string title, string body) => toasts.Enqueue((title, body));

        public void FlashDamage() => flash = 0.45f;

        public void SetVisible(bool v) => rootGroup.alpha = v ? 1 : 0;

        void Update()
        {
            bool locked = InputLock.PlayerLocked;
            rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, locked ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            if (player)
            {
                var h = player.GetComponent<PlayerHealth>();
                if (h) ((RectTransform)healthFill.transform).anchorMax = new Vector2(h.Current / h.max, 1);
                mode.text = (player.Cam && player.Cam.FirstPerson ? "FIRST PERSON" : "THIRD PERSON") + (player.Crouching ? "  |  CROUCHED" : "");
            }
            if (GameManager.Exists)
            {
                var run = GameManager.Instance.Run;
                progress.text = $"CASE 11/2026  -  RUN {run.runNumber}  SEED {run.seed}\nRIDDLES SOLVED {run.solvedRiddles.Count}/20   EVIDENCE {run.evidence.Count}";
            }
            flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * 0.8f);
            damageFlash.color = new Color(0.6f, 0, 0, flash);

            if (toastTimer > 0)
            {
                toastTimer -= Time.unscaledDeltaTime;
                toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toastTimer > 0.4f ? 1 : 0, Time.unscaledDeltaTime * 4f);
            }
            else if (toasts.Count > 0)
            {
                var (t, b) = toasts.Dequeue();
                toastTitle.text = t; toastBody.text = b; toastTimer = 4.5f;
                AudioManager.Instance?.Play2D("notify", 0.6f);
            }
            else toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 0, Time.unscaledDeltaTime * 4f);
        }
    }
}
