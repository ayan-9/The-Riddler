using System;
using System.Collections;
using Riddler.Audio;
using Riddler.Characters;
using Riddler.Core;
using Riddler.Player;
using Riddler.UI;
using Riddler.Util;
using UnityEngine;

namespace Riddler.Missions
{
    /// <summary>
    /// The detective's backpack and the laptop he carries in it once riddle 1 is solved.
    /// [L] takes the laptop out: he reaches over his shoulder, sets it on the nearest table, counter or ledge
    /// within reach (or holds it on his forearm when there is nothing), opens the lid, and the laptop screen
    /// comes up. Closing the laptop plays it in reverse.
    /// </summary>
    public class LaptopCarry : MonoBehaviour
    {
        public const string Lock = "laptop";

        PlayerController player;
        HumanoidRig rig;
        HumanoidAnimator anim;
        Transform laptop, lid, backpack;
        public bool Busy { get; private set; }
        /// <summary>Where the laptop was last put down (null when held). For tests and screenshots.</summary>
        public Vector3? LastSurfacePoint { get; private set; }
        public string LastSurfaceName { get; private set; }
        string candidate, clutter;
        /// <summary>Why each nearby object was not used (diagnostics).</summary>
        public System.Text.StringBuilder Why { get; private set; }
        public Transform Laptop => laptop;
        /// <summary>A preferred resting place (the desk laptop's spot at home): used when he is beside it.</summary>
        public Transform homeSpot;

        public static LaptopCarry Create(PlayerController player)
        {
            var c = player.gameObject.AddComponent<LaptopCarry>();
            c.player = player;
            c.rig = player.Rig;
            c.anim = player.Rig.GetComponent<HumanoidAnimator>();
            c.BuildBackpack();
            c.BuildLaptop();
            return c;
        }

        // ================================================================== models

        void BuildBackpack()
        {
            var chest = rig.chest;
            // the back of the torso: half the depth of the outermost layer on the chest
            float back = 0.13f;
            foreach (var n in new[] { "CoatBody", "JacketBody", "Ribcage" })
            {
                var t = chest.Find(n);
                if (t) { back = Mathf.Max(back, t.localScale.z * 0.5f); break; }
            }
            // khaki canvas with dark straps: reads against his dark coat at night
            var canvas = MatLib.Lit(Prim.Hex("7A6A48"), 0.2f);
            var trim = MatLib.Lit(Prim.Hex("3A3024"), 0.3f);
            var zip = MatLib.Lit(Prim.Hex("A8A8A0"), 0.8f, 0.9f);
            backpack = Prim.Group("Backpack", chest, new Vector3(0, 0.03f, -(back + 0.075f)));
            Prim.Box("Body", backpack, new Vector3(0, -0.03f, 0), new Vector3(0.3f, 0.36f, 0.15f), canvas, false);
            Prim.Capsule("Top", backpack, new Vector3(0, 0.15f, 0), new Vector3(0.3f, 0.09f, 0.15f), canvas, false, new Vector3(0, 0, 90));
            Prim.Box("Base", backpack, new Vector3(0, -0.21f, 0), new Vector3(0.31f, 0.03f, 0.16f), trim, false);
            Prim.Box("FrontPocket", backpack, new Vector3(0, -0.1f, -0.085f), new Vector3(0.24f, 0.17f, 0.05f), trim, false);
            Prim.Box("PocketZip", backpack, new Vector3(0, -0.015f, -0.111f), new Vector3(0.22f, 0.008f, 0.004f), zip, false);
            Prim.Box("MainZip", backpack, new Vector3(0, 0.15f, -0.075f), new Vector3(0.24f, 0.008f, 0.004f), zip, false, new Vector3(-30, 0, 0));
            Prim.Box("Handle", backpack, new Vector3(0, 0.235f, 0.01f), new Vector3(0.09f, 0.02f, 0.025f), trim, false);
            // shoulder straps: over the shoulder and down the front of the chest
            foreach (float sx in new[] { -1f, 1f })
            {
                Prim.Box("StrapTop", chest, new Vector3(sx * 0.085f, 0.235f, -0.02f), new Vector3(0.05f, 0.025f, back * 2f + 0.02f), trim, false);
                Prim.Box("StrapFront", chest, new Vector3(sx * 0.09f, 0.1f, back + 0.012f), new Vector3(0.05f, 0.26f, 0.015f), trim, false, new Vector3(0, 0, sx * -6f));
                Prim.Box("StrapBack", chest, new Vector3(sx * 0.1f, 0.08f, -(back + 0.005f)), new Vector3(0.045f, 0.3f, 0.012f), trim, false);
            }
        }

        void BuildLaptop()
        {
            // same proportions as the desk laptop: hinge at the back (+z), the user sits on the -z side
            var shell = MatLib.Lit(Prim.Hex("1A1A1C"), 0.6f, 0.5f);
            laptop = Prim.Group("CarriedLaptop", transform, Vector3.zero);
            Prim.Box("Base", laptop, new Vector3(0, 0.01f, 0), new Vector3(0.36f, 0.02f, 0.25f), shell, false);
            Prim.Box("Keys", laptop, new Vector3(0, 0.0205f, -0.01f), new Vector3(0.3f, 0.002f, 0.12f), MatLib.Lit(Prim.Hex("2A2A2E"), 0.4f), false);
            lid = Prim.Group("Lid", laptop, new Vector3(0, 0.02f, 0.12f));
            Prim.Box("LidShell", lid, new Vector3(0, 0, 0.125f), new Vector3(0.36f, 0.012f, 0.25f), shell, false);
            Prim.Box("Screen", lid, new Vector3(0, 0.007f, 0.125f), new Vector3(0.32f, 0.002f, 0.21f), MatLib.Emissive(Prim.Hex("0E1A12"), Prim.Hex("3FAE5A"), 0.6f), false);
            SetLid(0f);
            laptop.gameObject.SetActive(false);
        }

        /// <summary>0 = closed, 1 = open (the desk laptop's angle).</summary>
        void SetLid(float open) => lid.localRotation = Quaternion.Euler(Mathf.Lerp(-180f, -75f, open), 0, 0);

        // ================================================================== finding a surface

        /// <summary>
        /// The nearest flat top at table height within reach in front of or beside the detective:
        /// tables, counters, desks, crates, walls and car bonnets all qualify. Returns false when there is none.
        /// </summary>
        public bool FindSurface(out Vector3 point, out float yaw)
        {
            point = default; yaw = 0;
            Vector3 feet = transform.position;
            float best = float.MaxValue;
            Why = new System.Text.StringBuilder();
            foreach (var col in Physics.OverlapSphere(feet + Vector3.up * 0.8f, 1.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (col.transform.IsChildOf(transform) || col.attachedRigidbody && !col.attachedRigidbody.isKinematic) continue;
                var b = col.bounds;
                float top = b.max.y - feet.y;
                string nm = (col.transform.parent ? col.transform.parent.name + "/" : "") + col.name;
                if (top < 0.6f || top > 1.25f) { Why.Append($"{nm}: height {top:0.00}; "); continue; }   // table/counter height: not chair seats or steps
                Vector3 footprint = col is BoxCollider bx ? Vector3.Scale(bx.size, bx.transform.lossyScale) : b.size;
                if (footprint.x < 0.34f || footprint.z < 0.34f) { Why.Append($"{nm}: small; "); continue; }
                // the spot on the top nearest the detective, kept 0.17 m in from the edges (in the box's own,
                // possibly rotated, frame; other shapes use their world bounds)
                Vector3 p;
                if (col is BoxCollider box)
                {
                    var t = box.transform;
                    Vector3 half = Vector3.Scale(box.size, t.lossyScale) * 0.5f;
                    Vector3 local = Quaternion.Inverse(t.rotation) * (feet - t.TransformPoint(box.center));
                    float ix = Mathf.Max(0, half.x - 0.17f), iz = Mathf.Max(0, half.z - 0.17f);
                    local = new Vector3(Mathf.Clamp(local.x, -ix, ix), half.y, Mathf.Clamp(local.z, -iz, iz));
                    p = t.TransformPoint(box.center) + t.rotation * local;
                    // not in his belly: at least 0.42 m out, sliding further onto the top (away from him)
                    Vector3 away = p - feet; away.y = 0;
                    if (away.magnitude < 0.42f)
                    {
                        Vector3 dir = away.sqrMagnitude > 0.0004f ? away.normalized : new Vector3(transform.forward.x, 0, transform.forward.z).normalized;
                        Vector3 l2 = Quaternion.Inverse(t.rotation) * (p + dir * (0.42f - away.magnitude) - t.TransformPoint(box.center));
                        if (Mathf.Abs(l2.x) > ix + 0.001f || Mathf.Abs(l2.z) > iz + 0.001f) { Why.Append($"{nm}: too close, no room; "); continue; }
                        p = t.TransformPoint(box.center) + t.rotation * new Vector3(l2.x, half.y, l2.z);
                    }
                    if (Mathf.Abs(Vector3.Dot(t.up, Vector3.up)) < 0.95f) { Why.Append($"{nm}: tilted; "); continue; }
                }
                else p = new Vector3(Mathf.Clamp(feet.x, b.min.x + 0.17f, b.max.x - 0.17f), b.max.y, Mathf.Clamp(feet.z, b.min.z + 0.17f, b.max.z - 0.17f));
                Vector3 flat = p - feet; flat.y = 0;
                float d = flat.magnitude;
                if (d > 1.15f || d < 0.05f) { Why.Append($"{nm}: distance {d:0.00}; "); continue; }
                // really the top of this object, with nothing on it
                if (!Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var hit, 0.7f, ~0, QueryTriggerInteraction.Ignore) || hit.collider != col) { Why.Append($"{nm}: ray hit {(hit.collider ? hit.collider.name : "nothing")}; "); continue; }
                if (hit.normal.y < 0.9f) continue;
                if (Cluttered(hit.point)) { Why.Append($"{nm}: cluttered by {clutter}; "); continue; }
                // table height is the most natural; something in front beats something behind him
                float behind = Vector3.Angle(transform.forward, flat) / 180f;
                float score = d + Mathf.Abs(top - 0.8f) * 0.8f + behind * 0.6f;
                if (score < best) { best = score; point = hit.point; yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg; candidate = col.transform.parent ? col.transform.parent.name + "/" + col.name : col.name; }
            }
            return best < float.MaxValue;
        }

        /// <summary>Anything already standing where the laptop would go (his own body does not count).</summary>
        bool Cluttered(Vector3 p)
        {
            foreach (var c in Physics.OverlapBox(p + Vector3.up * 0.16f, new Vector3(0.17f, 0.13f, 0.14f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(transform)) { clutter = c.name; return true; }
            return false;
        }

        // ================================================================== take out / put away

        /// <summary>
        /// Take the laptop out of the backpack, set it up, open the laptop screen, and put it away when it closes.
        /// </summary>
        public void Use(ComputerUI computer, int focus, Action closed = null)
        {
            if (Busy) return;
            StartCoroutine(UseRoutine(computer, focus, closed));
        }

        IEnumerator UseRoutine(ComputerUI computer, int focus, Action closed)
        {
            Busy = true;
            InputLock.Lock(Lock, false);
            bool onSurface = FindSurface(out var spot, out var yaw);
            if (homeSpot)
            {
                Vector3 h = homeSpot.position - transform.position; h.y = 0;
                if (h.magnitude < 1.1f && Mathf.Abs(homeSpot.position.y - transform.position.y - 0.8f) < 0.3f)
                { onSurface = true; spot = homeSpot.position; yaw = Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg; candidate = "home"; }
            }
            LastSurfacePoint = onSurface ? spot : (Vector3?)null;
            LastSurfaceName = onSurface ? candidate : null;
            if (onSurface) player.Teleport(transform.position, yaw);   // turn to face it

            // 1. reach over the shoulder and pull it out of the backpack
            anim.gesture = Gesture.ReachBack;
            yield return Wait(0.45f);
            laptop.gameObject.SetActive(true);
            SetLid(0);
            CineKitAttach(laptop, rig.rHand, new Vector3(0, -0.06f, 0.02f), new Vector3(0, 90, 90));
            AudioManager.Instance?.Play2D("click", 0.35f, 0.6f);
            yield return Wait(0.25f);

            // 2. bring it round to the front and set it down (or onto the forearm)
            anim.gesture = onSurface ? Gesture.Type : Gesture.HoldLaptop;
            laptop.SetParent(null, true);
            Vector3 fromP = laptop.position; Quaternion fromR = laptop.rotation;
            Vector3 toP; Quaternion toR;
            Vector3 fwd = transform.forward; fwd.y = 0; fwd.Normalize();
            if (onSurface) { toP = spot + Vector3.up * 0.002f; toR = LastSurfaceName == "home" ? homeSpot.rotation : Quaternion.LookRotation(fwd); }
            else { toP = transform.position + fwd * 0.36f + Vector3.up * (1.02f * rig.look.height / 1.76f); toR = Quaternion.LookRotation(fwd) * Quaternion.Euler(-12, 0, 0); }
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
            {
                float e = Mathf.SmoothStep(0, 1, t);
                laptop.SetPositionAndRotation(Vector3.Lerp(fromP, toP, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.08f, Quaternion.Slerp(fromR, toR, e));
                yield return null;
            }
            laptop.SetPositionAndRotation(toP, toR);
            if (!onSurface) laptop.SetParent(transform, true);   // held: it moves with him

            // 3. lift the lid
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.4f) { SetLid(Mathf.SmoothStep(0, 1, t)); yield return null; }
            SetLid(1);
            anim.lookPoint = lid.TransformPoint(new Vector3(0, 0, 0.12f));
            AudioManager.Instance?.Play2D("notify", 0.4f, 0.8f);
            yield return Wait(0.2f);

            // 4. the laptop screen; wait for it to close
            bool open = true;
            computer.Show(() => open = false, focus);
            while (open) yield return null;

            // 5. close the lid, back over the shoulder into the backpack
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.3f) { SetLid(1 - Mathf.SmoothStep(0, 1, t)); yield return null; }
            SetLid(0);
            anim.lookPoint = null;
            anim.gesture = Gesture.ReachBack;
            fromP = laptop.position; fromR = laptop.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f)
            {
                float e = Mathf.SmoothStep(0, 1, t);
                Vector3 hand = rig.rHand.position;
                laptop.SetPositionAndRotation(Vector3.Lerp(fromP, hand, e), Quaternion.Slerp(fromR, rig.rHand.rotation * Quaternion.Euler(0, 90, 90), e));
                yield return null;
            }
            laptop.gameObject.SetActive(false);
            laptop.SetParent(transform, false);
            AudioManager.Instance?.Play2D("click", 0.3f, 0.5f);
            yield return Wait(0.25f);
            anim.gesture = Gesture.None;
            InputLock.Unlock(Lock);
            Busy = false;
            closed?.Invoke();
        }

        /// <summary>
        /// After riddle 1: close the desk laptop, pick it up and slide it into the backpack.
        /// </summary>
        public IEnumerator PackFromDesk(Transform deskLaptop)
        {
            Busy = true;
            InputLock.Lock(Lock, false);
            // he is where he used it: just turn to the desk
            Vector3 look = deskLaptop.position - transform.position; look.y = 0;
            if (look.sqrMagnitude > 0.01f) player.Teleport(transform.position, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            // our laptop takes the desk laptop's place, lid open
            laptop.gameObject.SetActive(true);
            laptop.SetParent(null, true);
            laptop.SetPositionAndRotation(deskLaptop.position, deskLaptop.rotation);
            SetLid(1);
            deskLaptop.gameObject.SetActive(false);
            anim.gesture = Gesture.Type;
            anim.lookPoint = laptop.position;
            yield return Wait(0.5f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f) { SetLid(1 - Mathf.SmoothStep(0, 1, t)); yield return null; }
            SetLid(0);
            AudioManager.Instance?.Play2D("click", 0.4f, 0.6f);
            yield return Wait(0.3f);
            // up from the desk and over the shoulder
            anim.gesture = Gesture.Reach;
            yield return Wait(0.35f);
            anim.gesture = Gesture.ReachBack;
            anim.lookPoint = null;
            Vector3 fromP = laptop.position; Quaternion fromR = laptop.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
            {
                float e = Mathf.SmoothStep(0, 1, t);
                laptop.SetPositionAndRotation(Vector3.Lerp(fromP, rig.rHand.position, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.1f,
                    Quaternion.Slerp(fromR, rig.rHand.rotation * Quaternion.Euler(0, 90, 90), e));
                yield return null;
            }
            laptop.gameObject.SetActive(false);
            laptop.SetParent(transform, false);
            AudioManager.Instance?.Play2D("click", 0.35f, 0.5f);
            yield return Wait(0.35f);
            anim.gesture = Gesture.None;
            InputLock.Unlock(Lock);
            Busy = false;
        }

        static void CineKitAttach(Transform prop, Transform bone, Vector3 pos, Vector3 euler) => Riddler.Cinematics.CineKit.Attach(prop, bone, pos, euler);

        // the laptop screen pauses nothing, but tests run fast: keep waits on game time
        static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        void OnDisable() { if (Busy) { InputLock.Unlock(Lock); Busy = false; } }
    }
}
