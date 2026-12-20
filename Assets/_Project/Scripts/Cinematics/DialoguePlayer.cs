using System.Collections;
using Riddler.Audio;
using Riddler.Characters;
using Riddler.UI;
using UnityEngine;

namespace Riddler.Cinematics
{
    /// <summary>
    /// Speaks a database line through a character: plays the voice clip from the character's head
    /// (spatial, lip-synced), applies the line's facial expression and gesture, and shows the
    /// optional subtitle. Voice audio is always the primary delivery; subtitles are accessibility only.
    /// </summary>
    public static class DialoguePlayer
    {
        public static float LastLineLength { get; private set; }

        /// <summary>A voiced line spoken by a seeded character (a shop worker, a witness): their own name on the subtitle.</summary>
        public static IEnumerator SayAs(string lineId, HumanoidRig speaker, string displayName)
        {
            nameOverride = displayName;
            try { yield return Say(lineId, speaker); }
            finally { nameOverride = null; }
        }
        static string nameOverride;

        /// <summary>
        /// A line written at run time (seeded names, what a witness was told). Voiced from the pre-rendered seeded
        /// clips (<see cref="SeededVoice"/>) when <paramref name="voice"/> names a character; otherwise subtitled only.
        /// </summary>
        public static IEnumerator SayText(string displayName, string text, HumanoidRig speaker, Expression expr = Expression.Neutral, string voice = null)
        {
            var anim = speaker ? speaker.GetComponent<HumanoidAnimator>() : null;
            if (anim) { anim.expression = expr; anim.gesture = Gesture.Explain; }
            float len = Mathf.Clamp(text.Length * 0.06f, 2f, 9f);
            var clip = voice != null ? SeededVoice.Clip(voice, text) : null;
            if (clip != null)
            {
                float pitch = DialogueDatabase.Voice(voice).unityPitch;
                var src = speaker ? speaker.voice : null;
                if (src == null) src = TempSource();
                src.pitch = pitch;
                src.volume = AudioManager.BusVolume(AudioBus.Dialogue);
                src.clip = clip;
                src.Play();
                len = clip.length / Mathf.Max(0.1f, pitch) + 0.25f;
            }
            LastLineLength = len;
            CinematicUI.Instance.ShowSubtitle(displayName, text, len + 0.15f);
            yield return new WaitForSeconds(len);
            if (anim) anim.gesture = Gesture.None;
        }

        public static IEnumerator Say(string lineId, HumanoidRig speaker, bool applyFace = true, bool keepGesture = false)
        {
            var line = DialogueDatabase.Get(lineId);
            var voice = DialogueDatabase.Voice(line.character);
            var clip = DialogueDatabase.Clip(line);
            var anim = speaker ? speaker.GetComponent<HumanoidAnimator>() : null;
            if (anim && applyFace)
            {
                anim.expression = line.Expr;
                if (!keepGesture) anim.gesture = line.Gest;
            }

            float len;
            if (clip != null)
            {
                var src = speaker ? speaker.voice : null;
                if (src == null) src = TempSource();
                src.pitch = voice.unityPitch;
                src.volume = AudioManager.BusVolume(AudioBus.Dialogue);
                src.clip = clip;
                src.Play();
                len = clip.length / Mathf.Max(0.1f, voice.unityPitch);
            }
            else
            {
                // Missing voice file: the line is NOT voice acted. Show the text so the scene still reads,
                // and keep warning (see DialogueDatabase.Clip) until a recording is added.
                len = Mathf.Max(1.5f, line.text.Length * 0.065f);
            }
            LastLineLength = len;
            CinematicUI.Instance.ShowSubtitle(nameOverride ?? DialogueDatabase.DisplayName(line.character), line.text, len + 0.15f);
            yield return new WaitForSeconds(len);
            if (line.pauseAfter > 0) yield return new WaitForSeconds(line.pauseAfter);
        }

        /// <summary>Non-positional line (voice message, off-screen laugh) through a supplied source.</summary>
        public static IEnumerator SayFrom(string lineId, AudioSource src, bool subtitle = true)
        {
            var line = DialogueDatabase.Get(lineId);
            var voice = DialogueDatabase.Voice(line.character);
            var clip = DialogueDatabase.Clip(line);
            float len = Mathf.Max(1.5f, line.text.Length * 0.065f);
            if (clip != null && src != null)
            {
                src.pitch = voice.unityPitch; src.clip = clip;
                src.volume = AudioManager.BusVolume(AudioBus.Dialogue);
                src.Play();
                len = clip.length / Mathf.Max(0.1f, voice.unityPitch);
            }
            LastLineLength = len;
            if (subtitle) CinematicUI.Instance.ShowSubtitle(DialogueDatabase.DisplayName(line.character), line.text, len + 0.15f);
            yield return new WaitForSeconds(len);
            if (line.pauseAfter > 0) yield return new WaitForSeconds(line.pauseAfter);
        }

        static AudioSource temp;
        static AudioSource TempSource()
        {
            if (temp) return temp;
            var go = new GameObject("TempVoice");
            temp = go.AddComponent<AudioSource>();
            return temp;
        }
    }
}
