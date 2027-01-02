using System;
using System.Collections.Generic;
using System.Linq;

namespace LegendaryPlanner.Core {

    /// <summary>One entry of /v2/account/achievements, or a mastery track written as if it were one.</summary>
    public sealed class AchievementProgress {
        public int Id { get; set; }
        public bool Done { get; set; }
        public List<int> Bits { get; set; }
        public bool Unlocked { get; set; }
        /// <summary>How far along it is, for one that counts something.</summary>
        public int Current { get; set; }

        /// <summary>A mastery track gets its id below zero, and a finished step for every level that is trained.</summary>
        /// <param name="level">As /v2/account/masteries has it: 0 when the first one is trained.</param>
        public static AchievementProgress OfMastery(int id, int level) => new() { Id = -id, Bits = Enumerable.Range(0, level + 1).ToList() };

        /// <summary>Reaching personal fractal level N is the "achievement" -1000 - N.</summary>
        public static IEnumerable<AchievementProgress> OfFractalLevel(int level) => Enumerable.Range(1, Math.Max(0, level)).Select(n => new AchievementProgress { Id = FractalLevels - n, Done = true });
        public const int FractalLevels = -1000;
    }

    /// <summary>What is still to do: account progress plus the steps ticked by hand.</summary>
    public sealed class Progress {
        private readonly Dictionary<int, AchievementProgress> _account = new();
        private readonly Dictionary<int, HashSet<string>> _bits = new();
        private readonly HashSet<string> _ticks;
        private readonly HashSet<int> _notNeeded; // the collections of accessories the player has
        private readonly Dictionary<string, GroupState> _groups = new();

        /// <param name="ticks">Copied, so the planner thread never sees a set that is being changed.</param>
        /// <param name="accessories">Without them, every prerequisite is still to do.</param>
        /// <param name="off">The prerequisites the player left out.</param>
        public Progress(IEnumerable<AchievementProgress> account = null, IEnumerable<string> ticks = null, IReadOnlyCollection<Accessory> accessories = null, ICollection<string> off = null) {
            foreach (var a in account ?? Enumerable.Empty<AchievementProgress>()) {
                _account[a.Id] = a;
                _bits[a.Id] = new HashSet<string>((a.Bits ?? new List<int>()).Select(b => b.ToString()));
            }
            _ticks = new HashSet<string>(ticks ?? Enumerable.Empty<string>());
            accessories ??= new Accessory[0];
            _notNeeded = new HashSet<int>(accessories.Where(IsMade).SelectMany(a => a.Route.Collections).Select(c => c.AchievementId));
            foreach (var (a, g) in accessories.SelectMany(a => a.Groups.Select(g => (a, g))))
                _groups[g.Id] = IsMade(a) || g.Steps.All(Had) || (g.Done != null && Had(g.Done)) ? GroupState.Done : off?.Contains(g.Id) == true ? GroupState.LeftOut : GroupState.InRoute;
        }

        private bool IsMade(Accessory a) => Had(a.Made.ToString());

        /// <param name="key">"achievementId:bit", or only the id for all of it.</param>
        private bool Had(string key) {
            if (_ticks.Contains(key)) return true;
            string[] parts = key.Split(':');
            int id = int.Parse(parts[0]);
            return (_account.TryGetValue(id, out var mine) && mine.Done) || (parts.Length > 1 && _bits.TryGetValue(id, out var bits) && bits.Contains(parts[1]));
        }

        private bool IsOpen(int id) => _account.TryGetValue(id, out var mine) && (mine.Unlocked || mine.Done || mine.Current > 0 || mine.Bits?.Count > 0);

        /// <summary>Done, or only there for steps that are.</summary>
        private bool IsOver(Collection c, Step s) =>
            _notNeeded.Contains(c.AchievementId) || Had($"{c.AchievementId}:{s.Bit}") || s.For?.All(bit => Had($"{c.AchievementId}:{bit}")) == true || s.Gone?.Any(IsOpen) == true
            || (s.DoneBy != null && !IsOpen(c.AchievementId) && Had(s.DoneBy));

        private bool IsInRoute(string group) => !_groups.TryGetValue(group, out var state) || state == GroupState.InRoute;

        /// <summary>The steps to do; an extra stop goes once everything that uses it is done.</summary>
        public List<Step> StepsLeft(Collection c) {
            var left = c.Steps.Where(s => s.Groups?.Any(IsInRoute) != false && !IsOver(c, s));
            // The last ones in the list are only there to choose from.
            if (c.Any is int any) left = left.Take(Math.Max(0, any - c.Steps.Count(s => Had($"{c.AchievementId}:{s.Bit}"))));
            return left.ToList();
        }

        /// <summary>Where the player is with an accessory.</summary>
        public AccessoryStatus StatusOf(Accessory accessory) {
            var collections = accessory.Route.Collections;
            var steps = collections.SelectMany(c => c.Steps.Select(s => (Collection: c, Step: s))).Where(x => x.Step.Groups != null).ToList();
            var insights = collections.SingleOrDefault(c => c.Any != null);
            AchievementProgress kneeled = null;
            if (insights != null) _account.TryGetValue(insights.AchievementId, out kneeled);
            var toDo = new HashSet<string>(collections.SelectMany(c => StepsLeft(c).SelectMany(s => new[] { s.Key, c.AchievementId.ToString() })));
            var status = new AccessoryStatus {
                IsDone = CountLeft(accessory.Route) == 0,
                Groups = accessory.Groups.Where(g => g.Name != null).Select(g => {
                    var all = steps.Where(x => x.Step.Groups.Contains(g.Id)).ToList();
                    int left = all.Count(x => !IsOver(x.Collection, x.Step));
                    // All ticked off is as good as done, whatever its switch says.
                    return (g, left == 0 ? GroupState.Done : _groups[g.Id], left, all.Count);
                }).ToList(),
                Episodes = accessory.Counted.Select(m => {
                    _account.TryGetValue(m.Id, out var mine);
                    return (m, mine?.Current ?? 0, mine?.Done == true || Had(m.Step));
                }).ToList(),
                Insights = insights == null ? null : (kneeled?.Done == true ? insights.Any.Value : kneeled?.Current ?? 0, insights.Any.Value),
            };
            status.Gates = accessory.Gates.Where(g => g.Steps?.Any(toDo.Contains) ?? status.InRoute.Contains(g.Group)).Select(g => g.Text).ToList();
            return status;
        }

        /// <summary>
        /// The hand tick for "this collection is unlocked". The API leaves some collections out
        /// altogether, so whether their book was used can only be known from the player.
        /// </summary>
        public static string UnlockKey(Collection c) => $"unlock:{c.AchievementId}";

        public bool IsUnlocked(Collection c) =>
            _ticks.Contains(UnlockKey(c)) || (_account.TryGetValue(c.AchievementId, out var mine) && (mine.Unlocked || mine.Done));

        /// <summary>Collection steps left for a weapon (extra stops don't count).</summary>
        public int CountLeft(Weapon w) => w.Collections.Sum(c => StepsLeft(c).Count(s => s.For == null));

        /// <summary>Keys of every step still to do for these weapons.</summary>
        public HashSet<string> KeysLeft(IEnumerable<Weapon> weapons) =>
            new(weapons.SelectMany(w => w.Collections).SelectMany(StepsLeft).Select(s => s.Key));

        /// <summary>The planner's input: the chosen weapons without their finished steps.</summary>
        public PlanInput Remaining(IEnumerable<Weapon> all, ICollection<string> chosen) {
            var input = new PlanInput();
            foreach (var w in all.Where(w => chosen.Contains(w.Name))) {
                var left = new Weapon { Name = w.Name, Gen = w.Gen };
                foreach (var c in w.Collections) {
                    var steps = StepsLeft(c);
                    // Grandmaster Craftsman Hobbs, who unlocks the weapons' collections, has nothing to do with the accessories.
                    if (steps.Count < c.Steps.Count || IsUnlocked(c) || w.IsAccessory) input.Started.Add(c.AchievementId);
                    left.Collections.Add(new Collection { AchievementId = c.AchievementId, Part = c.Part, Name = c.Name, Steps = steps });
                }
                if (left.Collections.Any(c => c.Steps.Count > 0)) input.Weapons.Add(left);
            }
            return input;
        }
    }

    public sealed class PlanInput {
        public List<Weapon> Weapons { get; } = new();
        /// <summary>Collections already unlocked: no "unlock this" reminder.</summary>
        public HashSet<int> Started { get; } = new();
    }
}
