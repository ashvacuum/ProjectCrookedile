using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Localization;
using Crookedile.Data.Save;
using Crookedile.Gameplay;
using Crookedile.Gameplay.City;
using Crookedile.UI.Campaign;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.UI.Title
{
    /// <summary>
    /// The title scene's composition root: the city drifting behind the main menu and class select, the saved run
    /// read for Continue, and every press's outcome. New Run over a saved run asks first, then ends that run as a
    /// loss. Starting a class creates the run and loads the campaign; Continue loads the campaign, which picks the
    /// saved run up. An empty save first asks for a language and shows the satire note.
    /// </summary>
    [Debuggable("Title", LogLevel.Info)]
    public class TitleFlow : MonoBehaviour
    {
        [Tooltip("The campaign's pool (the same one CampaignFlow plays): reads the saved run and draws the backdrop's districts.")]
        [SerializeField]
        private EncounterPoolData _pool;

        [SerializeField]
        private MainMenuPanel _menu;

        [SerializeField]
        private ClassSelectPanel _classSelect;

        [Tooltip("Asks before a saved run is abandoned.")]
        [SerializeField]
        private ChoicePopup _confirm;

        [Header("Backdrop")]
        [SerializeField]
        private CampaignCity _city;

        [SerializeField]
        private Camera _camera;

        [Tooltip("Seed of the city behind the menus.")]
        [SerializeField]
        private int _backdropSeed = 1987;

        [Tooltip("Time of day the backdrop's sky is held at, in minutes after midnight (1080 = 6:00 PM).")]
        [SerializeField, Range(0, 1439)]
        private int _backdropMinute = 1080;

        [Tooltip("Camera zoom over the backdrop: half the screen's height in world units.")]
        [SerializeField, Min(1f)]
        private float _backdropZoom = 7f;

        [Tooltip("How far the camera drifts from downtown, in world units, and how long one lap takes in seconds.")]
        [SerializeField]
        private Vector2 _drift = new Vector2(5f, 90f);

        private Vector3 _centre;

        private void Awake()
        {
            _menu.ContinuePressed += () => SceneLoader.Instance?.LoadScene("campaign");
            _menu.NewRunPressed += NewRun;
            _menu.QuitPressed += AppQuit.Quit;
            _classSelect.StartPressed += StartRun;
            _classSelect.BackPressed += ShowMenu;
        }

        private void Start()
        {
            // The title only reads the save; the campaign loads the run it continues.
            RunState.Clear();
            _city.ShowBackdrop(_backdropSeed, _pool != null ? _pool.Travel : null, _backdropMinute);
            _centre = _city.DowntownPosition;
            _camera.orthographic = true;
            _camera.orthographicSize = _backdropZoom;
            _classSelect.Hide();
            ShowMenu();
            if (IsFirstLaunch())
                AskLanguage();
        }

        // An empty save: nothing played on this profile yet, and these screens not finished on it either.
        private static bool IsFirstLaunch() =>
            !SaveSystem.HasRunInProgress
            && SaveSystem.ActiveProfile.Counters.Count == 0
            && GameSettings.IntroSeenBy != SaveSystem.ActiveProfile.Id;

        private void AskLanguage()
        {
            // The language it already runs in (Steam's, or the last one picked) comes first, under the cursor.
            var choices = Loc
                .Languages.OrderByDescending(code => code == Loc.Current)
                .Select(code => new ChoicePopup.Choice(
                    Loc.NameOf(code),
                    null,
                    true,
                    () =>
                    {
                        Loc.SetLanguage(code).Forget();
                        ShowDisclaimer();
                    }
                ))
                .ToArray();
            _confirm.Open(Loc.Get("ui.intro.language"), Loc.Get("ui.intro.language_note"), null, null, choices);
        }

        private void ShowDisclaimer() =>
            _confirm.Open(
                Loc.Get("ui.intro.disclaimer_title"),
                Loc.Get("ui.intro.disclaimer"),
                null,
                null,
                new[]
                {
                    new ChoicePopup.Choice(
                        Loc.Get("ui.intro.disclaimer_accept"),
                        null,
                        true,
                        () =>
                        {
                            GameSettings.IntroSeenBy = SaveSystem.ActiveProfile.Id;
                            _confirm.Close();
                            ShowMenu();
                        }
                    ),
                }
            );

        private void Update()
        {
            // A slow lap around downtown, so the city reads as alive behind the menus.
            float angle = Time.unscaledTime / Mathf.Max(1f, _drift.y) * 2f * Mathf.PI;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.5f, 0f) * _drift.x;
            _camera.transform.position = new Vector3(_centre.x + offset.x, _centre.y + offset.y, _camera.transform.position.z);
        }

        private void ShowMenu()
        {
            _classSelect.Hide();
            _menu.Show(SavedRunLine(), SaveSystem.ActiveProfile.DisplayName);
        }

        // "Faith Leader · Day 3 · 72 Credibility" for a saved run, else null.
        private string SavedRunLine()
        {
            if (!SaveSystem.HasRunInProgress)
                return null;
            var run = SaveSystem.ContinueRun(_pool, out _);
            if (run == null)
                return null;
            OriginDatabase.Shared.TryGet(run.Origin, out var entry);
            string line = $"{entry.DisplayName ?? run.Origin.ToString()}  ·  Day {run.Day}  ·  {run.Credibility} Credibility";
            RunState.Clear();
            return line;
        }

        private void NewRun()
        {
            if (!SaveSystem.HasRunInProgress)
            {
                ShowClassSelect();
                return;
            }
            _confirm.Open(
                "Abandon your current run?",
                SavedRunLine(),
                null,
                "It ends as a loss and counts in your stats.",
                new[]
                {
                    new ChoicePopup.Choice("Keep it", null, true, _confirm.Close),
                    new ChoicePopup.Choice(
                        "Abandon and start over",
                        null,
                        true,
                        () =>
                        {
                            _confirm.Close();
                            AbandonSavedRun();
                            ShowClassSelect();
                        }
                    ),
                }
            );
        }

        private void AbandonSavedRun()
        {
            if (SaveSystem.ContinueRun(_pool, out _) != null)
                SaveSystem.EndRun(RunEnding.Abandoned);
            GameLogger.LogInfo<TitleFlow>("Abandoned the saved run.");
        }

        private void ShowClassSelect()
        {
            _menu.Hide();
            _classSelect.Show(_classSelect.Selected);
        }

        private void StartRun(OriginType origin)
        {
            SaveSystem.StartNewRun(
                origin,
                seed: 0,
                maxHours: RunState.DEFAULT_MAX_HOURS,
                skipIntro: _classSelect.SkipIntro
            );
            SceneLoader.Instance?.LoadScene("campaign");
        }
    }
}
