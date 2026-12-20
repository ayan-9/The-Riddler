using System;

namespace Riddler.Core
{
    /// <summary>Decoupled game-wide events. Systems subscribe instead of referencing each other.</summary>
    public static class GameEvents
    {
        public static event Action<string> EvidenceCollected;
        public static event Action<int> RiddleSolved;
        public static event Action<string> ObjectiveChanged;
        public static event Action<string, string> Notification;   // title, body
        public static event Action PlayerDied;
        public static event Action SettingsChanged;

        public static void RaiseEvidence(string id) => EvidenceCollected?.Invoke(id);
        public static void RaiseRiddleSolved(int i) => RiddleSolved?.Invoke(i);
        public static void RaiseObjective(string text) => ObjectiveChanged?.Invoke(text);
        public static void Notify(string title, string body) => Notification?.Invoke(title, body);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaiseSettingsChanged() => SettingsChanged?.Invoke();

        /// <summary>Static events survive domain-reload-less play mode; clear them on each boot.</summary>
        public static void ClearAll()
        {
            EvidenceCollected = null; RiddleSolved = null; ObjectiveChanged = null;
            Notification = null; PlayerDied = null; SettingsChanged = null;
        }
    }
}
