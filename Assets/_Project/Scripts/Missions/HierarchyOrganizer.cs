using System.Collections.Generic;
using Riddler.Characters;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Riddler.Missions
{
    /// <summary>
    /// Keeps the Hierarchy tidy while playing. Everything a scene builds at runtime is filed into
    /// labelled folders, so it is easy to find and select:
    ///   --- SYSTEMS ---         scene director (SceneBootstrap)
    ///   --- UI & MENUS ---      main menu, HUD, pause menu, laptop, subtitles, EventSystem
    ///   --- CAMERAS ---         main camera
    ///   --- LIGHTING ---        moon/sun, post-processing volume, [Lighting Controller]
    ///   --- CHARACTERS ---      detective, officer, Riddler, director, crowd
    ///   --- ENVIRONMENT ---     apartment, city block, rooftop, office, props, effects
    ///   --- AUDIO ---           positional sound sources
    /// Persistent managers live under DontDestroyOnLoad > [GameManager] (with [Game Settings] and
    /// [Settings Button]).
    /// </summary>
    public class HierarchyOrganizer : MonoBehaviour
    {
        static readonly string[] Order = { "SYSTEMS", "UI & MENUS", "CAMERAS", "LIGHTING", "CHARACTERS", "ENVIRONMENT", "AUDIO" };
        readonly Dictionary<string, Transform> folders = new Dictionary<string, Transform>();
        readonly HashSet<GameObject> filed = new HashSet<GameObject>();
        readonly List<GameObject> roots = new List<GameObject>();
        float next;

        void Awake()
        {
            for (int i = 0; i < Order.Length; i++)
            {
                var f = new GameObject("--- " + Order[i] + " ---").transform;
                f.SetSiblingIndex(i);
                folders[Order[i]] = f;
                filed.Add(f.gameObject);
            }
        }

        void LateUpdate()
        {
            next -= Time.unscaledDeltaTime;
            if (next > 0f) return;
            next = 0.5f;
            roots.Clear();
            gameObject.scene.GetRootGameObjects(roots);
            foreach (var go in roots)
            {
                if (filed.Contains(go)) continue;
                var cat = Classify(go);
                if (cat == null) continue;
                go.transform.SetParent(Folder(cat), true);
            }
        }

        /// <summary>The folder for a category, recreated if it is missing or was destroyed.</summary>
        Transform Folder(string cat)
        {
            if (folders.TryGetValue(cat, out var f) && f) return f;
            f = new GameObject("--- " + cat + " ---").transform;
            folders[cat] = f;
            filed.Add(f.gameObject);
            return f;
        }

        string Classify(GameObject go)
        {
            if (go == gameObject) return "SYSTEMS";
            if (go.GetComponent<Canvas>() || go.GetComponent<EventSystem>()) return "UI & MENUS";
            if (go.GetComponent<Camera>()) return "CAMERAS";
            if (go.GetComponent<Light>() || go.GetComponent<Volume>() || go.name == "Lighting") return "LIGHTING";
            if (go.GetComponent<HumanoidRig>()) return "CHARACTERS";
            if (go.GetComponent<AudioSource>() && go.transform.childCount == 0) return "AUDIO";
            return "ENVIRONMENT";
        }
    }
}
