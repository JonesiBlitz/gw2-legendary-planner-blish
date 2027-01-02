using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace LegendaryPlanner.Core {

    // The legendary accessories Vision and Aurora, and the backpack Ad Infinitum. Their routes are
    // planned like a weapon's, but they have many prerequisites a player may have already: the
    // Season 4 skyscale, Rift Repair, a personal fractal level… Each is a group of steps that leaves
    // the route when the account shows it is done, or when the player switches it off.

    public sealed class AccessoryGroup {
        /// <summary>Different for every group, also between accessories.</summary>
        public string Id { get; set; }
        /// <summary>Null for one that only follows from the account.</summary>
        public string Name { get; set; }
        /// <summary>The steps it is for: with these done it isn't needed any more.</summary>
        public List<string> Steps { get; set; } = new();
        /// <summary>The achievement or step that says it is done, if there is one.</summary>
        public string Done { get; set; }
        /// <summary>What can't be done without it.</summary>
        public string Without { get; set; }

        /// <summary>Only the account's masteries can say whether it is done.</summary>
        [JsonIgnore] public bool IsMastery => DoneId < 0 && !IsFractalLevel;
        /// <summary>Only the account's personal fractal level can.</summary>
        [JsonIgnore] public bool IsFractalLevel => DoneId < AchievementProgress.FractalLevels;
        private int DoneId => Done == null ? 0 : int.Parse(Done.Split(':')[0]);
    }

    /// <summary>A "… Mastery" achievement: any achievements of its episode count, so the route can't say which.</summary>
    public sealed class EpisodeMastery {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Count { get; set; }
        /// <summary>The reward track that will do instead.</summary>
        public string Or { get; set; }
        /// <summary>The step of the route it is for.</summary>
        public string Step { get; set; }
    }

    /// <summary>Something that takes days whatever you do.</summary>
    public sealed class TimeGate {
        /// <summary>It matters while this group is in the route…</summary>
        public string Group { get; set; }
        /// <summary>…or, when it has them, while one of these steps or collections is still to do.</summary>
        public List<string> Steps { get; set; }
        public string Text { get; set; }
    }

    public sealed class AccessoryMaterial {
        public string Name { get; set; }
        /// <summary>How many each group takes, and the parts that are always needed.</summary>
        public Dictionary<string, int> Per { get; set; } = new();
    }

    /// <summary>What its tab says around the lists.</summary>
    public sealed class AccessoryText {
        public string Intro { get; set; }
        /// <summary>The heading above the episodes' achievements, if it has any.</summary>
        public string Counted { get; set; }
        /// <summary>The second stage's name, and what to do in it. Null where that depends on how far the player is.</summary>
        public string Second { get; set; }
        public string SecondText { get; set; }
        public string Materials { get; set; }
    }

    public sealed class Accessory {
        /// <summary>What it is called among the weapons.</summary>
        public string Name { get; set; }
        /// <summary>The achievement for having it: nothing is needed any more.</summary>
        public int Made { get; set; }
        public List<AccessoryGroup> Groups { get; set; } = new();
        public List<EpisodeMastery> Counted { get; set; } = new();
        public List<TimeGate> Gates { get; set; } = new();
        public List<AccessoryMaterial> Materials { get; set; } = new();
        public AccessoryText Text { get; set; } = new();

        /// <summary>Its collections, which the planner treats as a weapon's.</summary>
        [JsonIgnore] public Weapon Route { get; set; }

        /// <summary>The big materials, without those for groups that aren't in the route.</summary>
        public IEnumerable<(string Name, int Count)> MaterialsFor(ICollection<string> inRoute) {
            var not = new HashSet<string>(Groups.Where(g => g.Name != null).Select(g => g.Id).Except(inRoute));
            return Materials.Select(m => (m.Name, m.Per.Where(p => !not.Contains(p.Key)).Sum(p => p.Value))).Where(m => m.Item2 > 0);
        }

        /// <summary>Achievements and mastery tracks that say something about it.</summary>
        public IEnumerable<int> Achievements =>
            Route.Collections.Select(c => c.AchievementId)
                .Concat(Counted.Select(m => m.Id))
                .Concat(Groups.Select(g => g.Done).Concat(Route.Collections.SelectMany(c => c.Steps).Select(s => s.DoneBy)).Where(key => key != null).Select(key => int.Parse(key.Split(':')[0])))
                .Concat(new[] { Made });
    }

    public enum GroupState { InRoute, LeftOut, Done }

    /// <summary>Where the player is with an accessory: what its tab shows.</summary>
    public sealed class AccessoryStatus {
        public List<(AccessoryGroup Group, GroupState State, int Left, int Total)> Groups { get; set; }
        /// <summary>Done of each episode's achievements; <c>IsDone</c> also when the step they are for is.</summary>
        public List<(EpisodeMastery Mastery, int Count, bool IsDone)> Episodes { get; set; }
        /// <summary>The time gates that still matter.</summary>
        public List<string> Gates { get; set; }
        /// <summary>For Vision: how many insights the game has counted, and how many it takes.</summary>
        public (int Done, int Needed)? Insights { get; set; }
        /// <summary>Nothing is left to do for it.</summary>
        public bool IsDone { get; set; }

        public List<string> InRoute => Groups.Where(g => g.State == GroupState.InRoute).Select(g => g.Group.Id).ToList();
    }
}
