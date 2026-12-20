using System;
using System.Collections;
using Riddler.Core;
using Riddler.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Riddler.Cinematics
{
    /// <summary>
    /// Runs a scripted cinematic coroutine: locks player input, shows letterbox bars, and lets the
    /// player hold Space (or gamepad South) for one second to skip to the scene's end state.
    /// </summary>
    public class CinematicRunner : MonoBehaviour
    {
        public bool IsPlaying { get; private set; }
        Coroutine routine;
        Action onSkip, onDone;
        float hold;
        bool skippable;

        public void Play(IEnumerator script, Action done, Action skip, bool canSkip = true)
        {
            onDone = done; onSkip = skip; skippable = canSkip; hold = 0;
            IsPlaying = true;
            InputLock.Lock("cinematic", false);
            CinematicUI.Instance.Letterbox(true);
            routine = StartCoroutine(Wrap(script));
        }

        IEnumerator Wrap(IEnumerator script)
        {
            yield return script;
            Finish(false);
        }

        void Update()
        {
            if (!IsPlaying || !skippable) return;
            bool pressed = (Keyboard.current != null && (Keyboard.current.spaceKey.isPressed || Keyboard.current.escapeKey.isPressed))
                           || (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
            hold = pressed ? hold + Time.unscaledDeltaTime : Mathf.Max(0, hold - Time.unscaledDeltaTime * 2f);
            CinematicUI.Instance.SetSkipProgress(hold / 1f, hold > 0.01f);   // prompt appears once the player starts holding
            if (hold >= 1f) Finish(true);
        }

        /// <summary>Skip to the end state (same as holding the skip key).</summary>
        public void Skip() { if (IsPlaying && skippable) Finish(true); }

        void Finish(bool skipped)
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            foreach (var src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (src.gameObject.name == "Head" || src.gameObject.name == "TempVoice") src.Stop();
            CinematicUI.Instance.ClearSubtitle();
            CinematicUI.Instance.SetSkipProgress(0, false);
            CinematicUI.Instance.Letterbox(false);
            if (skipped) CinematicUI.Instance.HideTitle();
            InputLock.Unlock("cinematic");
            if (skipped) onSkip?.Invoke();
            onDone?.Invoke();
        }
    }
}
