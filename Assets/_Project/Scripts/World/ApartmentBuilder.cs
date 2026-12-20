using Riddler.Interaction;
using Riddler.UI;
using Riddler.Util;
using UnityEngine;

namespace Riddler.World
{
    /// <summary>
    /// The detective's flat on the 4th floor of Mehran Heights, Saddar: a dim one-room apartment with
    /// rain on the window, a desk lamp, the daughter's photograph, a laptop, a ceiling fan.
    /// </summary>
    public class Apartment
    {
        public Transform root;
        public Transform photo, chairSeat, doorHinge, laptop, window, deskLamp, officerMark, officerEntry, doorFrame;
        public Door door;
        public Interactable photoInteract, laptopInteract, exitInteract;
        public Vector3 playerStart;
        public float playerYaw;
        public Light lamp;
    }

    public static class ApartmentBuilder
    {
        public const float W = 7f, D = 9f, H = 2.9f;

        public static Apartment Build(Transform parent, Vector3 origin)
        {
            var a = new Apartment();
            var root = Prim.Group("Apartment (Mehran Heights 4-B)", parent, origin);
            a.root = root;
            var plaster = MatLib.LitTex(TextureFactory.Noise("plaster", Prim.Hex("8F8A80"), Prim.Hex("A49E92"), 128, 6f, 3), Color.white, 0.1f);
            var floor = MatLib.LitTex(TextureFactory.Noise("tiles", Prim.Hex("5A5048"), Prim.Hex("6E6258"), 128, 20f, 5), Color.white, 0.55f);
            var wood = MatLib.Lit(Prim.Hex("3B2A1E"), 0.45f);
            var darkWood = MatLib.Lit(Prim.Hex("24180F"), 0.5f);
            var fabric = MatLib.Lit(Prim.Hex("3A3F44"), 0.05f);
            var metal = MatLib.Lit(Prim.Hex("2B2B2B"), 0.6f, 0.7f);

            float hw = W / 2, hd = D / 2;
            Prim.Box("Floor", root, new Vector3(0, -0.05f, 0), new Vector3(W, 0.1f, D), floor);
            Prim.Box("Ceiling", root, new Vector3(0, H + 0.05f, 0), new Vector3(W, 0.1f, D), MatLib.Lit(Prim.Hex("6E6A64"), 0.05f));
            // north wall (behind desk)
            Prim.Box("Wall_N", root, new Vector3(0, H / 2, hd + 0.1f), new Vector3(W + 0.4f, H, 0.2f), plaster);
            // west wall
            Prim.Box("Wall_W", root, new Vector3(-hw - 0.1f, H / 2, 0), new Vector3(0.2f, H, D), plaster);
            // east wall with a window (z -1.3..1.3, y 0.9..2.4)
            Prim.Box("Wall_E_a", root, new Vector3(hw + 0.1f, H / 2, (-hd - 1.3f) / 2), new Vector3(0.2f, H, hd - 1.3f), plaster);
            Prim.Box("Wall_E_b", root, new Vector3(hw + 0.1f, H / 2, (hd + 1.3f) / 2), new Vector3(0.2f, H, hd - 1.3f), plaster);
            Prim.Box("Wall_E_low", root, new Vector3(hw + 0.1f, 0.45f, 0), new Vector3(0.2f, 0.9f, 2.6f), plaster);
            Prim.Box("Wall_E_high", root, new Vector3(hw + 0.1f, (2.4f + H) / 2, 0), new Vector3(0.2f, H - 2.4f, 2.6f), plaster);
            // window: frame, grille (Karachi flats always have grilles), glass
            var frameM = MatLib.Lit(Prim.Hex("1C1C1C"), 0.4f, 0.4f);
            a.window = Prim.Group("Window", root, new Vector3(hw + 0.1f, 1.65f, 0));
            Prim.Box("Glass", a.window, Vector3.zero, new Vector3(0.02f, 1.5f, 2.6f), MatLib.Glass(new Color(0.55f, 0.65f, 0.75f, 0.16f)), false);
            for (int i = -2; i <= 2; i++) Prim.Box("Grille_V", a.window, new Vector3(0.08f, 0, i * 0.52f), new Vector3(0.025f, 1.5f, 0.025f), frameM, false);
            for (int i = -1; i <= 1; i++) Prim.Box("Grille_H", a.window, new Vector3(0.08f, i * 0.5f, 0), new Vector3(0.025f, 0.025f, 2.6f), frameM, false);
            Prim.Box("Sill", root, new Vector3(hw - 0.05f, 0.9f, 0), new Vector3(0.3f, 0.05f, 2.8f), MatLib.Lit(Prim.Hex("706A60"), 0.3f));
            // curtain, half drawn
            Prim.Box("Curtain", root, new Vector3(hw - 0.08f, 1.55f, 1.45f), new Vector3(0.05f, 2.2f, 0.9f), MatLib.Lit(Prim.Hex("4A2E2A"), 0.05f), false);
            // city outside the window (emissive facades in the rain)
            var outside = Prim.Group("OutsideView", root, new Vector3(hw + 14f, 0, 0));
            for (int i = 0; i < 7; i++)
            {
                Texture2D em; var tex = TextureFactory.Facade("facade_out" + i, Prim.Hex(i % 2 == 0 ? "57524A" : "4A4E55"), Prim.Hex("2A2A2A"), 50 + i, 0.35f, out em);
                var m = new Material(MatLib.EmissiveTex(tex, 1.4f, "out" + i)); m.SetTexture("_EmissionMap", em); m.SetTextureScale("_BaseMap", new Vector2(2, 3));
                float z = -14 + i * 4.6f, hgt = 12 + (i * 37 % 11);
                Prim.Box("Bldg", outside, new Vector3(i % 3 * 3f, hgt / 2 - 10, z), new Vector3(4, hgt, 4.2f), m, false);
            }
            Prim.PointLight(outside, new Vector3(-6, -2, 2), Prim.Hex("FF9A4A"), 3f, 14f);

            // south wall with door (door gap x 1.2..2.2)
            float dx0 = 1.2f, dx1 = 2.2f;
            Prim.Box("Wall_S_a", root, new Vector3((-hw + dx0) / 2, H / 2, -hd - 0.1f), new Vector3(dx0 + hw, H, 0.2f), plaster);
            Prim.Box("Wall_S_b", root, new Vector3((hw + dx1) / 2, H / 2, -hd - 0.1f), new Vector3(hw - dx1, H, 0.2f), plaster);
            Prim.Box("Wall_S_top", root, new Vector3((dx0 + dx1) / 2, (2.15f + H) / 2, -hd - 0.1f), new Vector3(dx1 - dx0, H - 2.15f, 0.2f), plaster);
            a.doorHinge = Prim.Group("DoorHinge", root, new Vector3(dx0, 0, -hd - 0.1f));
            var leaf = Prim.Box("DoorLeaf", a.doorHinge, new Vector3((dx1 - dx0) / 2, 1.075f, 0), new Vector3(dx1 - dx0 - 0.02f, 2.13f, 0.06f), darkWood);
            Prim.Sphere("Knob", a.doorHinge, new Vector3(dx1 - dx0 - 0.12f, 1.0f, 0.06f), Vector3.one * 0.06f, metal);
            a.door = leaf.AddComponent<Door>(); a.door.hinge = a.doorHinge; a.door.openAngle = -100f;
            a.officerEntry = Prim.Group("OfficerEntry", root, new Vector3((dx0 + dx1) / 2, 0, -hd - 1.4f));
            // landing outside (so the opened door reveals a dim corridor)
            Prim.Box("Landing", root, new Vector3((dx0 + dx1) / 2, -0.05f, -hd - 1.5f), new Vector3(3f, 0.1f, 2.6f), floor);
            // back wall of the landing, with the stairwell opening in the middle
            float sx = (dx0 + dx1) / 2, open = 1.3f, wz = -hd - 2.9f;
            var landWall = MatLib.Lit(Prim.Hex("5E5A52"), 0.1f);
            Prim.Box("LandingWall_L", root, new Vector3(sx - (1.5f + open / 2) / 2, H / 2, wz), new Vector3(1.5f - open / 2, H, 0.2f), landWall);
            Prim.Box("LandingWall_R", root, new Vector3(sx + (1.5f + open / 2) / 2, H / 2, wz), new Vector3(1.5f - open / 2, H, 0.2f), landWall);
            Prim.Box("LandingWall_Top", root, new Vector3(sx, (2.25f + H) / 2, wz), new Vector3(open, H - 2.25f, 0.2f), landWall);
            Prim.PointLight(root, new Vector3(sx, 2.5f, -hd - 1.5f), Prim.Hex("CFE6FF"), 0.8f, 5f);
            Prim.Box("TubeLight", root, new Vector3(sx + 0.9f, 2.7f, wz + 0.15f), new Vector3(0.9f, 0.05f, 0.05f), MatLib.Emissive(Color.white, Prim.Hex("CFE6FF"), 2f), false);
            // lit EXIT sign over the opening
            Prim.Box("ExitSign", root, new Vector3(sx, 2.5f, wz + 0.12f), new Vector3(1.1f, 0.26f, 0.04f), MatLib.Emissive(Prim.Hex("0C3A1A"), Prim.Hex("2BD45A"), 1.6f), false);
            UIFactory.WorldText(root, "EXIT  -  STAIRS", new Vector3(sx, 2.5f, wz + 0.15f), new Vector3(0, 180, 0), new Vector2(1.0f, 0.22f), 40, Color.white);
            Prim.PointLight(root, new Vector3(sx, 2.3f, wz + 0.5f), Prim.Hex("4CFF7A"), 0.6f, 3f);

            // the stairwell: ten steps down, a bottom landing and the street door
            var stepM = MatLib.Lit(Prim.Hex("6A655C"), 0.25f);
            Prim.Box("Threshold", root, new Vector3(sx, -0.05f, wz), new Vector3(open, 0.1f, 0.24f), stepM);
            var shaftM = MatLib.Lit(Prim.Hex("4E4A44"), 0.1f);
            const int steps = 10; const float rise = 0.18f, run = 0.3f;
            float z0 = wz - 0.1f;
            for (int i = 0; i < steps; i++)
            {
                float top = -rise * (i + 1);
                Prim.Box("Step", root, new Vector3(sx, top - 0.5f, z0 - run * (i + 0.5f)), new Vector3(open, 1f, run), stepM);
                Prim.Box("StepNose", root, new Vector3(sx, top + 0.005f, z0 - run * i - 0.03f), new Vector3(open, 0.01f, 0.05f), MatLib.Lit(Prim.Hex("C8A030"), 0.3f), false);
            }
            float zb = z0 - run * steps, yb = -rise * steps;
            Prim.Box("BottomLanding", root, new Vector3(sx, yb - 0.5f, zb - 1.0f), new Vector3(open + 0.6f, 1f, 2f), stepM);
            float shaftLen = run * steps + 2.2f, shaftMid = z0 - shaftLen / 2;
            foreach (float side in new[] { -1f, 1f })
                Prim.Box("StairWall", root, new Vector3(sx + side * (open / 2 + 0.1f), (yb + H) / 2, shaftMid), new Vector3(0.2f, H - yb, shaftLen), shaftM);
            Prim.Box("StairCeiling", root, new Vector3(sx, H + 0.05f, shaftMid), new Vector3(open + 0.4f, 0.1f, shaftLen), shaftM);
            Prim.Box("StairEndWall", root, new Vector3(sx, (yb + H) / 2, z0 - shaftLen - 0.1f), new Vector3(open + 0.4f, H - yb, 0.2f), shaftM);
            Prim.Box("Handrail", root, new Vector3(sx + open / 2 - 0.05f, -rise * steps / 2 + 0.95f, z0 - run * steps / 2), new Vector3(0.05f, 0.05f, run * steps + 0.3f), MatLib.Lit(Prim.Hex("2A2A2A"), 0.6f, 0.8f), false,
                new Vector3(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0));
            // street door at the bottom, glowing with the streetlight outside
            Prim.Box("StreetDoor", root, new Vector3(sx, yb + 1.05f, z0 - shaftLen + 0.02f), new Vector3(1.0f, 2.1f, 0.04f), MatLib.Emissive(Prim.Hex("2A2620"), Prim.Hex("FFB060"), 0.5f), false);
            Prim.PointLight(root, new Vector3(sx, 1.2f, z0 - run * steps * 0.5f), Prim.Hex("E6EEFF"), 1.2f, 6f);
            Prim.PointLight(root, new Vector3(sx, yb + 1.8f, zb - 1.2f), Prim.Hex("FFB060"), 1.2f, 4f);

            // E at the top of the stairs, or just walk down: either way you reach the street
            var exitBox = Prim.Box("StairsTrigger", root, new Vector3(sx, 1.1f, wz), new Vector3(open, 2.2f, 0.3f), null);
            exitBox.GetComponent<Collider>().isTrigger = true;
            exitBox.GetComponent<Renderer>().enabled = false;
            a.exitInteract = Interactable.Add(exitBox, "Go down to the street", null);
            var walkIn = Prim.Box("StairsBottomTrigger", root, new Vector3(sx, yb + 1f, zb - 1.0f), new Vector3(open + 0.4f, 2f, 1.6f), null);
            walkIn.GetComponent<Collider>().isTrigger = true;
            walkIn.GetComponent<Renderer>().enabled = false;
            walkIn.AddComponent<WalkInTrigger>().target = a.exitInteract;

            // ---- desk area (north wall)
            var desk = Prim.Group("Desk", root, new Vector3(1.0f, 0, hd - 0.55f));
            Prim.Box("Top", desk, new Vector3(0, 0.76f, 0), new Vector3(1.6f, 0.05f, 0.75f), wood);
            foreach (var x in new[] { -0.75f, 0.75f }) foreach (var z in new[] { -0.32f, 0.32f })
                    Prim.Box("Leg", desk, new Vector3(x, 0.37f, z), new Vector3(0.05f, 0.74f, 0.05f), darkWood, false);
            Prim.Box("Drawers", desk, new Vector3(0.52f, 0.45f, 0), new Vector3(0.5f, 0.55f, 0.68f), wood);
            // photo frame facing the chair
            a.photo = Prim.Group("DaughterPhoto", desk, new Vector3(-0.42f, 0.785f, 0.12f));
            a.photo.localRotation = Quaternion.Euler(12, -18, 0);   // print (a -Z facing quad) turned toward the chair
            Prim.Box("Frame", a.photo, new Vector3(0, 0.12f, 0), new Vector3(0.19f, 0.24f, 0.015f), MatLib.Lit(Prim.Hex("5B3A1C"), 0.6f));
            Prim.Quad("Print", a.photo, new Vector3(0, 0.12f, -0.009f), new Vector2(0.16f, 0.2f), MatLib.LitTex(TextureFactory.DaughterPhoto(), Color.white, 0.35f, "daughter"), new Vector3(0, 0, 0));
            Prim.Box("Stand", a.photo, new Vector3(0, 0.09f, 0.05f), new Vector3(0.03f, 0.18f, 0.01f), MatLib.Lit(Prim.Hex("5B3A1C"), 0.6f), false, new Vector3(-20, 0, 0));
            a.photoInteract = Interactable.Add(Prim.Box("PhotoCollider", a.photo, new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.3f, 0.15f), null), "Look at the photograph", null);
            a.photoInteract.GetComponent<Renderer>().enabled = false;
            // laptop (closed lid half open)
            a.laptop = Prim.Group("Laptop", desk, new Vector3(0.3f, 0.785f, -0.02f));
            Prim.Box("Base", a.laptop, new Vector3(0, 0.01f, 0), new Vector3(0.36f, 0.02f, 0.25f), MatLib.Lit(Prim.Hex("1A1A1C"), 0.6f, 0.5f));
            var lid = Prim.Group("Lid", a.laptop, new Vector3(0, 0.02f, 0.12f)); lid.localRotation = Quaternion.Euler(-75, 0, 0);   // open, leaning back toward the wall
            Prim.Box("LidShell", lid, new Vector3(0, 0, 0.125f), new Vector3(0.36f, 0.012f, 0.25f), MatLib.Lit(Prim.Hex("1A1A1C"), 0.6f, 0.5f));
            Prim.Box("Screen", lid, new Vector3(0, 0.007f, 0.125f), new Vector3(0.32f, 0.002f, 0.21f), MatLib.Emissive(Prim.Hex("0E1A12"), Prim.Hex("3FAE5A"), 0.6f), false);
            a.laptopInteract = Interactable.Add(Prim.Box("LaptopCollider", a.laptop, new Vector3(0, 0.12f, 0.05f), new Vector3(0.45f, 0.3f, 0.4f), null), "Use laptop", null);
            a.laptopInteract.GetComponent<Renderer>().enabled = false;
            // desk lamp
            a.deskLamp = Prim.Group("Lamp", desk, new Vector3(-0.68f, 0.785f, 0.22f));
            Prim.Cyl("Base", a.deskLamp, new Vector3(0, 0.01f, 0), 0.14f, 0.02f, metal, false);
            Prim.Cyl("Arm", a.deskLamp, new Vector3(0, 0.22f, 0), 0.02f, 0.42f, metal, false);
            Prim.Cyl("Shade", a.deskLamp, new Vector3(0.06f, 0.43f, -0.04f), 0.16f, 0.12f, MatLib.Lit(Prim.Hex("1F3A2A"), 0.5f, 0.3f), false, new Vector3(30, 0, -20));
            Prim.Sphere("Bulb", a.deskLamp, new Vector3(0.07f, 0.38f, -0.06f), Vector3.one * 0.05f, MatLib.Emissive(Color.white, Prim.Hex("FFC27A"), 4f));
            a.lamp = Prim.SpotLight(a.deskLamp, new Vector3(0.07f, 0.4f, -0.06f), new Vector3(62, 105, 0), Prim.Hex("FFB46A"), 9f, 5f, 110f, true);
            Prim.PointLight(desk, new Vector3(-0.5f, 1.15f, -0.15f), Prim.Hex("FFC890"), 0.9f, 1.4f);   // spill from the lamp shade onto the photo
            // clutter: files, tea cup, ashtray
            Prim.Box("Files", desk, new Vector3(-0.05f, 0.8f, 0.15f), new Vector3(0.3f, 0.04f, 0.22f), MatLib.Lit(Prim.Hex("B8A47A"), 0.1f), false, new Vector3(0, 12, 0));
            Prim.Box("Files2", desk, new Vector3(-0.02f, 0.83f, 0.13f), new Vector3(0.28f, 0.02f, 0.21f), MatLib.Lit(Prim.Hex("D9D2C0"), 0.1f), false, new Vector3(0, -7, 0));
            Prim.Cyl("TeaCup", desk, new Vector3(0.7f, 0.82f, -0.2f), 0.07f, 0.08f, MatLib.Lit(Prim.Hex("E8E4DA"), 0.7f), false);
            Prim.Cyl("Tea", desk, new Vector3(0.7f, 0.855f, -0.2f), 0.06f, 0.005f, MatLib.Lit(Prim.Hex("6B4426"), 0.9f), false);
            // chair
            var chair = Prim.Group("Chair", root, new Vector3(1.0f, 0, hd - 1.38f));
            Prim.Box("Seat", chair, new Vector3(0, 0.46f, 0), new Vector3(0.48f, 0.06f, 0.46f), fabric);
            Prim.Box("Back", chair, new Vector3(0, 0.82f, -0.22f), new Vector3(0.46f, 0.6f, 0.05f), fabric, true, new Vector3(-6, 0, 0));
            Prim.Cyl("Post", chair, new Vector3(0, 0.23f, 0), 0.05f, 0.42f, metal, false);
            Prim.Box("BaseX", chair, new Vector3(0, 0.03f, 0), new Vector3(0.55f, 0.04f, 0.06f), metal, false);
            Prim.Box("BaseZ", chair, new Vector3(0, 0.03f, 0), new Vector3(0.06f, 0.04f, 0.55f), metal, false);
            a.chairSeat = Prim.Group("SeatPoint", chair, new Vector3(0, 0, -0.06f));

            // ---- living area
            var sofa = Prim.Group("Sofa", root, new Vector3(-hw + 0.55f, 0, -0.5f));
            sofa.localRotation = Quaternion.Euler(0, 90, 0);
            Prim.Box("Base", sofa, new Vector3(0, 0.22f, 0), new Vector3(2.0f, 0.44f, 0.85f), fabric);
            Prim.Box("Back", sofa, new Vector3(0, 0.62f, -0.35f), new Vector3(2.0f, 0.5f, 0.2f), fabric);
            Prim.Box("ArmL", sofa, new Vector3(-0.95f, 0.5f, 0), new Vector3(0.18f, 0.3f, 0.85f), fabric);
            Prim.Box("ArmR", sofa, new Vector3(0.95f, 0.5f, 0), new Vector3(0.18f, 0.3f, 0.85f), fabric);
            Prim.Box("Blanket", sofa, new Vector3(0.3f, 0.46f, 0.05f), new Vector3(0.8f, 0.06f, 0.7f), MatLib.Lit(Prim.Hex("5A4636"), 0.05f), false, new Vector3(0, 15, 3));
            var table = Prim.Group("CoffeeTable", root, new Vector3(-hw + 1.7f, 0, -0.5f));
            Prim.Box("Top", table, new Vector3(0, 0.42f, 0), new Vector3(0.6f, 0.04f, 1.1f), darkWood);
            Prim.Box("Leg", table, new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.4f, 0.9f), darkWood);
            Prim.Cyl("Glass1", table, new Vector3(0.1f, 0.49f, 0.2f), 0.07f, 0.1f, MatLib.Glass(new Color(0.8f, 0.85f, 0.9f, 0.3f)), false);
            Prim.Box("Newspaper", table, new Vector3(-0.05f, 0.45f, -0.2f), new Vector3(0.4f, 0.01f, 0.3f), MatLib.Lit(Prim.Hex("C9C3B4"), 0.05f), false, new Vector3(0, 20, 0));
            Prim.Box("Rug", root, new Vector3(-hw + 1.6f, 0.005f, -0.5f), new Vector3(2.2f, 0.01f, 2.8f), MatLib.Lit(Prim.Hex("5E2A22"), 0.05f), false);
            // bookshelf
            var shelf = Prim.Group("Shelf", root, new Vector3(-hw + 0.2f, 0, 2.8f));
            Prim.Box("Body", shelf, new Vector3(0, 1.0f, 0), new Vector3(0.35f, 2.0f, 1.2f), wood);
            var rnd = new System.Random(4);
            for (int s = 0; s < 4; s++)
                for (int b = 0; b < 8; b++)
                    if (rnd.NextDouble() < 0.8)
                        Prim.Box("Book", shelf, new Vector3(0.05f, 0.3f + s * 0.45f, -0.5f + b * 0.13f), new Vector3(0.25f, 0.28f + (float)rnd.NextDouble() * 0.08f, 0.08f),
                            MatLib.Lit(Color.HSVToRGB((float)rnd.NextDouble(), 0.35f, 0.3f), 0.2f), false);
            // ceiling fan, slowly turning
            var fan = Prim.Group("CeilingFan", root, new Vector3(-0.3f, H - 0.35f, 0.2f));
            Prim.Cyl("Rod", fan, new Vector3(0, 0.18f, 0), 0.04f, 0.3f, metal, false);
            Prim.Cyl("Hub", fan, Vector3.zero, 0.2f, 0.1f, metal, false);
            for (int i = 0; i < 3; i++) { var bl = Prim.Group("BladePivot", fan); bl.localRotation = Quaternion.Euler(0, i * 120, 0); Prim.Box("Blade", bl, new Vector3(0.45f, 0, 0), new Vector3(0.75f, 0.01f, 0.13f), MatLib.Lit(Prim.Hex("B7B1A4"), 0.3f), false); }
            fan.gameObject.AddComponent<Spinner>().speed = 70f;
            // wall calendar & clock
            Prim.Box("Calendar", root, new Vector3(-1.4f, 1.6f, hd - 0.01f), new Vector3(0.4f, 0.55f, 0.01f), MatLib.Lit(Prim.Hex("D8D2C4"), 0.05f), false);
            UIFactory.WorldText(root, "NOVEMBER\n2026", new Vector3(-1.4f, 1.72f, hd - 0.02f), Vector3.zero, new Vector2(0.36f, 0.16f), 40, Prim.Hex("8E2A2A"));
            var clock = Prim.Cyl("WallClock", root, new Vector3(-0.4f, 2.2f, hd - 0.02f), 0.3f, 0.03f, MatLib.Lit(Prim.Hex("E8E4DA"), 0.5f), false, new Vector3(90, 0, 0));

            // dim fill so the room isn't pitch black (TV-off blue spill from the window)
            Prim.PointLight(root, new Vector3(hw - 1f, 1.8f, 0), Prim.Hex("5A7AAA"), 3.2f, 7f);
            Prim.PointLight(root, new Vector3(-1.5f, 2.3f, -1.5f), Prim.Hex("8A8070"), 2.6f, 8f);   // warm room fill (a shaded ceiling bulb)
            Prim.PointLight(root, new Vector3(0.6f, 2.4f, -3.4f), Prim.Hex("6A6A70"), 2.2f, 6f);
            Prim.PointLight(root, new Vector3(-hw + 1.2f, 2.0f, 1.0f), Prim.Hex("7A6E60"), 1.8f, 6f);   // west side of the room

            a.officerMark = Prim.Group("OfficerMark", root, new Vector3(-0.15f, 0, 1.55f));
            RainFX.Indoors.Add(new Bounds(root.TransformPoint(new Vector3(0, H / 2, -1.5f)), new Vector3(W + 1f, H + 0.5f, D + 4f)));   // room + landing
            a.playerStart = root.TransformPoint(new Vector3(1.0f, 0, hd - 1.9f));
            a.playerYaw = 180f;
            return a;
        }
    }

    public class Spinner : MonoBehaviour
    {
        public float speed = 60f;
        public Vector3 axis = Vector3.up;
        void Update() => transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
    }

    /// <summary>Fires an interactable's action when the player walks into this trigger (the bottom of the stairs).</summary>
    public class WalkInTrigger : MonoBehaviour
    {
        public Riddler.Interaction.Interactable target;
        float cooldown;

        void Update() => cooldown -= Time.deltaTime;

        void OnTriggerEnter(Collider other)
        {
            if (cooldown > 0f || !target || target.onInteract == null) return;
            if (!other.GetComponentInParent<Riddler.Player.PlayerController>()) return;
            cooldown = 3f;
            target.onInteract(gameObject);
        }
    }
}
