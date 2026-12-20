using System.Collections.Generic;
using Riddler.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Riddler.World
{
    /// <summary>
    /// Live lighting adjustment for the whole scene, driven by Settings > LIGHTING:
    /// brightness (exposure), room fill (ambient light), lamps (every light's intensity), vignette and grain.
    /// Lights keep their designed ratios: this only multiplies them. Lights animated by scripts
    /// (flicker, cinematic key lights) are picked up automatically.
    /// Hierarchy: Lighting > [Lighting Controller].
    /// </summary>
    public class LightingController : MonoBehaviour
    {
        [Header("Scene base values (designed per scene)")]
        public float baseExposure;
        public float baseVignette = 0.38f;
        public Color baseSky, baseEquator, baseGround;

        [Header("Applied now (read only, from settings)")]
        [SerializeField] float brightness;
        [SerializeField] float ambient;
        [SerializeField] float lamps;
        [SerializeField] int lightsControlled;

        class Tracked { public float baseIntensity, lastSet; }
        readonly Dictionary<Light, Tracked> lights = new Dictionary<Light, Tracked>();
        float rescan;

        public static LightingController Instance { get; private set; }

        public void Init(float exposure)
        {
            Instance = this;
            baseExposure = exposure;
            baseSky = RenderSettings.ambientSkyColor;
            baseEquator = RenderSettings.ambientEquatorColor;
            baseGround = RenderSettings.ambientGroundColor;
            if (Atmosphere.Vig != null) baseVignette = Atmosphere.Vig.intensity.value;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void LateUpdate()
        {
            var s = GameManager.Exists ? GameManager.Instance.Settings : new GameSettings();
            brightness = s.brightness; ambient = s.ambientLight; lamps = s.lampIntensity;

            if (Atmosphere.Grade != null) Atmosphere.Grade.postExposure.value = baseExposure + s.brightness;
            if (Atmosphere.Vig != null) Atmosphere.Vig.intensity.value = s.vignette;
            if (Atmosphere.Grain != null) Atmosphere.Grain.active = s.filmGrain;
            RenderSettings.ambientSkyColor = baseSky * s.ambientLight;
            RenderSettings.ambientEquatorColor = baseEquator * s.ambientLight;
            RenderSettings.ambientGroundColor = baseGround * s.ambientLight;

            rescan -= Time.unscaledDeltaTime;
            if (rescan <= 0f)
            {
                rescan = 0.5f;
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (!lights.ContainsKey(l))
                        lights[l] = new Tracked { baseIntensity = l.intensity, lastSet = -1f };
                var dead = new List<Light>();
                foreach (var kv in lights) if (!kv.Key) dead.Add(kv.Key);
                foreach (var d in dead) lights.Remove(d);
                lightsControlled = lights.Count;
            }
            foreach (var kv in lights)
            {
                var l = kv.Key; var t = kv.Value;
                if (!l) continue;
                // someone else (flicker, a cinematic) changed it since we last did: that is the new design value
                if (t.lastSet >= 0f && !Mathf.Approximately(l.intensity, t.lastSet)) t.baseIntensity = l.intensity;
                t.lastSet = t.baseIntensity * s.lampIntensity;
                l.intensity = t.lastSet;
            }
        }
    }
}
