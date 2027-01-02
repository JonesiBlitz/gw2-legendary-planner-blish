using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Modules;
using Blish_HUD.Settings;
using Gw2Sharp.WebApi.V2.Models;
using LegendaryPlanner.Core;
using LegendaryPlanner.UI;
using Microsoft.Xna.Framework;
using File = System.IO.File;

namespace LegendaryPlanner {

    [Export(typeof(Module))]
    public partial class LegendaryPlannerModule : Module {
        private static readonly Logger Logger = Logger.GetLogger<LegendaryPlannerModule>();
        private static readonly TokenPermission[] Needed = { TokenPermission.Account, TokenPermission.Progression };

        private SettingEntry<bool> _useProgress;
        private SettingEntry<bool> _checkForUpdates;
        private Session _session;
        private PlannerWindow _window;
        private CornerIcon _icon;
        private AsyncTexture2D _iconTexture;
        private bool _unloaded;
        private bool _readOnce; // progress was read since the module was enabled
        private bool _reading;

        [ImportingConstructor]
        public LegendaryPlannerModule([Import("ModuleParameters")] ModuleParameters moduleParameters) : base(moduleParameters) { }

        protected override void DefineSettings(SettingCollection settings) {
            _useProgress = settings.DefineSetting("useAccountProgress", true,
                () => "Use my account progress",
                () => "Drops the collection steps you have finished. Needs the account and progression permissions. Off: only the steps you tick by hand count, and the saved progress is deleted.");
            _checkForUpdates = settings.DefineSetting("checkForUpdates", true,
                () => "Tell me about new versions",
                () => "Asks GitHub for the latest version each time the module starts. Off: look at the download page yourself.");
        }

        protected override async Task LoadAsync() {
            string file = Path.Combine(ModuleParameters.DirectoriesManager.GetFullDirectoryPath("legendary-planner"), "state.json");
            // About 1 MB of JSON.
            _session = await Task.Run(() => new Session(
                Read("route.json", RouteData.Load), Read("crafted.json", CraftedData.Load), Read("notes.json", Note.Load),
                SavedState.Load(file), state => Save(state, file), OnUiThread));
            _iconTexture = ModuleParameters.ContentsManager.GetTexture("icon.png");
        }

        private T Read<T>(string file, Func<Stream, T> load) {
            using var stream = ModuleParameters.ContentsManager.GetFileStream(file);
            return load(stream);
        }

        private static void Save(SavedState state, string file) {
            try {
                state.Save(file);
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
                Logger.Warn(e, "Couldn't save the picked weapons and ticks.");
                ScreenNotification.ShowNotification("Legendary planner: couldn't save your ticks", ScreenNotification.NotificationType.Error);
            }
        }

        private void OnUiThread(Action action) => GameService.Overlay.QueueMainThreadUpdate(_ => {
            if (!_unloaded) action();
        });

        protected override void OnModuleLoaded(EventArgs e) {
            _window = new PlannerWindow(_session, ModuleParameters.ContentsManager, () => ReadProgress(true));
            _icon = new CornerIcon(_iconTexture, "Legendary planner");
            _icon.Click += (_, _) => _window.ToggleWindow();

            ModuleParameters.Gw2ApiManager.SubtokenUpdated += OnSubtokenUpdated;
            _useProgress.SettingChanged += OnUseProgressChanged;
            _session.Rebuild();
            ReadProgress(false);
            CheckForUpdates();
            StartSmokeTest();
            base.OnModuleLoaded(e);
        }

        /// <summary>Only there in the "Smoke" configuration: see tools/smoke.</summary>
        partial void StartSmokeTest();

        // ── Account progress ─────────────────────────────────────────────────

        private void OnSubtokenUpdated(object sender, ValueEventArgs<IEnumerable<TokenPermission>> e) => OnUiThread(() => ReadProgress(false));

        private void OnUseProgressChanged(object sender, ValueChangedEventArgs<bool> e) => OnUiThread(() => {
            if (e.NewValue) ReadProgress(true);
            else _session.SetProgress(null, true);
        });

        /// <param name="asked">The player pressed the button, so the route may be rebuilt under them.</param>
        private async void ReadProgress(bool asked) {
            if (_reading) return;
            if (!_useProgress.Value) {
                if (asked) _session.SetProgressMessage("Account progress is switched off in this module's settings.");
                return;
            }
            var api = ModuleParameters.Gw2ApiManager;
            if (!api.HasPermissions(Needed)) {
                _session.SetProgressMessage("Blish HUD can't read your progress yet. Log in to a character, and check that Blish HUD has an API key with the progression permission and that this module may use it.");
                return;
            }
            _reading = true;
            _session.SetProgressMessage("Reading your progress…");
            try {
                var achievements = await api.Gw2ApiClient.V2.Account.Achievements.GetAsync();
                var masteries = await ReadMasteries();
                int? fractalLevel = await ReadFractalLevel();
                var entries = achievements.Select(a => new AchievementProgress { Id = a.Id, Done = a.Done, Bits = a.Bits?.ToList(), Unlocked = a.Unlocked == true, Current = a.Current }).ToList();
                OnUiThread(() => {
                    _reading = false;
                    if (!_useProgress.Value) return; // switched off meanwhile
                    // Later automatic reads don't reshuffle a route you are in the middle of.
                    _session.SetProgress(entries, asked || !_readOnce, masteries, fractalLevel);
                    _readOnce = true;
                });
            } catch (Exception e) {
                Logger.Warn(e, "Couldn't read account achievements.");
                OnUiThread(() => {
                    _reading = false;
                    _session.SetProgressMessage("Couldn't read your progress from the Guild Wars 2 API. Try again in a moment.");
                });
            }
        }

        /// <summary>Only the accessories need them, so without an answer the rest is still worth having.</summary>
        private async Task<List<AchievementProgress>> ReadMasteries() {
            try {
                var masteries = await ModuleParameters.Gw2ApiManager.Gw2ApiClient.V2.Account.Masteries.GetAsync();
                return masteries.Select(m => AchievementProgress.OfMastery(m.Id, m.Level)).ToList();
            } catch (Exception e) {
                Logger.Warn(e, "Couldn't read account masteries.");
                return null;
            }
        }

        private async Task<int?> ReadFractalLevel() {
            try {
                return (await ModuleParameters.Gw2ApiManager.Gw2ApiClient.V2.Account.GetAsync()).FractalLevel;
            } catch (Exception e) {
                Logger.Warn(e, "Couldn't read the personal fractal level.");
                return null;
            }
        }

        // ── New versions ─────────────────────────────────────────────────────

        private async void CheckForUpdates() {
            if (!_checkForUpdates.Value) return;
            try {
                string version = UpdateCheck.NewerThan(UpdateCheck.Current, await UpdateCheck.ReadAsync());
                if (version == null) return;
                OnUiThread(() => {
                    _session.SetNewVersion(version);
                    ScreenNotification.ShowNotification($"Legendary planner: version {version} is out", ScreenNotification.NotificationType.Info, null, 8);
                });
            } catch (Exception e) {
                Logger.Info(e, "Couldn't check for a new version."); // no internet, or GitHub is down: it can wait
            }
        }

        // ── Update and unload ────────────────────────────────────────────────

        protected override void Unload() {
            _unloaded = true;
            ModuleParameters.Gw2ApiManager.SubtokenUpdated -= OnSubtokenUpdated;
            if (_useProgress != null) _useProgress.SettingChanged -= OnUseProgressChanged;
            _icon?.Dispose();
            _window?.Dispose();
            _session?.Dispose();
            _iconTexture?.Dispose();
        }
    }
}
