using System.Collections;
using Riddler.Core;
using Riddler.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>Letterbox bars, optional subtitles, title/chapter cards and the hold-to-skip prompt.</summary>
    public class CinematicUI : MonoBehaviour
    {
        static CinematicUI instance;
        public static CinematicUI Instance
        {
            get
            {
                if (instance == null) instance = Create();
                return instance;
            }
        }

        RectTransform topBar, bottomBar;
        Text subName, subLine, title, subtitleCard, skip;
        CanvasGroup subGroup, titleGroup, skipGroup;
        Image skipFill;
        float barTarget, barCur, subTimer;
        bool skipVisible;

        static CinematicUI Create()
        {
            var c = UIFactory.Canvas("[CinematicUI]", 500);
            var ui = c.gameObject.AddComponent<CinematicUI>();
            ui.Build(c.transform);
            return ui;
        }

        void Build(Transform root)
        {
            topBar = (RectTransform)UIFactory.Panel(root, "TopBar", Color.black).transform;
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1); topBar.pivot = new Vector2(0.5f, 1);
            bottomBar = (RectTransform)UIFactory.Panel(root, "BottomBar", Color.black).transform;
            bottomBar.anchorMin = new Vector2(0, 0); bottomBar.anchorMax = new Vector2(1, 0); bottomBar.pivot = new Vector2(0.5f, 0);

            var sub = UIFactory.Rect("Subtitles", root).Place(new Vector2(0.15f, 0), new Vector2(0.85f, 0), new Vector2(0, 34), new Vector2(0, 150));
            subGroup = sub.gameObject.AddComponent<CanvasGroup>(); subGroup.alpha = 0;
            subName = UIFactory.Label(sub, "", 22, UIFactory.Amber, Fonts.UI, TextAnchor.LowerCenter, FontStyle.Bold);
            ((RectTransform)subName.transform).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -26), new Vector2(0, 0));
            subLine = UIFactory.Label(sub, "", 31, UIFactory.OffWhite, Fonts.UI, TextAnchor.UpperCenter);
            ((RectTransform)subLine.transform).Stretch(0, 0, 0, 30);
            var sh = subLine.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.9f); sh.effectDistance = new Vector2(2, -2);

            var tr = UIFactory.Rect("Title", root).Stretch();
            titleGroup = tr.gameObject.AddComponent<CanvasGroup>(); titleGroup.alpha = 0;
            title = UIFactory.Label(tr, "", 120, UIFactory.OffWhite, Fonts.Title, TextAnchor.MiddleCenter);
            ((RectTransform)title.transform).Stretch(0, 60, 0, 0);
            subtitleCard = UIFactory.Label(tr, "", 26, UIFactory.Dim, Fonts.UI, TextAnchor.MiddleCenter);
            ((RectTransform)subtitleCard.transform).Stretch(0, 0, 0, 170);

            var sk = UIFactory.Rect("Skip", root).Box(new Vector2(1, 0), new Vector2(-40, 30), new Vector2(330, 36));
            skipGroup = sk.gameObject.AddComponent<CanvasGroup>(); skipGroup.alpha = 0;
            skip = UIFactory.Label(sk, "HOLD  [SPACE]  TO SKIP", 18, UIFactory.Dim, Fonts.UI, TextAnchor.MiddleRight);
            ((RectTransform)skip.transform).Stretch(0, 6, 0, 0);
            skipFill = UIFactory.Panel(sk, "Fill", UIFactory.MutedRed);
            ((RectTransform)skipFill.transform).Place(new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(0, 3));
        }

        public void Letterbox(bool on) => barTarget = on ? 0.115f : 0f;

        public void ShowSubtitle(string speaker, string text, float duration)
        {
            bool enabled = !GameManager.Exists || GameManager.Instance.Settings.subtitles;
            if (!enabled) { subGroup.alpha = 0; return; }
            subName.text = speaker;
            subLine.text = text;
            subTimer = duration;
        }

        public void ClearSubtitle() => subTimer = 0;

        public void SetSkipProgress(float p, bool visible)
        {
            skipVisible = visible;
            var r = (RectTransform)skipFill.transform;
            r.anchorMax = new Vector2(Mathf.Clamp01(p), 0);
        }

        public IEnumerator TitleCard(string big, string small, float hold, float fade = 1.6f, Font font = null, bool glitch = false)
        {
            title.text = big; subtitleCard.text = small;
            title.font = font ? font : Fonts.Title;
            title.fontSize = big.Length > 16 ? 78 : 120;
            float t = 0;
            while (t < fade) { t += Time.deltaTime; titleGroup.alpha = t / fade; if (glitch) Glitch(); yield return null; }
            titleGroup.alpha = 1;
            t = 0;
            while (t < hold) { t += Time.deltaTime; if (glitch) Glitch(); yield return null; }
            t = 0;
            while (t < fade) { t += Time.deltaTime; titleGroup.alpha = 1 - t / fade; yield return null; }
            HideTitle();
        }

        /// <summary>Instantly removes a title card (used when a cinematic is skipped mid-title).</summary>
        public void HideTitle()
        {
            titleGroup.alpha = 0;
            title.rectTransform.anchoredPosition = Vector2.zero;
            title.color = UIFactory.OffWhite;
        }

        void Glitch()
        {
            bool g = Random.value < 0.06f;
            title.rectTransform.anchoredPosition = g ? new Vector2(Random.Range(-14f, 14f), Random.Range(-3f, 3f)) : Vector2.zero;
            title.color = g ? (Random.value < 0.5f ? UIFactory.Green : UIFactory.BrightRed) : UIFactory.OffWhite;
        }

        void Update()
        {
            barCur = Mathf.Lerp(barCur, barTarget, Time.unscaledDeltaTime * 2.5f);
            float h = barCur * 1080f;
            topBar.sizeDelta = new Vector2(0, h); bottomBar.sizeDelta = new Vector2(0, h);
            skipGroup.alpha = Mathf.MoveTowards(skipGroup.alpha, skipVisible ? 1 : 0, Time.unscaledDeltaTime * 3f);
            if (subTimer > 0) { subTimer -= Time.deltaTime; subGroup.alpha = Mathf.MoveTowards(subGroup.alpha, 1, Time.unscaledDeltaTime * 6f); }
            else subGroup.alpha = Mathf.MoveTowards(subGroup.alpha, 0, Time.unscaledDeltaTime * 4f);
        }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
