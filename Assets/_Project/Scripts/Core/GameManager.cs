using System.Collections;
using Riddler.Audio;
using Riddler.Puzzles;
using Riddler.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Riddler.Core
{
    /// <summary>
    /// The one persistent object: owns the current run, settings, scene transitions and permadeath.
    /// Everything else lives in scenes and talks to it through GameEvents or this small API.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        static GameManager instance;
        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[GameManager]");
                    instance = go.AddComponent<GameManager>();
                }
                return instance;
            }
        }
        public static bool Exists => instance != null;

        public RunState Run { get; private set; }
        public GameSettings Settings { get; private set; }
        public PuzzleSet Puzzles { get; private set; }
        public ScreenFader Fader { get; private set; }
        public bool IsLoading { get; private set; }

        /// <summary>Set when the archive asks a scene to play its cinematic straight away.</summary>
        public bool CinematicPreviewRequested { get; set; }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            // evidence files, timestamps and answers must read the same on every regional setting
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            GameEvents.ClearAll();
            InputLock.Reset();

            Settings = SaveManager.LoadSettings();
            Settings.UpgradeLighting();
            Run = SaveManager.LoadRun() ?? RunState.CreateNew(1, 0);
            Puzzles = new PuzzleSet(Run.seed);

            Fader = ScreenFader.Create(transform);
            gameObject.AddComponent<AudioManager>();
            QuickSettings.Create(transform);
            var view = new GameObject("[Game Settings]  (edit live in Inspector)");
            view.transform.SetParent(transform, false);
            view.AddComponent<SettingsView>();
            ApplySettings();
        }

        void Update()
        {
            if (!IsLoading && Time.timeScale > 0f) Run.playTimeSeconds += Time.unscaledDeltaTime;
        }

        // ---------------------------------------------------------------- runs

        public void StartNewRun()
        {
            int deaths = Run != null ? Run.deaths : 0;
            int number = Run != null ? Run.runNumber + 1 : 1;
            Run = RunState.CreateNew(number, deaths);
            Puzzles = new PuzzleSet(Run.seed);
            SaveManager.SaveRun(Run);
            Debug.Log($"[Run] New run #{Run.runNumber} seed {Run.seed}");
        }

        /// <summary>Start a run on a chosen seed (tests and replaying a known case).</summary>
        public void StartRunWithSeed(int seed)
        {
            StartNewRun();
            Run.seed = seed;
            Puzzles = new PuzzleSet(seed);
            SaveManager.SaveRun(Run);
            Debug.Log($"[Run] Run #{Run.runNumber} set to seed {seed}");
        }

        public void SaveRun() => SaveManager.SaveRun(Run);

        public void CollectEvidence(string id, string title)
        {
            if (Run.HasEvidence(id)) return;
            Run.evidence.Add(id);
            SaveRun();
            GameEvents.RaiseEvidence(id);
            GameEvents.Notify("EVIDENCE COLLECTED", title);
        }

        public bool SubmitAnswer(int riddle, string answer)
        {
            var p = Puzzles.Get(riddle);
            bool ok = p.Check(answer);
            if (ok)
            {
                if (!Run.IsSolved(riddle)) Run.solvedRiddles.Add(riddle);
                SaveRun();
                GameEvents.RaiseRiddleSolved(riddle);
            }
            else if (!p.CheckKey(answer))   // the right value, not yet followed to its place or person, is not a mistake
            {
                Run.wrongAnswers++;
                SaveRun();
            }
            return ok;
        }

        /// <summary>Permadeath: the run ends, a summary is shown, and the next run gets a new seed.</summary>
        public void HandlePlayerDeath(string cause)
        {
            Run.deaths++;
            var dead = Run;
            SaveManager.DeleteRun();
            GameEvents.RaisePlayerDied();
            DeathScreenUI.Show(dead, cause, () =>
            {
                StartNewRun();
                LoadScene(SceneIds.Prologue);
            }, () =>
            {
                StartNewRun();
                LoadScene(SceneIds.MainMenu);
            });
        }

        // ---------------------------------------------------------------- scenes

        public void LoadScene(string sceneName) => StartCoroutine(LoadRoutine(sceneName));

        IEnumerator LoadRoutine(string sceneName)
        {
            if (IsLoading) yield break;
            IsLoading = true;
            yield return Fader.FadeTo(1f, 0.6f);
            InputLock.Reset();
            AudioManager.Instance?.StopAllLoops();
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[Scene] '{sceneName}' is not in Build Settings. Run 'The Riddler > Setup Project'.");
                IsLoading = false;
                yield return Fader.FadeTo(0f, 0.3f);
                yield break;
            }
            while (!op.isDone) yield return null;
            yield return null;
            IsLoading = false;
            // Scenes fade themselves in (cinematics want control of the first frame).
        }

        // ---------------------------------------------------------------- settings

        public void ApplySettings()
        {
            SaveManager.SaveSettings(Settings);
            AudioListener.volume = Settings.masterVolume;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            switch (Settings.quality)
            {
                case QualityTier.Low:
                    if (urp) { urp.renderScale = 0.75f; urp.shadowDistance = 25f; urp.msaaSampleCount = 1; }
                    Application.targetFrameRate = 45;
                    break;
                case QualityTier.Medium:
                    if (urp) { urp.renderScale = 0.9f; urp.shadowDistance = 45f; urp.msaaSampleCount = 1; }
                    Application.targetFrameRate = 60;
                    break;
                default:
                    if (urp) { urp.renderScale = 1f; urp.shadowDistance = 70f; urp.msaaSampleCount = 2; }
                    Application.targetFrameRate = 60;
                    break;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;   // the browser paces frames (requestAnimationFrame)
#endif
            GameEvents.RaiseSettingsChanged();
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
