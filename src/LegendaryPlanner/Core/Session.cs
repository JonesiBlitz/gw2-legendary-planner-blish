using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace LegendaryPlanner.Core {

    /// <summary>A route with fewer trips or stops than the one being followed.</summary>
    public sealed class ShorterRoute {
        public KeptRoute Order { get; set; }
        /// <summary>How many fewer.</summary>
        public int Trips { get; set; }
        public int Stops { get; set; }
    }

    /// <summary>
    /// Everything the window shows: picked weapons, ticks, account progress and the route.
    /// Knows nothing of Blish HUD, so it can be tested without the game.
    ///
    /// Call it from the UI thread only. The planner runs on another thread and hands its
    /// answer back through <c>onUiThread</c>; events are always raised on the UI thread.
    /// </summary>
    public sealed class Session : IDisposable {
        private const int Tries = 1000; // a second or less, about three with every weapon
        private const int LookTries = 10000; // in the background
        private const int ProgressVersion = 4; // 2: counts and masteries, for Vision; 3: what Aurora needs; 4: the fractal level, for Ad Infinitum

        private readonly Action<Action> _onUiThread;
        private readonly Action<SavedState> _save;
        private Progress _progress;
        private HashSet<string> _left;
        private CancellationTokenSource _planning;
        private CancellationTokenSource _looking;
        private bool _disposed;

        public RouteData Route { get; }
        public CraftedData Crafted { get; }
        public IReadOnlyDictionary<string, Note> Notes { get; }
        public MapGuide Guide { get; }
        public SavedState State { get; }

        /// <summary>The current route; null while there is none.</summary>
        public Plan Plan { get; private set; }
        public bool IsPlanning => _planning != null;
        /// <summary>A route that takes less than the one being followed, if one was found.</summary>
        public ShorterRoute Shorter { get; private set; }
        /// <summary>Why there is no route, if the planner failed.</summary>
        public string PlanError { get; private set; }
        /// <summary>Steps were finished since the route was built.</summary>
        public bool IsStale { get; private set; }
        /// <summary>What the last attempt to read progress came to, if it isn't simply "loaded".</summary>
        public string ProgressMessage { get; private set; }

        /// <summary>The route, the picked weapons or whether it is up to date changed.</summary>
        public event Action RouteChanged;
        /// <summary>Steps were ticked, unticked or finished: the route itself is the same.</summary>
        public event Action StepsChanged;

        public Session(RouteData route, CraftedData crafted, IReadOnlyDictionary<string, Note> notes, SavedState state, Action<SavedState> save, Action<Action> onUiThread) {
            Route = route;
            Crafted = crafted;
            Notes = notes;
            State = state;
            Guide = new MapGuide(route, crafted);
            _save = save;
            _onUiThread = onUiThread;
            Recount();
        }

        // ── Weapons ──────────────────────────────────────────────────────────

        public IEnumerable<string> AllWeapons => Route.Weapons.Where(w => !w.IsAccessory).Select(w => w.Name).Concat(Crafted.Weapons.Select(w => w.Name));
        public List<Accessory> ChosenAccessories => Route.Accessories.Where(a => State.Weapons.Contains(a.Name)).ToList();
        public bool HasCollectionWeapon => Route.Weapons.Any(w => State.Weapons.Contains(w.Name));
        public List<CraftedWeapon> ChosenCrafted => Crafted.Weapons.Where(w => State.Weapons.Contains(w.Name)).ToList();
        public bool NeedsTributes => ChosenCrafted.Any(w => w.Left(State.Ticks).Count > 0);

        public void Choose(IEnumerable<string> names) {
            var chosen = new HashSet<string>(names);
            if (chosen.SetEquals(State.Weapons)) return;
            State.Weapons = chosen;
            _save(State);
            Rebuild();
        }

        public void Choose(string name, bool on) => Choose(on ? State.Weapons.Concat(new[] { name }) : State.Weapons.Where(w => w != name));

        // ── Steps ────────────────────────────────────────────────────────────

        private void Recount() {
            _progress = new Progress(State.Progress, State.Ticks, Route.Accessories, State.LeftOut);
            _left = _progress.KeysLeft(Route.Weapons);
        }

        public int CountLeft(Weapon w) => _progress.CountLeft(w);
        public ISet<string> Left => _left;

        public bool IsDone(IEnumerable<string> keys) => keys.All(k => !_left.Contains(k));

        /// <summary>False when the account itself says it is done: a tick can't change that.</summary>
        public bool CanTick(IReadOnlyCollection<string> keys) => !IsDone(keys) || keys.Any(State.Ticks.Contains);

        /// <summary>Marks steps (or crafts) done by hand. The route is only rebuilt when asked.</summary>
        public void Tick(IEnumerable<string> keys, bool done) {
            bool route = false;
            foreach (string key in keys) {
                bool changed = done ? State.Ticks.Add(key) : State.Ticks.Remove(key);
                // Crafts and unlocks don't change where the route goes.
                route |= changed && !key.StartsWith("craft:", StringComparison.Ordinal) && !key.StartsWith("unlock:", StringComparison.Ordinal);
            }
            _save(State);
            Recount();
            StepsChanged?.Invoke();
            if (route) MarkStale();
        }

        private IEnumerable<Collection> CollectionsOf(Stage stage) =>
            Route.Weapons.Single(w => w.Name == stage.Weapon).Collections.Where(c => c.Part == stage.Part);

        public List<string> UnlockKeys(Stage stage) => CollectionsOf(stage).Select(Core.Progress.UnlockKey).ToList();
        public bool IsUnlocked(Stage stage) => CollectionsOf(stage).All(_progress.IsUnlocked);

        /// <summary>What a stop ticks off. The accessories have too many collections for "Vision I" to say much.</summary>
        public List<string> TicksOff(Stop stop) =>
            stop.TicksOff.Where(s => !Route.IsAccessory(s.Weapon)).Select(s => s.ToString())
                .Concat(stop.Steps.Where(s => Route.IsAccessory(s.Weapon) && s.UsedFor == null).Select(s => s.Collection).Distinct()).ToList();

        // ── Accessories ──────────────────────────────────────────────────────

        public AccessoryStatus StatusOf(Accessory accessory) => _progress.StatusOf(accessory);
        /// <summary>The account was read with what the accessories need in it.</summary>
        public bool IsChecked => State.ProgressAt != null && State.ProgressVersion >= ProgressVersion;
        /// <summary>The account was read, but the game gave no answer about this one.</summary>
        public bool IsUnknown(AccessoryGroup group) => IsChecked && ((State.MasteriesUnknown && group.IsMastery) || (State.FractalLevelUnknown && group.IsFractalLevel));

        /// <summary>Puts a prerequisite of an accessory in the route, or leaves it out.</summary>
        public void Include(string group, bool on) {
            if (on ? !State.LeftOut.Remove(group) : !State.LeftOut.Add(group)) return;
            _save(State);
            Recount();
            StepsChanged?.Invoke();
            if (ChosenAccessories.Any(a => a.Groups.Any(g => g.Id == group))) Rebuild();
        }

        public void ClearTicks() {
            State.Ticks.Clear();
            _save(State);
            Recount();
            StepsChanged?.Invoke();
            Rebuild();
        }

        private void MarkStale() {
            if (IsStale || (Plan == null && !IsPlanning)) return;
            IsStale = true;
            RouteChanged?.Invoke();
        }

        // ── Account progress ─────────────────────────────────────────────────

        /// <summary>A version newer than this one, once GitHub has said there is one.</summary>
        public string NewVersion { get; private set; }

        public void SetNewVersion(string version) {
            NewVersion = version;
            StepsChanged?.Invoke();
        }

        public void SetProgressMessage(string message) {
            ProgressMessage = message;
            StepsChanged?.Invoke();
        }

        /// <param name="entries">The whole of /v2/account/achievements, or null to forget it.</param>
        /// <param name="masteries">From <see cref="AchievementProgress.OfMastery"/>, or null when the game gave no answer.</param>
        /// <param name="fractalLevel">The personal one, or null when the game gave no answer.</param>
        /// <param name="rebuild">False to leave the route as it is and only mark it out of date.</param>
        public void SetProgress(IEnumerable<AchievementProgress> entries, bool rebuild, IEnumerable<AchievementProgress> masteries = null, int? fractalLevel = null) {
            var wanted = new HashSet<int>(Route.Weapons.SelectMany(w => w.Collections).Select(c => c.AchievementId).Concat(Route.Accessories.SelectMany(a => a.Achievements)));
            // A trained mastery stays trained and a level stays reached, so without an answer the last one still holds.
            var trained = (masteries ?? State.Progress.Where(a => a.Id < 0 && a.Id > AchievementProgress.FractalLevels)).ToList();
            var reached = (fractalLevel is int level ? AchievementProgress.OfFractalLevel(level) : State.Progress.Where(a => a.Id < AchievementProgress.FractalLevels)).ToList();
            // One read by an older version may miss what is looked at now.
            bool Unknown(bool answered, int known, bool before) => entries != null && !answered && (known == 0 || before || State.ProgressVersion < ProgressVersion);
            State.MasteriesUnknown = Unknown(masteries != null, trained.Count, State.MasteriesUnknown);
            State.FractalLevelUnknown = Unknown(fractalLevel != null, reached.Count, State.FractalLevelUnknown);
            State.Progress = entries?.Concat(trained).Concat(reached).Where(a => wanted.Contains(a.Id)).ToList() ?? new List<AchievementProgress>();
            State.ProgressVersion = ProgressVersion;
            State.ProgressAt = entries == null ? null : DateTime.UtcNow;
            ProgressMessage = null;
            _save(State);
            var before = _left;
            Recount();
            StepsChanged?.Invoke();
            if (before.SetEquals(_left)) return;
            if (rebuild) Rebuild();
            else MarkStale();
        }

        // ── Route ────────────────────────────────────────────────────────────

        private List<string> CollectionWeapons => Route.Weapons.Select(w => w.Name).Where(State.Weapons.Contains).ToList();

        /// <summary>
        /// Brings the route up to date. For the same weapons that only takes the finished steps out;
        /// otherwise a new one is planned in the background, dropping any search still running.
        /// </summary>
        public void Rebuild() {
            _planning?.Cancel();
            _planning = null;
            _looking?.Cancel();
            _looking = null;
            Shorter = null;
            Plan = null;
            PlanError = null;
            IsStale = false;

            var input = _progress.Remaining(Route.Weapons, State.Weapons);
            var weapons = CollectionWeapons;
            if (input.Weapons.Count > 0 && State.Route?.Weapons.SetEquals(weapons) == true) Plan = Planner.Continue(input, Route, State.Route);
            if (Plan != null) Look(input);
            else if (input.Weapons.Count > 0) {
                var planning = _planning = new CancellationTokenSource();
                Task.Run(() => {
                    Plan plan = null;
                    string error = null;
                    try {
                        plan = Planner.Shortest(input, Route, Tries, cancel: planning.Token);
                        plan = Planner.Continue(input, Route, plan.Order) ?? plan; // exactly as it will be shown from now on
                    } catch (OperationCanceledException) {
                        return;
                    } catch (Exception e) {
                        error = e.Message;
                    }
                    _onUiThread(() => {
                        if (_disposed || _planning != planning) return; // another search has started since
                        _planning = null;
                        Plan = plan;
                        PlanError = error;
                        if (plan != null) Keep(plan.Order, weapons);
                        RouteChanged?.Invoke();
                    });
                });
            }
            RouteChanged?.Invoke();
        }

        private void Keep(KeptRoute order, IEnumerable<string> weapons) {
            order.Weapons = new HashSet<string>(weapons); // also those with nothing left
            State.Route = order;
            _save(State);
        }

        /// <summary>
        /// Looks for a shorter route in the background. It is only offered: switching by itself would
        /// move things around while you are in the middle of a map.
        /// </summary>
        private void Look(PlanInput input) {
            var now = Plan;
            var looking = _looking = new CancellationTokenSource();
            Task.Factory.StartNew(() => {
                Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; // the game comes first
                Plan plan;
                try {
                    // Never more of the one for fewer of the other.
                    plan = Planner.Shortest(input, Route, LookTries, now.Summary.Trips, now.Summary.Stops, looking.Token);
                    if (plan == null) return;
                    plan = Planner.Continue(input, Route, plan.Order) ?? plan;
                } catch (Exception) {
                    return; // cancelled, or there is just nothing to offer
                }
                int trips = now.Summary.Trips - plan.Summary.Trips, stops = now.Summary.Stops - plan.Summary.Stops;
                if (trips < 0 || stops < 0 || trips + stops == 0) return;
                _onUiThread(() => {
                    if (_disposed || _looking != looking) return; // the route has changed since
                    _looking = null;
                    Shorter = new ShorterRoute { Order = plan.Order, Trips = trips, Stops = stops };
                    RouteChanged?.Invoke();
                });
            }, looking.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        public void UseShorter() {
            if (Shorter == null) return;
            Keep(Shorter.Order, CollectionWeapons);
            Rebuild(); // without what was finished in the meantime
        }

        /// <summary>The first trip with something left to do.</summary>
        public int NextTrip() => Plan == null ? -1 : Plan.Trips.FindIndex(t => !IsDone(t.Keys));

        public void Dispose() {
            _disposed = true;
            _planning?.Cancel();
            _planning = null;
            _looking?.Cancel();
            _looking = null;
        }
    }
}
