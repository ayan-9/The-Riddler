using System.Collections.Generic;
using System.IO;
using System.Linq;
using Riddler.Core;
using Riddler.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Riddler.EditorTools
{
    /// <summary>
    /// One-click project setup: base URP materials (so shaders and keyword variants ship in builds),
    /// the four game scenes and Build Settings. Runs automatically once when the project opens if
    /// anything is missing; also available from the menu and from batch mode:
    ///   Unity.exe -batchmode -projectPath . -executeMethod Riddler.EditorTools.ProjectSetup.RunBatch -quit
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string MatDir = "Assets/_Project/Resources/Materials";
        const string SceneDir = "Assets/_Project/Scenes";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!IsComplete())
                {
                    Debug.Log("[Setup] First run: creating materials, scenes and build settings.");
                    Run(openMenu: true);
                }
            };
        }

        static bool IsComplete()
        {
            if (!File.Exists(MatDir + "/Base_Lit.mat")) return false;
            if (!File.Exists(AudioLibrarySetup.AssetPath)) return false;
            foreach (var s in SceneIds.All) if (!File.Exists($"{SceneDir}/{s}.unity")) return false;
            return EditorBuildSettings.scenes.Any(s => s.path.EndsWith("MainMenu.unity"));
        }

        [MenuItem("The Riddler/Setup Project (materials, scenes, build settings)")]
        public static void Menu() => Run(openMenu: true);

        [MenuItem("The Riddler/Open Main Menu Scene")]
        public static void OpenMenuScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene($"{SceneDir}/{SceneIds.MainMenu}.unity");
        }

        public static void RunBatch()
        {
            Run(openMenu: false);
            Debug.Log("[Setup] Batch setup complete.");
        }

        static void Run(bool openMenu)
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(SceneDir);
            CreateMaterials();
            CreateScenes();
            AudioLibrarySetup.Ensure();
            PlayerSettings.productName = "The Riddler";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (openMenu && !Application.isBatchMode)
                EditorSceneManager.OpenScene($"{SceneDir}/{SceneIds.MainMenu}.unity");
        }

        // ------------------------------------------------------------------ materials

        static void CreateMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var particle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (lit == null) { Debug.LogError("[Setup] URP Lit shader not found - is URP installed?"); return; }

            Save("Base_Lit", new Material(lit));

            var emi = new Material(lit);
            emi.EnableKeyword("_EMISSION");
            emi.SetColor("_EmissionColor", Color.white);
            emi.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            Save("Base_LitEmissive", emi);

            var glass = new Material(lit);
            MakeTransparent(glass);
            glass.SetColor("_BaseColor", new Color(1, 1, 1, 0.2f));
            Save("Base_LitTransparent", glass);

            Save("Base_Unlit", new Material(unlit));

            if (particle != null)
            {
                var p = new Material(particle);
                MakeTransparent(p);
                Save("Base_Particle", p);
            }
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static void Save(string name, Material m)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = m.shader;
                existing.CopyPropertiesFromMaterial(m);
                existing.shaderKeywords = m.shaderKeywords;
                existing.renderQueue = m.renderQueue;
                existing.SetOverrideTag("RenderType", m.GetTag("RenderType", false));
                EditorUtility.SetDirty(existing);
                return;
            }
            m.name = name;
            AssetDatabase.CreateAsset(m, path);
        }

        // ------------------------------------------------------------------ scenes

        static void CreateScenes()
        {
            var kinds = new Dictionary<string, SceneKind>
            {
                { SceneIds.MainMenu, SceneKind.MainMenu },
                { SceneIds.Prologue, SceneKind.Prologue },
                { SceneIds.Confrontation, SceneKind.Confrontation },
                { SceneIds.JokerEnding, SceneKind.JokerEnding },
                { SceneIds.Finale, SceneKind.Finale },
            };
            var build = new List<EditorBuildSettingsScene>();
            foreach (var id in SceneIds.All)
            {
                string path = $"{SceneDir}/{id}.unity";
                if (!File.Exists(path))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    var go = new GameObject("[Bootstrap]");
                    go.AddComponent<SceneBootstrap>().kind = kinds[id];
                    var note = new GameObject("-- Everything in this scene is built at runtime by SceneBootstrap --");
                    note.transform.SetParent(go.transform);
                    EditorSceneManager.SaveScene(scene, path);
                }
                build.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = build.ToArray();
        }
    }
}
