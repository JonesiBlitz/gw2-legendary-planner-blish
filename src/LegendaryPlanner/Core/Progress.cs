using System;
using System.Collections.Generic;
using System.Linq;

namespace LegendaryPlanner.Core {

    /// <summary>One entry of /v2/account/achievements.</summary>
    public sealed class AchievementProgress {
        public int Id { get; set; }
        public bool Done { get; set; }
        public List<int> Bits { get; set; }
        public bool Unlocked { get; set; }
    }

    /// <summary>What is still to do: account progress plus the steps ticked by hand.</summary>
    public sealed class Progress {
        private static readonly HashSet<string> Nothing = new();

        private readonly Dictionary<int, AchievementProgress> _account = new();
        private readonly Dictionary<int, HashSet<string>> _bits = new();
        private readonly HashSet<string> _ticks;

        /// <param name="ticks">Copied, so the planner thread never sees a set that is being changed.</param>
        public Progress(IEnumerable<AchievementProgress> account = null, IEnumerable<string> ticks = null) {
            foreach (var a in account ?? Enumerable.Empty<AchievementProgress>()) {
                _account[a.Id] = a;
                _bits[a.Id] = new HashSet<string>((a.Bits ?? new List<int>()).Select(b => b.ToString()));
            }
            _ticks = new HashSet<string>(ticks ?? Enumerable.Empty<string>());
        }

        /// <summary>The steps to do; an extra stop goes once everything that uses it is done.</summary>
        public List<Step> StepsLeft(Collection c) {
            if (_account.TryGetValue(c.AchievementId, out var mine) && mine.Done) return new List<Step>();
            var done = _bits.TryGetValue(c.AchievementId, out var bits) ? bits : Nothing;
            bool Had(string bit) => done.Contains(bit) || _ticks.Contains($"{c.AchievementId}:{bit}");
            return c.Steps.Where(s => !Had(s.Bit) && !(s.For != null && s.For.All(Had))).ToList();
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
                    if (steps.Count < c.Steps.Count || IsUnlocked(c)) input.Started.Add(c.AchievementId);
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
