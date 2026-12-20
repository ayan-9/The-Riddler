using Riddler.Core;
using Riddler.Interaction;
using Riddler.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Riddler.Player
{
    /// <summary>Looks along the camera centre for IInteractable objects and triggers them with E.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public float range = 2.6f;
        IInteractable current;
        PlayerController pc;

        void Awake() => pc = GetComponent<PlayerController>();

        void Update()
        {
            current = null;
            if (InputLock.PlayerLocked || pc.Cam == null) { HUD.Instance?.SetPrompt(null); return; }
            var cam = pc.Cam.transform;
            float camToPlayer = Vector3.Distance(cam.position, transform.position + Vector3.up * 1.5f);
            var ray = new Ray(cam.position, cam.forward);
            if (Physics.SphereCast(ray, 0.12f, out var hit, range + camToPlayer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                // must also be within reach of the detective's body, not just the camera
                if (Vector3.Distance(hit.point, transform.position + Vector3.up) <= range)
                {
                    var i = hit.collider.GetComponentInParent<IInteractable>();
                    if (i != null && i.CanInteract) current = i;
                }
            }
            HUD.Instance?.SetPrompt(current?.Prompt);
            bool press = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
                         (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
            if (press && current != null) current.Interact(gameObject);
        }
    }
}
