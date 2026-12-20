using System.Collections.Generic;
using Riddler.Util;
using UnityEngine;

namespace Riddler.Characters
{
    /// <summary>
    /// A jointed human figure assembled from smooth primitives with a full face (eyes, lids, brows,
    /// nose, ears, jaw, lips, hair, beard). Joints are plain transforms so HumanoidAnimator can pose
    /// them procedurally. This is the stand-in body until skinned, rigged character models are added.
    /// </summary>
    public class HumanoidRig : MonoBehaviour
    {
        public HumanoidLook look;
        public Transform hips, spine, chest, neck, head, jaw;
        public Transform lUpperArm, lForeArm, lHand, rUpperArm, rForeArm, rHand;
        public Transform lThigh, lShin, lFoot, rThigh, rShin, rFoot;
        public Transform lEye, rEye, lPupil, rPupil, lLid, rLid, lBrow, rBrow, mouth;
        public Transform maskObject;
        public float hipHeight;
        public readonly List<Renderer> headRenderers = new List<Renderer>();
        public AudioSource voice;

        public static HumanoidRig Build(HumanoidLook look, Transform parent, Vector3 pos, float yaw)
        {
            var root = new GameObject(look.name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var rig = root.AddComponent<HumanoidRig>();
            rig.look = look;
            rig.Assemble();
            return rig;
        }

        Transform Joint(string n, Transform parent, Vector3 local)
        {
            var t = new GameObject(n).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
        }

        Material M(Color c, float s = 0.2f) => MatLib.Lit(c, s);

        void Assemble()
        {
            var L = look;
            float k = L.height / 1.76f;             // global scale factor
            float w = L.build;
            Color hairC = L.age > 42 ? Color.Lerp(L.hair, new Color(0.45f, 0.43f, 0.42f), Mathf.Clamp01((L.age - 42) / 30f)) : L.hair;
            var skin = M(L.skin, 0.35f);
            var top = M(L.top, 0.15f);
            var bottom = M(L.bottom, 0.12f);
            var outer = M(L.outer, 0.25f);
            var shoe = M(L.shoes, 0.45f);
            var hairM = M(hairC, 0.3f);

            hipHeight = 0.93f * k;
            hips = Joint("Hips", transform, new Vector3(0, hipHeight, 0));
            spine = Joint("Spine", hips, new Vector3(0, 0.1f * k, 0));
            chest = Joint("Chest", spine, new Vector3(0, 0.2f * k, 0));
            neck = Joint("Neck", chest, new Vector3(0, 0.25f * k, 0.0f));
            head = Joint("Head", neck, new Vector3(0, 0.09f * k, 0.01f));

            // ---- torso
            float sh = (L.female ? 0.34f : 0.4f) * w * k;
            Prim.Capsule("Pelvis", hips, new Vector3(0, 0.0f, 0), new Vector3(sh * 0.82f, 0.13f * k, 0.22f * k), bottom);
            Prim.Capsule("Abdomen", spine, new Vector3(0, 0.07f * k, 0), new Vector3(sh * 0.78f, 0.17f * k, 0.21f * k * w), top);
            Prim.Capsule("Ribcage", chest, new Vector3(0, 0.08f * k, 0), new Vector3(sh * 0.95f, 0.2f * k, 0.24f * k * w), top);
            if (L.female) Prim.Sphere("Bust", chest, new Vector3(0, 0.06f * k, 0.06f * k), new Vector3(sh * 0.7f, 0.12f * k, 0.12f * k), top);
            Prim.Capsule("Shoulders", chest, new Vector3(0, 0.19f * k, 0), new Vector3(sh * 0.4f, sh * 0.55f, 0.16f * k), Coat(L) ? outer : top, false, new Vector3(0, 0, 90));
            Prim.Capsule("NeckMesh", neck, new Vector3(0, 0.02f * k, 0), new Vector3(0.11f * k, 0.07f * k, 0.11f * k), skin);

            switch (L.outfit)
            {
                case Outfit.Jacket:
                case Outfit.Blazer:
                    Prim.Capsule("JacketBody", chest, new Vector3(0, 0.02f * k, -0.005f), new Vector3(sh * 1.02f, 0.27f * k, 0.26f * k * w), outer);
                    Prim.Capsule("JacketLow", spine, new Vector3(0, 0.03f * k, 0), new Vector3(sh * 0.86f, 0.2f * k, 0.235f * k * w), outer);
                    // open front reveals the shirt
                    Prim.Box("ShirtFront", chest, new Vector3(0, 0.04f * k, 0.118f * k * w), new Vector3(0.09f * k, 0.36f * k, 0.02f), top, false);
                    Prim.Box("LapelL", chest, new Vector3(-0.055f * k, 0.12f * k, 0.12f * k * w), new Vector3(0.035f * k, 0.16f * k, 0.015f), outer, false, new Vector3(0, 0, -12));
                    Prim.Box("LapelR", chest, new Vector3(0.055f * k, 0.12f * k, 0.12f * k * w), new Vector3(0.035f * k, 0.16f * k, 0.015f), outer, false, new Vector3(0, 0, 12));
                    break;
                case Outfit.TrenchCoat:
                case Outfit.HoodedCoat:
                    // a long coat: open over the shirt above, flaring to the knee below
                    Prim.Capsule("CoatBody", chest, new Vector3(0, 0.02f * k, -0.005f), new Vector3(sh * 1.05f, 0.28f * k, 0.27f * k * w), outer);
                    Prim.Capsule("CoatLow", spine, new Vector3(0, 0.02f * k, 0), new Vector3(sh * 0.9f, 0.22f * k, 0.25f * k * w), outer);
                    // two coat tails, split at the front, flaring a little toward the knee
                    foreach (float cs in new[] { -1f, 1f })
                        Prim.Box("CoatTail", hips, new Vector3(cs * sh * 0.22f, -0.27f * k, -0.005f), new Vector3(sh * 0.43f, 0.52f * k, 0.25f * k * w), outer, false, new Vector3(0, 0, cs * 3.5f));
                    Prim.Box("ShirtFront", chest, new Vector3(0, 0.03f * k, 0.128f * k * w), new Vector3(0.1f * k, 0.36f * k, 0.02f), top, false);
                    Prim.Box("LapelL", chest, new Vector3(-0.065f * k, 0.11f * k, 0.13f * k * w), new Vector3(0.05f * k, 0.2f * k, 0.016f), outer, false, new Vector3(0, 0, -14));
                    Prim.Box("LapelR", chest, new Vector3(0.065f * k, 0.11f * k, 0.13f * k * w), new Vector3(0.05f * k, 0.2f * k, 0.016f), outer, false, new Vector3(0, 0, 14));
                    Prim.Box("Collar", chest, new Vector3(0, 0.235f * k, -0.07f * k), new Vector3(sh * 0.45f, 0.055f * k, 0.025f), outer, false, new Vector3(-15, 0, 0));
                    foreach (float bx in new[] { -1f, 1f })
                        Prim.Box("Pocket", hips, new Vector3(bx * sh * 0.4f, -0.08f * k, 0.12f * k), new Vector3(0.1f * k, 0.012f, 0.012f), M(L.outer * 0.7f), false);
                    break;
                case Outfit.Uniform:
                    Prim.Box("Belt", hips, new Vector3(0, 0.07f * k, 0), new Vector3(sh * 0.86f, 0.045f * k, 0.235f * k), M(new Color(0.05f, 0.04f, 0.03f), 0.6f), false);
                    Prim.Box("Buckle", hips, new Vector3(0, 0.07f * k, 0.12f * k), new Vector3(0.05f, 0.035f, 0.01f), MatLib.Lit(L.accent, 0.8f, 0.9f), false);
                    Prim.Box("Badge", chest, new Vector3(-0.09f * k, 0.12f * k, 0.12f * k * w), new Vector3(0.05f, 0.06f, 0.01f), MatLib.Lit(L.accent, 0.8f, 0.9f), false);
                    Prim.Box("NameTag", chest, new Vector3(0.09f * k, 0.1f * k, 0.12f * k * w), new Vector3(0.07f, 0.018f, 0.01f), M(new Color(0.85f, 0.85f, 0.8f)), false);
                    Prim.Box("EpauletL", chest, new Vector3(-sh * 0.42f, 0.2f * k, 0), new Vector3(0.1f, 0.012f, 0.06f), MatLib.Lit(L.accent, 0.6f, 0.6f), false);
                    Prim.Box("EpauletR", chest, new Vector3(sh * 0.42f, 0.2f * k, 0), new Vector3(0.1f, 0.012f, 0.06f), MatLib.Lit(L.accent, 0.6f, 0.6f), false);
                    break;
                case Outfit.ShalwarKameez:
                case Outfit.Kurta:
                    // the long kameez/kurta flares from the hips to the knee
                    var skirtMat = L.outfit == Outfit.Kurta ? outer : top;
                    Prim.Cyl("KameezSkirt", hips, new Vector3(0, -0.2f * k, 0), sh * 0.95f, 0.46f * k, skirtMat, false);
                    Prim.Capsule("KameezBody", spine, new Vector3(0, 0.02f * k, 0), new Vector3(sh * 0.86f, 0.2f * k, 0.235f * k * w), skirtMat);
                    if (L.outfit == Outfit.Kurta)
                        Prim.Capsule("KurtaChest", chest, new Vector3(0, 0.03f * k, 0), new Vector3(sh * 1.0f, 0.25f * k, 0.255f * k * w), outer);
                    Prim.Box("Placket", chest, new Vector3(0, 0.1f * k, 0.118f * k * w), new Vector3(0.025f, 0.14f * k, 0.01f), M(L.outfit == Outfit.Kurta ? L.top : L.top * 0.85f), false);
                    break;
            }
            if (L.dupatta)
            {
                var dup = MatLib.Lit(L.accent, 0.1f);
                Prim.Box("Dupatta", chest, new Vector3(0, 0.17f * k, 0.02f), new Vector3(sh * 1.05f, 0.05f * k, 0.27f * k), dup, false);
                Prim.Box("DupattaTail", chest, new Vector3(sh * 0.35f, -0.05f * k, -0.12f * k), new Vector3(0.14f * k, 0.5f * k, 0.02f), dup, false, new Vector3(8, 0, 0));
            }

            // ---- arms
            float armW = (L.female ? 0.075f : 0.09f) * k * Mathf.Lerp(1, w, 0.5f);
            bool sleeves = true;
            var sleeveMat = Coat(L) || L.outfit == Outfit.Kurta ? outer : top;
            var handMat = L.gloves ? MatLib.Lit(new Color(0.03f, 0.03f, 0.03f), 0.55f) : skin;
            var foreMat = L.rolledSleeves ? skin : sleeveMat;
            BuildArm(true, sh, armW, k, sleeves ? sleeveMat : skin, handMat, out lUpperArm, out lForeArm, out lHand, foreMat);
            BuildArm(false, sh, armW, k, sleeves ? sleeveMat : skin, handMat, out rUpperArm, out rForeArm, out rHand, foreMat);
            if (L.rolledSleeves)
                foreach (var up in new[] { lUpperArm, rUpperArm })
                    Prim.Capsule("RolledCuff", up, new Vector3(0, -0.27f * k, 0), new Vector3(armW * 1.15f, 0.035f * k, armW * 1.15f), sleeveMat);
            if (L.watch)
            {
                Prim.Capsule("WatchStrap", lForeArm, new Vector3(0, -0.225f * k, 0), new Vector3(armW * 0.72f, 0.012f * k, armW * 0.72f), MatLib.Lit(new Color(0.75f, 0.75f, 0.78f), 0.8f, 1f));
                Prim.Cyl("WatchFace", lForeArm, new Vector3(0, -0.225f * k, armW * 0.36f), 0.03f * k, 0.004f, MatLib.Lit(new Color(0.9f, 0.9f, 0.92f), 0.9f, 0.6f), false, new Vector3(90, 0, 0));
            }
            Accessories(L, k, sh, w);

            // ---- legs
            float legW = (L.female ? 0.11f : 0.12f) * k * Mathf.Lerp(1, w, 0.5f);
            var legMat = L.outfit == Outfit.ShalwarKameez ? M(L.bottom, 0.1f) : bottom;
            float legSpread = L.outfit == Outfit.ShalwarKameez ? 1.15f : 1f;   // shalwar is baggy
            BuildLeg(true, k, legW * legSpread, legMat, shoe, out lThigh, out lShin, out lFoot);
            BuildLeg(false, k, legW * legSpread, legMat, shoe, out rThigh, out rShin, out rFoot);

            // ---- head
            BuildHead(L, k, skin, hairM);

            // voice source for lip sync & spatial dialogue
            voice = head.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false; voice.spatialBlend = 0.65f; voice.minDistance = 1.5f; voice.maxDistance = 25f;
            // a silent placeholder clip: a source with a reverb filter and no clip makes Unity warn
            // "Only custom filters can be played" for every character in the scene
            voice.clip = Silence;
            voice.dopplerLevel = 0f;
            VoiceAcoustics.Apply(voice.gameObject);
        }

        static AudioClip silence;
        static AudioClip Silence => silence ? silence : (silence = AudioClip.Create("Silence", 256, 1, 22050, false));

        static bool Coat(HumanoidLook L) => L.outfit == Outfit.Jacket || L.outfit == Outfit.Blazer || L.outfit == Outfit.TrenchCoat || L.outfit == Outfit.HoodedCoat;

        /// <summary>Badge chain, lanyard, police patches, the Riddler's coat mark.</summary>
        void Accessories(HumanoidLook L, float k, float sh, float w)
        {
            float front = (Coat(L) ? 0.14f : 0.125f) * k * w;
            if (L.badgeChain || L.lanyard)
            {
                var cord = L.badgeChain ? MatLib.Lit(new Color(0.7f, 0.7f, 0.72f), 0.8f, 1f) : M(new Color(0.04f, 0.04f, 0.05f), 0.3f);
                foreach (float s in new[] { -1f, 1f })
                    Prim.Box("Cord", chest, new Vector3(s * 0.03f * k, 0.14f * k, front + 0.004f), new Vector3(0.004f, 0.2f * k, 0.004f), cord, false, new Vector3(0, 0, s * 12f));
                if (L.badgeChain)
                {
                    Prim.Box("BadgeWallet", chest, new Vector3(0, 0.0f, front + 0.008f), new Vector3(0.055f * k, 0.075f * k, 0.008f), M(new Color(0.08f, 0.06f, 0.05f), 0.4f), false);
                    Prim.Box("Badge", chest, new Vector3(0, 0.005f, front + 0.013f), new Vector3(0.036f * k, 0.046f * k, 0.004f), MatLib.Lit(L.accent, 0.85f, 1f), false);
                }
                else
                {
                    Prim.Box("IDCard", chest, new Vector3(0, -0.01f, front + 0.008f), new Vector3(0.05f * k, 0.07f * k, 0.004f), M(new Color(0.9f, 0.9f, 0.88f), 0.5f), false);
                    Prim.Box("IDHolder", chest, new Vector3(0, 0.03f * k, front + 0.011f), new Vector3(0.05f * k, 0.008f, 0.004f), M(new Color(0.04f, 0.04f, 0.05f), 0.3f), false);
                }
            }
            if (L.policePatches)
            {
                Prim.Box("PoliceTag", chest, new Vector3(0.07f * k, 0.13f * k, front - 0.002f), new Vector3(0.1f * k, 0.024f * k, 0.006f), M(new Color(0.05f, 0.05f, 0.06f), 0.2f), false);
                Riddler.UI.UIFactory.WorldText(chest, "POLICE", new Vector3(0.07f * k, 0.13f * k, front + 0.002f), new Vector3(0, 180, 0), new Vector2(0.1f * k, 0.022f * k), 40, new Color(0.92f, 0.92f, 0.9f));
                // Pakistan flag on the left shoulder: green field, white hoist, crescent and star
                var flag = Prim.Group("FlagPatch", chest, new Vector3(-sh * 0.56f, 0.12f * k, 0.03f));
                flag.localRotation = Quaternion.Euler(0, -90, 0);
                Prim.Box("Field", flag, Vector3.zero, new Vector3(0.07f * k, 0.047f * k, 0.004f), M(new Color(0.0f, 0.3f, 0.15f), 0.2f), false);
                Prim.Box("Hoist", flag, new Vector3(-0.028f * k, 0, -0.001f), new Vector3(0.016f * k, 0.047f * k, 0.004f), M(new Color(0.95f, 0.95f, 0.93f), 0.2f), false);
                Prim.Cyl("Crescent", flag, new Vector3(0.008f * k, 0, -0.003f), 0.024f * k, 0.002f, M(new Color(0.95f, 0.95f, 0.93f), 0.2f), false, new Vector3(90, 0, 0));
                Prim.Cyl("CrescentCut", flag, new Vector3(0.013f * k, 0.003f * k, -0.004f), 0.02f * k, 0.002f, M(new Color(0.0f, 0.3f, 0.15f), 0.2f), false, new Vector3(90, 0, 0));
            }
            if (L.coatMark)
            {
                // a large question mark on the lower right of the coat
                var mark = Prim.Group("CoatMark", hips, new Vector3(sh * 0.24f, -0.2f * k, 0.13f * k * w + 0.004f));
                mark.localScale = Vector3.one * 1.5f;
                var mm = M(L.markColor, 0.3f);
                Prim.Box("Q1", mark, new Vector3(0, 0.05f * k, 0), new Vector3(0.06f * k, 0.014f * k, 0.004f), mm, false);
                Prim.Box("Q2", mark, new Vector3(0.03f * k, 0.03f * k, 0), new Vector3(0.014f * k, 0.05f * k, 0.004f), mm, false);
                Prim.Box("Q3", mark, new Vector3(0.012f * k, 0.004f * k, 0), new Vector3(0.04f * k, 0.014f * k, 0.004f), mm, false, new Vector3(0, 0, 30));
                Prim.Box("Q4", mark, new Vector3(0, -0.022f * k, 0), new Vector3(0.014f * k, 0.03f * k, 0.004f), mm, false);
                Prim.Box("Q5", mark, new Vector3(0, -0.058f * k, 0), new Vector3(0.016f * k, 0.016f * k, 0.004f), mm, false);
            }
        }

        void BuildArm(bool left, float sh, float armW, float k, Material sleeve, Material skin,
            out Transform upper, out Transform fore, out Transform hand, Material foreSleeve = null)
        {
            float s = left ? -1 : 1;
            upper = Joint(left ? "L_UpperArm" : "R_UpperArm", chest, new Vector3(s * sh * 0.5f, 0.17f * k, 0));
            Prim.Capsule("UpperArmMesh", upper, new Vector3(0, -0.15f * k, 0), new Vector3(armW, 0.17f * k, armW), sleeve);
            fore = Joint(left ? "L_ForeArm" : "R_ForeArm", upper, new Vector3(0, -0.29f * k, 0));
            Prim.Capsule("ForeArmMesh", fore, new Vector3(0, -0.12f * k, 0), new Vector3(armW * 0.85f, 0.15f * k, armW * 0.85f), foreSleeve ?? sleeve);
            Prim.Capsule("Wrist", fore, new Vector3(0, -0.245f * k, 0), new Vector3(armW * 0.6f, 0.03f * k, armW * 0.6f), skin);
            hand = Joint(left ? "L_Hand" : "R_Hand", fore, new Vector3(0, -0.26f * k, 0));
            Prim.Sphere("Palm", hand, new Vector3(0, -0.05f * k, 0.005f), new Vector3(0.075f * k, 0.1f * k, 0.035f * k), skin);
            Prim.Capsule("Fingers", hand, new Vector3(0, -0.11f * k, 0.008f), new Vector3(0.07f * k, 0.04f * k, 0.026f * k), skin);
            Prim.Capsule("Thumb", hand, new Vector3(s * -0.035f * k, -0.06f * k, 0.022f), new Vector3(0.022f * k, 0.03f * k, 0.022f * k), skin, false, new Vector3(0, 0, s * 30));
        }

        void BuildLeg(bool left, float k, float legW, Material pants, Material shoe,
            out Transform thigh, out Transform shin, out Transform foot)
        {
            float s = left ? -1 : 1;
            thigh = Joint(left ? "L_Thigh" : "R_Thigh", hips, new Vector3(s * 0.095f * k, -0.04f * k, 0));
            Prim.Capsule("ThighMesh", thigh, new Vector3(0, -0.22f * k, 0), new Vector3(legW * 1.15f, 0.25f * k, legW * 1.2f), pants);
            shin = Joint(left ? "L_Shin" : "R_Shin", thigh, new Vector3(0, -0.44f * k, 0));
            Prim.Capsule("ShinMesh", shin, new Vector3(0, -0.2f * k, 0), new Vector3(legW * 0.9f, 0.23f * k, legW * 0.95f), pants);
            foot = Joint(left ? "L_Foot" : "R_Foot", shin, new Vector3(0, -0.42f * k, 0));
            Prim.Capsule("Shoe", foot, new Vector3(0, -0.03f * k, 0.05f * k), new Vector3(0.095f * k, 0.13f * k, 0.085f * k), shoe, false, new Vector3(90, 0, 0));
        }

        void BuildHead(HumanoidLook L, float k, Material skin, Material hairM)
        {
            float hk = k * (L.female ? 0.95f : 1f);
            var lips = M(Color.Lerp(L.skin, new Color(0.55f, 0.25f, 0.25f), 0.45f), 0.5f);
            var white = M(new Color(0.92f, 0.9f, 0.86f), 0.7f);
            var iris = M(new Color(0.18f, 0.11f, 0.06f), 0.8f);
            var dark = M(new Color(0.02f, 0.02f, 0.02f), 0.9f);
            Color browC = L.hair * 0.9f;

            var cranium = Prim.Sphere("Cranium", head, new Vector3(0, 0.12f * hk, -0.005f * hk), new Vector3(0.185f * hk, 0.215f * hk, 0.215f * hk), skin);
            var face = Prim.Sphere("Face", head, new Vector3(0, 0.085f * hk, 0.035f * hk), new Vector3(0.155f * hk, 0.19f * hk, 0.16f * hk), skin);
            // slim bridge + small rounded tip (was oversized)
            var nose = Prim.Capsule("Nose", head, new Vector3(0, 0.098f * hk, 0.106f * hk), new Vector3(0.016f * hk, 0.026f * hk, 0.02f * hk), skin, false, new Vector3(-16, 0, 0));
            var noseTip = Prim.Sphere("NoseTip", head, new Vector3(0, 0.08f * hk, 0.112f * hk), new Vector3(0.022f * hk, 0.017f * hk, 0.021f * hk), skin);
            var earL = Prim.Sphere("EarL", head, new Vector3(-0.092f * hk, 0.11f * hk, 0f), new Vector3(0.02f * hk, 0.06f * hk, 0.04f * hk), skin);
            var earR = Prim.Sphere("EarR", head, new Vector3(0.092f * hk, 0.11f * hk, 0f), new Vector3(0.02f * hk, 0.06f * hk, 0.04f * hk), skin);
            foreach (var g in new[] { cranium, face, nose, noseTip, earL, earR }) headRenderers.Add(g.GetComponent<Renderer>());

            // eyes: white, iris+pupil (moves with gaze), skin lids that close on blink
            lEye = Joint("L_Eye", head, new Vector3(-0.034f * hk, 0.125f * hk, 0.088f * hk));
            rEye = Joint("R_Eye", head, new Vector3(0.034f * hk, 0.125f * hk, 0.088f * hk));
            foreach (var eye in new[] { lEye, rEye })
            {
                headRenderers.Add(Prim.Sphere("White", eye, Vector3.zero, new Vector3(0.03f * hk, 0.022f * hk, 0.02f * hk), white).GetComponent<Renderer>());
                var p = Joint("Iris", eye, new Vector3(0, 0, 0.008f * hk));
                headRenderers.Add(Prim.Sphere("IrisMesh", p, Vector3.zero, new Vector3(0.016f * hk, 0.016f * hk, 0.006f * hk), iris).GetComponent<Renderer>());
                headRenderers.Add(Prim.Sphere("Pupil", p, new Vector3(0, 0, 0.002f), new Vector3(0.007f * hk, 0.007f * hk, 0.004f * hk), dark).GetComponent<Renderer>());
                var lid = Joint("Lid", eye, new Vector3(0, 0.004f * hk, 0.002f));
                headRenderers.Add(Prim.Sphere("LidMesh", lid, Vector3.zero, new Vector3(0.034f * hk, 0.026f * hk, 0.024f * hk), skin).GetComponent<Renderer>());
                lid.localPosition = new Vector3(0, 0.014f * hk, 0.002f);
                lid.localScale = new Vector3(1, 0.3f, 1);    // open: rests above the eyeball
                if (eye == lEye) { lPupil = p; lLid = lid; } else { rPupil = p; rLid = lid; }
            }
            var browM = M(browC, 0.2f);
            lBrow = Joint("L_Brow", head, new Vector3(-0.036f * hk, 0.152f * hk, 0.097f * hk));
            rBrow = Joint("R_Brow", head, new Vector3(0.036f * hk, 0.152f * hk, 0.097f * hk));
            headRenderers.Add(Prim.Capsule("BrowMesh", lBrow, Vector3.zero, new Vector3(0.011f * hk, 0.022f * hk, 0.01f * hk), browM, false, new Vector3(0, 0, 84)).GetComponent<Renderer>());
            headRenderers.Add(Prim.Capsule("BrowMesh", rBrow, Vector3.zero, new Vector3(0.011f * hk, 0.022f * hk, 0.01f * hk), browM, false, new Vector3(0, 0, -84)).GetComponent<Renderer>());

            // jaw hinge: chin, lower lip and beard ride on it so speech opens the mouth
            jaw = Joint("Jaw", head, new Vector3(0, 0.07f * hk, 0.01f * hk));
            headRenderers.Add(Prim.Sphere("Chin", jaw, new Vector3(0, -0.04f * hk, 0.065f * hk), new Vector3(0.1f * hk, 0.06f * hk, 0.075f * hk), skin).GetComponent<Renderer>());
            headRenderers.Add(Prim.Capsule("LowerLip", jaw, new Vector3(0, -0.008f * hk, 0.1f * hk), new Vector3(0.012f * hk, 0.018f * hk, 0.012f * hk), lips, false, new Vector3(0, 0, 90)).GetComponent<Renderer>());
            mouth = Joint("Mouth", head, new Vector3(0, 0.064f * hk, 0.105f * hk));
            headRenderers.Add(Prim.Sphere("MouthCavity", mouth, Vector3.zero, new Vector3(0.036f * hk, 0.008f * hk, 0.012f * hk), M(new Color(0.12f, 0.03f, 0.03f), 0.5f)).GetComponent<Renderer>());
            headRenderers.Add(Prim.Capsule("UpperLip", head, new Vector3(0, 0.07f * hk, 0.106f * hk), new Vector3(0.011f * hk, 0.019f * hk, 0.011f * hk), lips, false, new Vector3(0, 0, 90)).GetComponent<Renderer>());

            // hair
            Color hc = hairM.GetColor("_BaseColor");
            switch (L.hairStyle)
            {
                case HairStyle.Short:
                    headRenderers.Add(Prim.Sphere("Hair", head, new Vector3(0, 0.15f * hk, -0.012f * hk), new Vector3(0.195f * hk, 0.18f * hk, 0.215f * hk), hairM).GetComponent<Renderer>());
                    break;
                case HairStyle.Messy:
                    headRenderers.Add(Prim.Sphere("Hair", head, new Vector3(0, 0.155f * hk, -0.01f * hk), new Vector3(0.2f * hk, 0.19f * hk, 0.222f * hk), hairM).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Sphere("HairTuft", head, new Vector3(0.02f, 0.225f * hk, 0.04f * hk), new Vector3(0.12f * hk, 0.05f * hk, 0.1f * hk), hairM).GetComponent<Renderer>());
                    break;
                case HairStyle.Long:
                    headRenderers.Add(Prim.Sphere("Hair", head, new Vector3(0, 0.155f * hk, -0.015f * hk), new Vector3(0.2f * hk, 0.19f * hk, 0.225f * hk), hairM).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Capsule("HairBack", head, new Vector3(0, 0.02f * hk, -0.07f * hk), new Vector3(0.19f * hk, 0.15f * hk, 0.09f * hk), hairM).GetComponent<Renderer>());
                    break;
                case HairStyle.Bun:
                    headRenderers.Add(Prim.Sphere("Hair", head, new Vector3(0, 0.152f * hk, -0.012f * hk), new Vector3(0.198f * hk, 0.185f * hk, 0.218f * hk), hairM).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Sphere("Bun", head, new Vector3(0, 0.17f * hk, -0.115f * hk), new Vector3(0.08f * hk, 0.08f * hk, 0.07f * hk), hairM).GetComponent<Renderer>());
                    break;
                case HairStyle.Wavy:
                    // full, swept-back waves with a little volume at the front and sides
                    headRenderers.Add(Prim.Sphere("Hair", head, new Vector3(0, 0.158f * hk, -0.012f * hk), new Vector3(0.205f * hk, 0.2f * hk, 0.228f * hk), hairM).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Sphere("HairFront", head, new Vector3(0.012f * hk, 0.225f * hk, 0.045f * hk), new Vector3(0.15f * hk, 0.06f * hk, 0.11f * hk), hairM).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Sphere("HairNape", head, new Vector3(0, 0.08f * hk, -0.085f * hk), new Vector3(0.16f * hk, 0.1f * hk, 0.07f * hk), hairM).GetComponent<Renderer>());
                    break;
                case HairStyle.Ponytail:
                    headRenderers.Add(Prim.Sphere("Hair", head, new Vector3(0, 0.153f * hk, -0.014f * hk), new Vector3(0.2f * hk, 0.188f * hk, 0.222f * hk), hairM).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Sphere("Fringe", head, new Vector3(0.03f * hk, 0.21f * hk, 0.06f * hk), new Vector3(0.13f * hk, 0.05f * hk, 0.08f * hk), hairM).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Capsule("Tie", head, new Vector3(0, 0.14f * hk, -0.118f * hk), new Vector3(0.045f * hk, 0.012f * hk, 0.045f * hk), hairM, false, new Vector3(70, 0, 0)).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Capsule("Ponytail", head, new Vector3(0, 0.02f * hk, -0.135f * hk), new Vector3(0.055f * hk, 0.15f * hk, 0.05f * hk), hairM, false, new Vector3(-12, 0, 0)).GetComponent<Renderer>());
                    break;
                case HairStyle.Cap:
                    headRenderers.Add(Prim.Cyl("Topi", head, new Vector3(0, 0.2f * hk, -0.005f), 0.19f * hk, 0.07f * hk, M(new Color(0.9f, 0.9f, 0.86f), 0.1f), false).GetComponent<Renderer>());
                    break;
            }
            if (L.beret)
            {
                var bm = M(new Color(0.04f, 0.04f, 0.06f), 0.15f);
                headRenderers.Add(Prim.Cyl("BeretBand", head, new Vector3(0, 0.2f * hk, -0.008f), 0.205f * hk, 0.022f * hk, bm, false).GetComponent<Renderer>());
                headRenderers.Add(Prim.Sphere("BeretCrown", head, new Vector3(0.03f * hk, 0.222f * hk, -0.012f), new Vector3(0.25f * hk, 0.075f * hk, 0.25f * hk), bm).GetComponent<Renderer>());
                headRenderers.Add(Prim.Cyl("BeretBadge", head, new Vector3(-0.045f * hk, 0.22f * hk, 0.095f * hk), 0.032f * hk, 0.005f, MatLib.Lit(L.accent, 0.85f, 1f), false, new Vector3(80, 0, 0)).GetComponent<Renderer>());
            }
            if (L.policeCap)
            {
                var capM = M(new Color(0.05f, 0.05f, 0.07f), 0.3f);
                headRenderers.Add(Prim.Cyl("Cap", head, new Vector3(0, 0.225f * hk, 0f), 0.215f * hk, 0.07f * hk, capM, false).GetComponent<Renderer>());
                headRenderers.Add(Prim.Box("Visor", head, new Vector3(0, 0.198f * hk, 0.1f * hk), new Vector3(0.17f * hk, 0.01f, 0.07f * hk), MatLib.Lit(new Color(0.02f, 0.02f, 0.02f), 0.9f), false, new Vector3(12, 0, 0)).GetComponent<Renderer>());
                headRenderers.Add(Prim.Box("CapBadge", head, new Vector3(0, 0.235f * hk, 0.105f * hk), new Vector3(0.035f, 0.03f, 0.01f), MatLib.Lit(L.accent, 0.8f, 0.9f), false).GetComponent<Renderer>());
            }
            // facial hair
            var beardM = M(Color.Lerp(hc, L.skin, L.stubble && !L.beard ? 0.55f : 0.05f), 0.15f);
            if (L.beard || L.stubble)
            {
                float t = L.beard ? 1f : 0.6f;
                headRenderers.Add(Prim.Sphere("BeardJaw", jaw, new Vector3(0, -0.035f * hk, 0.05f * hk), new Vector3(0.13f * hk, 0.075f * hk * t + 0.01f, 0.1f * hk), beardM).GetComponent<Renderer>());
                headRenderers.Add(Prim.Sphere("Sideburns", head, new Vector3(0, 0.09f * hk, 0.02f * hk), new Vector3(0.165f * hk, 0.11f * hk, 0.14f * hk), beardM).GetComponent<Renderer>());
            }
            if (L.mustache)
                headRenderers.Add(Prim.Capsule("Mustache", head, new Vector3(0, 0.078f * hk, 0.11f * hk), new Vector3(0.014f * hk, 0.03f * hk, 0.012f * hk), M(hc, 0.15f), false, new Vector3(0, 0, 90)).GetComponent<Renderer>());
            if (L.glasses)
            {
                var frame = MatLib.Lit(new Color(0.05f, 0.05f, 0.05f), 0.8f, 0.5f);
                // browline frames: a short bridge over the nose, a thin rim along the top of each lens,
                // and arms back to the ears - nothing crosses the eyes themselves
                headRenderers.Add(Prim.Box("GlassesBridge", head, new Vector3(0, 0.133f * hk, 0.113f * hk), new Vector3(0.018f * hk, 0.004f, 0.004f), frame, false).GetComponent<Renderer>());
                foreach (float x in new[] { -0.034f, 0.034f })
                {
                    headRenderers.Add(Prim.Box("GlassesRim", head, new Vector3(x * hk, 0.139f * hk, 0.112f * hk), new Vector3(0.042f * hk, 0.005f, 0.005f), frame, false).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Box("GlassesArm", head, new Vector3(x * 1.85f * hk, 0.14f * hk, 0.07f * hk), new Vector3(0.003f, 0.003f, 0.085f * hk), frame, false).GetComponent<Renderer>());
                    headRenderers.Add(Prim.Cyl("Lens", head, new Vector3(x * hk, 0.126f * hk, 0.112f * hk), 0.038f * hk, 0.002f, MatLib.Glass(new Color(0.85f, 0.92f, 1f, 0.06f)), false, new Vector3(90, 0, 0)).GetComponent<Renderer>());
                }
            }
            if (L.mask)
            {
                // black balaclava with a green question mark stitched on the forehead
                var mask = new GameObject("Mask").transform; mask.SetParent(head, false);
                var mm = M(new Color(0.03f, 0.03f, 0.035f), 0.15f);
                Prim.Sphere("MaskShell", mask, new Vector3(0, 0.11f * hk, 0.005f), new Vector3(0.205f * hk, 0.245f * hk, 0.235f * hk), mm);
                Prim.Box("EyeSlit", mask, new Vector3(0, 0.125f * hk, 0.117f * hk), new Vector3(0.1f * hk, 0.02f * hk, 0.005f), M(new Color(0.01f, 0.01f, 0.01f)), false);
                var q = MatLib.Emissive(L.accent, L.accent, 1.2f);
                Prim.Box("Q1", mask, new Vector3(0, 0.2f * hk, 0.095f * hk), new Vector3(0.03f * hk, 0.006f, 0.005f), q, false, new Vector3(-35, 0, 0));
                Prim.Box("Q2", mask, new Vector3(0.016f * hk, 0.19f * hk, 0.1f * hk), new Vector3(0.006f, 0.02f * hk, 0.005f), q, false, new Vector3(-30, 0, 0));
                Prim.Box("Q3", mask, new Vector3(0, 0.175f * hk, 0.106f * hk), new Vector3(0.006f, 0.014f * hk, 0.005f), q, false, new Vector3(-25, 0, 0));
                Prim.Box("Q4", mask, new Vector3(0, 0.158f * hk, 0.109f * hk), new Vector3(0.007f, 0.007f, 0.005f), q, false, new Vector3(-20, 0, 0));
                maskObject = mask;
            }
            if (L.hood)
            {
                // the hood: a deep cowl over the head with a peak that throws the face into shadow
                var hm = M(L.outer, 0.2f);
                var hoodT = new GameObject("Hood").transform; hoodT.SetParent(head, false);
                // set back from the face so it frames it; it is bigger than the mask, so it shows over it
                headRenderers.Add(Prim.Sphere("HoodShell", hoodT, new Vector3(0, 0.13f * hk, -0.055f * hk), new Vector3(0.285f * hk, 0.31f * hk, 0.3f * hk), hm).GetComponent<Renderer>());
                headRenderers.Add(Prim.Capsule("HoodPeak", hoodT, new Vector3(0, 0.245f * hk, 0.06f * hk), new Vector3(0.06f * hk, 0.1f * hk, 0.08f * hk), hm, false, new Vector3(0, 0, 90)).GetComponent<Renderer>());
                headRenderers.Add(Prim.Capsule("HoodDrape", neck, new Vector3(0, -0.02f * hk, -0.06f * hk), new Vector3(0.26f * hk, 0.09f * hk, 0.14f * hk), hm, false, new Vector3(0, 0, 90)).GetComponent<Renderer>());
            }
        }

        /// <summary>Hide the head in first person so the camera doesn't see inside the skull.</summary>
        public void SetHeadVisible(bool visible)
        {
            foreach (var r in headRenderers)
                if (r) r.shadowCastingMode = visible ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        public Vector3 EyePoint => head.TransformPoint(new Vector3(0, 0.125f * look.height / 1.76f, 0.09f));
    }

    /// <summary>
    /// A light room reflection on every voice so dialogue sits in the space (a small flat, an office,
    /// an open rooftop) instead of sounding like a dry recording pasted on top. Set per scene.
    /// </summary>
    public static class VoiceAcoustics
    {
        public enum Space { Dry, SmallRoom, Office, Outdoors }
        public static Space Current = Space.SmallRoom;

        public static void Apply(GameObject voice)
        {
            if (Current == Space.Dry) return;
            var r = voice.AddComponent<AudioReverbFilter>();
            r.reverbPreset = AudioReverbPreset.User;
            r.dryLevel = 0f;
            r.room = Current == Space.Outdoors ? -2600f : -1500f;
            r.roomHF = Current == Space.Outdoors ? -1800f : -600f;
            r.decayTime = Current == Space.Outdoors ? 1.6f : Current == Space.Office ? 0.7f : 0.5f;
            r.decayHFRatio = 0.6f;
            r.reflectionsLevel = Current == Space.Outdoors ? -2000f : -900f;
            r.reflectionsDelay = 0.01f;
            r.reverbLevel = Current == Space.Outdoors ? -1100f : -700f;
            r.reverbDelay = Current == Space.Outdoors ? 0.04f : 0.012f;
            r.diffusion = 80f; r.density = 90f;
        }
    }
}
