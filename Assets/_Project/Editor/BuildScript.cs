using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Riddler.EditorTools
{
    /// <summary>
    /// Release builds. Batch mode:
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod Riddler.EditorTools.BuildScript.WebGL   -> Builds/WebGL
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod Riddler.EditorTools.BuildScript.Windows -> Builds/Windows
    /// The web build uses gzip with the decompression fallback, so it runs from any static host (GitHub Pages).
    /// </summary>
    public static class BuildScript
    {
        static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        [MenuItem("The Riddler/Build/Web (WebGL)", priority = 60)]
        public static void WebGL()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.runInBackground = true;
            Run(BuildTarget.WebGL, "Builds/WebGL");
        }

        [MenuItem("The Riddler/Build/Windows", priority = 61)]
        public static void Windows()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Run(BuildTarget.StandaloneWindows64, "Builds/Windows/TheRiddler.exe");
        }

        static void Run(BuildTarget target, string path)
        {
            // The whole game is built from code at run time, so nothing in the scenes tells Unity which
            // engine classes CreatePrimitive adds (CapsuleCollider...). Assets/_Project/link.xml keeps them;
            // engine stripping stays on so the web build stays small.
            PlayerSettings.stripEngineCode = true;
            var dir = target == BuildTarget.WebGL ? path : Path.GetDirectoryName(path);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = path, target = target, options = BuildOptions.None });
            var s = report.summary;
            if (target == BuildTarget.WebGL && s.result == BuildResult.Succeeded) PatchWebPage(Path.Combine(path, "index.html"));
            Debug.Log($"[Build] {target}: {s.result}, {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize / (1024 * 1024)} MB, {s.totalTime}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>
        /// Web page fixes: save files sync to IndexedDB automatically, and a refused pointer lock
        /// (Esc pressed, or a click the browser does not count) no longer pops up Unity's
        /// "An error occurred running the Unity content" alert.
        /// </summary>
        static void PatchWebPage(string index)
        {
            if (!File.Exists(index)) return;
            var html = File.ReadAllText(index);
            const string guard = @"<style>
      /* fill the browser window at any size; keep the fullscreen button in the corner */
      html, body { margin: 0; width: 100%; height: 100%; overflow: hidden; background: #000; }
      #unity-container, #unity-container.unity-desktop { position: fixed !important; left: 0 !important; top: 0 !important; transform: none !important; width: 100% !important; height: 100% !important; }
      #unity-canvas { width: 100% !important; height: 100% !important; display: block; background: #000; }
      #unity-footer { position: fixed; right: 6px; top: 6px; height: auto; opacity: 0.45; }
      #unity-footer:hover { opacity: 1; }
      #unity-fullscreen-button { width: 26px !important; height: 26px !important; background-size: contain; }
      #unity-logo-title-footer, #unity-build-title { display: none; }
      #unity-loading-bar { position: fixed; left: 50%; top: 50%; transform: translate(-50%, -50%); }
    </style>
    <script>
      // A refused pointer lock is harmless (the player clicks again); keep it from reaching Unity's error alert.
      window.addEventListener('unhandledrejection', function (e) {
        var r = e.reason, m = r ? (String(r.name) + ' ' + String(r.message)) : '';
        if (/pointer ?lock|WrongDocumentError/i.test(m)) { e.preventDefault(); e.stopImmediatePropagation(); }
      }, true);
      window.addEventListener('error', function (e) {
        if (/pointer ?lock|WrongDocumentError/i.test(String(e.message))) { e.preventDefault(); e.stopImmediatePropagation(); }
      }, true);
    </script>
  </head>";
            if (!html.Contains("unhandledrejection")) html = html.Replace("</head>", guard);
            if (!html.Contains("autoSyncPersistentDataPath")) html = html.Replace("var config = {", "var config = {\n        autoSyncPersistentDataPath: true,");
            File.WriteAllText(index, html);
        }
    }
}
