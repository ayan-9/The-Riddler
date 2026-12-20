using System.Collections;
using System.Collections.Generic;
using Riddler.Characters;
using UnityEngine;

namespace Riddler.Cinematics
{
    /// <summary>
    /// Staging helpers shared by the cinematic directors: actor creation, blocking (walk / turn),
    /// prop hand-offs and standard shot framings (over-the-shoulder, close-up, two-shot, insert).
    /// </summary>
    public class CineKit
    {
        readonly MonoBehaviour host;
        readonly List<Coroutine> running = new List<Coroutine>();
        public CinematicCamera cam;

        public CineKit(MonoBehaviour host, CinematicCamera cam) { this.host = host; this.cam = cam; }

        // ------------------------------------------------------------ face lighting
        // Film lighting cheat: every framing call places a soft key light beside the camera and a
        // rim light behind the subject, so faces read clearly even in dark, moody sets.
        Light key, rim;
        public Color keyColor = new Color(1f, 0.86f, 0.72f), rimColor = new Color(0.6f, 0.72f, 1f);
        public float keyIntensity = 2.4f, rimIntensity = 1.8f;

        public void LightAt(Vector3 subject, Vector3 camPos)
        {
            if (key == null)
            {
                key = NewLight("CineKey"); rim = NewLight("CineRim");
            }
            Vector3 toCam = camPos - subject; toCam.y = 0;
            if (toCam.sqrMagnitude < 0.0001f) toCam = Vector3.forward;
            toCam.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toCam);
            key.transform.position = subject + (Quaternion.Euler(0, 35f, 0) * toCam) * 0.9f + Vector3.up * 0.35f;
            key.color = keyColor; key.intensity = keyIntensity;
            rim.transform.position = subject - toCam * 0.7f + side * 0.45f + Vector3.up * 0.45f;
            rim.color = rimColor; rim.intensity = rimIntensity;
        }

        Light NewLight(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(host.transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 2.6f; l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        public void LightsOff() { if (key) key.intensity = 0; if (rim) rim.intensity = 0; }

        public static HumanoidRig Actor(HumanoidLook look, Transform parent, Vector3 worldPos, float yaw)
        {
            var rig = HumanoidRig.Build(look, parent, Vector3.zero, yaw);
            rig.transform.position = worldPos;
            rig.transform.rotation = Quaternion.Euler(0, yaw, 0);
            rig.gameObject.AddComponent<LipSync>();
            rig.gameObject.AddComponent<HumanoidAnimator>();
            return rig;
        }

        public static HumanoidAnimator Anim(HumanoidRig r) => r.GetComponent<HumanoidAnimator>();

        /// <summary>Start a parallel action (walking while someone talks). Stopped by StopAll.</summary>
        public void Par(IEnumerator e) => running.Add(host.StartCoroutine(e));

        public void StopAll()
        {
            foreach (var c in running) if (c != null) host.StopCoroutine(c);
            running.Clear();
        }

        public static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        public static float YawTo(Transform from, Vector3 to)
        {
            var d = to - from.position; d.y = 0;
            return d.sqrMagnitude < 0.0001f ? from.eulerAngles.y : Quaternion.LookRotation(d).eulerAngles.y;
        }

        public static void Face(HumanoidRig r, Vector3 point) => r.transform.rotation = Quaternion.Euler(0, YawTo(r.transform, point), 0);

        public static IEnumerator Turn(HumanoidRig r, Vector3 point, float time)
        {
            var from = r.transform.rotation; var to = Quaternion.Euler(0, YawTo(r.transform, point), 0);
            var anim = Anim(r);
            float t = 0;
            while (t < time)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0, 1, t / time);
                r.transform.rotation = Quaternion.Slerp(from, to, u);
                if (anim) anim.speed = 0.6f * Mathf.Sin(u * Mathf.PI);   // a couple of footsteps while turning
                yield return null;
            }
            if (anim) anim.speed = 0;
        }

        /// <summary>Walk along points with natural acceleration, turning into each leg.</summary>
        public static IEnumerator Walk(HumanoidRig r, float speed, params Vector3[] points)
        {
            var anim = Anim(r);
            float cur = 0;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 target = points[i];
                bool last = i == points.Length - 1;
                while (true)
                {
                    Vector3 to = target - r.transform.position; to.y = 0;
                    float d = to.magnitude;
                    if (d < 0.06f) break;
                    float want = last ? Mathf.Min(speed, d * 2.2f + 0.25f) : speed;
                    cur = Mathf.MoveTowards(cur, want, Time.deltaTime * 3.5f);
                    var step = to.normalized * Mathf.Min(d, cur * Time.deltaTime);
                    r.transform.position += step;
                    if (to.sqrMagnitude > 0.0004f)
                        r.transform.rotation = Quaternion.Slerp(r.transform.rotation, Quaternion.LookRotation(to.normalized), 1f - Mathf.Exp(-7f * Time.deltaTime));
                    if (anim) anim.speed = cur;
                    yield return null;
                }
            }
            if (anim) anim.speed = 0;
        }

        /// <summary>Re-parent a prop into a hand (or any bone) with a local offset.</summary>
        public static void Attach(Transform prop, Transform bone, Vector3 localPos, Vector3 localEuler)
        {
            prop.SetParent(bone, false);
            prop.localPosition = localPos;
            prop.localRotation = Quaternion.Euler(localEuler);
        }

        // ------------------------------------------------------------ shot framings

        static Vector3 Eye(HumanoidRig r) => r.EyePoint;

        /// <summary>
        /// Eye height that does not move when the head bows or tilts (from the skull pivot, not the face),
        /// so a framing chosen while he looks down still holds his face when he looks up.
        /// </summary>
        static Vector3 StableEye(HumanoidRig r)
        {
            Vector3 fwd = r.transform.forward; fwd.y = 0; fwd.Normalize();
            return r.head.position + Vector3.up * (0.125f * r.look.height / 1.76f) + fwd * 0.06f;
        }

        /// <summary>Over-the-shoulder of A looking at B. side +1 = A's right shoulder.</summary>
        public void OTS(HumanoidRig a, HumanoidRig b, float side = 1f, float fov = 38f)
        {
            Vector3 ea = Eye(a), eb = Eye(b);
            Vector3 fwd = eb - ea; fwd.y = 0; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 pos = ea - fwd * 0.75f + right * side * 0.42f + Vector3.up * 0.06f;
            cam.Cut(pos, eb + Vector3.down * 0.04f, fov, Vector3.Distance(pos, eb));
            LightAt(eb, pos);
        }

        /// <summary>
        /// Where the face points, flattened, but never more than 30 degrees from the body's facing:
        /// a bowed, tilted or turned head must not swing the camera round behind the actor.
        /// </summary>
        static Vector3 FaceDir(HumanoidRig r)
        {
            Vector3 body = r.transform.forward; body.y = 0; body.Normalize();
            Vector3 head = r.head.forward; head.y = 0;
            if (head.sqrMagnitude < 0.01f) return body;
            float yaw = Mathf.Clamp(Vector3.SignedAngle(body, head.normalized, Vector3.up), -30f, 30f);
            return Quaternion.Euler(0, yaw, 0) * body;
        }

        /// <summary>Close-up on a face, from 'angle' degrees off the actor's facing.</summary>
        public void Close(HumanoidRig r, float dist = 0.9f, float angle = 20f, float height = 0f, float fov = 32f)
        {
            Vector3 e = StableEye(r);
            Vector3 dir = Quaternion.Euler(0, angle, 0) * FaceDir(r);
            Vector3 pos = e + dir * dist + Vector3.up * height;
            cam.Cut(pos, e + Vector3.down * 0.03f, fov, dist);
            LightAt(e, pos);
        }

        /// <summary>Slow push-in onto a face (the camera keeps moving while the line plays).</summary>
        public void PushIn(HumanoidRig r, float fromDist, float toDist, float angle, float time, float fov = 32f, float height = 0f)
        {
            Vector3 e = StableEye(r);
            // from the body's facing, not the head's: a bowed or turned head must not swing the camera behind him
            Vector3 dir = Quaternion.Euler(0, angle, 0) * FaceDir(r);
            cam.Move(e + dir * fromDist + Vector3.up * height, e, e + dir * toDist + Vector3.up * height * 0.6f, e, time, fov, fov - 4f);
            LightAt(e, e + dir);
        }

        /// <summary>Profile two-shot of A and B.</summary>
        public void TwoShot(HumanoidRig a, HumanoidRig b, float dist = 3.2f, float side = 1f, float fov = 40f, float height = -0.1f)
        {
            Vector3 mid = (Eye(a) + Eye(b)) * 0.5f;
            Vector3 ab = Eye(b) - Eye(a); ab.y = 0;
            Vector3 perp = Vector3.Cross(Vector3.up, ab.normalized) * side;
            Vector3 pos = mid + perp * dist + Vector3.up * height;
            cam.Cut(pos, mid + Vector3.down * 0.1f, fov, dist);
            LightAt(mid, pos);
        }
    }
}
