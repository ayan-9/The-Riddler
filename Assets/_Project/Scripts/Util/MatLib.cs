using System.Collections.Generic;
using UnityEngine;

namespace Riddler.Util
{
    /// <summary>
    /// Cached URP materials. Copies are made from base materials in Resources/Materials (created by
    /// 'The Riddler > Setup Project') so the shaders and their variants are always included in builds.
    /// </summary>
    public static class MatLib
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        static Material Base(string name, string fallbackShader)
        {
            if (cache.TryGetValue("__base_" + name, out var m) && m) return m;
            m = Resources.Load<Material>("Materials/" + name);
            if (m == null)
            {
                var sh = Shader.Find(fallbackShader);
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(sh);
                Debug.LogWarning($"[MatLib] Base material '{name}' missing - run 'The Riddler > Setup Project'. Using {sh?.name}.");
            }
            cache["__base_" + name] = m;
            return m;
        }

        static Material Get(string key, string baseName, string shader, System.Action<Material> setup)
        {
            if (cache.TryGetValue(key, out var m) && m) return m;
            m = new Material(Base(baseName, shader)) { name = key, enableInstancing = true };
            setup(m);
            cache[key] = m;
            return m;
        }

        public static Material Lit(Color c, float smooth = 0.25f, float metal = 0f)
        {
            string key = $"lit_{ColorUtility.ToHtmlStringRGBA(c)}_{smooth:0.00}_{metal:0.00}";
            return Get(key, "Base_Lit", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor(BaseColor, c); m.SetFloat(Smoothness, smooth); m.SetFloat(Metallic, metal);
            });
        }

        public static Material LitTex(Texture tex, Color tint, float smooth = 0.2f, string id = null)
        {
            string key = $"littex_{(id ?? tex.name)}_{ColorUtility.ToHtmlStringRGBA(tint)}_{smooth:0.00}";
            return Get(key, "Base_Lit", "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture(BaseMap, tex); m.SetColor(BaseColor, tint); m.SetFloat(Smoothness, smooth);
            });
        }

        public static Material Emissive(Color baseC, Color emission, float intensity)
        {
            string key = $"emi_{ColorUtility.ToHtmlStringRGBA(baseC)}_{ColorUtility.ToHtmlStringRGBA(emission)}_{intensity:0.0}";
            return Get(key, "Base_LitEmissive", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor(BaseColor, baseC);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor(EmissionColor, emission * intensity);
            });
        }

        public static Material EmissiveTex(Texture tex, float intensity, string id = null)
        {
            string key = $"emitex_{(id ?? tex.name)}_{intensity:0.0}";
            return Get(key, "Base_LitEmissive", "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture(BaseMap, tex); m.SetColor(BaseColor, Color.white);
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", tex);
                m.SetColor(EmissionColor, Color.white * intensity);
            });
        }

        public static Material Glass(Color c)
        {
            string key = $"glass_{ColorUtility.ToHtmlStringRGBA(c)}";
            return Get(key, "Base_LitTransparent", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor(BaseColor, c); m.SetFloat(Smoothness, 0.95f);
            });
        }

        public static Material Unlit(Color c)
        {
            string key = $"unlit_{ColorUtility.ToHtmlStringRGBA(c)}";
            return Get(key, "Base_Unlit", "Universal Render Pipeline/Unlit", m => m.SetColor(BaseColor, c));
        }

        public static Material UnlitTex(Texture tex, Color tint, string id = null)
        {
            string key = $"unlittex_{(id ?? tex.name)}_{ColorUtility.ToHtmlStringRGBA(tint)}";
            return Get(key, "Base_Unlit", "Universal Render Pipeline/Unlit", m =>
            {
                m.SetTexture(BaseMap, tex); m.SetColor(BaseColor, tint);
            });
        }

        public static Material Particle(Color c)
        {
            string key = $"particle_{ColorUtility.ToHtmlStringRGBA(c)}";
            return Get(key, "Base_Particle", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                m.SetColor(BaseColor, c);
                m.SetColor("_Color", c);
            });
        }
    }
}
