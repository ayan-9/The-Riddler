using System.Linq;
using System.Collections.Generic;
using Riddler.Characters;
using Riddler.Core;
using Riddler.Interaction;
using Riddler.UI;
using Riddler.Util;
using UnityEngine;

namespace Riddler.World
{
    public class CityBlock
    {
        public Transform root, staticRoot;
        public Dictionary<string, Transform> landmarks = new Dictionary<string, Transform>();   // id -> clue spot
        /// <summary>Venue id -> the worker's spot: local +Z points into the shop, the detective stands at local z = -1.6.</summary>
        public Dictionary<string, Transform> venues = new Dictionary<string, Transform>();
        public Vector3 apartmentEntrance; public float apartmentEntranceYaw;
        public Interactable apartmentDoor;
    }

    /// <summary>
    /// A Karachi-inspired Saddar block at night: a main road with a signalled junction, mixed colonial
    /// and concrete buildings with shops, signboards, balconies, AC units, rooftop water tanks and
    /// tangled overhead wires, a Burns Road food street, and four real landmarks used by the riddles.
    /// </summary>
    public static class CityBuilder
    {
        const float RoadHalf = 6f, Walk = 4f, Extent = 110f;
        static System.Random rnd;
        static readonly Dictionary<string, Material> facadeMats = new Dictionary<string, Material>();

        static readonly string[] ShopNames =
        {
            "AL-HABIB CHAI KHANA", "JAVED NIHARI HOUSE", "BISMILLAH ELECTRONICS", "SADDAR MOBILE ZONE", "KARACHI BIRYANI CENTRE",
            "MADINA CLOTH HOUSE", "HAFIZ MEDICAL STORE", "NEW STAR PHOTOSTAT", "ZAM ZAM SWEETS", "RAHIM TAILORS",
            "CITY OPTICS", "IQBAL HARDWARE", "MEHRAN GENERAL STORE", "SHAHEEN TRAVELS", "AL-MADINA JUICE CORNER", "FAST COMPUTERS"
        };
        static readonly string[] Colors = { "D9D0BE", "C9B89A", "BFC6C9", "D6C39B", "B9A9A0", "A8B5A4", "C4B0B6", "9FA3A8", "E0D7C2" };

        /// <summary>The district being built (null or Saddar = the original block with the flat and landmarks).</summary>
        static Riddler.Puzzles.District district;
        static bool IsSaddar => district == null || district.index == 0;
        /// <summary>World offset of the block being built: districts sit side by side along +Z, 400 m apart.</summary>
        public static Vector3 OriginOf(Riddler.Puzzles.District d) => d == null ? Vector3.zero : new Vector3(0, 0, d.index * 400f);

        public static CityBlock Build(Transform parent, QualityTier q, Riddler.Puzzles.District d = null)
        {
            district = d;
            rnd = new System.Random(1947 + (d == null ? 0 : d.index * 7919));
            var city = new CityBlock();
            city.root = Prim.Group(IsSaddar ? "Saddar Block" : d.name + " Block", parent, OriginOf(d));
            city.staticRoot = Prim.Group("Static", city.root);
            city.root.gameObject.AddComponent<CityAgents>();
            facadeMats.Clear();
            var S = city.staticRoot;

            var asphalt = MatLib.LitTex(TextureFactory.Noise("asphalt", Prim.Hex("1A1A1C"), Prim.Hex("2A2A2C"), 128, 30f, 7), Color.white, 0.82f);
            asphalt.SetTextureScale("_BaseMap", new Vector2(40, 4));
            var pave = MatLib.LitTex(TextureFactory.Noise("pave", Prim.Hex("4A4642"), Prim.Hex("5E5852"), 128, 14f, 9), Color.white, 0.55f);
            pave.SetTextureScale("_BaseMap", new Vector2(30, 2));
            var curbY = MatLib.Lit(Prim.Hex("C9A227"), 0.4f);
            var curbK = MatLib.Lit(Prim.Hex("181818"), 0.4f);
            var paint = MatLib.Lit(Prim.Hex("D8D4C8"), 0.4f);

            // ---- ground & roads
            Prim.Box("Road_Main", S, new Vector3(0, -0.05f, 0), new Vector3(Extent * 2, 0.1f, RoadHalf * 2), asphalt);
            Prim.Box("Road_Side", S, new Vector3(0, -0.05f, 30f), new Vector3(10f, 0.1f, 48f), asphalt);
            Prim.Box("Ground", S, new Vector3(0, -0.3f, 0), new Vector3(Extent * 2 + 40, 0.4f, 220), MatLib.Lit(Prim.Hex("201E1C"), 0.2f));
            foreach (float side in new[] { 1f, -1f })
            {
                float z = side * (RoadHalf + Walk / 2);
                // sidewalks, split around the side street on the north
                if (side > 0)
                {
                    Prim.Box("Walk_N_W", S, new Vector3((-Extent - 5) / 2, 0.08f, z), new Vector3(Extent - 5, 0.16f, Walk), pave);
                    Prim.Box("Walk_N_E", S, new Vector3((Extent + 5) / 2, 0.08f, z), new Vector3(Extent - 5, 0.16f, Walk), pave);
                }
                else Prim.Box("Walk_S", S, new Vector3(0, 0.08f, z), new Vector3(Extent * 2, 0.16f, Walk), pave);
                // Karachi's painted black-and-yellow curbs
                for (float x = -Extent; x < Extent; x += 2f)
                {
                    if (side > 0 && Mathf.Abs(x + 1) < 6) continue;
                    Prim.Box("Curb", S, new Vector3(x + 1, 0.1f, side * (RoadHalf + 0.08f)), new Vector3(2f, 0.2f, 0.16f), ((int)(x / 2) & 1) == 0 ? curbY : curbK, false);
                }
            }
            // lane markings + zebra crossing
            for (float x = -Extent; x < Extent; x += 8f)
                if (Mathf.Abs(x) > 10) Prim.Box("Dash", S, new Vector3(x, 0.005f, 0), new Vector3(3f, 0.01f, 0.15f), paint, false);
            for (int i = 0; i < 7; i++) Prim.Box("Zebra", S, new Vector3(-8.5f, 0.006f, -RoadHalf + 0.9f + i * 1.7f), new Vector3(2.6f, 0.01f, 0.8f), paint, false);
            for (int i = 0; i < 7; i++) Prim.Box("Zebra", S, new Vector3(8.5f, 0.006f, -RoadHalf + 0.9f + i * 1.7f), new Vector3(2.6f, 0.01f, 0.8f), paint, false);
            // side-street sidewalks
            Prim.Box("Walk_Side_W", S, new Vector3(-6.5f, 0.08f, 33f), new Vector3(3f, 0.16f, 42f), pave);
            Prim.Box("Walk_Side_E", S, new Vector3(6.5f, 0.08f, 33f), new Vector3(3f, 0.16f, 42f), pave);

            // ---- buildings along both sides
            BuildRow(city, S, 1f, q);
            BuildRow(city, S, -1f, q);

            // ---- landmarks
            if (IsSaddar) { Landmarks(city, S); BurnsRoad(city, S); }
            else DistrictLandmarks(city, S);
            RoadSigns(S);

            // ---- street furniture: lamps, wires, signal
            StreetLamps(S, q);
            Signal(city.root);
            Wires(S);

            // ---- invisible bounds so the player can't walk into the fog
            var wallM = (Material)null;
            foreach (var b in new[] { (new Vector3(0, 5, 22f + 30), new Vector3(Extent * 2, 10, 1)), (new Vector3(0, 5, -40), new Vector3(Extent * 2, 10, 1)),
                                      (new Vector3(Extent - 8, 5, 0), new Vector3(1, 10, 80)), (new Vector3(-Extent + 8, 5, 0), new Vector3(1, 10, 80)),
                                      (new Vector3(0, 5, 55f), new Vector3(14, 10, 1)) })
            {
                var w = Prim.Box("Bound", city.root, b.Item1, b.Item2, wallM);
                w.GetComponent<Renderer>().enabled = false;
            }

            // ---- people & traffic
            Populate(city, q);
            Traffic(city.root, q);

            // static batching for everything that never moves
            foreach (var r in S.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
            StaticBatchingUtility.Combine(S.gameObject);
            return city;
        }

        // ------------------------------------------------------------------ buildings

        static Queue<Riddler.Puzzles.Venue> venueQueue;

        static void BuildRow(CityBlock city, Transform S, float side, QualityTier q)
        {
            // this district's venues: about half on each side, every other shopfront
            string did = IsSaddar ? "saddar" : district.id;
            var mine = Riddler.Puzzles.CaseRoute.Venues.Where(v => !v.landmark && v.district == did).ToList();
            int half = (mine.Count + 1) / 2;
            venueQueue = new Queue<Riddler.Puzzles.Venue>(side > 0 ? mine.Take(half) : mine.Skip(half));
            int count = 0;
            float z0 = side * (RoadHalf + Walk);
            float x = -Extent + 6;
            int shop = side > 0 ? 0 : 8;
            while (x < Extent - 6)
            {
                float w = 9f + (float)rnd.NextDouble() * 7f;
                // leave gaps for the side street (north) and landmark plots
                if (side > 0 && x + w > -6 && x < 6) { x = 6; continue; }
                if (side > 0 && x > 62 && x < 98) { x = 98; continue; }           // Empress Market plot
                if (side < 0 && x + w > 30 && x < 54) { x = 54; continue; }       // Frere Hall plot
                if (x < -84 && side > 0) { x = -84; continue; }                    // Bolton Market plot
                int floors = 3 + rnd.Next(5);
                bool apartment = IsSaddar && side < 0 && x < -26 && x + w > -26 && city.apartmentEntrance == Vector3.zero;
                if (apartment) floors = 6;
                // the investigation's venues: alternate with ordinary shops until all are placed (7 per side)
                Riddler.Puzzles.Venue venue = null;
                if (!apartment && venueQueue.Count > 0 && x > -80 && count++ % 2 == 0) venue = venueQueue.Dequeue();
                Building(city, S, new Vector3(x + w / 2, 0, z0), w, floors, side, venue != null ? venue.name.ToUpperInvariant() : ShopNames[shop++ % ShopNames.Length], apartment, venue);
                x += w + (rnd.NextDouble() < 0.25 ? 1.2f : 0.05f);
            }
        }

        static void Building(CityBlock city, Transform S, Vector3 frontCenter, float width, int floors, float side, string shopName, bool apartment, Riddler.Puzzles.Venue venue = null)
        {
            float fh = 3.1f, depth = 12f, h = floors * fh;
            var b = Prim.Group(apartment ? "Mehran Heights (Detective)" : "Building", S, frontCenter);
            b.localRotation = Quaternion.Euler(0, side > 0 ? 0 : 180, 0);   // local +Z points away from road; front face at local z=0
            Color wall = Prim.Hex(Colors[rnd.Next(Colors.Length)]);
            int fv = rnd.Next(6);
            Texture2D em; var tex = TextureFactory.Facade("facade" + fv + "_" + ColorUtility.ToHtmlStringRGB(wall), wall, Prim.Hex("2E2B28"), 100 + fv, 0.32f, out em);
            // one material per facade variant + size class, so static batching can merge buildings
            int wClass = Mathf.RoundToInt(width / 3f);
            string mkey = tex.name + "_" + wClass + "_" + floors;
            if (!facadeMats.TryGetValue(mkey, out var fm))
            {
                fm = new Material(MatLib.Emissive(Color.white, Color.white, 1.3f)) { name = mkey };
                fm.SetTexture("_BaseMap", tex); fm.SetTexture("_EmissionMap", em); fm.SetFloat("_Smoothness", 0.2f);
                fm.SetTextureScale("_BaseMap", new Vector2(wClass * 3f / 12f, (floors - 1) / 4f));
                facadeMats[mkey] = fm;
            }
            // upper floors (start above the shop storey)
            Prim.Box("Body", b, new Vector3(0, fh + (h - fh) / 2, depth / 2), new Vector3(width, h - fh, depth), fm);
            var plain = MatLib.Lit(wall * 0.85f, 0.15f);
            // ground floor shop: a recessed storefront with shutter, lit interior and signboard
            Prim.Box("GroundBack", b, new Vector3(0, fh / 2, depth / 2 + 1.2f), new Vector3(width, fh, depth - 2.4f), plain);
            Prim.Box("PillarL", b, new Vector3(-width / 2 + 0.3f, fh / 2, 0.6f), new Vector3(0.6f, fh, 1.2f), plain);
            Prim.Box("PillarR", b, new Vector3(width / 2 - 0.3f, fh / 2, 0.6f), new Vector3(0.6f, fh, 1.2f), plain);
            bool open = !apartment && (rnd.NextDouble() < 0.7 || venue != null);
            var interiorC = rnd.NextDouble() < 0.6 ? Prim.Hex("FFD9A0") : Prim.Hex("D8F0FF");
            if (open)
            {
                Prim.Box("ShopGlow", b, new Vector3(0, 1.3f, 1.19f), new Vector3(width - 1.4f, 2.4f, 0.02f), MatLib.Emissive(interiorC * 0.25f, interiorC, 0.3f), false);
                // goods / counter silhouettes
                Prim.Box("Counter", b, new Vector3(0, 0.5f, 0.6f), new Vector3(width * 0.5f, 1.0f, 0.6f), MatLib.Lit(Prim.Hex("3A2E24"), 0.3f));
                for (int i = 0; i < 6; i++)
                    Prim.Box("Goods", b, new Vector3(-width / 2 + 1.2f + i * (width - 2.4f) / 5f, 1.6f + (i % 2) * 0.5f, 1.1f), new Vector3(0.6f, 0.4f, 0.12f), MatLib.Lit(Color.HSVToRGB((float)rnd.NextDouble(), 0.6f, 0.6f), 0.3f), false);
                if (rnd.NextDouble() < 0.6) Prim.PointLight(b, new Vector3(0, 2.3f, 0.4f), interiorC, 1.2f, 6f);
            }
            else
            {
                var shutter = MatLib.LitTex(TextureFactory.Noise("shutter", Prim.Hex("5A5D60"), Prim.Hex("7A7D80"), 64, 2f, 11), Color.white, 0.5f, "shutter");
                Prim.Box("Shutter", b, new Vector3(0, 1.35f, 0.05f), new Vector3(width - 1.2f, 2.5f, 0.08f), shutter);
            }
            if (venue != null) VenueDressing(city, b, venue, width, interiorC);
            // signboard
            if (!apartment)
            {
                var signC = Color.HSVToRGB((float)rnd.NextDouble(), 0.65f, 0.55f);
                Prim.Box("Signboard", b, new Vector3(0, fh - 0.25f, -0.12f), new Vector3(width - 1.0f, 0.85f, 0.12f), MatLib.Emissive(signC, signC, 0.35f), false);
                UIFactory.WorldText(b, shopName, new Vector3(0, fh - 0.25f, -0.19f), Vector3.zero, new Vector2(width - 1.3f, 0.7f), 60, Color.white);
                UIFactory.WorldText(b, "0300-" + rnd.Next(1000000, 9999999), new Vector3(0, fh - 0.58f, -0.19f), Vector3.zero, new Vector2(width - 1.3f, 0.18f), 20, new Color(1, 1, 1, 0.8f));
            }
            else
            {
                Prim.Box("EntranceFrame", b, new Vector3(0, 1.3f, 0.02f), new Vector3(2.2f, 2.6f, 0.1f), MatLib.Lit(Prim.Hex("2A2624"), 0.3f));
                Prim.Box("EntranceDoor", b, new Vector3(0, 1.2f, -0.02f), new Vector3(1.6f, 2.3f, 0.06f), MatLib.Lit(Prim.Hex("4A3020"), 0.5f));
                var plate = Prim.Box("NamePlate", b, new Vector3(0, fh - 0.3f, -0.05f), new Vector3(3.2f, 0.6f, 0.08f), MatLib.Lit(Prim.Hex("1E1E1E"), 0.5f), false);
                UIFactory.WorldText(b, "MEHRAN HEIGHTS", new Vector3(0, fh - 0.3f, -0.1f), Vector3.zero, new Vector2(3f, 0.5f), 50, Prim.Hex("D9A441"));
                Prim.PointLight(b, new Vector3(0, 2.8f, -0.6f), Prim.Hex("CFE6FF"), 1.3f, 6f);
                city.apartmentEntrance = b.TransformPoint(new Vector3(0, 0.2f, -1.4f));
                city.apartmentEntranceYaw = side > 0 ? 180 : 0;
                var doorGo = Prim.Box("ApartmentDoorTrigger", b, new Vector3(0, 1.2f, -0.2f), new Vector3(1.8f, 2.3f, 0.3f), null);
                doorGo.GetComponent<Renderer>().enabled = false;
                city.apartmentDoor = Interactable.Add(doorGo, "Go up to your apartment", null);
            }
            // balconies with grilles and laundry, AC units
            for (int f = 1; f < floors; f++)
            {
                int bays = Mathf.Max(1, (int)(width / 3.2f));
                for (int k = 0; k < bays; k++)
                {
                    float bx = -width / 2 + (k + 0.5f) * width / bays;
                    double roll = rnd.NextDouble();
                    if (roll < 0.25)
                    {
                        Prim.Box("Balcony", b, new Vector3(bx, f * fh + 0.05f, -0.45f), new Vector3(2.4f, 0.12f, 0.9f), plain, false);
                        Prim.Box("Railing", b, new Vector3(bx, f * fh + 0.55f, -0.88f), new Vector3(2.4f, 0.9f, 0.04f), MatLib.Lit(Prim.Hex("1E1E1E"), 0.4f, 0.4f), false);
                        if (rnd.NextDouble() < 0.4) Prim.Box("Laundry", b, new Vector3(bx + 0.3f, f * fh + 0.78f, -0.92f), new Vector3(1.4f, 0.5f, 0.02f), MatLib.Lit(Color.HSVToRGB((float)rnd.NextDouble(), 0.4f, 0.7f), 0.05f), false);
                    }
                    else if (roll < 0.55)
                    {
                        Prim.Box("AC", b, new Vector3(bx + 0.8f, f * fh + 0.5f, -0.3f), new Vector3(0.8f, 0.55f, 0.55f), MatLib.Lit(Prim.Hex("C8C6C0"), 0.4f), false);
                    }
                }
            }
            // roof: parapet + the black plastic water tanks that crown every Karachi building
            Prim.Box("Parapet", b, new Vector3(0, h + 0.5f, 0.1f), new Vector3(width, 1f, 0.2f), plain, false);
            int tanks = 1 + rnd.Next(3);
            for (int t = 0; t < tanks; t++)
                Prim.Cyl("WaterTank", b, new Vector3(-width / 2 + 1.5f + t * 1.8f, h + 0.75f, depth * 0.5f + (float)rnd.NextDouble() * 3), 1.3f, 1.5f, MatLib.Lit(Prim.Hex("111111"), 0.5f), false);
            if (rnd.NextDouble() < 0.4)
            {
                // rooftop billboard
                var bc = Color.HSVToRGB((float)rnd.NextDouble(), 0.6f, 0.7f);
                Prim.Box("Billboard", b, new Vector3(0, h + 3.2f, 2f), new Vector3(Mathf.Min(width - 1, 8), 3f, 0.2f), MatLib.Emissive(bc * 0.4f, bc, 0.8f), false);
                UIFactory.WorldText(b, rnd.NextDouble() < 0.5 ? "PAK FONE 5G\nFASTER THAN EVER" : "SAMAA CHAI\nEVERY SIP, KARACHI", new Vector3(0, h + 3.2f, 1.88f), Vector3.zero, new Vector2(Mathf.Min(width - 1.4f, 7.6f), 2.6f), 90, Color.white);
            }
        }

        /// <summary>Props for each trade at a venue's counter, a brighter shop light and the worker's spot.</summary>
        static void VenueDressing(CityBlock city, Transform b, Riddler.Puzzles.Venue v, float width, Color light)
        {
            var dark = MatLib.Lit(Prim.Hex("2A2420"), 0.3f);
            var steel = MatLib.Lit(Prim.Hex("9A9EA2"), 0.7f, 0.8f);
            Prim.PointLight(b, new Vector3(0, 2.4f, 0.2f), light, 1.8f, 7f);
            switch (v.id)
            {
                case "kabab": case "biryani": case "nihari":
                    Prim.Box("Grill", b, new Vector3(-width * 0.3f, 0.85f, -0.35f), new Vector3(1.4f, 0.1f, 0.5f), MatLib.Emissive(Prim.Hex("3A1A08"), Prim.Hex("FF5A10"), 1.4f), false);
                    Prim.Box("GrillBase", b, new Vector3(-width * 0.3f, 0.4f, -0.35f), new Vector3(1.4f, 0.8f, 0.5f), dark);
                    Prim.Cyl("Degh", b, new Vector3(width * 0.28f, 1.15f, 0.55f), 0.7f, 0.5f, MatLib.Lit(Prim.Hex("B08A3A"), 0.8f, 0.9f), false);
                    break;
                case "chai":
                    for (int i = 0; i < 3; i++) Prim.Cyl("Kettle", b, new Vector3(-0.6f + i * 0.5f, 1.12f, 0.55f), 0.26f, 0.24f, steel, false);
                    Prim.Box("Bench", b, new Vector3(width * 0.3f, 0.45f, -0.7f), new Vector3(1.6f, 0.08f, 0.4f), MatLib.Lit(Prim.Hex("5A3A22"), 0.2f));
                    break;
                case "books":
                    for (int i = 0; i < 8; i++) Prim.Box("Books", b, new Vector3(-width * 0.35f + i * 0.35f, 1.1f + (i % 3) * 0.08f, 0.55f), new Vector3(0.3f, 0.2f + (i % 3) * 0.08f, 0.22f), MatLib.Lit(Color.HSVToRGB(i * 0.13f % 1f, 0.5f, 0.45f), 0.1f), false);
                    break;
                case "cyber": case "mobile":
                    for (int i = 0; i < 3; i++) Prim.Box("Screen", b, new Vector3(-0.8f + i * 0.8f, 1.25f, 0.6f), new Vector3(0.5f, 0.32f, 0.04f), MatLib.Emissive(Prim.Hex("102030"), Prim.Hex("6FB8FF"), 1.2f), false);
                    break;
                case "juice":
                    for (int i = 0; i < 6; i++) Prim.Sphere("Fruit", b, new Vector3(-0.9f + i * 0.35f, 1.1f, 0.45f), Vector3.one * 0.2f, MatLib.Lit(i % 2 == 0 ? Prim.Hex("E8A020") : Prim.Hex("5AA030"), 0.3f), false);
                    break;
                case "press": case "photostat":
                    Prim.Box("Machine", b, new Vector3(width * 0.25f, 0.6f, 0.7f), new Vector3(1.0f, 1.2f, 0.7f), MatLib.Lit(Prim.Hex("D8D4CC"), 0.4f));
                    break;
                default:
                    for (int i = 0; i < 4; i++) Prim.Box("Stock", b, new Vector3(-0.8f + i * 0.55f, 1.15f, 0.55f), new Vector3(0.4f, 0.3f, 0.3f), MatLib.Lit(Color.HSVToRGB(i * 0.21f % 1f, 0.4f, 0.6f), 0.2f), false);
                    break;
            }
            // the worker stands in front of the counter, on the pavement side, facing the street
            var spot = Prim.Group("VenueSpot_" + v.id, b, new Vector3(width * 0.12f, 0, -0.35f));
            spot.localRotation = Quaternion.Euler(0, 180, 0);   // +Z of the spot points out to the road... flipped below
            spot.localRotation = Quaternion.identity;            // +Z into the shop; the detective stands at z = -1.6
            city.venues[v.id] = spot;
        }

        // ------------------------------------------------------------------ other districts

        /// <summary>A district's own landmarks in the plots Saddar uses for Empress Market, Frere Hall and Bolton Market.</summary>
        static void DistrictLandmarks(CityBlock city, Transform S)
        {
            float zN = RoadHalf + Walk, zS = -(RoadHalf + Walk);
            var stone = MatLib.Lit(Prim.Hex(district.id == "defence" ? "D8D2C4" : "A89880"), 0.2f);
            var accent = district.id == "johar" ? Prim.Hex("3FA060") : district.id == "gulshan" ? Prim.Hex("4A80C0") : district.id == "nazimabad" ? Prim.Hex("C08A30") : Prim.Hex("30A0B0");

            // the chowrangi: a monument on a raised plaza with the district's name
            var plaza = Prim.Group(district.landmark, S, new Vector3(80, 0, zN + 4));
            Prim.Box("Plaza", plaza, new Vector3(0, 0.12f, 8), new Vector3(30, 0.24f, 16), MatLib.Lit(Prim.Hex("5A5650"), 0.3f));
            Prim.Cyl("Base", plaza, new Vector3(0, 0.9f, 8), 5f, 1.3f, stone);
            Prim.Box("Column", plaza, new Vector3(0, 7, 8), new Vector3(1.4f, 11, 1.4f), stone);
            Prim.Box("Crown", plaza, new Vector3(0, 13, 8), new Vector3(3f, 1.2f, 3f), MatLib.Emissive(accent * 0.5f, accent, 1.2f), false);
            Prim.SpotLight(plaza, new Vector3(0, 0.6f, 2), new Vector3(-70, 0, 0), Prim.Hex("FFD8A0"), 6f, 30f, 50f);
            UIFactory.WorldText(plaza, district.landmark.ToUpperInvariant(), new Vector3(0, 2.2f, 5.4f), Vector3.zero, new Vector2(10, 1.2f), 80, Prim.Hex("F3E2B8"));
            Prim.Box("Backdrop", plaza, new Vector3(0, 6, 16.5f), new Vector3(30, 12, 1), MatLib.Lit(Prim.Hex("3A3834"), 0.2f));
            for (int i = -2; i <= 2; i++)
            {
                var c = Color.HSVToRGB((district.index * 0.17f + i * 0.09f + 1f) % 1f, 0.55f, 0.7f);
                Prim.Box("Hoarding", plaza, new Vector3(i * 5.6f, 8, 15.9f), new Vector3(5, 3, 0.1f), MatLib.Emissive(c * 0.4f, c, 0.6f), false);
            }
            city.landmarks[district.id + "_chowrangi"] = Prim.Group("ClueSpot", plaza, new Vector3(-6, 0, 2));

            // a park (or the sea wall in Defence) across the road
            var park = Prim.Group(district.id == "defence" ? "Seafront" : "Park", S, new Vector3(42, 0, zS - 2));
            park.localRotation = Quaternion.Euler(0, 180, 0);
            if (district.id == "defence")
            {
                Prim.Box("Promenade", park, new Vector3(0, 0.1f, 6), new Vector3(24, 0.2f, 10), MatLib.Lit(Prim.Hex("8C8478"), 0.3f));
                Prim.Box("SeaWall", park, new Vector3(0, 0.6f, 11.2f), new Vector3(24, 1.2f, 0.4f), stone);
                Prim.Box("Sea", park, new Vector3(0, -0.4f, 60), new Vector3(400, 0.1f, 98), MatLib.Lit(Prim.Hex("0E1A24"), 0.95f), false);
                UIFactory.WorldText(park, "SEAFRONT", new Vector3(0, 1.4f, 10.9f), new Vector3(0, 180, 0), new Vector2(6, 0.8f), 60, Prim.Hex("F3E2B8"));
            }
            else
            {
                Prim.Box("Lawn", park, new Vector3(0, 0.02f, 8), new Vector3(22, 0.04f, 14), MatLib.Lit(Prim.Hex("2E4426"), 0.1f), false);
                var trunk = MatLib.Lit(Prim.Hex("3A2A1E"), 0.2f); var leaf = MatLib.Lit(Prim.Hex("1E3A1C"), 0.1f);
                for (int i = 0; i < 6; i++)
                {
                    var tp = new Vector3(-9 + i * 3.6f, 0, 6 + (i % 2) * 5);
                    Prim.Cyl("Trunk", park, tp + Vector3.up * 1.5f, 0.3f, 3f, trunk);
                    Prim.Sphere("Canopy", park, tp + Vector3.up * 3.8f, new Vector3(3, 2.4f, 3), leaf, false);
                }
                Prim.Box("ParkWall", park, new Vector3(0, 0.5f, 1), new Vector3(22, 1f, 0.3f), stone);
                UIFactory.WorldText(park, district.name.ToUpperInvariant() + " PARK", new Vector3(0, 1.2f, 0.8f), new Vector3(0, 0, 0), new Vector2(8, 0.6f), 50, Prim.Hex("F3E2B8"));
            }
            if (district.id == "johar") UniversalHeights(city, S);

            // a mosque in the west plot
            var mosque = Prim.Group("Masjid", S, new Vector3(-92, 0, zN + 3));
            Prim.Box("Hall", mosque, new Vector3(0, 4, 8), new Vector3(16, 8, 14), MatLib.Lit(Prim.Hex("E8E2D4"), 0.2f));
            Prim.Sphere("Dome", mosque, new Vector3(0, 9, 8), new Vector3(8, 6, 8), MatLib.Lit(Prim.Hex("4A8A6A"), 0.4f), false);
            Prim.Cyl("Minaret", mosque, new Vector3(7, 9, 2), 1.4f, 18f, MatLib.Lit(Prim.Hex("E8E2D4"), 0.2f));
            Prim.PointLight(mosque, new Vector3(0, 3, -1.5f), Prim.Hex("CFFFE0"), 2f, 10f);
        }

        /// <summary>
        /// Universal Heights, Gulistan-e-Johar: a fourteen-storey residential tower closing the side street, where
        /// the Riddler waits on the roof at the end of every run. Its entrance spot is city.landmarks["universal"].
        /// Built without the block's random stream, so nothing else in the district moves.
        /// </summary>
        static void UniversalHeights(CityBlock city, Transform S)
        {
            var t = Prim.Group("Universal Heights", S, new Vector3(0, 0, 65f));
            const int floors = 14; const float fh = 3.1f, W = 20f, D = 18f;
            float H = floors * fh;
            var wallM = MatLib.Lit(Prim.Hex("BDB6A8"), 0.15f);
            var band = MatLib.Lit(Prim.Hex("8E877A"), 0.2f);
            var glass = MatLib.Lit(Prim.Hex("0C1218"), 0.9f);
            var lit = MatLib.Emissive(Prim.Hex("2A2214"), Prim.Hex("FFC878"), 0.9f);
            Prim.Box("Tower", t, new Vector3(0, H / 2, D / 2), new Vector3(W, H, D), wallM, false);
            // window grid on the street face: some flats awake, most asleep
            for (int f = 1; f < floors; f++)
            {
                Prim.Box("Band", t, new Vector3(0, f * fh, -0.06f), new Vector3(W + 0.2f, 0.25f, 0.12f), band, false);
                for (int i = 0; i < 6; i++)
                {
                    bool on = ((f * 7 + i * 3) % 5) == 0;
                    Prim.Box("Window", t, new Vector3(-W / 2 + 1.9f + i * 3.24f, f * fh + 1.5f, -0.03f), new Vector3(1.8f, 1.5f, 0.05f), on ? lit : glass, false);
                    if (i % 2 == 0) Prim.Box("Balcony", t, new Vector3(-W / 2 + 1.9f + i * 3.24f, f * fh + 0.55f, -0.55f), new Vector3(2.2f, 0.9f, 0.08f), band, false);
                }
            }
            // the entrance: a canopy, glass doors, the building's name in lights
            Prim.Box("Lobby", t, new Vector3(0, 1.6f, -0.04f), new Vector3(6f, 3.2f, 0.08f), MatLib.Emissive(Prim.Hex("1A1810"), Prim.Hex("FFE2A8"), 0.6f), false);
            Prim.Box("Canopy", t, new Vector3(0, 3.4f, -1.6f), new Vector3(7.5f, 0.25f, 3.2f), band, false);
            foreach (var x in new[] { -3.4f, 3.4f }) Prim.Box("CanopyPost", t, new Vector3(x, 1.65f, -3.0f), new Vector3(0.25f, 3.3f, 0.25f), band, false);
            UIFactory.WorldText(t, "UNIVERSAL HEIGHTS", new Vector3(0, 4.15f, -3.25f), Vector3.zero, new Vector2(9f, 1.1f), 90, Prim.Hex("F3E2B8"));
            Prim.SpotLight(t, new Vector3(0, 3.2f, -2.6f), new Vector3(70, 0, 0), Prim.Hex("FFD8A0"), 5f, 10f, 80f);
            // the name on the roof, and the parapet the police will stand behind
            var sign = Prim.Group("RoofSign", t, new Vector3(0, H + 2.4f, 1.0f));
            Prim.Box("SignFrame", sign, new Vector3(0, 0, 0.15f), new Vector3(16f, 2.6f, 0.2f), MatLib.Lit(Prim.Hex("1A1A1A"), 0.4f), false);
            UIFactory.WorldText(sign, "UNIVERSAL HEIGHTS", Vector3.zero, Vector3.zero, new Vector2(15.5f, 2.2f), 120, Prim.Hex("7FFFA0"));
            Prim.PointLight(sign, new Vector3(0, 0, -1.2f), Prim.Hex("7FFFA0"), 3f, 9f);
            Prim.Box("Parapet", t, new Vector3(0, H + 0.5f, -0.1f), new Vector3(W, 1f, 0.3f), band, false);
            Prim.Box("StairHouse", t, new Vector3(-6f, H + 1.5f, 6f), new Vector3(4f, 3f, 4f), wallM, false);
            Prim.PointLight(t, new Vector3(0, H + 3.5f, 4f), Prim.Hex("CFE0FF"), 3f, 14f);   // work lights on the roof
            // floodlights washing up the face of the tower
            foreach (var fx in new[] { -7f, 7f })
                Prim.SpotLight(t, new Vector3(fx, 0.4f, -7f), new Vector3(-62, fx > 0 ? -8 : 8, 0), Prim.Hex("FFE6C0"), 14f, 60f, 40f);
            // forecourt to the side street
            Prim.Box("Forecourt", t, new Vector3(0, 0.06f, -5f), new Vector3(W, 0.12f, 10f), MatLib.Lit(Prim.Hex("4E4A44"), 0.3f), false);
            city.landmarks["universal"] = Prim.Group("UniversalEntrance", t, new Vector3(0, 0, -3.6f));
            city.landmarks["universal_roof"] = Prim.Group("UniversalRoof", t, new Vector3(0, H + 1.2f, -0.2f));
        }

        /// <summary>Gantries over the road: the district's name, and the highway to the rest of Karachi at the east end.</summary>
        static void RoadSigns(Transform S)
        {
            var steel = MatLib.Lit(Prim.Hex("4A4E52"), 0.5f, 0.6f);
            var green = MatLib.Emissive(Prim.Hex("0E4A2A"), Prim.Hex("1E7A44"), 0.5f);
            void Gantry(float x, string text)
            {
                var g = Prim.Group("Gantry", S, new Vector3(x, 0, 0));
                foreach (float z in new[] { -RoadHalf - 0.6f, RoadHalf + 0.6f }) Prim.Cyl("Post", g, new Vector3(0, 3.2f, z), 0.3f, 6.4f, steel);
                Prim.Box("Beam", g, new Vector3(0, 6.3f, 0), new Vector3(0.3f, 0.3f, RoadHalf * 2 + 1.2f), steel, false);
                Prim.Box("Board", g, new Vector3(-0.2f, 5.4f, 0), new Vector3(0.1f, 1.6f, 9f), green, false);
                UIFactory.WorldText(g, text, new Vector3(-0.27f, 5.4f, 0), new Vector3(0, 90, 0), new Vector2(8.6f, 1.4f), 70, Color.white);
            }
            string here = IsSaddar ? "SADDAR" : district.name.ToUpperInvariant();
            Gantry(-60f, "WELCOME TO " + here);
            Gantry(96f, "SHAHRAH-E-FAISAL  >\nTO OTHER DISTRICTS");
        }

        // ------------------------------------------------------------------ landmarks

        static void Landmarks(CityBlock city, Transform S)
        {
            var stone = MatLib.LitTex(TextureFactory.Noise("stone", Prim.Hex("8C7B62"), Prim.Hex("A59275"), 128, 10f, 13), Color.white, 0.2f, "stone");
            var stoneDark = MatLib.Lit(Prim.Hex("6E5F4B"), 0.2f);
            float zN = RoadHalf + Walk, zS = -(RoadHalf + Walk);

            // Empress Market (east end, north): long Victorian hall + clock tower
            var em = Prim.Group("Empress Market", S, new Vector3(80, 0, zN + 4));
            Prim.Box("Hall", em, new Vector3(0, 5, 8), new Vector3(34, 10, 16), stone);
            for (int i = -7; i <= 7; i++) Prim.Box("Arch", em, new Vector3(i * 2.2f, 2.2f, -0.05f), new Vector3(1.4f, 3.6f, 0.2f), MatLib.Emissive(Prim.Hex("3A2410"), Prim.Hex("FFB060"), 0.5f), false);
            Prim.Box("Tower", em, new Vector3(0, 14, 2), new Vector3(6, 28, 6), stone);
            Prim.Box("TowerTop", em, new Vector3(0, 29.5f, 2), new Vector3(4, 3, 4), stoneDark);
            Prim.Box("Spire", em, new Vector3(0, 32.5f, 2), new Vector3(1.6f, 3, 1.6f), stoneDark);
            var clockM = MatLib.Emissive(Prim.Hex("F0E8D0"), Prim.Hex("FFE8B0"), 1.6f);
            Prim.Cyl("ClockFace", em, new Vector3(0, 24, -1.05f), 3.4f, 0.1f, clockM, false, new Vector3(90, 0, 0));
            Prim.Box("HandH", em, new Vector3(0, 24.5f, -1.15f), new Vector3(0.15f, 1.1f, 0.05f), MatLib.Lit(Color.black, 0.5f), false, new Vector3(0, 0, -40));
            Prim.Box("HandM", em, new Vector3(0, 24.6f, -1.16f), new Vector3(0.1f, 1.5f, 0.05f), MatLib.Lit(Color.black, 0.5f), false, new Vector3(0, 0, 70));
            UIFactory.WorldText(em, "EMPRESS MARKET", new Vector3(0, 6.6f, -0.2f), new Vector3(0, 0, 0), new Vector2(14, 1.4f), 90, Prim.Hex("F3E2B8"));
            Prim.SpotLight(em, new Vector3(0, 0.5f, -8), new Vector3(-60, 0, 0), Prim.Hex("FFC88A"), 6f, 40f, 50f);
            city.landmarks["empress"] = Prim.Group("ClueSpot", em, new Vector3(-6, 0, -3.5f));
            FruitCart(city.landmarks["empress"], new Vector3(1.5f, 0, 0));

            // Bolton Market (west end, north): old trading house with arcade
            var bm = Prim.Group("Bolton Market", S, new Vector3(-92, 0, zN + 3));
            Prim.Box("House", bm, new Vector3(0, 7, 8), new Vector3(16, 14, 16), MatLib.Lit(Prim.Hex("9A8A74"), 0.2f));
            for (int i = -3; i <= 3; i++) Prim.Box("ArcadePillar", bm, new Vector3(i * 2.4f, 2, 0), new Vector3(0.6f, 4, 0.6f), stone);
            Prim.Box("ArcadeRoof", bm, new Vector3(0, 4.2f, 0.2f), new Vector3(16, 0.4f, 1.6f), stone, false);
            UIFactory.WorldText(bm, "BOLTON MARKET", new Vector3(0, 5.2f, -0.65f), Vector3.zero, new Vector2(10, 1.1f), 80, Prim.Hex("F3E2B8"));
            Prim.PointLight(bm, new Vector3(0, 3.5f, -1.5f), Prim.Hex("FFB060"), 2.5f, 12f);
            city.landmarks["bolton"] = Prim.Group("ClueSpot", bm, new Vector3(3, 0, -2));
            Prim.Box("Crates", city.landmarks["bolton"], new Vector3(0, 0.4f, 0.5f), new Vector3(1.2f, 0.8f, 0.9f), MatLib.Lit(Prim.Hex("6A4A2A"), 0.1f));

            // Frere Hall (south side): pale stone hall set back behind a lawn
            var fh = Prim.Group("Frere Hall", S, new Vector3(42, 0, zS - 2));
            fh.localRotation = Quaternion.Euler(0, 180, 0);
            Prim.Box("Lawn", fh, new Vector3(0, 0.02f, 6), new Vector3(22, 0.04f, 10), MatLib.Lit(Prim.Hex("2E4426"), 0.1f), false);
            Prim.Box("Hall", fh, new Vector3(0, 6, 17), new Vector3(18, 12, 12), MatLib.Lit(Prim.Hex("B9A88C"), 0.2f));
            Prim.Box("Gable", fh, new Vector3(0, 13, 11.5f), new Vector3(8, 4, 1), stoneDark);
            Prim.Box("Tower", fh, new Vector3(7, 10, 11.5f), new Vector3(3, 20, 3), stoneDark);
            for (int i = -2; i <= 2; i++) Prim.Box("GothicWindow", fh, new Vector3(i * 3, 6, 10.9f), new Vector3(1.2f, 4, 0.1f), MatLib.Emissive(Prim.Hex("201810"), Prim.Hex("FFC880"), 0.7f), false);
            UIFactory.WorldText(fh, "FRERE HALL", new Vector3(0, 1.2f, 1.05f), Vector3.zero, new Vector2(5, 0.8f), 60, Prim.Hex("F3E2B8"));
            Prim.Box("SignStone", fh, new Vector3(0, 1.0f, 1.15f), new Vector3(5.4f, 1.2f, 0.15f), stoneDark);
            Prim.SpotLight(fh, new Vector3(0, 0.5f, 3), new Vector3(-30, 0, 0), Prim.Hex("FFD8A0"), 5f, 30f, 60f);
            city.landmarks["frere"] = Prim.Group("ClueSpot", fh, new Vector3(-4, 0, 2.5f));
            Prim.Box("Bench", city.landmarks["frere"], new Vector3(0, 0.4f, 0.4f), new Vector3(1.8f, 0.1f, 0.5f), MatLib.Lit(Prim.Hex("3A2A1E"), 0.3f));
            foreach (var lx in new[] { -0.75f, 0.75f })
                Prim.Box("BenchLeg", city.landmarks["frere"], new Vector3(lx, 0.18f, 0.4f), new Vector3(0.08f, 0.36f, 0.42f), MatLib.Lit(Prim.Hex("1E1E1E"), 0.4f, 0.5f), false);
        }

        static void FruitCart(Transform parent, Vector3 pos)
        {
            var cart = Prim.Group("Thela", parent, pos);
            Prim.Box("Bed", cart, new Vector3(0, 0.85f, 0), new Vector3(1.8f, 0.12f, 1.0f), MatLib.Lit(Prim.Hex("5A3A1E"), 0.2f));
            var iron = MatLib.Lit(Prim.Hex("2A2A2A"), 0.4f, 0.6f);
            foreach (var x in new[] { -0.55f, 0.55f })
            {
                foreach (var z in new[] { -0.55f, 0.55f })
                    Prim.Cyl("Wheel", cart, new Vector3(x, 0.32f, z), 0.64f, 0.06f, MatLib.Lit(Prim.Hex("1A1A1A"), 0.4f), false, new Vector3(90, 0, 0));
                Prim.Box("Axle", cart, new Vector3(x, 0.32f, 0), new Vector3(0.05f, 0.05f, 1.12f), iron, false);
                Prim.Box("Strut", cart, new Vector3(x, 0.56f, 0), new Vector3(0.06f, 0.5f, 0.06f), iron, false);
            }
            Prim.Cyl("LampPole", cart, new Vector3(0, 1.38f, 0), 0.04f, 1.0f, iron, false);
            var fr = new System.Random(5);
            for (int i = 0; i < 26; i++)
                Prim.Sphere("Fruit", cart, new Vector3(-0.8f + (float)fr.NextDouble() * 1.6f, 0.975f + (float)fr.NextDouble() * 0.02f, -0.4f + (float)fr.NextDouble() * 0.8f), Vector3.one * 0.13f,
                    MatLib.Lit(fr.NextDouble() < 0.5 ? Prim.Hex("E0A020") : Prim.Hex("C83A1E"), 0.5f));
            Prim.PointLight(cart, new Vector3(0, 1.9f, 0), Prim.Hex("FFE0A0"), 1.2f, 4f);
            Prim.Sphere("Bulb", cart, new Vector3(0, 1.9f, 0), Vector3.one * 0.08f, MatLib.Emissive(Color.white, Prim.Hex("FFE0A0"), 5f));
        }

        static void BurnsRoad(CityBlock city, Transform S)
        {
            var br = Prim.Group("Burns Road Food Street", S, new Vector3(0, 0, RoadHalf + Walk));
            var arch = MatLib.Emissive(Prim.Hex("2A1A10"), Prim.Hex("FF8A3A"), 0.6f);
            Prim.Box("GateL", br, new Vector3(-5.6f, 3, 0.5f), new Vector3(0.5f, 6, 0.5f), arch);
            Prim.Box("GateR", br, new Vector3(5.6f, 3, 0.5f), new Vector3(0.5f, 6, 0.5f), arch);
            Prim.Box("GateTop", br, new Vector3(0, 6.2f, 0.5f), new Vector3(11.7f, 1.2f, 0.4f), MatLib.Emissive(Prim.Hex("5A1010"), Prim.Hex("FF4A2A"), 0.7f), false);
            UIFactory.WorldText(br, "BURNS ROAD FOOD STREET", new Vector3(0, 6.2f, 0.25f), Vector3.zero, new Vector2(11, 1f), 70, Prim.Hex("FFE8B0"));
            // stalls and string lights deeper in the street
            string[] stalls = { "WAHEED KABAB", "DELHI RABRI", "NIHARI POINT", "FRY CHICKEN", "BUN KABAB", "CHAI" };
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1 : 1; float z = 6 + (i / 2) * 10;
                var st = Prim.Group("Stall", br, new Vector3(side * 6.2f, 0, z));
                st.localRotation = Quaternion.Euler(0, side > 0 ? -90 : 90, 0);
                Prim.Box("Counter", st, new Vector3(0, 0.5f, 0), new Vector3(2.6f, 1f, 0.8f), MatLib.Lit(Prim.Hex("8A6A40"), 0.3f));
                Prim.Box("Awning", st, new Vector3(0, 2.6f, 0.2f), new Vector3(3f, 0.08f, 1.6f), MatLib.Lit(Color.HSVToRGB(i * 0.13f % 1f, 0.7f, 0.6f), 0.2f), false, new Vector3(-12, 0, 0));
                Prim.Cyl("Tawa", st, new Vector3(0.6f, 1.05f, 0), 0.7f, 0.05f, MatLib.Lit(Prim.Hex("111111"), 0.7f, 0.8f), false);
                foreach (var px in new[] { -1.24f, 1.24f })
                    Prim.Cyl("AwningPost", st, new Vector3(px, 1.32f, -0.4f), 0.07f, 2.64f, MatLib.Lit(Prim.Hex("2A2A2A"), 0.4f, 0.6f), false);
                Prim.Box("StallSign", st, new Vector3(0, 2.25f, -0.35f), new Vector3(2.4f, 0.45f, 0.06f), MatLib.Emissive(Prim.Hex("FFE08A"), Prim.Hex("FFC040"), 0.6f), false);
                UIFactory.WorldText(st, stalls[i], new Vector3(0, 2.25f, -0.39f), Vector3.zero, new Vector2(2.3f, 0.4f), 40, Prim.Hex("5A1010"));
                Prim.PointLight(st, new Vector3(0, 2.2f, -0.6f), Prim.Hex("FFB060"), 1.6f, 6f);
                // plastic chairs & tables (every Karachi food street)
                Prim.Box("Table", st, new Vector3(0, 0.38f, -2.2f), new Vector3(0.9f, 0.05f, 0.9f), MatLib.Lit(Prim.Hex("D02A2A"), 0.4f), true);
                Prim.Box("TableLeg", st, new Vector3(0, 0.18f, -2.2f), new Vector3(0.1f, 0.36f, 0.1f), MatLib.Lit(Prim.Hex("D02A2A"), 0.4f), false);
            }
            // string lights: a cable between two poles per row, with the bulbs hanging on it
            var cableM = MatLib.Lit(Prim.Hex("111111"), 0.3f);
            for (int i = 0; i < 4; i++)
            {
                float rz = 11 + i * 9.5f;   // between the stalls, clear of their awnings
                foreach (var px in new[] { -6f, 6f })
                    Prim.Cyl("LightPole", br, new Vector3(px, 2.25f, rz), 0.08f, 4.5f, cableM, false);
                Vector3 prev = new Vector3(-6f, 4.45f, rz);
                for (int k = 0; k <= 12; k++)
                {
                    var p = k < 12 ? new Vector3(-5.5f + k, 4.4f - Mathf.Sin(k / 11f * Mathf.PI) * 0.5f + 0.06f, rz) : new Vector3(6f, 4.45f, rz);
                    var d = p - prev;
                    Prim.Box("Cable", br, (p + prev) * 0.5f, new Vector3(0.015f, 0.015f, d.magnitude + 0.02f), cableM, false, Quaternion.LookRotation(d).eulerAngles);
                    prev = p;
                }
            }
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 12; k++)
                    Prim.Sphere("StringBulb", br, new Vector3(-5.5f + k, 4.4f - Mathf.Sin(k / 11f * Mathf.PI) * 0.5f, 11 + i * 9.5f), Vector3.one * 0.09f,
                        MatLib.Emissive(Color.white, k % 3 == 0 ? Prim.Hex("FF5A3A") : k % 3 == 1 ? Prim.Hex("FFD040") : Prim.Hex("5AFF8A"), 5f));
            // on the open walkway just inside the gate (the stalls stand at x = +/-6.2, so the clue must not)
            city.landmarks["burns"] = Prim.Group("ClueSpot", br, new Vector3(-1.6f, 0, 7.5f));
        }

        // ------------------------------------------------------------------ furniture

        static void StreetLamps(Transform S, QualityTier q)
        {
            var pole = MatLib.Lit(Prim.Hex("3A3C3E"), 0.5f, 0.5f);
            var bulb = MatLib.Emissive(Prim.Hex("FFD2A0"), Prim.Hex("FF9A40"), 6f);
            int realEvery = q == QualityTier.Low ? 3 : q == QualityTier.Medium ? 2 : 1;
            int n = 0;
            for (float x = -Extent + 10; x < Extent - 10; x += 16f)
                foreach (float side in new[] { 1f, -1f })
                {
                    float z = side * (RoadHalf + 0.6f);
                    var lamp = Prim.Group("StreetLamp", S, new Vector3(x + (side > 0 ? 8 : 0), 0, z));
                    Prim.Cyl("Pole", lamp, new Vector3(0, 4, 0), 0.16f, 8f, pole);
                    Prim.Box("Arm", lamp, new Vector3(0, 7.9f, -side * 1.0f), new Vector3(0.1f, 0.1f, 2f), pole, false);
                    Prim.Box("Head", lamp, new Vector3(0, 7.8f, -side * 1.9f), new Vector3(0.35f, 0.15f, 0.6f), bulb, false);
                    if (n++ % realEvery == 0 && Mathf.Abs(x) < 75)
                        Prim.SpotLight(lamp, new Vector3(0, 7.6f, -side * 1.9f), new Vector3(90, 0, 0), Prim.Hex("FF9A4A"), 22f, 16f, 110f);
                }
        }

        static void Signal(Transform root)
        {
            var go = Prim.Group("TrafficSignal", root);
            var sig = go.gameObject.AddComponent<TrafficSignal>();
            var pole = MatLib.Lit(Prim.Hex("2A2C2E"), 0.5f, 0.5f);
            foreach (var p in new[] { new Vector3(-8.5f, 0, -RoadHalf - 0.8f), new Vector3(8.5f, 0, RoadHalf + 0.8f) })
            {
                var g = Prim.Group("SignalPole", go, p);
                g.localRotation = Quaternion.Euler(0, p.x < 0 ? -90 : 90, 0);   // heads face oncoming traffic
                Prim.Cyl("Pole", g, new Vector3(0, 2, 0), 0.14f, 4f, pole);
                Prim.Box("Housing", g, new Vector3(0, 3.6f, 0.12f), new Vector3(0.35f, 1.0f, 0.25f), MatLib.Lit(Prim.Hex("111111"), 0.4f), false);
                foreach (var y in new[] { 3.92f, 3.6f, 3.28f })
                {
                    var l = Prim.Sphere("Lamp", g, new Vector3(0, y, -0.02f), new Vector3(0.22f, 0.22f, 0.1f), null);
                    sig.mainLamps.Add(l.GetComponent<Renderer>());
                }
            }
            sig.Paint();
        }

        static void Wires(Transform S)
        {
            var wire = MatLib.Lit(Prim.Hex("0C0C0C"), 0.3f);
            for (int i = 0; i < 46; i++)
            {
                float x0 = -90 + (float)rnd.NextDouble() * 180, x1 = x0 + (float)(rnd.NextDouble() - 0.5) * 20;
                float z0 = (RoadHalf + Walk) * (rnd.NextDouble() < 0.5 ? 1 : -1), z1 = -z0 * (float)(0.3 + rnd.NextDouble() * 0.7);
                float y0 = 6 + (float)rnd.NextDouble() * 4, y1 = 6 + (float)rnd.NextDouble() * 4;
                var a = new Vector3(x0, y0, z0); var b = new Vector3(x1, y1, z1);
                var mid = (a + b) / 2 + Vector3.down * (0.6f + (float)rnd.NextDouble());
                Segment(S, a, mid, wire); Segment(S, mid, b, wire);
            }
        }

        static void Segment(Transform parent, Vector3 a, Vector3 b, Material m)
        {
            var go = Prim.Cyl("Wire", parent, (a + b) / 2, 0.025f, Vector3.Distance(a, b), m, false);
            go.transform.up = (b - a).normalized;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ people & vehicles

        static void Populate(CityBlock city, QualityTier q)
        {
            var root = Prim.Group("People", city.root);
            int count = q == QualityTier.Low ? 8 : q == QualityTier.Medium ? 14 : 20;
            var r = new System.Random(77);
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                float z = side * (RoadHalf + 1.2f + (float)r.NextDouble() * 2.2f);
                float xa = -80 + (float)r.NextDouble() * 160;
                var look = CharacterCatalog.Pedestrian(r);
                var rig = HumanoidRig.Build(look, root, new Vector3(xa, 0.16f, z), side > 0 ? 90 : -90);
                rig.gameObject.AddComponent<HumanoidAnimator>();
                var ped = rig.gameObject.AddComponent<Pedestrian>();
                ped.speed = 1.1f + (float)r.NextDouble() * 0.6f;
                float span = 20 + (float)r.NextDouble() * 40;
                // routes are world positions: add the block's origin
                ped.route.Add(city.root.position + new Vector3(Mathf.Clamp(xa - span, -95, 95), 0.16f, z));
                ped.route.Add(city.root.position + new Vector3(Mathf.Clamp(xa + span, -95, 95), 0.16f, z + (float)(r.NextDouble() - 0.5) * 0.8f));
            }
            // a few people on Burns Road
            for (int i = 0; i < (IsSaddar ? (q == QualityTier.Low ? 2 : 5) : 0); i++)
            {
                var rig = HumanoidRig.Build(CharacterCatalog.Pedestrian(r), root, new Vector3((float)(r.NextDouble() - 0.5) * 6, 0, RoadHalf + Walk + 8 + i * 6), 0);
                rig.gameObject.AddComponent<HumanoidAnimator>();
                var ped = rig.gameObject.AddComponent<Pedestrian>();
                ped.speed = 0.9f;
                ped.route.Add(rig.transform.position); ped.route.Add(rig.transform.position + new Vector3((float)(r.NextDouble() - 0.5) * 4, 0, 14));
            }
            // shopkeepers / vendors at stalls and the fruit cart
            foreach (var kv in city.landmarks)
            {
                // parented to People (not the static landmark) so static batching never freezes them
                var spot = kv.Value;
                var rig = HumanoidRig.Build(CharacterCatalog.Pedestrian(r), root, spot.TransformPoint(new Vector3(2.4f, 0, 1.4f)), spot.eulerAngles.y + 180);
                rig.gameObject.AddComponent<HumanoidAnimator>();
                rig.gameObject.AddComponent<Shopkeeper>();
            }
        }

        static void Traffic(Transform root, QualityTier q)
        {
            var t = Prim.Group("Traffic", root);
            int perLane = q == QualityTier.Low ? 3 : q == QualityTier.Medium ? 4 : 5;
            var r = new System.Random(91);
            for (int lane = 0; lane < 2; lane++)
            {
                float dir = lane == 0 ? 1 : -1;
                float z = lane == 0 ? -3f : 3f;
                for (int i = 0; i < perLane; i++)
                {
                    int kind = r.Next(3);
                    float x = -100 + i * (200f / perLane) + (float)r.NextDouble() * 10;
                    var v = VehicleBuilder.Build(t, kind, r);
                    v.transform.position = new Vector3(x, 0, root.position.z + z);
                    v.transform.rotation = Quaternion.Euler(0, dir > 0 ? 90 : -90, 0);
                    var ve = v.AddComponent<Vehicle>();
                    ve.dir = dir; ve.laneZ = root.position.z + z; ve.cruise = kind == 0 ? 7f : 10f + (float)r.NextDouble() * 3; ve.length = kind == 2 ? 7f : kind == 0 ? 2.8f : 4.4f;
                    ve.stopLineX = dir > 0 ? -10.5f : 10.5f;
                }
            }
        }
    }

    /// <summary>Rickshaw (0), sedan (1) and decorated Karachi minibus (2).</summary>
    public static class VehicleBuilder
    {
        public static GameObject Build(Transform parent, int kind, System.Random r)
        {
            var root = new GameObject(kind == 0 ? "Rickshaw" : kind == 1 ? "Car" : "Minibus");
            root.transform.SetParent(parent, false);
            var tire = MatLib.Lit(Prim.Hex("111111"), 0.3f);
            var glass = MatLib.Lit(Prim.Hex("0A0E12"), 0.95f);
            var head = MatLib.Emissive(Color.white, Prim.Hex("FFF2D0"), 3f);
            var tail = MatLib.Emissive(Prim.Hex("FF2010"), Prim.Hex("FF2010"), 2.5f);
            if (kind == 0)
            {
                var green = MatLib.Lit(Prim.Hex("2E7A3A"), 0.6f, 0.2f); var yellow = MatLib.Lit(Prim.Hex("E0B820"), 0.5f);
                Prim.Box("Body", root.transform, new Vector3(0, 0.75f, 0), new Vector3(1.3f, 0.7f, 2.4f), green, true);
                Prim.Box("Canopy", root.transform, new Vector3(0, 1.55f, -0.2f), new Vector3(1.35f, 0.1f, 1.9f), yellow, false);
                Prim.Box("CanopySides", root.transform, new Vector3(0, 1.3f, -0.6f), new Vector3(1.36f, 0.5f, 1.1f), MatLib.Lit(Prim.Hex("1A1A1A"), 0.2f), false);
                Prim.Box("Windshield", root.transform, new Vector3(0, 1.3f, 0.75f), new Vector3(1.1f, 0.5f, 0.05f), glass, false, new Vector3(-10, 0, 0));
                foreach (var p in new[] { new Vector3(0, 0.25f, 1.0f), new Vector3(-0.6f, 0.25f, -0.8f), new Vector3(0.6f, 0.25f, -0.8f) })
                    Prim.Cyl("Wheel", root.transform, p, 0.5f, 0.15f, tire, false, new Vector3(0, 0, 90));
                Prim.Sphere("Headlight", root.transform, new Vector3(0, 0.9f, 1.21f), Vector3.one * 0.18f, head);
                Prim.Box("Tail", root.transform, new Vector3(0, 0.6f, -1.21f), new Vector3(0.8f, 0.08f, 0.02f), tail, false);
            }
            else if (kind == 1)
            {
                Color c = Color.HSVToRGB((float)r.NextDouble(), r.NextDouble() < 0.5 ? 0.05f : 0.5f, 0.3f + (float)r.NextDouble() * 0.6f);
                var paint = MatLib.Lit(c, 0.85f, 0.4f);
                Prim.Box("Body", root.transform, new Vector3(0, 0.62f, 0), new Vector3(1.75f, 0.7f, 4.3f), paint, true);
                Prim.Box("Cabin", root.transform, new Vector3(0, 1.22f, -0.2f), new Vector3(1.6f, 0.55f, 2.2f), glass, false);
                Prim.Box("Roof", root.transform, new Vector3(0, 1.5f, -0.25f), new Vector3(1.55f, 0.06f, 1.8f), paint, false);
                foreach (var x in new[] { -0.85f, 0.85f }) foreach (var z in new[] { -1.35f, 1.35f })
                        Prim.Cyl("Wheel", root.transform, new Vector3(x, 0.32f, z), 0.62f, 0.2f, tire, false, new Vector3(0, 0, 90));
                foreach (var x in new[] { -0.6f, 0.6f })
                {
                    Prim.Box("Headlight", root.transform, new Vector3(x, 0.72f, 2.16f), new Vector3(0.35f, 0.15f, 0.02f), head, false);
                    Prim.Box("Tail", root.transform, new Vector3(x, 0.75f, -2.16f), new Vector3(0.3f, 0.12f, 0.02f), tail, false);
                }
                Prim.SpotLight(root.transform, new Vector3(0, 0.7f, 2.3f), new Vector3(8, 0, 0), Prim.Hex("FFF2D0"), 6f, 18f, 60f);
            }
            else
            {
                // Karachi W-route minibus: bright paint, chrome, decorated
                var body = MatLib.Lit(Color.HSVToRGB((float)r.NextDouble(), 0.75f, 0.7f), 0.7f, 0.2f);
                var deco = MatLib.Lit(Color.HSVToRGB((float)r.NextDouble(), 0.8f, 0.8f), 0.7f, 0.3f);
                var chrome = MatLib.Lit(Prim.Hex("CFCFCF"), 0.95f, 1f);
                Prim.Box("Body", root.transform, new Vector3(0, 1.45f, 0), new Vector3(2.2f, 2.2f, 7f), body, true);
                Prim.Box("Windows", root.transform, new Vector3(0, 2.0f, 0), new Vector3(2.22f, 0.7f, 6.2f), glass, false);
                Prim.Box("Stripe", root.transform, new Vector3(0, 1.2f, 0), new Vector3(2.24f, 0.3f, 7.02f), deco, false);
                Prim.Box("Bumper", root.transform, new Vector3(0, 0.45f, 3.55f), new Vector3(2.2f, 0.25f, 0.15f), chrome, false);
                Prim.Box("RoofRack", root.transform, new Vector3(0, 2.65f, 0), new Vector3(2.1f, 0.2f, 6.5f), deco, false);
                foreach (var x in new[] { -1.0f, 1.0f }) foreach (var z in new[] { -2.4f, 2.4f })
                        Prim.Cyl("Wheel", root.transform, new Vector3(x, 0.45f, z), 0.9f, 0.3f, tire, false, new Vector3(0, 0, 90));
                foreach (var x in new[] { -0.8f, 0.8f }) Prim.Box("Headlight", root.transform, new Vector3(x, 0.9f, 3.51f), new Vector3(0.3f, 0.2f, 0.02f), head, false);
                Prim.Box("Tail", root.transform, new Vector3(0, 0.9f, -3.51f), new Vector3(1.6f, 0.12f, 0.02f), tail, false);
                UIFactory.WorldText(root.transform, "W-11", new Vector3(0, 2.0f, 3.52f), new Vector3(0, 180, 0), new Vector2(1.4f, 0.4f), 50, Prim.Hex("FFE040"));
            }
            // one solid collider for the whole vehicle (body, cabin, canopy and wheels) on a kinematic
            // rigidbody, so the player, the bike and physics queries all hit it while it drives
            foreach (var col in root.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            var box = root.AddComponent<BoxCollider>();
            if (kind == 0) { box.center = new Vector3(0, 0.82f, 0.05f); box.size = new Vector3(1.4f, 1.64f, 2.5f); }
            else if (kind == 1) { box.center = new Vector3(0, 0.78f, 0); box.size = new Vector3(1.8f, 1.56f, 4.35f); }
            else { box.center = new Vector3(0, 1.38f, 0); box.size = new Vector3(2.25f, 2.76f, 7.1f); }
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;   // moved by Vehicle through its transform
            return root;
        }
    }
}
