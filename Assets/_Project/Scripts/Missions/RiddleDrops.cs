using System.Collections;
using Riddler.Characters;
using Riddler.UI;
using Riddler.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Riddler.Missions
{
    /// <summary>
    /// Where the Riddler leaves his next riddle along the trail: written on an envelope, sprayed across a shop's
    /// wall, in a letter in a dead man's hand, or in a storeroom upstairs. Each piece shows the riddle's own words
    /// (the same text the laptop shows for that riddle).
    /// </summary>
    public static class RiddleDrops
    {
        static readonly Color Ink = new Color(0.02f, 0.18f, 0.08f);
        static readonly Color Paint = new Color(0.35f, 1f, 0.5f);

        /// <summary>Wrapped text on a world-space canvas, best fit to the box. Readable from its -Z side.</summary>
        public static Text Writing(Transform parent, string text, Vector3 localPos, Vector3 euler, Vector2 sizeM, float pxPerM, int maxFont, Color color, Font font, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Writing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = sizeM * pxPerM;
            rt.localScale = Vector3.one / pxPerM;
            var t = UIFactory.Label(go.transform, text, maxFont, color, font, TextAnchor.MiddleCenter, style);
            t.supportRichText = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 4; t.resizeTextMaxSize = maxFont;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            var trt = (RectTransform)t.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            return t;
        }

        /// <summary>
        /// The Riddler's envelope (or an opened letter): a stiff cream card, front facing -Z, with the riddle
        /// written across it in green ink and the question-mark seal. About 0.26 x 0.18 m.
        /// </summary>
        public static Transform Letter(Transform parent, string riddle, bool envelope)
        {
            var root = Prim.Group(envelope ? "Envelope" : "Letter", parent);
            float w = envelope ? 0.26f : 0.21f, h = envelope ? 0.18f : 0.28f;
            var paper = MatLib.Lit(Prim.Hex(envelope ? "DCCFAE" : "E8E1CF"), 0.1f);
            Prim.Box("Paper", root, Vector3.zero, new Vector3(w, h, 0.003f), paper, false);
            if (envelope)
            {
                // the flap's fold lines on the back
                Prim.Box("FlapL", root, new Vector3(-w * 0.25f, h * 0.18f, 0.0018f), new Vector3(w * 0.56f, 0.002f, 0.0005f), MatLib.Lit(Prim.Hex("BFAF88"), 0.1f), false, new Vector3(0, 0, -24));
                Prim.Box("FlapR", root, new Vector3(w * 0.25f, h * 0.18f, 0.0018f), new Vector3(w * 0.56f, 0.002f, 0.0005f), MatLib.Lit(Prim.Hex("BFAF88"), 0.1f), false, new Vector3(0, 0, 24));
                Prim.Cyl("Seal", root, new Vector3(0, 0.0f, 0.0025f), 0.035f, 0.002f, MatLib.Emissive(Prim.Hex("1F6A33"), Prim.Hex("3FAE5A"), 1.2f), false, new Vector3(90, 0, 0));
            }
            Writing(root, "DETECTIVE ARSALAN  -  ?", new Vector3(0, h * 0.5f - 0.016f, -0.0022f), Vector3.zero, new Vector2(w - 0.02f, 0.018f), 2000, 26, Ink, Fonts.Title, FontStyle.Bold);
            Writing(root, riddle, new Vector3(0, -0.009f, -0.0022f), Vector3.zero, new Vector2(w - 0.022f, h - 0.046f), 2000, 40, Ink, Fonts.Title, FontStyle.BoldAndItalic);
            return root;
        }

        /// <summary>The riddle sprayed in glowing green across the upper facade of a shop (its building transform).</summary>
        public static Transform Graffiti(Transform building, string riddle)
        {
            float width = 6f;
            var pillar = building.Find("PillarL");
            if (pillar) width = Mathf.Max(4f, (-pillar.localPosition.x + 0.3f) * 2f);
            // the first-floor balconies and AC units would hide the paint: the wall he chose is bare
            foreach (Transform c in building)
                if ((c.name == "Balcony" || c.name == "Railing" || c.name == "Laundry" || c.name == "AC") && c.localPosition.y > 2.9f && c.localPosition.y < 6.3f)
                    c.gameObject.SetActive(false);
            var root = Prim.Group("RiddleGraffiti", building, new Vector3(0, 3.1f + 1.45f, -0.04f));
            Writing(root, riddle, new Vector3(0.35f, 0, 0), Vector3.zero, new Vector2(width - 2.2f, 2.5f), 120, 60, Paint, Fonts.Title, FontStyle.BoldAndItalic);
            Writing(root, "?", new Vector3(-width / 2 + 0.75f, 0, 0), Vector3.zero, new Vector2(1.2f, 2.6f), 120, 260, Paint, Fonts.Title, FontStyle.Bold);
            // drips under the question mark
            for (int i = 0; i < 5; i++)
                Prim.Box("Drip", root, new Vector3(-width / 2 + 0.45f + i * 0.14f, -1.35f - (i % 3) * 0.09f, 0.01f), new Vector3(0.025f, 0.22f + (i % 3) * 0.16f, 0.005f), MatLib.Emissive(Prim.Hex("1E6A30"), Prim.Hex("3FD06A"), 1.1f), false);
            Prim.SpotLight(root, new Vector3(0, -2.6f, -2.2f), new Vector3(-38, 0, 0), Prim.Hex("B8FFC8"), 4f, 9f, 70f);
            return root;
        }

        /// <summary>
        /// A man lying on his back on the pavement, still, eyes closed, a letter in his right hand.
        /// <paramref name="headDir"/> is the direction from his feet to his head (along the ground).
        /// </summary>
        public static HumanoidRig Body(Transform parent, Vector3 feet, Vector3 headDir, string riddle, MonoBehaviour host, out Transform letter)
        {
            var r = new System.Random(feet.GetHashCode() & 0x7fffffff);
            var look = CharacterCatalog.Pedestrian(r);
            for (int i = 0; i < 30 && look.female; i++) look = CharacterCatalog.Pedestrian(r);
            look.name = "Victim";
            var rig = HumanoidRig.Build(look, parent, Vector3.zero, 0);
            rig.gameObject.name = "Victim (the Riddler's courier)";
            var anim = rig.gameObject.AddComponent<HumanoidAnimator>();
            anim.gesture = Gesture.None; anim.expression = Expression.Tired;
            foreach (var c in rig.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            headDir.y = 0; headDir.Normalize();
            // lying on his back: the chest faces the sky, the head points along the pavement
            rig.transform.SetPositionAndRotation(feet + Vector3.up * 0.13f, Quaternion.LookRotation(Vector3.up, headDir));
            letter = Letter(rig.transform, riddle, false);
            if (rig.rHand)
            {
                letter.SetParent(rig.rHand, false);
                letter.localPosition = new Vector3(0, -0.12f, 0.04f);
                letter.localRotation = Quaternion.Euler(0, 0, 0);
            }
            // a shop light spills over him, so he can be seen from the street
            var lamp = Prim.Group("VictimLight", rig.transform);
            lamp.position = feet + headDir * 0.9f + Vector3.up * 2.6f;
            Prim.PointLight(lamp, Vector3.zero, Prim.Hex("FFE0B8"), 4.5f, 6f);
            host.StartCoroutine(Still(rig, anim));
            return rig;
        }

        static IEnumerator Still(HumanoidRig rig, HumanoidAnimator anim)
        {
            // let the pose settle, then nothing moves: no breathing, no blinking, eyes shut
            for (int i = 0; i < 20; i++) yield return null;
            if (!rig) yield break;
            anim.enabled = false;
            foreach (var lid in new[] { rig.lLid, rig.rLid })
                if (lid) { lid.localScale = Vector3.one; lid.localPosition = new Vector3(0, 0, 0.002f); }
            if (rig.head) rig.head.localRotation = Quaternion.Euler(0, 0, 18f);   // turned a little to one side
            if (rig.lUpperArm) rig.lUpperArm.localRotation = Quaternion.Euler(0, 0, -12f);
            if (rig.rUpperArm) rig.rUpperArm.localRotation = Quaternion.Euler(0, 0, 28f);   // the hand with the letter, out to the side
        }

        /// <summary>A store room (or the room the Riddler rented): one bare bulb, the riddle on the wall and in a letter on the table.</summary>
        public class Room
        {
            public Transform root, detectiveStart, letter, wallText, door;
        }

        public static Room Storeroom(Transform parent, Vector3 origin, string riddle, bool riddlersRoom)
        {
            var room = new Room();
            var root = Prim.Group(riddlersRoom ? "RiddlersRoom" : "Storeroom", parent);
            root.position = origin;
            room.root = root;
            var plaster = MatLib.LitTex(TextureFactory.Noise("plaster", Prim.Hex("8A8274"), Prim.Hex("A49C8C"), 128, 10f, 41), Color.white, 0.15f);
            var floorM = MatLib.LitTex(TextureFactory.Noise("roomfloor", Prim.Hex("3A342C"), Prim.Hex("4C443A"), 128, 20f, 43), Color.white, 0.3f);
            var wood = MatLib.Lit(Prim.Hex("5A3E26"), 0.25f);
            float W = 5f, D = 5f, H = 2.9f;
            Prim.Box("Floor", root, new Vector3(0, -0.05f, 0), new Vector3(W, 0.1f, D), floorM);
            Prim.Box("Ceiling", root, new Vector3(0, H + 0.05f, 0), new Vector3(W, 0.1f, D), plaster);
            Prim.Box("WallN", root, new Vector3(0, H / 2, D / 2), new Vector3(W, H, 0.12f), plaster);
            Prim.Box("WallS", root, new Vector3(0, H / 2, -D / 2), new Vector3(W, H, 0.12f), plaster);
            Prim.Box("WallE", root, new Vector3(W / 2, H / 2, 0), new Vector3(0.12f, H, D), plaster);
            Prim.Box("WallW", root, new Vector3(-W / 2, H / 2, 0), new Vector3(0.12f, H, D), plaster);
            room.door = Prim.Box("Door", root, new Vector3(-1.4f, 1.05f, -D / 2 + 0.07f), new Vector3(0.95f, 2.1f, 0.05f), MatLib.Lit(Prim.Hex("3A2A1E"), 0.3f), false).transform;
            // the bulb on its wire
            Prim.Cyl("Wire", root, new Vector3(0, H - 0.25f, 0.3f), 0.006f, 0.5f, MatLib.Lit(Prim.Hex("111111"), 0.2f), false);
            Prim.Sphere("Bulb", root, new Vector3(0, H - 0.55f, 0.3f), Vector3.one * 0.09f, MatLib.Emissive(Color.white, Prim.Hex("FFD9A0"), 5f));
            Prim.PointLight(root, new Vector3(0, H - 0.65f, 0.3f), Prim.Hex("FFCF90"), 3.2f, 8f, true);
            Prim.PointLight(root, new Vector3(0, 1.2f, -1.6f), Prim.Hex("6F88B0"), 0.6f, 6f);   // a little cold fill from the door
            // the table, the chair, boxes
            Prim.Box("TableTop", root, new Vector3(0.6f, 0.76f, 1.3f), new Vector3(1.4f, 0.05f, 0.75f), wood);
            foreach (var lx in new[] { -0.62f, 0.62f }) foreach (var lz in new[] { -0.32f, 0.32f })
                    Prim.Box("TableLeg", root, new Vector3(0.6f + lx, 0.37f, 1.3f + lz), new Vector3(0.05f, 0.74f, 0.05f), wood, false);
            Prim.Box("ChairSeat", root, new Vector3(0.4f, 0.45f, 0.6f), new Vector3(0.45f, 0.05f, 0.45f), wood);
            Prim.Box("ChairBack", root, new Vector3(0.4f, 0.75f, 0.39f), new Vector3(0.45f, 0.55f, 0.04f), wood, false);
            var card = MatLib.Lit(Prim.Hex("7A6448"), 0.1f);
            for (int i = 0; i < 5; i++)
                Prim.Box("Box", root, new Vector3(-1.9f + (i % 2) * 0.5f, 0.25f + (i / 2) * 0.5f, 1.8f - (i % 3) * 0.55f), new Vector3(0.5f, 0.5f, 0.5f), card);
            if (riddlersRoom)
            {
                // the workbench of a man who was always building something, and his son's puzzles
                Prim.Box("Board", root, new Vector3(0.95f, 0.8f, 1.25f), new Vector3(0.3f, 0.015f, 0.2f), MatLib.Lit(Prim.Hex("1E5A2E"), 0.6f), false);
                for (int i = 0; i < 6; i++)
                    Prim.Box("Chip", root, new Vector3(0.85f + (i % 3) * 0.08f, 0.815f, 1.2f + (i / 3) * 0.08f), new Vector3(0.05f, 0.012f, 0.03f), MatLib.Lit(Prim.Hex("111111"), 0.5f), false);
                Prim.Box("ToyCube", root, new Vector3(0.15f, 0.82f, 1.45f), Vector3.one * 0.08f, MatLib.Lit(Prim.Hex("D04030"), 0.4f), false, new Vector3(0, 30, 0));
                Prim.Box("ToyCube2", root, new Vector3(0.25f, 0.82f, 1.5f), Vector3.one * 0.06f, MatLib.Lit(Prim.Hex("3070D0"), 0.4f), false, new Vector3(0, -20, 0));
                // newspaper cuttings pinned round the riddle
                for (int i = 0; i < 9; i++)
                    Prim.Box("Cutting", root, new Vector3(-2.1f + i * 0.52f, 2.45f - (i % 2) * 0.12f, D / 2 - 0.07f), new Vector3(0.34f, 0.24f, 0.005f), MatLib.Lit(Prim.Hex(i % 3 == 0 ? "D8D2C0" : "C8C0AA"), 0.1f), false, new Vector3(0, 0, (i % 3 - 1) * 4f));
            }
            // the riddle on the north wall, and the letter on the table
            var wall = Prim.Group("WallRiddle", root, new Vector3(0, 1.45f, D / 2 - 0.075f));
            Writing(wall, riddle, new Vector3(0.3f, 0, 0), Vector3.zero, new Vector2(3.4f, 1.5f), 160, 70, Paint * 0.9f, Fonts.Title, FontStyle.BoldAndItalic);
            Writing(wall, "?", new Vector3(-2.05f, 0, 0), Vector3.zero, new Vector2(0.7f, 1.6f), 160, 200, Paint, Fonts.Title, FontStyle.Bold);
            room.wallText = wall;
            room.letter = Letter(root, riddle, false);
            room.letter.localPosition = new Vector3(0.45f, 0.787f, 1.2f);
            room.letter.localRotation = Quaternion.Euler(90, 12, 0);   // flat on the table, words up
            room.detectiveStart = Prim.Group("DetectiveStart", root, new Vector3(-1.4f, 0, -1.6f));
            return room;
        }
    }
}
