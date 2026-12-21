using System.Collections.Generic;
using UnityEngine;

namespace Riddler.Characters
{
    public enum Gesture
    {
        None, Explain, Point, Shrug, HeadDown, HandsOnHead, FistsClenched, Reach, HoldUp, OpenBag,
        Restrained, Laugh, ArmsCrossed, PalmOut, HandOnChest, TouchPhoto, Salute, Clap, Cheer, Ride,
        ReachBack, Type, HoldLaptop, Phone
    }

    public enum Expression { Neutral, Sad, Grief, Angry, Rage, Shocked, Manic, Smirk, Determined, Tired }

    /// <summary>
    /// Procedural body + face animation for HumanoidRig: walk/run cycle, idle breathing and weight
    /// shift, sitting, blended gesture poses, head/eye look-at, blinking, brow/eyelid expressions and
    /// jaw movement driven by LipSync.
    /// </summary>
    [RequireComponent(typeof(HumanoidRig))]
    public class HumanoidAnimator : MonoBehaviour
    {
        public float speed;                 // m/s, set by controller
        public bool crouch;
        public bool sitting;
        public bool aiming;
        public Gesture gesture = Gesture.None;
        public Expression expression = Expression.Neutral;
        public Transform lookTarget;
        public Vector3? lookPoint;
        public float lookWeight = 1f;
        public float gestureBlendSpeed = 3.5f;
        public float shake;                 // emotional trembling 0..1 (rage, sobbing)

        HumanoidRig rig;
        LipSync lip;
        float phase, blinkTimer, blinkT = 1f, idleT;
        float talkT, talkW, accent, prevOpen;
        Quaternion headCur = Quaternion.identity, neckCur = Quaternion.identity;
        Vector2 pupilCur;
        readonly Dictionary<Transform, Quaternion> cur = new Dictionary<Transform, Quaternion>();
        float sitW, crouchW;
        Vector3 browL, browR; float lidOpen = 1f; float mouthSmile;

        struct Pose
        {
            public Vector3 lu, lf, ru, rf, spine, head, lh, rh;
        }

        void Awake()
        {
            rig = GetComponent<HumanoidRig>();
            // every speaking character gets lip sync: shop workers, witnesses and drop victims were built
            // without one, so their mouths stayed shut while their voice played
            lip = GetComponent<LipSync>();
            if (!lip && rig) lip = gameObject.AddComponent<LipSync>();
            blinkTimer = Random.Range(1f, 4f);
            idleT = Random.Range(0f, 10f);
        }

        static Pose GetPose(Gesture g)
        {
            var p = new Pose { lu = new Vector3(0, 0, -7), ru = new Vector3(0, 0, 7), lf = new Vector3(-8, 0, 0), rf = new Vector3(-8, 0, 0) };
            switch (g)
            {
                case Gesture.Explain: p.ru = new Vector3(-30, 0, 14); p.rf = new Vector3(-55, -25, 0); p.rh = new Vector3(0, 0, 70); p.lf = new Vector3(-15, 0, 0); break;
                case Gesture.Point: p.ru = new Vector3(-82, 8, 6); p.rf = new Vector3(-6, 0, 0); break;
                case Gesture.Shrug: p.lu = new Vector3(-12, 0, -26); p.ru = new Vector3(-12, 0, 26); p.lf = new Vector3(-75, 20, 0); p.rf = new Vector3(-75, -20, 0); p.head = new Vector3(0, 0, 8); break;
                case Gesture.HeadDown: p.head = new Vector3(28, 0, 0); p.spine = new Vector3(8, 0, 0); break;
                case Gesture.HandsOnHead: p.lu = new Vector3(-145, 0, -32); p.ru = new Vector3(-145, 0, 32); p.lf = new Vector3(-110, 0, 0); p.rf = new Vector3(-110, 0, 0); p.head = new Vector3(18, 0, 0); p.spine = new Vector3(14, 0, 0); break;
                case Gesture.FistsClenched: p.lu = new Vector3(-8, 0, -14); p.ru = new Vector3(-8, 0, 14); p.lf = new Vector3(-45, 0, 0); p.rf = new Vector3(-45, 0, 0); p.spine = new Vector3(8, 0, 0); p.head = new Vector3(-4, 0, 0); break;
                case Gesture.Reach: p.ru = new Vector3(-62, 0, 6); p.rf = new Vector3(-20, 0, 0); p.spine = new Vector3(14, 0, 0); p.head = new Vector3(12, 0, 0); break;
                case Gesture.HoldUp: p.ru = new Vector3(-50, 0, 16); p.rf = new Vector3(-85, -15, 0); p.rh = new Vector3(-10, 0, 0); p.head = new Vector3(14, -6, 0); break;
                case Gesture.OpenBag: p.lu = new Vector3(-48, 0, -8); p.ru = new Vector3(-48, 0, 8); p.lf = new Vector3(-45, 15, 0); p.rf = new Vector3(-45, -15, 0); p.spine = new Vector3(10, 0, 0); p.head = new Vector3(22, 0, 0); break;
                case Gesture.Restrained: p.lu = new Vector3(28, 0, -14); p.ru = new Vector3(28, 0, 14); p.lf = new Vector3(-35, -30, 0); p.rf = new Vector3(-35, 30, 0); break;
                case Gesture.Laugh: p.head = new Vector3(-22, 0, 0); p.spine = new Vector3(-8, 0, 0); p.lu = new Vector3(6, 0, -12); p.ru = new Vector3(6, 0, 12); break;
                case Gesture.ArmsCrossed: p.lu = new Vector3(-22, 0, 8); p.ru = new Vector3(-22, 0, -8); p.lf = new Vector3(-100, 55, 0); p.rf = new Vector3(-100, -55, 0); break;
                case Gesture.PalmOut: p.ru = new Vector3(-48, 0, 10); p.rf = new Vector3(-62, 0, 0); p.rh = new Vector3(-60, 0, 0); break;
                case Gesture.HandOnChest: p.ru = new Vector3(-30, 0, -4); p.rf = new Vector3(-108, -50, 0); break;
                case Gesture.TouchPhoto: p.ru = new Vector3(-48, 0, 4); p.rf = new Vector3(-38, 0, 0); p.head = new Vector3(26, 0, 0); p.spine = new Vector3(12, 0, 0); break;
                case Gesture.Salute: p.ru = new Vector3(-80, 0, 70); p.rf = new Vector3(-120, 0, 0); break;
                case Gesture.Clap: p.lu = new Vector3(-42, 0, -6); p.ru = new Vector3(-42, 0, 6); p.lf = new Vector3(-62, 40, 0); p.rf = new Vector3(-62, -40, 0); p.head = new Vector3(-4, 0, 0); break;
                case Gesture.Cheer: p.lu = new Vector3(-160, 0, -28); p.ru = new Vector3(-160, 0, 28); p.lf = new Vector3(-20, 0, 0); p.rf = new Vector3(-20, 0, 0); p.head = new Vector3(-14, 0, 0); p.spine = new Vector3(-6, 0, 0); break;
                // a phone held to the right ear
                case Gesture.Phone: p.ru = new Vector3(-80, 0, 62); p.rf = new Vector3(-128, 0, 0); p.head = new Vector3(4, -8, 6); break;   // the salute arm, hand at the ear
                // right hand over the shoulder into the backpack
                case Gesture.ReachBack: p.ru = new Vector3(-150, 0, 24); p.rf = new Vector3(-125, 0, 0); p.rh = new Vector3(0, 0, -20); p.head = new Vector3(4, 28, 0); p.spine = new Vector3(-4, 12, 0); break;
                // both hands on a keyboard in front, eyes on the screen
                case Gesture.Type: p.lu = new Vector3(-18, 0, -8); p.ru = new Vector3(-18, 0, 8); p.lf = new Vector3(-68, 16, 0); p.rf = new Vector3(-68, -16, 0); p.head = new Vector3(24, 0, 0); p.spine = new Vector3(18, 0, 0); break;
                // laptop resting on the left forearm, right hand on the keys
                case Gesture.HoldLaptop: p.lu = new Vector3(-24, 0, -10); p.lf = new Vector3(-92, 34, 0); p.ru = new Vector3(-30, 0, 8); p.rf = new Vector3(-76, -30, 0); p.head = new Vector3(26, 0, 0); p.spine = new Vector3(6, 0, 0); break;
                case Gesture.Ride: p.lu = new Vector3(-62, 0, -18); p.ru = new Vector3(-62, 0, 18); p.lf = new Vector3(-22, 0, 0); p.rf = new Vector3(-22, 0, 0); p.spine = new Vector3(18, 0, 0); p.head = new Vector3(-12, 0, 0); break;
            }
            return p;
        }

        void Blend(Transform t, Quaternion target, float k)
        {
            if (!t) return;
            if (!cur.TryGetValue(t, out var q)) q = Quaternion.identity;
            q = Quaternion.Slerp(q, target, k);
            cur[t] = q;
            t.localRotation = q;
        }

        void LateUpdate()
        {
            if (!rig || !rig.hips) return;
            float dt = Time.deltaTime;
            idleT += dt;
            float k = 1f - Mathf.Exp(-gestureBlendSpeed * dt);
            sitW = Mathf.MoveTowards(sitW, sitting ? 1 : 0, dt * 2.5f);
            crouchW = Mathf.MoveTowards(crouchW, crouch ? 1 : 0, dt * 5f);

            // ---------------- locomotion
            float spd = sitting ? 0f : speed;
            float runW = Mathf.Clamp01((spd - 2f) / 3f);
            float stride = Mathf.Lerp(1.15f, 1.9f, runW);
            phase += spd / stride * Mathf.PI * dt;
            float moveW = Mathf.Clamp01(spd / 1.2f);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float legAmp = Mathf.Lerp(28f, 48f, runW) * moveW;
            float armAmp = Mathf.Lerp(22f, 55f, runW) * moveW;

            var pose = GetPose(gesture);
            if (gesture == Gesture.Clap)
            {
                // hands meet and part, three claps a second
                float clap = Mathf.Abs(Mathf.Sin(idleT * 9.4f)) * 22f;
                pose.lf.y += clap; pose.rf.y -= clap;
            }
            else if (gesture == Gesture.Cheer)
            {
                float pump = Mathf.Sin(idleT * 6f) * 12f;
                pose.lu.x += pump; pose.ru.x -= pump;
            }
            float breath = Mathf.Sin(idleT * 1.6f) * 1.2f;
            float sway = Mathf.Sin(idleT * 0.45f) * 1.5f;
            Vector3 tremble = shake > 0 ? new Vector3(Mathf.PerlinNoise(idleT * 9, 1) - 0.5f, Mathf.PerlinNoise(idleT * 9, 2) - 0.5f, 0) * shake * 6f : Vector3.zero;

            // hips & spine
            float bob = Mathf.Abs(s) * 0.035f * moveW * (1 + runW);
            float sitDrop = sitW * (rig.hipHeight - 0.5f);
            float crouchDrop = crouchW * 0.32f;
            rig.hips.localPosition = new Vector3(0, rig.hipHeight - bob - sitDrop - crouchDrop, sitW * -0.05f);
            Blend(rig.hips, Quaternion.Euler(0, s * 6f * moveW, sway * (1 - moveW) * 0.5f), 0.5f);
            float lean = runW * 12f + crouchW * 18f;
            Blend(rig.spine, Quaternion.Euler(pose.spine + new Vector3(lean + breath * 0.5f, -s * 5f * moveW, 0)), k);
            Blend(rig.chest, Quaternion.Euler(breath, -s * 4f * moveW, 0) * Quaternion.Euler(tremble * 0.5f), 0.5f);

            // arms: gesture pose + swing
            float swingW = gesture == Gesture.None ? 1f : 0.15f;
            var luT = Quaternion.Euler(pose.lu + new Vector3(s * armAmp * swingW, 0, 0) + tremble);
            var ruT = Quaternion.Euler(pose.ru + new Vector3(-s * armAmp * swingW, 0, 0) - tremble);
            var lfT = Quaternion.Euler(pose.lf + new Vector3(-Mathf.Max(0, s) * armAmp * 0.6f * swingW - runW * 60f * swingW, 0, 0));
            var rfT = Quaternion.Euler(pose.rf + new Vector3(-Mathf.Max(0, -s) * armAmp * 0.6f * swingW - runW * 60f * swingW, 0, 0));
            if (aiming && gesture == Gesture.None)
            {
                ruT = Quaternion.Euler(-85, 0, 4); rfT = Quaternion.Euler(-5, 0, 0);
                luT = Quaternion.Euler(-75, 0, 32); lfT = Quaternion.Euler(-30, 40, 0);
            }
            Blend(rig.lUpperArm, luT, k); Blend(rig.rUpperArm, ruT, k);
            Blend(rig.lForeArm, lfT, k); Blend(rig.rForeArm, rfT, k);
            Blend(rig.lHand, Quaternion.Euler(pose.lh), k); Blend(rig.rHand, Quaternion.Euler(pose.rh), k);

            // legs
            float lThigh = -s * legAmp, rThigh = s * legAmp;
            float lKnee = Mathf.Max(0, c) * legAmp * 1.4f + 4, rKnee = Mathf.Max(0, -c) * legAmp * 1.4f + 4;
            lThigh = Mathf.Lerp(lThigh, -88f, sitW) - crouchW * 55f; rThigh = Mathf.Lerp(rThigh, -88f, sitW) - crouchW * 55f;
            lKnee = Mathf.Lerp(lKnee, 88f, sitW) + crouchW * 100f; rKnee = Mathf.Lerp(rKnee, 88f, sitW) + crouchW * 100f;
            Blend(rig.lThigh, Quaternion.Euler(lThigh, 0, sitW * -4f), 0.6f);
            Blend(rig.rThigh, Quaternion.Euler(rThigh, 0, sitW * 4f), 0.6f);
            Blend(rig.lShin, Quaternion.Euler(lKnee, 0, 0), 0.6f);
            Blend(rig.rShin, Quaternion.Euler(rKnee, 0, 0), 0.6f);
            Blend(rig.lFoot, Quaternion.Euler(-lThigh * 0.2f - (lKnee - 4) * 0.3f * (1 - sitW) - crouchW * 40f, 0, 0), 0.6f);
            Blend(rig.rFoot, Quaternion.Euler(-rThigh * 0.2f - (rKnee - 4) * 0.3f * (1 - sitW) - crouchW * 40f, 0, 0), 0.6f);

            // ---------------- head & eyes
            Quaternion lookQ = Quaternion.identity; Vector2 pupil = Vector2.zero;
            Vector3? target = lookTarget ? lookTarget.position : lookPoint;
            if (target.HasValue && lookWeight > 0.01f && rig.neck.parent)
            {
                Vector3 dir = rig.neck.parent.InverseTransformDirection(target.Value - rig.head.position);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
                float cy = Mathf.Clamp(yaw, -75f, 75f), cp = Mathf.Clamp(pitch, -40f, 45f);
                lookQ = Quaternion.Euler(cp * lookWeight, cy * lookWeight, 0);
                pupil = new Vector2(Mathf.Clamp((yaw - cy) / 20f + yaw / 120f, -1, 1), Mathf.Clamp(-(pitch - cp) / 20f - pitch / 120f, -1, 1));
            }
            // speaking: people move their head while they talk - small nods on stressed syllables,
            // a slow drift side to side, and brows that lift with emphasis
            float open = lip ? lip.Open : 0f;
            talkW = Mathf.MoveTowards(talkW, open > 0.04f ? 1f : 0f, dt * (open > 0.04f ? 3f : 0.8f));
            talkT += dt;
            float rise = open - prevOpen; prevOpen = open;
            if (rise > 0.12f) accent = Mathf.Min(1f, accent + rise * 2.5f);   // syllable onset
            accent = Mathf.MoveTowards(accent, 0f, dt * 3.5f);
            float agitated = expression == Expression.Rage || expression == Expression.Angry || expression == Expression.Manic ? 1.8f : 1f;
            var talkHead = new Vector3(
                (accent * 3.2f + Mathf.Sin(talkT * 1.9f) * 1.1f) * agitated,
                Mathf.Sin(talkT * 0.83f) * 3.2f + Mathf.Sin(talkT * 2.7f) * 0.8f * agitated,
                Mathf.Sin(talkT * 0.61f + 1f) * 1.8f) * talkW;
            var gestureHead = Quaternion.Euler(pose.head + tremble * 0.6f + talkHead);
            float hk = 1f - Mathf.Exp(-6f * dt);
            neckCur = Quaternion.Slerp(neckCur, Quaternion.Slerp(Quaternion.identity, lookQ, 0.4f), hk);
            headCur = Quaternion.Slerp(headCur, Quaternion.Slerp(Quaternion.identity, lookQ, 0.6f) * gestureHead, hk);
            rig.neck.localRotation = neckCur;
            rig.head.localRotation = headCur;
            pupilCur = Vector2.Lerp(pupilCur, pupil, hk * 2f);
            float px = pupilCur.x * 0.006f, py = pupilCur.y * 0.004f;
            if (rig.lPupil) { rig.lPupil.localPosition = new Vector3(px, py, rig.lPupil.localPosition.z); rig.rPupil.localPosition = new Vector3(px, py, rig.rPupil.localPosition.z); }

            // ---------------- face
            Vector3 bL, bR; float lid, smile;
            switch (expression)
            {
                case Expression.Sad: bL = new Vector3(0, 0, -14); bR = new Vector3(0, 0, 14); lid = 0.75f; smile = -0.4f; break;
                case Expression.Grief: bL = new Vector3(0, 0, -24); bR = new Vector3(0, 0, 24); lid = 0.55f; smile = -0.8f; break;
                case Expression.Angry: bL = new Vector3(0, 0, 16); bR = new Vector3(0, 0, -16); lid = 0.8f; smile = -0.3f; break;
                case Expression.Rage: bL = new Vector3(0, 0, 26); bR = new Vector3(0, 0, -26); lid = 1f; smile = -0.6f; break;
                case Expression.Shocked: bL = new Vector3(0, 0, -6); bR = new Vector3(0, 0, 6); lid = 1.25f; smile = 0f; break;
                case Expression.Manic: bL = new Vector3(0, 0, -10); bR = new Vector3(0, 0, 18); lid = 1.2f; smile = 0.9f; break;
                case Expression.Smirk: bL = new Vector3(0, 0, 4); bR = new Vector3(0, 0, -12); lid = 0.85f; smile = 0.5f; break;
                case Expression.Determined: bL = new Vector3(0, 0, 9); bR = new Vector3(0, 0, -9); lid = 0.85f; smile = 0f; break;
                case Expression.Tired: bL = new Vector3(0, 0, -6); bR = new Vector3(0, 0, 6); lid = 0.6f; smile = -0.2f; break;
                default: bL = Vector3.zero; bR = Vector3.zero; lid = 1f; smile = 0f; break;
            }
            // emphasis lifts the inner brows a touch
            bL += new Vector3(0, 0, -accent * 5f * talkW); bR += new Vector3(0, 0, accent * 5f * talkW);
            browL = Vector3.Lerp(browL, bL, hk); browR = Vector3.Lerp(browR, bR, hk);
            lidOpen = Mathf.Lerp(lidOpen, lid, hk); mouthSmile = Mathf.Lerp(mouthSmile, smile, hk);
            if (rig.lBrow)
            {
                float browDrop = (Mathf.Abs(browL.z) > 12 && browL.z > 0) ? -0.004f : 0.002f * Mathf.Max(0, -browL.z / 10f);
                rig.lBrow.localRotation = Quaternion.Euler(browL); rig.rBrow.localRotation = Quaternion.Euler(browR);
                rig.lBrow.localPosition = new Vector3(rig.lBrow.localPosition.x, 0.152f * rig.look.height / 1.76f + browDrop, rig.lBrow.localPosition.z);
                rig.rBrow.localPosition = new Vector3(rig.rBrow.localPosition.x, 0.152f * rig.look.height / 1.76f + browDrop, rig.rBrow.localPosition.z);
            }

            // blink
            blinkTimer -= dt;
            if (blinkTimer <= 0) { blinkT = 0f; blinkTimer = Random.Range(2.2f, 5.5f) * (expression == Expression.Grief ? 0.6f : 1f); }
            blinkT = Mathf.Min(1f, blinkT + dt / 0.16f);
            float blink = 1f - Mathf.Sin(blinkT * Mathf.PI);           // 1 open -> 0 closed -> 1
            float openness = lidOpen * blink;
            // upper lid: a skin shell resting above the eyeball that slides down and grows to close it
            float closed = Mathf.Clamp01(1f - openness);
            float hs = rig.look.height / 1.76f;
            float lidY = Mathf.Lerp(0.014f, 0.0f, closed) * hs;
            float lidScale = Mathf.Lerp(openness > 1f ? 0.15f : 0.3f, 1f, closed);
            if (rig.lLid)
            {
                rig.lLid.localScale = new Vector3(1, lidScale, 1); rig.rLid.localScale = new Vector3(1, lidScale, 1);
                rig.lLid.localPosition = new Vector3(0, lidY, 0.002f); rig.rLid.localPosition = new Vector3(0, lidY, 0.002f);
            }

            // jaw & mouth (lip sync)
            open = lip ? lip.Open : 0f;
            if (gesture == Gesture.Laugh) open = Mathf.Max(open, 0.35f + 0.25f * Mathf.Abs(Mathf.Sin(idleT * 14f)));
            if (expression == Expression.Shocked) open = Mathf.Max(open, 0.25f);
            if (rig.jaw) rig.jaw.localRotation = Quaternion.Euler(open * 16f, 0, 0);
            if (rig.mouth)
                rig.mouth.localScale = new Vector3(1f + mouthSmile * 0.25f + open * 0.1f, 1f + open * 3.2f, 1f);
        }
    }
}
