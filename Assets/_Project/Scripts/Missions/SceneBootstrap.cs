using Riddler.Audio;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.UI;
using Riddler.Util;
using Riddler.World;
using UnityEngine;

namespace Riddler.Missions
{
    /// <summary>
    /// The only object saved in each scene. Makes sure the persistent GameManager exists (so any
    /// scene can be played directly from the editor), then hands over to that scene's director,
    /// which builds the level procedurally.
    /// </summary>
    public class SceneBootstrap : MonoBehaviour
    {
        public SceneKind kind;

        void Awake()
        {
            var gm = GameManager.Instance;   // creates it on first use
            UIFactory.EnsureEventSystem();
            gameObject.name = "SceneBootstrap (" + kind + ")";
            gameObject.AddComponent<HierarchyOrganizer>();
            switch (kind)
            {
                case SceneKind.MainMenu: gameObject.AddComponent<MainMenuDirector>(); break;
                case SceneKind.Prologue: gameObject.AddComponent<PrologueDirector>(); break;
                case SceneKind.Confrontation: gameObject.AddComponent<ConfrontationDirector>(); break;
                case SceneKind.JokerEnding: gameObject.AddComponent<JokerEndingDirector>(); break;
                case SceneKind.Finale: gameObject.AddComponent<FinaleDirector>(); break;
            }
        }
    }

    /// <summary>Main menu: a slow camera drifting over the rain-soaked Karachi skyline at night.</summary>
    public class MainMenuDirector : MonoBehaviour
    {
        Transform camT;
        float t;

        void Start()
        {
            var gm = GameManager.Instance;
            gm.CinematicPreviewRequested = false;
            InputLock.Reset();
            InputLock.GameplayCursor = false;
            InputLock.ApplyCursor();
            gm.Fader.Set(1f);

            var world = new GameObject("World").transform;
            Atmosphere.Setup(LightPreset.MenuNight, world);
            var roof = RooftopBuilder.Build(world);   // the menu looks out from the same Saddar rooftop
            roof.workLights[0].intensity = 0f;
            var cam = Atmosphere.CreateCamera(null, new Vector3(-9, 2.2f, 9), new Vector3(4, 40, 0));
            camT = cam.transform;
            cam.fieldOfView = 50f;
            RainFX.Create(camT, gm.Settings.quality == QualityTier.Low ? 700 : 1500, world);
            // a lone figure at the parapet: the detective, back to us
            var det = CineKit.Actor(Characters.CharacterCatalog.Detective(), world, new Vector3(-2.5f, 0, 11.6f), 20f);
            Prim.SpotLight(world, new Vector3(-2.5f, 5f, 9f), new Vector3(60, 10, 0), Prim.Hex("9FB6E0"), 6f, 10f, 40f, true);

            AudioManager.Instance.PlayLoop("rain", 0.45f);
            AudioManager.Instance.PlayLoop("traffic", 0.12f);
            AudioManager.Instance.PlayMusic("music_suspense", 0.45f);
            MainMenuUI.Create();
            StartCoroutine(gm.Fader.FadeTo(0f, 1.5f));
        }

        void Update()
        {
            t += Time.deltaTime;
            if (!camT) return;
            camT.position = new Vector3(-9 + Mathf.Sin(t * 0.03f) * 1.5f, 2.2f + Mathf.Sin(t * 0.05f) * 0.2f, 9 + Mathf.Cos(t * 0.03f) * 0.8f);
            camT.rotation = Quaternion.Euler(4 + Mathf.Sin(t * 0.04f), 40 + Mathf.Sin(t * 0.025f) * 6f, 0);
        }
    }
}
