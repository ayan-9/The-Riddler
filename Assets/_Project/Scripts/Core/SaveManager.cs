using System;
using System.IO;
using UnityEngine;

namespace Riddler.Core
{
    /// <summary>JSON save files in Application.persistentDataPath. One run slot plus settings.</summary>
    public static class SaveManager
    {
        static string Dir => Application.persistentDataPath;
        static string RunPath => Path.Combine(Dir, "run.json");
        static string SettingsPath => Path.Combine(Dir, "settings.json");

        public static bool HasRun => File.Exists(RunPath);

        public static void SaveRun(RunState run)
        {
            TryWrite(RunPath, JsonUtility.ToJson(run, true));
        }

        public static RunState LoadRun()
        {
            var json = TryRead(RunPath);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<RunState>(json); }
            catch (Exception e) { Debug.LogWarning($"[Save] Run file unreadable, ignoring it: {e.Message}"); return null; }
        }

        public static void DeleteRun()
        {
            try { if (File.Exists(RunPath)) File.Delete(RunPath); }
            catch (Exception e) { Debug.LogWarning($"[Save] Could not delete run: {e.Message}"); }
        }

        public static void SaveSettings(GameSettings s) => TryWrite(SettingsPath, JsonUtility.ToJson(s, true));

        public static GameSettings LoadSettings()
        {
            var json = TryRead(SettingsPath);
            if (string.IsNullOrEmpty(json)) return new GameSettings();
            try { return JsonUtility.FromJson<GameSettings>(json) ?? new GameSettings(); }
            catch { return new GameSettings(); }
        }

        static void TryWrite(string path, string text)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, text);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e) { Debug.LogWarning($"[Save] Write failed for {path}: {e.Message}"); }
        }

        static string TryRead(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path) : null; }
            catch (Exception e) { Debug.LogWarning($"[Save] Read failed for {path}: {e.Message}"); return null; }
        }
    }
}
