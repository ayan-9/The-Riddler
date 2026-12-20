using Riddler.UI;
using Riddler.Util;
using UnityEngine;

namespace Riddler.World
{
    /// <summary>Hero props used in cinematics: the Director's handbag and the card.</summary>
    public static class Props
    {
        /// <summary>
        /// The playing card from the attached artwork. Real card proportions from the image aspect
        /// (352x559). The face is a -Z facing quad; the back is a plain dark-red pattern.
        /// </summary>
        public static Transform Card(Transform parent)
        {
            var root = Prim.Group("Card", parent);
            float w = 0.063f, h = w * 559f / 352f;
            var tex = TextureFactory.JokerCard();
            Prim.Box("Edge", root, Vector3.zero, new Vector3(w, h, 0.0006f), MatLib.Lit(Prim.Hex("EDE8DC"), 0.3f), false);
            if (tex != null)
                Prim.Quad("Face", root, new Vector3(0, 0, -0.00035f), new Vector2(w, h), MatLib.LitTex(tex, Color.white * 0.74f, 0.1f, "JokerCardFace"));   // matte, so lamps don't burn it out
            Prim.Quad("Back", root, new Vector3(0, 0, 0.00035f), new Vector2(w * 0.94f, h * 0.95f),
                MatLib.LitTex(TextureFactory.Noise("cardback", Prim.Hex("5A0E12"), Prim.Hex("7A1A1E"), 64, 24f, 21), Color.white, 0.4f, "cardback"), new Vector3(0, 180, 0));
            return root;
        }

        /// <summary>A structured leather handbag with a clasp; the lid hinges open.</summary>
        public static Transform Handbag(Transform parent, out Transform flap)
        {
            var root = Prim.Group("Handbag", parent);
            var leather = MatLib.Lit(Prim.Hex("2A1712"), 0.55f);
            var gold = MatLib.Lit(Prim.Hex("C9A24A"), 0.8f, 1f);
            Prim.Box("Body", root, new Vector3(0, 0.11f, 0), new Vector3(0.3f, 0.2f, 0.12f), leather, false);
            Prim.Box("Base", root, new Vector3(0, 0.005f, 0), new Vector3(0.31f, 0.01f, 0.13f), MatLib.Lit(Prim.Hex("1A0E0B"), 0.4f), false);
            // handle (three segments forming an arch)
            Prim.Box("HandleL", root, new Vector3(-0.085f, 0.26f, 0), new Vector3(0.015f, 0.1f, 0.015f), leather, false, new Vector3(0, 0, -25));
            Prim.Box("HandleR", root, new Vector3(0.085f, 0.26f, 0), new Vector3(0.015f, 0.1f, 0.015f), leather, false, new Vector3(0, 0, 25));
            Prim.Box("HandleTop", root, new Vector3(0, 0.305f, 0), new Vector3(0.12f, 0.015f, 0.015f), leather, false);
            flap = Prim.Group("FlapHinge", root, new Vector3(0, 0.21f, 0.06f));
            Prim.Box("Flap", flap, new Vector3(0, -0.005f, -0.06f), new Vector3(0.305f, 0.01f, 0.125f), leather, false);
            Prim.Box("FlapFront", flap, new Vector3(0, -0.04f, -0.123f), new Vector3(0.305f, 0.07f, 0.006f), leather, false);
            Prim.Box("Clasp", flap, new Vector3(0, -0.07f, -0.128f), new Vector3(0.03f, 0.02f, 0.006f), gold, false);
            return root;
        }
    }

    /// <summary>Distant city massing for rooftop and office views: lit facades in fog.</summary>
    public static class Skyline
    {
        public static void Build(Transform parent, Vector3 center, float innerR, float outerR, int count, float baseY, int seed, float minH = 10, float maxH = 55)
        {
            var root = Prim.Group("Skyline", parent);
            var r = new System.Random(seed);
            // facade tiles hold 4x4 windows of ~3.2 m; materials are bucketed by tower size so
            // windows keep a believable scale while towers still batch together
            var mats = new System.Collections.Generic.Dictionary<string, Material>();
            Material Mat(int v, float w, float h)
            {
                int wb = Mathf.Clamp(Mathf.RoundToInt(w / 6f), 1, 4), hb = Mathf.Clamp(Mathf.RoundToInt(h / 15f), 1, 6);
                string key = v + "_" + wb + "_" + hb;
                if (mats.TryGetValue(key, out var m)) return m;
                Texture2D em;
                var tex = TextureFactory.Facade("sky" + v, Color.Lerp(Prim.Hex("4A4640"), Prim.Hex("6A6A70"), v / 6f), Prim.Hex("222222"), 300 + v, 0.3f + v * 0.04f, out em);
                m = new Material(MatLib.Emissive(Color.white, Color.white, 1.6f)) { name = "sky" + key };
                m.SetTexture("_BaseMap", tex); m.SetTexture("_EmissionMap", em);
                m.SetTextureScale("_BaseMap", new Vector2(wb * 6f / 12.8f, hb * 15f / 12.8f));
                return mats[key] = m;
            }
            var roofM = MatLib.Lit(Prim.Hex("1A1A1C"), 0.2f);
            var tankM = MatLib.Lit(Prim.Hex("0E0E0E"), 0.4f);
            for (int i = 0; i < count; i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2f;
                float d = Mathf.Lerp(innerR, outerR, Mathf.Sqrt((float)r.NextDouble()));
                float h = Mathf.Lerp(minH, maxH, Mathf.Pow((float)r.NextDouble(), 2.2f));
                float w = 8 + (float)r.NextDouble() * 14, dd = 8 + (float)r.NextDouble() * 14;
                var pos = center + new Vector3(Mathf.Cos(a) * d, baseY + h / 2, Mathf.Sin(a) * d);
                var b = Prim.Box("Tower", root, pos, new Vector3(w, h, dd), Mat(r.Next(6), Mathf.Max(w, dd), h), false, new Vector3(0, (float)r.NextDouble() * 90, 0));
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var top = Prim.Box("Roof", b.transform, new Vector3(0, 0.5f, 0), new Vector3(1.01f, 0.02f, 1.01f), roofM, false);
                if (r.NextDouble() < 0.5)
                    Prim.Cyl("Tank", b.transform, new Vector3(0.2f, 0.5f + 1.2f / h, 0.2f), 1.4f / w, 2.4f / h, tankM, false);
                if (r.NextDouble() < 0.25)   // red aircraft warning light
                    Prim.Sphere("Beacon", b.transform, new Vector3(0, 0.5f + 0.6f / h, 0), new Vector3(0.5f / w, 0.5f / h, 0.5f / dd), MatLib.Emissive(Color.red, Prim.Hex("FF2010"), 6f));
            }
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            StaticBatchingUtility.Combine(root.gameObject);
        }
    }

    /// <summary>The roof of Universal Heights, Gulistan-e-Johar, at night: the confrontation set.</summary>
    public class Rooftop
    {
        public Transform root, detectiveStart, detectiveMark, riddlerMark, officerMark, exitDoor, explosionPoint;
        public Light[] workLights;
    }

    public static class RooftopBuilder
    {
        public static Rooftop Build(Transform parent)
        {
            var r = new Rooftop();
            var root = Prim.Group("Rooftop", parent);
            r.root = root;
            var concrete = MatLib.LitTex(TextureFactory.Noise("roofconc", Prim.Hex("3C3A38"), Prim.Hex("55524E"), 128, 16f, 31), Color.white, 0.35f);
            concrete.SetTextureScale("_BaseMap", new Vector2(6, 6));
            var wall = MatLib.Lit(Prim.Hex("6A645C"), 0.1f);
            Prim.Box("RoofSlab", root, new Vector3(0, -0.15f, 0), new Vector3(26, 0.3f, 26), concrete);
            Prim.Box("BuildingBody", root, new Vector3(0, -20.3f, 0), new Vector3(26, 40, 26), MatLib.Lit(Prim.Hex("47433E"), 0.1f), false);
            // parapets
            Prim.Box("Parapet_N", root, new Vector3(0, 0.5f, 13), new Vector3(26.4f, 1f, 0.4f), wall);
            Prim.Box("Parapet_S", root, new Vector3(0, 0.5f, -13), new Vector3(26.4f, 1f, 0.4f), wall);
            Prim.Box("Parapet_E", root, new Vector3(13, 0.5f, 0), new Vector3(0.4f, 1f, 26), wall);
            Prim.Box("Parapet_W", root, new Vector3(-13, 0.5f, 0), new Vector3(0.4f, 1f, 26), wall);
            // stair housing with door (exit)
            Prim.Box("StairHouse", root, new Vector3(-8, 1.5f, -8), new Vector3(4, 3, 4), wall);
            Prim.Box("StairDoor", root, new Vector3(-8, 1.05f, -5.98f), new Vector3(1.1f, 2.1f, 0.05f), MatLib.Lit(Prim.Hex("2A2E30"), 0.5f, 0.6f), false);
            Prim.Box("DoorLampBracket", root, new Vector3(-8, 2.5f, -5.97f), new Vector3(0.36f, 0.16f, 0.06f), MatLib.Lit(Prim.Hex("2A2E30"), 0.5f, 0.6f), false);
            Prim.Box("DoorLamp", root, new Vector3(-8, 2.5f, -5.89f), new Vector3(0.3f, 0.12f, 0.12f), MatLib.Emissive(Color.white, Prim.Hex("CFE6FF"), 4f), false);
            Prim.PointLight(root, new Vector3(-8, 2.4f, -5.2f), Prim.Hex("BFD8FF"), 2f, 7f);
            r.exitDoor = Prim.Group("ExitDoor", root, new Vector3(-8, 0, -5.4f));
            // the building's name over the roof door, and the back of its big roof sign along the north edge
            UIFactory.WorldText(root, "UNIVERSAL HEIGHTS  -  ROOF", new Vector3(-8, 2.82f, -5.96f), Vector3.zero, new Vector2(3.6f, 0.3f), 40, Prim.Hex("D8D4C8"));
            var signM = MatLib.Lit(Prim.Hex("1A1A1A"), 0.4f);
            Prim.Box("RoofSignBack", root, new Vector3(0, 3.2f, 12.4f), new Vector3(16f, 2.6f, 0.2f), signM, false);
            foreach (var x in new[] { -6f, 0f, 6f }) Prim.Box("RoofSignLeg", root, new Vector3(x, 1.2f, 12.4f), new Vector3(0.15f, 2.4f, 0.15f), MatLib.Lit(Prim.Hex("2A2A2A"), 0.4f, 0.7f), false);
            Prim.PointLight(root, new Vector3(0, 3.2f, 13.4f), Prim.Hex("7FFFA0"), 2.5f, 8f);   // its green glow spilling over the edge
            // water tanks, a dead billboard frame, AC junk, satellite dish
            for (int i = 0; i < 4; i++)
                Prim.Cyl("WaterTank", root, new Vector3(6 + (i % 2) * 2.2f, 0.9f, 7 + (i / 2) * 2.2f), 1.6f, 1.8f, MatLib.Lit(Prim.Hex("111111"), 0.5f));
            var steel = MatLib.Lit(Prim.Hex("2A2A2A"), 0.4f, 0.7f);
            Prim.Box("BillboardFrame", root, new Vector3(9, 6, -11), new Vector3(9, 4.5f, 0.2f), MatLib.Emissive(Prim.Hex("0A0A0A"), Prim.Hex("3FAE5A"), 0.25f), false);
            Prim.Box("BillboardLeg1", root, new Vector3(6, 2, -11.2f), new Vector3(0.2f, 4, 0.2f), steel);
            Prim.Box("BillboardLeg2", root, new Vector3(12, 2, -11.2f), new Vector3(0.2f, 4, 0.2f), steel);
            Prim.Box("AC1", root, new Vector3(-10, 0.4f, 6), new Vector3(1, 0.8f, 0.8f), MatLib.Lit(Prim.Hex("8A8880"), 0.3f));
            Prim.Box("AC2", root, new Vector3(-10, 0.4f, 7.2f), new Vector3(1, 0.8f, 0.8f), MatLib.Lit(Prim.Hex("8A8880"), 0.3f));
            Prim.Cyl("Dish", root, new Vector3(-11, 1.2f, -2), 1.2f, 0.05f, MatLib.Lit(Prim.Hex("C8C6C0"), 0.4f), false, new Vector3(50, 30, 0));
            Prim.Cyl("DishMast", root, new Vector3(-11, 0.5f, -2), 0.08f, 1.0f, steel, false);
            Prim.Box("DishFoot", root, new Vector3(-11, 0.03f, -2), new Vector3(0.6f, 0.06f, 0.6f), steel, false);
            // puddles (glossy) reflecting the work lights
            var puddle = MatLib.Lit(Prim.Hex("101214"), 0.97f);
            Prim.Box("Puddle1", root, new Vector3(1.2f, 0.005f, -1.5f), new Vector3(3, 0.01f, 2), puddle, false, new Vector3(0, 20, 0));
            Prim.Box("Puddle2", root, new Vector3(-2.5f, 0.005f, 1.8f), new Vector3(2, 0.01f, 1.4f), puddle, false, new Vector3(0, -15, 0));
            // police work lights placed by Bilal's team: hard key from one side, cold rim from the other
            var key = Prim.Group("WorkLightKey", root, new Vector3(-4.5f, 0, 1.2f));
            Prim.Cyl("Stand", key, new Vector3(0, 0.9f, 0), 0.05f, 1.8f, steel, false);
            Prim.Box("Head", key, new Vector3(0, 1.85f, 0), new Vector3(0.4f, 0.3f, 0.15f), MatLib.Emissive(Color.white, Prim.Hex("FFE2B0"), 5f), false, new Vector3(0, 70, 0));
            var keyL = Prim.SpotLight(key, new Vector3(0.1f, 1.85f, 0), new Vector3(15, 80, 0), Prim.Hex("FFD7A0"), 16f, 18f, 55f, true);
            var rim = Prim.SpotLight(root, new Vector3(4f, 3.2f, 3.5f), new Vector3(30, -130, 0), Prim.Hex("7FA8FF"), 10f, 16f, 50f);
            r.workLights = new[] { keyL, rim };
            // police beacon glow from the street below
            Prim.PointLight(root, new Vector3(0, -3, -16), Prim.Hex("3050FF"), 4f, 18f);
            Prim.PointLight(root, new Vector3(4, -3, -16), Prim.Hex("FF2020"), 3f, 18f);

            r.riddlerMark = Prim.Group("RiddlerMark", root, new Vector3(0, 0, 1.0f));
            r.officerMark = Prim.Group("OfficerMark", root, new Vector3(0.45f, 0, 1.75f));
            r.detectiveMark = Prim.Group("DetectiveMark", root, new Vector3(0, 0, -0.7f));
            r.detectiveStart = Prim.Group("DetectiveStart", root, new Vector3(-8, 0, -5.2f));
            // the explosion happens in the city beyond the Riddler (north)
            r.explosionPoint = Prim.Group("ExplosionPoint", root, new Vector3(-35, 6, 150));
            Skyline.Build(root, new Vector3(0, 0, 0), 40, 260, 140, -40, 77, 20, 70);
            return r;
        }
    }

    /// <summary>Director Zara Malik's office at the Sindh Police Cyber Crime Cell, at dusk.</summary>
    public class Office
    {
        public Transform root, directorStart, directorMark, detectiveStart, detectiveMark, doorMark, cardRest, desk;
        public Transform directorSeat, visitorSeat, bagStart, bagDrop, bagPass, bagAside;
        public Light deskLamp, ceiling;
    }

    public static class OfficeBuilder
    {
        public const float W = 8f, D = 7f, H = 3.1f;

        public static Office Build(Transform parent)
        {
            var o = new Office();
            var root = Prim.Group("Office", parent);
            o.root = root;
            float hw = W / 2, hd = D / 2;
            var wallM = MatLib.LitTex(TextureFactory.Noise("officewall", Prim.Hex("8C857A"), Prim.Hex("9A9388"), 128, 5f, 41), Color.white, 0.15f);
            var carpet = MatLib.LitTex(TextureFactory.Noise("carpet", Prim.Hex("2E3236"), Prim.Hex("3A3E42"), 128, 40f, 43), Color.white, 0.05f);
            var wood = MatLib.Lit(Prim.Hex("4A3020"), 0.55f);
            var dark = MatLib.Lit(Prim.Hex("1E1A18"), 0.4f);
            Prim.Box("Floor", root, new Vector3(0, -0.05f, 0), new Vector3(W, 0.1f, D), carpet);
            Prim.Box("Ceiling", root, new Vector3(0, H + 0.05f, 0), new Vector3(W, 0.1f, D), MatLib.Lit(Prim.Hex("8A8680"), 0.05f));
            Prim.Box("Wall_N", root, new Vector3(0, H / 2, hd + 0.1f), new Vector3(W + 0.4f, H, 0.2f), wallM);
            Prim.Box("Wall_W", root, new Vector3(-hw - 0.1f, H / 2, 0), new Vector3(0.2f, H, D), wallM);
            // south wall with door at x -2.9..-1.9
            Prim.Box("Wall_S_a", root, new Vector3((-hw - 2.9f) / 2, H / 2, -hd - 0.1f), new Vector3(hw - 2.9f, H, 0.2f), wallM);
            Prim.Box("Wall_S_b", root, new Vector3((hw - 1.9f) / 2, H / 2, -hd - 0.1f), new Vector3(hw + 1.9f, H, 0.2f), wallM);
            Prim.Box("Wall_S_top", root, new Vector3(-2.4f, (2.2f + H) / 2, -hd - 0.1f), new Vector3(1f, H - 2.2f, 0.2f), wallM);
            var hinge = Prim.Group("DoorHinge", root, new Vector3(-2.9f, 0, -hd - 0.1f));
            hinge.localRotation = Quaternion.Euler(0, 80, 0);   // door stands open
            Prim.Box("DoorLeaf", hinge, new Vector3(0.5f, 1.1f, 0), new Vector3(0.98f, 2.18f, 0.05f), wood, false);
            Prim.Box("Corridor", root, new Vector3(-2.4f, H / 2, -hd - 2.6f), new Vector3(3f, H, 0.2f), MatLib.Lit(Prim.Hex("6E6A62"), 0.1f));
            Prim.Box("CorridorFloor", root, new Vector3(-2.4f, -0.05f, -hd - 1.3f), new Vector3(3f, 0.1f, 2.6f), carpet);
            Prim.PointLight(root, new Vector3(-2.4f, 2.6f, -hd - 1.3f), Prim.Hex("D8E8FF"), 1f, 5f);
            o.doorMark = Prim.Group("DoorMark", root, new Vector3(-2.4f, 0, -hd + 0.3f));
            o.detectiveStart = Prim.Group("DetectiveStart", root, new Vector3(-2.4f, 0, -hd - 1.6f));

            // east wall: floor-to-ceiling window over the city at dusk, with half-open blinds
            Prim.Box("Wall_E_low", root, new Vector3(hw + 0.1f, 0.35f, 0), new Vector3(0.2f, 0.7f, D), wallM);
            Prim.Box("Wall_E_top", root, new Vector3(hw + 0.1f, H - 0.15f, 0), new Vector3(0.2f, 0.3f, D), wallM);
            for (int i = -1; i <= 1; i++) Prim.Box("Mullion", root, new Vector3(hw + 0.1f, H / 2, i * 2.3f), new Vector3(0.12f, H, 0.08f), dark);
            Prim.Box("Glass", root, new Vector3(hw + 0.12f, 1.55f, 0), new Vector3(0.02f, 2.1f, D), MatLib.Glass(new Color(0.8f, 0.7f, 0.6f, 0.08f)), false);
            for (int s = 0; s < 9; s++)
                Prim.Box("Blind", root, new Vector3(hw - 0.05f, 2.6f - s * 0.06f, -1.8f), new Vector3(0.06f, 0.008f, 2.2f), MatLib.Lit(Prim.Hex("C8C0B0"), 0.2f), false, new Vector3(0, 0, 35));
            // headrail fixed under the wall above the window, and the ladder cords the slats hang on
            Prim.Box("BlindHeadrail", root, new Vector3(hw - 0.05f, H - 0.33f, -1.8f), new Vector3(0.07f, 0.06f, 2.25f), MatLib.Lit(Prim.Hex("C8C0B0"), 0.2f), false);
            Prim.Box("BlindRailMount", root, new Vector3(hw + 0.0f, H - 0.32f, -1.8f), new Vector3(0.1f, 0.04f, 0.1f), MatLib.Lit(Prim.Hex("C8C0B0"), 0.2f), false);
            foreach (var cz in new[] { -2.7f, -0.9f })
                Prim.Box("BlindCord", root, new Vector3(hw - 0.05f, (H - 0.33f + 2.1f) / 2f, cz), new Vector3(0.006f, H - 0.33f - 2.1f, 0.006f), MatLib.Lit(Prim.Hex("B8B0A0"), 0.1f), false);
            Skyline.Build(root, new Vector3(hw + 120, 0, 0), 30, 220, 110, -60, 913, 30, 90);

            // desk facing the room (Director sits on the window side)
            var desk = Prim.Group("Desk", root, new Vector3(1.6f, 0, 0.4f));
            o.desk = desk;
            Prim.Box("Top", desk, new Vector3(0, 0.76f, 0), new Vector3(0.95f, 0.05f, 1.9f), wood);
            Prim.Box("Modesty", desk, new Vector3(-0.42f, 0.4f, 0), new Vector3(0.05f, 0.7f, 1.8f), wood);
            Prim.Box("Pedestal", desk, new Vector3(0.05f, 0.37f, 0.6f), new Vector3(0.8f, 0.74f, 0.5f), wood);
            Prim.Box("Pedestal2", desk, new Vector3(0.05f, 0.37f, -0.6f), new Vector3(0.8f, 0.74f, 0.5f), wood);
            Prim.Box("Monitor", desk, new Vector3(0.25f, 1.02f, 0.45f), new Vector3(0.04f, 0.32f, 0.55f), dark, false, new Vector3(0, 0, 0));
            Prim.Box("MonitorNeck", desk, new Vector3(0.27f, 0.835f, 0.45f), new Vector3(0.03f, 0.11f, 0.06f), dark, false);
            Prim.Box("MonitorFoot", desk, new Vector3(0.27f, 0.79f, 0.45f), new Vector3(0.16f, 0.01f, 0.2f), dark, false);
            Prim.Box("Screen", desk, new Vector3(0.226f, 1.02f, 0.45f), new Vector3(0.005f, 0.28f, 0.5f), MatLib.Emissive(Prim.Hex("0A1420"), Prim.Hex("3A6AA0"), 0.5f), false);
            Prim.Box("Files", desk, new Vector3(0.0f, 0.8f, 0.08f), new Vector3(0.24f, 0.05f, 0.32f), MatLib.Lit(Prim.Hex("B8A47A"), 0.1f), false, new Vector3(0, 8, 0));
            Prim.Box("Nameplate", desk, new Vector3(-0.36f, 0.81f, 0.05f), new Vector3(0.05f, 0.06f, 0.32f), MatLib.Lit(Prim.Hex("1A1A1A"), 0.7f), false);
            Riddler.UI.UIFactory.WorldText(desk, "DIR. ZARA MALIK", new Vector3(-0.39f, 0.81f, 0.05f), new Vector3(0, 90, 0), new Vector2(0.3f, 0.05f), 30, Prim.Hex("D9C28A"));
            // the card is laid at the desk's front edge, right in front of the visitor chair, well clear of bag and files
            o.cardRest = Prim.Group("CardRest", desk, new Vector3(-0.33f, 0.7865f, -0.6f));
            o.bagStart = Prim.Group("BagStart", desk, new Vector3(0.25f, 0.785f, -0.22f));   // by her hand
            o.bagDrop = o.bagStart;
            o.bagPass = Prim.Group("BagPass", desk, new Vector3(-0.3f, 0.785f, -0.25f));     // slid across to him
            o.bagAside = Prim.Group("BagAside", desk, new Vector3(-0.22f, 0.785f, 0.3f));    // set aside, out of the card's shots
            var lamp = Prim.Group("DeskLamp", desk, new Vector3(0.2f, 0.785f, -0.75f));
            Prim.Cyl("Base", lamp, new Vector3(0, 0.01f, 0), 0.14f, 0.02f, MatLib.Lit(Prim.Hex("8A6A30"), 0.8f, 1f), false);
            Prim.Cyl("Stem", lamp, new Vector3(0, 0.2f, 0), 0.02f, 0.4f, MatLib.Lit(Prim.Hex("8A6A30"), 0.8f, 1f), false);
            Prim.Cyl("Shade", lamp, new Vector3(0, 0.42f, 0), 0.26f, 0.16f, MatLib.Emissive(Prim.Hex("204030"), Prim.Hex("FFC070"), 0.4f), false);
            o.deskLamp = Prim.PointLight(lamp, new Vector3(0, 0.3f, 0), Prim.Hex("FFC27A"), 2.2f, 4f, true);
            var chair = Prim.Group("Chair", root, new Vector3(2.45f, 0, 0.4f));
            o.directorSeat = Prim.Group("DirectorSeat", root, new Vector3(2.51f, 0, 0.4f));
            o.directorSeat.localRotation = Quaternion.Euler(0, -90f, 0);
            Prim.Box("Seat", chair, new Vector3(0, 0.48f, 0), new Vector3(0.55f, 0.08f, 0.55f), dark);
            Prim.Box("Back", chair, new Vector3(0.27f, 0.95f, 0), new Vector3(0.08f, 0.9f, 0.55f), dark, false);
            Prim.Cyl("GasLift", chair, new Vector3(0, 0.25f, 0), 0.06f, 0.46f, MatLib.Lit(Prim.Hex("303030"), 0.6f, 0.8f), false);
            Prim.Cyl("StarBase", chair, new Vector3(0, 0.035f, 0), 0.62f, 0.05f, dark, false);
            // visitor chairs, shelves with case binders, a framed city map, a plant
            foreach (var z in new[] { -0.2f, 1.0f })
            {
                var vc = Prim.Group("VisitorChair", root, new Vector3(0.6f, 0, z));
                if (z < 0)
                {
                    o.visitorSeat = Prim.Group("VisitorSeat", root, new Vector3(0.54f, 0, z));
                    o.visitorSeat.localRotation = Quaternion.Euler(0, 90f, 0);
                }
                Prim.Box("Seat", vc, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.06f, 0.5f), MatLib.Lit(Prim.Hex("3A2A22"), 0.3f));
                Prim.Box("Back", vc, new Vector3(-0.23f, 0.8f, 0), new Vector3(0.05f, 0.65f, 0.5f), MatLib.Lit(Prim.Hex("3A2A22"), 0.3f), false);
                foreach (var lx in new[] { -0.21f, 0.21f })
                    foreach (var lz in new[] { -0.21f, 0.21f })
                        Prim.Box("Leg", vc, new Vector3(lx, 0.21f, lz), new Vector3(0.04f, 0.42f, 0.04f), MatLib.Lit(Prim.Hex("2A1E18"), 0.3f), false);
            }
            var shelf = Prim.Group("Shelf", root, new Vector3(-hw + 0.25f, 0, 0.5f));
            Prim.Box("Body", shelf, new Vector3(0, 1.1f, 0), new Vector3(0.4f, 2.2f, 2.4f), wood);
            var rr = new System.Random(8);
            for (int s = 0; s < 5; s++)
                for (int b = 0; b < 14; b++)
                    if (rr.NextDouble() < 0.85)
                        Prim.Box("Binder", shelf, new Vector3(0.05f, 0.3f + s * 0.42f, -1.1f + b * 0.16f), new Vector3(0.3f, 0.32f, 0.07f),
                            MatLib.Lit(rr.NextDouble() < 0.5 ? Prim.Hex("1E3A5A") : Prim.Hex("5A1E1E"), 0.3f), false);
            Prim.Box("MapFrame", root, new Vector3(-0.5f, 1.7f, hd - 0.02f), new Vector3(2.2f, 1.3f, 0.04f), dark, false);
            Prim.Box("Map", root, new Vector3(-0.5f, 1.7f, hd - 0.045f), new Vector3(2.05f, 1.15f, 0.01f),
                MatLib.LitTex(TextureFactory.Noise("citymap", Prim.Hex("C8C2B0"), Prim.Hex("8AA0A8"), 128, 14f, 47), Color.white, 0.2f), false);
            Riddler.UI.UIFactory.WorldText(root, "KARACHI  -  OPERATIONAL MAP", new Vector3(-0.5f, 2.42f, hd - 0.05f), Vector3.zero, new Vector2(2f, 0.12f), 30, Prim.Hex("D8D2C4"));
            var plant = Prim.Group("Plant", root, new Vector3(hw - 0.5f, 0, hd - 0.5f));
            Prim.Cyl("Pot", plant, new Vector3(0, 0.25f, 0), 0.4f, 0.5f, MatLib.Lit(Prim.Hex("5A4A3A"), 0.3f));
            Prim.Cyl("Stem", plant, new Vector3(0, 0.83f, 0), 0.045f, 0.75f, MatLib.Lit(Prim.Hex("3A3020"), 0.2f), false);
            for (int i = 0; i < 7; i++)
                Prim.Sphere("Leaf", plant, new Vector3(Mathf.Cos(i) * 0.15f, 0.7f + i * 0.08f, Mathf.Sin(i) * 0.15f), new Vector3(0.3f, 0.12f, 0.2f), MatLib.Lit(Prim.Hex("2E4A26"), 0.3f));

            o.ceiling = Prim.PointLight(root, new Vector3(-0.5f, H - 0.3f, 0), Prim.Hex("FFE6C8"), 1.8f, 9f);
            Prim.PointLight(root, new Vector3(hw - 0.8f, 1.8f, 0), Prim.Hex("FF9A5A"), 1.6f, 6f);   // dusk bounce off the window

            o.directorStart = Prim.Group("DirectorStart", root, new Vector3(hw - 0.55f, 0, -1.3f));
            o.directorMark = Prim.Group("DirectorMark", root, new Vector3(0.75f, 0, -1.25f));
            o.detectiveMark = Prim.Group("DetectiveMark", root, new Vector3(-0.35f, 0, -1.5f));
            return o;
        }
    }

    /// <summary>
    /// Holds a prop on a bone without inheriting the bone's twist: the prop follows the bone's
    /// position (plus an offset in the holder's facing space) and stays upright, or turns its face
    /// toward a viewer (a card held up to the eyes). Runs after the procedural animator.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class PropFollow : MonoBehaviour
    {
        public Transform bone, holder, viewer, bone2;
        public Vector3 offset, euler;
        public bool boneLocal;   // offset is in the bone's own space (rides exactly with the fingers)

        public static PropFollow Hold(Transform prop, Transform bone, Transform holder, Vector3 offset, Vector3 euler, Transform viewer = null)
        {
            prop.SetParent(null, true);
            var f = prop.GetComponent<PropFollow>(); if (f == null) f = prop.gameObject.AddComponent<PropFollow>();
            f.enabled = true;
            f.bone = bone; f.holder = holder; f.offset = offset; f.euler = euler; f.viewer = viewer;
            f.bone2 = null; f.boneLocal = false;
            f.LateUpdate();
            return f;
        }

        /// <summary>Held in the fingers: offset is in the hand bone's local space, so the prop never drifts off the hand.</summary>
        public static PropFollow HoldInHand(Transform prop, Transform hand, Transform holder, Vector3 handLocalOffset, Transform viewer)
        {
            var f = Hold(prop, hand, holder, handLocalOffset, Vector3.zero, viewer);
            f.boneLocal = true; f.LateUpdate();
            return f;
        }

        /// <summary>Held in both hands: follows the point between them.</summary>
        public static PropFollow HoldBetween(Transform prop, Transform handA, Transform handB, Transform holder, Vector3 offset, Vector3 euler)
        {
            var f = Hold(prop, handA, holder, offset, euler);
            f.bone2 = handB; f.LateUpdate();
            return f;
        }

        public static void Release(Transform prop, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            var f = prop.GetComponent<PropFollow>(); if (f) f.enabled = false;
            prop.SetParent(parent, false);
            prop.localPosition = localPos; prop.localRotation = Quaternion.Euler(localEuler);
        }

        void LateUpdate()
        {
            if (!bone) return;
            var yaw = Quaternion.Euler(0, holder ? holder.eulerAngles.y : 0, 0);
            var anchor = bone2 ? (bone.position + bone2.position) * 0.5f : bone.position;
            transform.position = boneLocal ? bone.TransformPoint(offset) : anchor + yaw * offset;
            if (viewer)
            {
                var to = transform.position - viewer.position;
                if (to.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            }
            else transform.rotation = yaw * Quaternion.Euler(euler);
        }
    }

    /// <summary>A distant explosion: flash, fireball, rising smoke, delayed boom.</summary>
    public static class ExplosionFX
    {
        public static void Spawn(Vector3 pos, MonoBehaviour host, Transform listener)
        {
            host.StartCoroutine(Run(pos, listener, 1f, -1f));
        }

        /// <summary>Scaled blast that removes itself (fire, smoke and lights) after `lifetime` seconds.</summary>
        public static void Spawn(Vector3 pos, MonoBehaviour host, Transform listener, float scale, float lifetime)
        {
            host.StartCoroutine(Run(pos, listener, scale, lifetime));
        }

        static System.Collections.IEnumerator Run(Vector3 pos, Transform listener, float scale, float lifetime)
        {
            var root = new GameObject("Explosion").transform;
            root.position = pos;
            var flash = Prim.PointLight(root, Vector3.zero, Prim.Hex("FFA040"), 0f, 220f * Mathf.Max(0.3f, scale));
            var ball = Prim.Sphere("Fireball", root, Vector3.zero, Vector3.one, MatLib.Emissive(Prim.Hex("FF8A20"), Prim.Hex("FF6A10"), 3.5f));
            ball.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // layered lobes so the fireball reads as a billowing burst, not a disc
            var lobeM = MatLib.Emissive(Prim.Hex("C8401A"), Prim.Hex("FF4A10"), 2.2f);
            for (int i = 0; i < 6; i++)
            {
                var d = Quaternion.Euler(Random.Range(-20f, 60f), i * 60f + Random.Range(-15f, 15f), 0) * Vector3.forward;
                var lobe = Prim.Sphere("Lobe", ball.transform, d * 0.45f + Vector3.up * 0.15f, Vector3.one * Random.Range(0.45f, 0.75f), lobeM);
                lobe.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var core = Prim.Sphere("Core", ball.transform, Vector3.zero, Vector3.one * 0.6f, MatLib.Emissive(Color.white, Prim.Hex("FFD070"), 6f));
            // smoke column
            var smokeGo = new GameObject("Smoke"); smokeGo.transform.SetParent(root, false);
            var ps = smokeGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.startLifetime = 9f; main.startSpeed = 6f * scale; main.startSize = 14f * scale; main.maxParticles = lifetime > 0 ? 120 : 300;
            main.startColor = new Color(0.12f, 0.1f, 0.1f, 0.6f); main.gravityModifier = -0.12f;
            var em = ps.emission; em.rateOverTime = 26f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18; sh.radius = 4 * scale; sh.rotation = new Vector3(-90, 0, 0);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
            smokeGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatLib.Particle(new Color(0.15f, 0.13f, 0.12f, 0.55f));
            ps.Play();
            float t = 0;
            while (t < 3.5f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.35f);
                ball.transform.localScale = Vector3.one * scale * Mathf.Lerp(2f, 26f, Mathf.Sqrt(k)) * (t > 1.2f ? Mathf.Clamp01(1f - (t - 1.2f) / 2.3f) : 1f);
                flash.intensity = t < 0.15f ? Mathf.Lerp(0, 60f, t / 0.15f) : Mathf.Lerp(60f, 4f, (t - 0.15f) / 3.3f);
                yield return null;
            }
            Object.Destroy(ball);
            flash.intensity = 4f;   // fire keeps burning
            var fire = Prim.PointLight(root, Vector3.down * 4f * scale, Prim.Hex("FF6A20"), 6f, 60f * Mathf.Max(0.3f, scale));
            if (lifetime <= 0) yield break;
            yield return new WaitForSeconds(Mathf.Max(0f, lifetime - 3.5f));
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            for (float f = 0; f < 3f; f += Time.deltaTime)
            {
                flash.intensity = Mathf.Lerp(4f, 0f, f / 3f); fire.intensity = Mathf.Lerp(6f, 0f, f / 3f);
                yield return null;
            }
            Object.Destroy(root.gameObject, 6f);
        }
    }
}
