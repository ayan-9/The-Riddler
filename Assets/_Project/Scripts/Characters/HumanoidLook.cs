using System;
using UnityEngine;

namespace Riddler.Characters
{
    public enum HairStyle { Short, Messy, Long, Bun, Bald, Cap, Ponytail, Wavy }
    public enum Outfit { ShirtTrousers, Jacket, ShalwarKameez, Uniform, Blazer, Kurta, TrenchCoat, HoodedCoat }

    /// <summary>Appearance description for a procedurally assembled character.</summary>
    [Serializable]
    public class HumanoidLook
    {
        public string name = "Person";
        public float height = 1.76f;
        public float build = 1f;            // shoulder/torso width multiplier
        public bool female;
        public Color skin = new Color(0.62f, 0.45f, 0.34f);
        public Color hair = new Color(0.08f, 0.06f, 0.05f);
        public Color top = new Color(0.25f, 0.27f, 0.3f);
        public Color bottom = new Color(0.12f, 0.12f, 0.14f);
        public Color outer = new Color(0.08f, 0.08f, 0.09f);
        public Color shoes = new Color(0.06f, 0.05f, 0.05f);
        public Color accent = new Color(0.6f, 0.1f, 0.1f);
        public Outfit outfit = Outfit.ShirtTrousers;
        public HairStyle hairStyle = HairStyle.Short;
        public bool beard;
        public bool stubble;
        public bool mustache;
        public bool glasses;
        public bool policeCap;
        public bool dupatta;
        public bool mask;                   // the Riddler's hood/mask before the reveal
        public bool hood;                   // hood up over the head (the Riddler)
        public bool gloves;                 // black leather gloves
        public bool coatMark;               // the Riddler's question mark on the coat
        public Color markColor = new Color(0.72f, 0.6f, 0.32f);
        public bool beret;                  // police beret with badge
        public bool policePatches;          // POLICE chest tag and the flag on the shoulder
        public bool rolledSleeves;          // forearms bare, cuffs at the elbow
        public bool badgeChain;             // police badge hanging on a chain
        public bool lanyard;                // ID card on a lanyard
        public bool watch;                  // wristwatch, left wrist
        public float age = 35f;             // greys hair/beard a little past 40
    }

    /// <summary>The cast. Appearances are kept in one place so every scene shows the same people.</summary>
    public static class CharacterCatalog
    {
        public static HumanoidLook Detective() => new HumanoidLook
        {
            name = "Detective Arsalan Mirza", height = 1.8f, build = 1.05f,
            skin = new Color(0.58f, 0.42f, 0.31f), hair = new Color(0.07f, 0.06f, 0.05f),
            top = new Color(0.09f, 0.085f, 0.08f), bottom = new Color(0.09f, 0.09f, 0.1f),
            outer = new Color(0.2f, 0.14f, 0.1f), outfit = Outfit.TrenchCoat,     // worn brown leather coat
            hairStyle = HairStyle.Wavy, beard = true, stubble = true, mustache = true, badgeChain = true,
            accent = new Color(0.78f, 0.66f, 0.38f), age = 41f
        };

        public static HumanoidLook Officer() => new HumanoidLook
        {
            name = "Sub-Inspector Bilal Qureshi", height = 1.74f, build = 1.1f,
            skin = new Color(0.55f, 0.39f, 0.29f),
            top = new Color(0.07f, 0.08f, 0.1f),               // Sindh Police dark shirt
            bottom = new Color(0.07f, 0.08f, 0.1f),            // dark uniform trousers
            accent = new Color(0.78f, 0.78f, 0.8f),            // silver badges
            outfit = Outfit.Uniform, hairStyle = HairStyle.Short, mustache = true, beret = true,
            policePatches = true, rolledSleeves = true, age = 38f
        };

        public static HumanoidLook Riddler(bool masked) => new HumanoidLook
        {
            name = "The Riddler", height = 1.75f, build = 0.92f,
            skin = new Color(0.6f, 0.44f, 0.33f), hair = new Color(0.1f, 0.08f, 0.07f),
            top = new Color(0.07f, 0.08f, 0.06f), bottom = new Color(0.07f, 0.075f, 0.06f),
            outer = new Color(0.2f, 0.22f, 0.13f), accent = new Color(0.25f, 0.85f, 0.35f),   // olive hooded coat
            outfit = Outfit.HoodedCoat, hairStyle = HairStyle.Long, beard = true, mustache = true, mask = masked,
            hood = true, gloves = true, coatMark = true, age = 44f
        };

        public static HumanoidLook Director() => new HumanoidLook
        {
            name = "Director Zara Malik", height = 1.68f, build = 0.85f, female = true,
            skin = new Color(0.66f, 0.49f, 0.38f), hair = new Color(0.06f, 0.05f, 0.05f),
            top = new Color(0.06f, 0.06f, 0.07f), bottom = new Color(0.05f, 0.05f, 0.06f),
            outer = new Color(0.07f, 0.07f, 0.08f), outfit = Outfit.Blazer, hairStyle = HairStyle.Ponytail,
            lanyard = true, watch = true, age = 38f
        };

        static readonly Color[] KameezColors =
        {
            new Color(0.92f, 0.91f, 0.87f), new Color(0.78f, 0.72f, 0.6f), new Color(0.55f, 0.65f, 0.75f),
            new Color(0.4f, 0.42f, 0.45f), new Color(0.12f, 0.12f, 0.13f), new Color(0.45f, 0.35f, 0.25f),
            new Color(0.3f, 0.4f, 0.32f), new Color(0.6f, 0.55f, 0.5f)
        };
        static readonly Color[] WomenColors =
        {
            new Color(0.75f, 0.2f, 0.35f), new Color(0.2f, 0.45f, 0.6f), new Color(0.85f, 0.6f, 0.2f),
            new Color(0.45f, 0.2f, 0.5f), new Color(0.15f, 0.5f, 0.4f), new Color(0.1f, 0.1f, 0.12f)
        };

        /// <summary>Random Karachi pedestrian: mostly shalwar kameez, some shirts and jeans.</summary>
        public static HumanoidLook Pedestrian(System.Random r)
        {
            bool female = r.NextDouble() < 0.35;
            var look = new HumanoidLook
            {
                name = female ? "Woman" : "Man",
                female = female,
                height = female ? 1.58f + (float)r.NextDouble() * 0.1f : 1.66f + (float)r.NextDouble() * 0.16f,
                build = female ? 0.85f : 0.92f + (float)r.NextDouble() * 0.25f,
                skin = Color.Lerp(new Color(0.48f, 0.33f, 0.24f), new Color(0.72f, 0.55f, 0.43f), (float)r.NextDouble()),
                age = 18 + (float)r.NextDouble() * 50,
            };
            if (female)
            {
                var c = WomenColors[r.Next(WomenColors.Length)];
                look.top = c; look.bottom = Color.Lerp(c, Color.white, 0.5f);
                look.outfit = Outfit.ShalwarKameez; look.hairStyle = HairStyle.Long; look.dupatta = r.NextDouble() < 0.75;
                look.accent = WomenColors[r.Next(WomenColors.Length)];
            }
            else
            {
                double o = r.NextDouble();
                if (o < 0.65)
                {
                    var c = KameezColors[r.Next(KameezColors.Length)];
                    look.top = c; look.bottom = c; look.outfit = Outfit.ShalwarKameez;
                }
                else
                {
                    look.top = KameezColors[r.Next(KameezColors.Length)];
                    look.bottom = new Color(0.15f, 0.2f, 0.3f); look.outfit = Outfit.ShirtTrousers;
                }
                look.hairStyle = r.NextDouble() < 0.15 ? HairStyle.Cap : r.NextDouble() < 0.1 ? HairStyle.Bald : HairStyle.Short;
                look.beard = r.NextDouble() < 0.45; look.mustache = look.beard || r.NextDouble() < 0.4;
                look.stubble = !look.beard && r.NextDouble() < 0.5;
            }
            look.shoes = r.NextDouble() < 0.5 ? new Color(0.2f, 0.14f, 0.1f) : new Color(0.08f, 0.08f, 0.08f);
            return look;
        }
    }
}
