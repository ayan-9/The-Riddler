using Riddler.Core;
using Riddler.Util;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Riddler.World
{
    public enum LightPreset { RainyNight, OfficeDusk, RooftopNight, MenuNight }

    /// <summary>Scene lighting, fog and a cinematic URP post-processing stack built at runtime.</summary>
    public static class Atmosphere
    {
        public static Volume Volume { get; private set; }
        public static DepthOfField Dof { get; private set; }
        public static Vignette Vig { get; private set; }
        public static ColorAdjustments Grade { get; private set; }
        public static FilmGrain Grain { get; private set; }

        public static Light Setup(LightPreset preset, Transform world)
        {
            // scene lighting gets its own root so it is easy to find in the Hierarchy
            var parent = new GameObject("Lighting").transform;
            Characters.VoiceAcoustics.Current = preset == LightPreset.RainyNight ? Characters.VoiceAcoustics.Space.SmallRoom
                : preset == LightPreset.OfficeDusk ? Characters.VoiceAcoustics.Space.Office : Characters.VoiceAcoustics.Space.Outdoors;
            var sunGo = new GameObject("Moon/Sun");
            sunGo.transform.SetParent(parent, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.skybox = null;

            switch (preset)
            {
                case LightPreset.RainyNight:
                case LightPreset.MenuNight:
                    sun.color = Prim.Hex("8FA6D6"); sun.intensity = 0.32f;
                    sunGo.transform.rotation = Quaternion.Euler(42, -35, 0);
                    RenderSettings.ambientSkyColor = Prim.Hex("3A4866");
                    RenderSettings.ambientEquatorColor = Prim.Hex("302A2E");
                    RenderSettings.ambientGroundColor = Prim.Hex("161414");
                    RenderSettings.fogColor = Prim.Hex("14181F");
                    RenderSettings.fogDensity = preset == LightPreset.MenuNight ? 0.02f : 0.018f;
                    break;
                case LightPreset.RooftopNight:
                    sun.color = Prim.Hex("7E93C0"); sun.intensity = 0.25f;
                    sunGo.transform.rotation = Quaternion.Euler(30, 160, 0);
                    RenderSettings.ambientSkyColor = Prim.Hex("36425E");
                    RenderSettings.ambientEquatorColor = Prim.Hex("2C2628");
                    RenderSettings.ambientGroundColor = Prim.Hex("121010");
                    RenderSettings.fogColor = Prim.Hex("161A22");
                    RenderSettings.fogDensity = 0.006f;
                    break;
                case LightPreset.OfficeDusk:
                    sun.color = Prim.Hex("FFB27A"); sun.intensity = 0.9f;
                    sunGo.transform.rotation = Quaternion.Euler(12, 250, 0);
                    RenderSettings.ambientSkyColor = Prim.Hex("6A6070");
                    RenderSettings.ambientEquatorColor = Prim.Hex("5A4438");
                    RenderSettings.ambientGroundColor = Prim.Hex("221A18");
                    RenderSettings.fogColor = Prim.Hex("7A5A58");   // warm dusk haze over the city
                    RenderSettings.fogDensity = 0.0045f;
                    break;
            }
            BuildVolume(preset, parent);
            var ctl = new GameObject("[Lighting Controller]").AddComponent<LightingController>();
            ctl.transform.SetParent(parent, false);
            ctl.Init(Grade.postExposure.value);
            return sun;
        }

        static void BuildVolume(LightPreset preset, Transform parent)
        {
            var go = new GameObject("PostFX Volume");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            v.sharedProfile = profile;
            Volume = v;

            var q = GameManager.Exists ? GameManager.Instance.Settings.quality : QualityTier.Medium;

            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(preset == LightPreset.OfficeDusk ? 0.5f : 1.1f);
            bloom.threshold.Override(0.85f); bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(q == QualityTier.High);
            Vig = profile.Add<Vignette>(true);
            Vig.intensity.Override(0.38f); Vig.smoothness.Override(0.45f); Vig.color.Override(UnityEngine.Color.black);
            Grade = profile.Add<ColorAdjustments>(true);
            Grade.postExposure.Override(preset == LightPreset.OfficeDusk ? 0.55f : 0.85f);
            Grade.contrast.Override(18f);
            Grade.saturation.Override(preset == LightPreset.OfficeDusk ? -12f : -22f);
            var lgg = profile.Add<LiftGammaGain>(true);
            // teal shadows, warm highlights - the classic thriller grade
            lgg.lift.Override(new Vector4(0.96f, 1.0f, 1.06f, -0.02f));
            lgg.gain.Override(new Vector4(1.05f, 1.0f, 0.93f, 0f));
            var grain = profile.Add<FilmGrain>(true);
            Grain = grain;
            grain.type.Override(FilmGrainLookup.Medium1); grain.intensity.Override(0.22f); grain.response.Override(0.8f);
            var ca = profile.Add<ChromaticAberration>(true); ca.intensity.Override(0.06f);
            Dof = profile.Add<DepthOfField>(true);
            Dof.mode.Override(q == QualityTier.Low ? DepthOfFieldMode.Off : DepthOfFieldMode.Bokeh);
            Dof.focusDistance.Override(3f); Dof.aperture.Override(2.4f); Dof.focalLength.Override(55f);
            Dof.active = false;   // cinematics switch it on
        }

        public static void CinematicDof(bool on)
        {
            if (Dof == null) return;
            var q = GameManager.Exists ? GameManager.Instance.Settings.quality : QualityTier.Medium;
            Dof.active = on && q != QualityTier.Low;
        }

        public static Camera CreateCamera(Transform parent, Vector3 pos, Vector3 euler)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.fieldOfView = 55f;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.Medium;
            return cam;
        }
    }

    /// <summary>Rain that follows the camera (only simulated around the viewer) plus a looping rain bed.</summary>
    public class RainFX : MonoBehaviour
    {
        /// <summary>Interior volumes (world space) where no rain should fall, e.g. the apartment.</summary>
        public static readonly System.Collections.Generic.List<Bounds> Indoors = new System.Collections.Generic.List<Bounds>();
        Transform follow; ParticleSystem ps; bool inside;
        void OnDestroy() => Indoors.Clear();
        public static RainFX Create(Transform follow, float rate, Transform parent)
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<RainFX>();
            r.follow = follow;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.startLifetime = 1.1f; main.startSpeed = 14f;
            main.startSize = 0.025f; main.maxParticles = 4000;
            main.startColor = new UnityEngine.Color(0.75f, 0.8f, 0.9f, 0.35f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.4f;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(28, 1, 28);
            sh.rotation = new Vector3(90, 0, 0);   // box emits along its local Z; point that down
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.2f); vel.y = new ParticleSystem.MinMaxCurve(-2f); vel.z = new ParticleSystem.MinMaxCurve(0.4f);
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.quality = ParticleSystemCollisionQuality.Low;
            col.lifetimeLoss = 1f; col.bounce = 0f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 2f; rend.velocityScale = 0.035f;
            rend.sharedMaterial = MatLib.Particle(new UnityEngine.Color(0.8f, 0.85f, 0.95f, 0.5f));
            rend.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            r.ps = ps;
            return r;
        }

        void LateUpdate()
        {
            if (!follow) return;
            transform.position = follow.position + Vector3.up * 12f + follow.forward * 6f;
            bool now = false;
            foreach (var b in Indoors) if (b.Contains(follow.position)) { now = true; break; }
            if (now != inside)
            {
                inside = now;
                if (inside) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); else ps.Play();
            }
        }
    }
}
