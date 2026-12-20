using Riddler.Audio;
using Riddler.Characters;
using Riddler.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Riddler.Player
{
    /// <summary>
    /// CharacterController locomotion for the detective: walk, run (default), sprint, crouch, jump,
    /// camera-relative movement and footsteps. Reads the Input System directly (keyboard/mouse and
    /// gamepad). Rotation follows movement in third person and the camera yaw in first person/aim.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 1.7f, runSpeed = 3.4f, sprintSpeed = 5.8f, crouchSpeed = 1.3f;
        public float jumpHeight = 1.0f, gravity = -19f, turnSpeed = 12f;

        public HumanoidRig Rig { get; private set; }
        public PlayerCamera Cam { get; set; }
        public bool Sprinting { get; private set; }
        public bool Crouching { get; private set; }
        public Vector3 Velocity => velocity;

        CharacterController cc;
        HumanoidAnimator anim;
        Vector3 velocity; float vy; float stepDist;
        bool walkToggle;

        public static PlayerController Spawn(Transform parent, Vector3 pos, float yaw)
        {
            var rig = HumanoidRig.Build(CharacterCatalog.Detective(), parent, pos, yaw);
            rig.gameObject.name = "Player (Detective)";
            rig.gameObject.tag = "Player";
            rig.gameObject.layer = 2; // Ignore Raycast: camera and interaction rays pass through the player
            rig.gameObject.AddComponent<LipSync>();
            rig.gameObject.AddComponent<HumanoidAnimator>();
            var cc = rig.gameObject.AddComponent<CharacterController>();
            cc.height = 1.78f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            var pc = rig.gameObject.AddComponent<PlayerController>();
            rig.gameObject.AddComponent<PlayerInteractor>();
            rig.gameObject.AddComponent<PlayerHealth>();
            return pc;
        }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            Rig = GetComponent<HumanoidRig>();
            anim = GetComponent<HumanoidAnimator>();
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            cc.enabled = true;
            velocity = Vector3.zero; vy = 0;
            if (Cam) Cam.SnapBehind(yaw);
        }

        void Update()
        {
            var kb = Keyboard.current; var gp = Gamepad.current;
            Vector2 move = Vector2.zero;
            bool sprint = false, jump = false, crouchPressed = false;
            if (!InputLock.PlayerLocked)
            {
                if (kb != null)
                {
                    if (kb.wKey.isPressed) move.y += 1; if (kb.sKey.isPressed) move.y -= 1;
                    if (kb.dKey.isPressed) move.x += 1; if (kb.aKey.isPressed) move.x -= 1;
                    sprint |= kb.leftShiftKey.isPressed;
                    jump |= kb.spaceKey.wasPressedThisFrame;
                    crouchPressed |= kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame;
                    if (kb.capsLockKey.wasPressedThisFrame) walkToggle = !walkToggle;
                }
                if (gp != null)
                {
                    var s = gp.leftStick.ReadValue(); if (s.sqrMagnitude > 0.04f) move += s;
                    sprint |= gp.leftStickButton.isPressed;
                    jump |= gp.buttonSouth.wasPressedThisFrame;
                    crouchPressed |= gp.buttonEast.wasPressedThisFrame;
                }
            }
            move = Vector2.ClampMagnitude(move, 1f);
            if (crouchPressed) SetCrouch(!Crouching);

            float yaw = Cam ? Cam.Yaw : transform.eulerAngles.y;
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            Vector3 wish = fwd * move.y + right * move.x;

            bool aiming = Cam && Cam.Aiming;
            Sprinting = sprint && move.y > 0.3f && !Crouching && !aiming;
            float speed = Crouching ? crouchSpeed : Sprinting ? sprintSpeed : (walkToggle || aiming) ? walkSpeed : runSpeed;
            Vector3 target = wish * speed;
            float accel = cc.isGrounded ? 14f : 3f;
            velocity = Vector3.MoveTowards(velocity, target, accel * Time.deltaTime * Mathf.Max(1f, speed));

            if (cc.isGrounded)
            {
                vy = -2f;
                if (jump && !Crouching) { vy = Mathf.Sqrt(jumpHeight * -2f * gravity); }
            }
            vy += gravity * Time.deltaTime;
            cc.Move((velocity + Vector3.up * vy) * Time.deltaTime);

            // facing
            bool firstPerson = Cam && Cam.FirstPerson;
            if (firstPerson || aiming)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), 1f - Mathf.Exp(-20f * Time.deltaTime));
            else if (wish.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wish), 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

            // animation + footsteps
            var flat = new Vector3(cc.velocity.x, 0, cc.velocity.z);
            if (anim) { anim.speed = flat.magnitude; anim.crouch = Crouching; anim.aiming = aiming; }
            if (cc.isGrounded && flat.magnitude > 0.5f)
            {
                stepDist += flat.magnitude * Time.deltaTime;
                float stride = Sprinting ? 1.6f : 1.1f;
                if (stepDist > stride)
                {
                    stepDist = 0;
                    AudioManager.Play3D("footstep", transform.position, Crouching ? 0.2f : Sprinting ? 0.6f : 0.4f, 1f, 15f, Random.Range(0.85f, 1.15f));
                }
            }

            if (transform.position.y < -30f) GetComponent<PlayerHealth>()?.Kill("Fell out of the world");
        }

        void SetCrouch(bool c)
        {
            if (!c && Physics.SphereCast(transform.position + Vector3.up * 0.6f, 0.28f, Vector3.up, out _, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return; // no room to stand
            Crouching = c;
            cc.height = c ? 1.15f : 1.78f;
            cc.center = new Vector3(0, cc.height / 2f, 0);
        }
    }
}
