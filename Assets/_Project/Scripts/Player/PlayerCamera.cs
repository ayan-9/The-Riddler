using Riddler.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Riddler.Player
{
    /// <summary>
    /// Gameplay camera with third-person (over-the-shoulder orbit, wall collision, aim zoom) and
    /// first-person (head-mounted, head hidden, subtle bob) modes. V toggles with a smooth blend.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        public PlayerController target;
        public float tpsDistance = 2.7f, aimDistance = 1.25f, shoulder = 0.5f, minPitch = -70f, maxPitch = 75f;
        public bool FirstPerson { get; private set; }
        public bool Aiming { get; private set; }
        public float Yaw => yaw;

        Camera cam;
        float yaw, pitch = 8f, blend, dist, bobT;
        float baseFov = 62f;

        void Awake() { cam = GetComponent<Camera>(); dist = tpsDistance; }

        public void Attach(PlayerController pc)
        {
            target = pc; pc.Cam = this;
            yaw = pc.transform.eulerAngles.y;
            if (GameManager.Exists) baseFov = GameManager.Instance.Settings.fieldOfView;
            LateUpdate();
        }

        public void SnapBehind(float newYaw) { yaw = newYaw; pitch = 8f; }

        public void SetFirstPerson(bool fp)
        {
            FirstPerson = fp;
            if (target && target.Rig) target.Rig.SetHeadVisible(!fp);
        }

        void LateUpdate()
        {
            if (!target) return;
            float sens = GameManager.Exists ? GameManager.Instance.Settings.mouseSensitivity : 1f;
            bool invert = GameManager.Exists && GameManager.Instance.Settings.invertY;
            if (!InputLock.PlayerLocked)
            {
                Vector2 look = Vector2.zero;
                if (Mouse.current != null) look += Mouse.current.delta.ReadValue() * 0.09f * sens;
                if (Gamepad.current != null) look += Gamepad.current.rightStick.ReadValue() * 160f * Time.deltaTime * sens;
                yaw += look.x;
                pitch += invert ? look.y : -look.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

                if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) SetFirstPerson(!FirstPerson);
                if (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame) SetFirstPerson(!FirstPerson);
                Aiming = (Mouse.current != null && Mouse.current.rightButton.isPressed) ||
                         (Gamepad.current != null && Gamepad.current.leftTrigger.isPressed);
            }
            else Aiming = false;

            blend = Mathf.MoveTowards(blend, FirstPerson ? 1f : 0f, Time.deltaTime * 4f);
            float eased = blend * blend * (3 - 2 * blend);
            var rot = Quaternion.Euler(pitch, yaw, 0);

            // third person
            float crouchDrop = target.Crouching ? 0.5f : 0f;
            Vector3 pivot = target.transform.position + Vector3.up * (1.62f - crouchDrop);
            float wantDist = Aiming ? aimDistance : tpsDistance;
            Vector3 side = rot * Vector3.right * (Aiming ? shoulder * 1.2f : shoulder);
            Vector3 dir = rot * Vector3.back;
            Vector3 start = pivot + side * 0.9f;
            float allowed = wantDist;
            if (Physics.SphereCast(pivot, 0.18f, (start - pivot).normalized, out var sideHit, side.magnitude + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                start = pivot + (start - pivot).normalized * Mathf.Max(0, sideHit.distance - 0.1f);
            if (Physics.SphereCast(start, 0.2f, dir, out var hit, wantDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0.3f, hit.distance - 0.05f);
            dist = allowed < dist ? allowed : Mathf.Lerp(dist, allowed, Time.deltaTime * 5f);   // snap in, ease out
            Vector3 tpsPos = start + dir * dist;

            // first person
            Vector3 eye = target.Rig ? target.Rig.EyePoint : pivot;
            var flatV = new Vector3(target.Velocity.x, 0, target.Velocity.z).magnitude;
            bobT += Time.deltaTime * flatV * 2.2f;
            Vector3 bob = (rot * Vector3.up) * Mathf.Sin(bobT * 2f) * 0.025f * Mathf.Clamp01(flatV / 3f)
                        + (rot * Vector3.right) * Mathf.Cos(bobT) * 0.02f * Mathf.Clamp01(flatV / 3f);
            Vector3 fpsPos = eye + rot * Vector3.forward * 0.08f + bob;

            transform.position = Vector3.Lerp(tpsPos, fpsPos, eased);
            transform.rotation = rot;
            float fov = baseFov + (target.Sprinting ? 6f : 0f) - (Aiming ? 14f : 0f) + eased * 8f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, Time.deltaTime * 8f);
            cam.nearClipPlane = Mathf.Lerp(0.1f, 0.03f, eased);
        }
    }
}
