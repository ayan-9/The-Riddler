using Riddler.Core;
using Riddler.UI;
using UnityEngine;

namespace Riddler.Player
{
    /// <summary>Player health. Reaching zero ends the run (permadeath) through GameManager.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public float max = 100f;
        public float Current { get; private set; }
        public bool Dead { get; private set; }
        float regenDelay;

        void Awake() => Current = max;

        public void Damage(float amount, string cause)
        {
            if (Dead) return;
            Current = Mathf.Max(0, Current - amount);
            regenDelay = 6f;
            HUD.Instance?.FlashDamage();
            if (Current <= 0) Kill(cause);
        }

        public void Kill(string cause)
        {
            if (Dead) return;
            Dead = true; Current = 0;
            InputLock.Lock("death", true);
            GameManager.Instance.HandlePlayerDeath(cause);
        }

        void Update()
        {
            if (Dead) return;
            regenDelay -= Time.deltaTime;
            if (regenDelay <= 0 && Current < max) Current = Mathf.Min(max, Current + 4f * Time.deltaTime);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Developer shortcut to test the permadeath/new-seed flow before combat exists.
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame)
                Damage(1000f, "Developer test (F9)");
#endif
        }
    }
}
