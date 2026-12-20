using System;

namespace Riddler.Core
{
    public enum QualityTier { Low = 0, Medium = 1, High = 2 }
    public enum Difficulty { Story = 0, Detective = 1, Hardboiled = 2 }

    [Serializable]
    public class GameSettings
    {
        [UnityEngine.Header("Game")]
#if UNITY_WEBGL && !UNITY_EDITOR
        public QualityTier quality = QualityTier.Low;      // browsers run single-threaded on often-integrated GPUs
#else
        public QualityTier quality = QualityTier.Medium;
#endif
        public Difficulty difficulty = Difficulty.Detective;
        public bool subtitles = true;
        [UnityEngine.Header("Audio")]
        [UnityEngine.Range(0f, 1f)] public float masterVolume = 0.9f;
        [UnityEngine.Range(0f, 1f)] public float musicVolume = 0.7f;
        [UnityEngine.Range(0f, 1f)] public float dialogueVolume = 1f;
        [UnityEngine.Range(0f, 1f)] public float sfxVolume = 0.85f;
        [UnityEngine.Range(0f, 1f)] public float ambienceVolume = 0.8f;

        [UnityEngine.Header("Lighting (live)")]
        [UnityEngine.Tooltip("Overall picture brightness (exposure offset in stops).")]
        [UnityEngine.Range(-1f, 2f)] public float brightness = 0.9f;
        [UnityEngine.Tooltip("Fill light in shadows and dark rooms.")]
        [UnityEngine.Range(0.3f, 3f)] public float ambientLight = 2.4f;
        [UnityEngine.Tooltip("Lamps, street lights, shop lights and every other light source in a scene.")]
        [UnityEngine.Range(0.2f, 3f)] public float lampIntensity = 1.4f;
        [UnityEngine.Tooltip("Dark edges of the screen.")]
        [UnityEngine.Range(0f, 0.6f)] public float vignette = 0.3f;
        public bool filmGrain = true;
        [UnityEngine.HideInInspector] public int lightingVersion;   // 0 in saves written before the lighting controls
        public const int CurrentLightingVersion = 3;

        /// <summary>Saves from before the lighting controls existed get the new brighter defaults once.</summary>
        public void UpgradeLighting()
        {
            if (lightingVersion >= CurrentLightingVersion) return;
            var d = new GameSettings();
            brightness = d.brightness; ambientLight = d.ambientLight; lampIntensity = d.lampIntensity;
            vignette = d.vignette; filmGrain = d.filmGrain; lightingVersion = CurrentLightingVersion;
        }

        [UnityEngine.Header("Controls")]
        [UnityEngine.Range(0.2f, 3f)] public float mouseSensitivity = 1f;
        public bool invertY;
        [UnityEngine.Range(50f, 85f)] public float fieldOfView = 62f;

        /// <summary>Hints available per riddle at this difficulty.</summary>
        public int HintsPerRiddle => difficulty == Difficulty.Story ? 3 : difficulty == Difficulty.Detective ? 2 : 1;
    }
}
