using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Riddler.Cinematics
{
    /// <summary>
    /// Shot-based camera for cinematics: hard cuts, eased dolly/crane moves between two framings,
    /// slow push-ins, handheld drift, impulse shake and rack focus (URP depth of field).
    /// </summary>
    public class CinematicCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public float handheld = 0.35f;
        Vector3 basePos; Quaternion baseRot;
        float shakeAmp, shakeT, noiseT;
        Coroutine move;
        DepthOfField dof;

        void Awake()
        {
            Cam = GetComponent<Camera>();
            basePos = transform.position; baseRot = transform.rotation;
            var vol = FindAnyObjectByType<Volume>();
            if (vol && vol.profile) vol.profile.TryGet(out dof);
        }

        public void Cut(Vector3 pos, Vector3 lookAt, float fov = 40f, float focus = -1f)
        {
            if (move != null) StopCoroutine(move);
            basePos = pos; baseRot = Quaternion.LookRotation(lookAt - pos);
            Cam.fieldOfView = fov;
            Focus(focus > 0 ? focus : Vector3.Distance(pos, lookAt));
        }

        /// <summary>Eased move from framing A to framing B over time (dolly, crane, push-in, pan).</summary>
        public void Move(Vector3 fromPos, Vector3 fromLook, Vector3 toPos, Vector3 toLook, float duration,
            float fovFrom = 40f, float fovTo = 40f, bool easeIn = true)
        {
            if (move != null) StopCoroutine(move);
            move = StartCoroutine(MoveRoutine(fromPos, fromLook, toPos, toLook, duration, fovFrom, fovTo, easeIn));
        }

        /// <summary>Move from wherever the camera is now.</summary>
        public void MoveTo(Vector3 toPos, Vector3 toLook, float duration, float fovTo)
        {
            Vector3 look = basePos + baseRot * Vector3.forward * 3f;
            Move(basePos, look, toPos, toLook, duration, Cam.fieldOfView, fovTo);
        }

        IEnumerator MoveRoutine(Vector3 a, Vector3 la, Vector3 b, Vector3 lb, float d, float f0, float f1, bool easeIn)
        {
            float t = 0;
            while (t < d)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / d);
                u = easeIn ? u * u * (3f - 2f * u) : 1f - (1f - u) * (1f - u);
                basePos = Vector3.Lerp(a, b, u);
                var look = Vector3.Lerp(la, lb, u);
                baseRot = Quaternion.LookRotation(look - basePos);
                Cam.fieldOfView = Mathf.Lerp(f0, f1, u);
                Focus(Vector3.Distance(basePos, look));
                yield return null;
            }
            move = null;
        }

        public void Shake(float amplitude, float duration) { shakeAmp = amplitude; shakeT = duration; }

        public void Focus(float distance)
        {
            if (dof == null) return;
            dof.focusDistance.Override(Mathf.Max(0.3f, distance));
        }

        void LateUpdate()
        {
            noiseT += Time.deltaTime;
            Vector3 hand = new Vector3(Mathf.PerlinNoise(noiseT * 0.35f, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, noiseT * 0.3f) - 0.5f, 0) * handheld;
            Vector3 jolt = Vector3.zero;
            if (shakeT > 0)
            {
                shakeT -= Time.deltaTime;
                jolt = Random.insideUnitSphere * shakeAmp * Mathf.Clamp01(shakeT);
            }
            transform.position = basePos + jolt * 0.05f;
            transform.rotation = baseRot * Quaternion.Euler(hand.y * 1.2f + jolt.x, hand.x * 1.2f + jolt.y, jolt.z * 0.5f);
        }
    }
}
