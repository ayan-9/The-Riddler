using UnityEngine;

namespace Riddler.Core
{
    /// <summary>
    /// Shows every game option that is currently applied, in the Inspector, while the game runs
    /// (Hierarchy: DontDestroyOnLoad > [GameManager] > [Game Settings]). Editing a value here
    /// applies it live exactly like the in-game SETTINGS panel does, and it is saved.
    /// </summary>
    [DisallowMultipleComponent]
    public class SettingsView : MonoBehaviour
    {
        [Tooltip("The options the game is using right now. Change them here or with the in-game SETTINGS button (top-left, or F1).")]
        public GameSettings applied = new GameSettings();

        bool inspectorEdited;
        string lastJson;

        void Start() => PullFromGame();
        void OnEnable() => GameEvents.SettingsChanged += PullFromGame;
        void OnDisable() => GameEvents.SettingsChanged -= PullFromGame;

        void OnValidate() { if (Application.isPlaying) inspectorEdited = true; }

        void PullFromGame()
        {
            if (!GameManager.Exists) return;
            lastJson = JsonUtility.ToJson(GameManager.Instance.Settings);
            JsonUtility.FromJsonOverwrite(lastJson, applied);
        }

        void Update()
        {
            if (!inspectorEdited || !GameManager.Exists) return;
            inspectorEdited = false;
            var json = JsonUtility.ToJson(applied);
            if (json == lastJson) return;
            lastJson = json;
            JsonUtility.FromJsonOverwrite(json, GameManager.Instance.Settings);
            AudioListener.volume = applied.masterVolume;
            GameManager.Instance.ApplySettings();   // saves and raises SettingsChanged
        }
    }
}
