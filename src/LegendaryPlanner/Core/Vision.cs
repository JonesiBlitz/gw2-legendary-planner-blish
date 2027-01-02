using System.Collections.Generic;
using System.Linq;

namespace LegendaryPlanner.Core {

    // The legendary accessory Vision. Its route is planned like a weapon's, but it has many
    // prerequisites a player may have already: the Season 4 skyscale, Rift Repair, six Astral
    // weapons… Each is a group of steps that leaves the route when the account shows it is done,
    // or when the player switches it off.

    public sealed class VisionGroup {
        public string Id { get; set; }
        /// <summary>Null for one that only follows from the account.</summary>
        public string Name { get; set; }
        /// <summary>The steps it is for: with these done it isn't needed any more.</summary>
        public List<string> Steps { get; set; } = new();
        /// <summary>The achievement or step that says it is done, if there is one.</summary>
        public string Done { get; set; }
        /// <summary>What can't be done without it.</summary>
        public string Without { get; set; }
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
    public sealed class VisionGate {
        public string Group { get; set; }
        public string Text { get; set; }
    }

    public sealed class VisionMaterial {
        public string Name { get; set; }
        /// <summary>How many each group takes.</summary>
        public Dictionary<string, int> Per { get; set; } = new();
    }

    public sealed class VisionData {
        /// <summary>What it is called among the weapons.</summary>
        public const string Name = "Vision";
        /// <summary>The mastery track with Rift Repair.</summary>
        public const int SkyscaleMastery = 21;
        /// <summary>What the materials call the parts that are always needed.</summary>
        private static readonly string[] Always = { "vision", "forge" };

        public List<VisionGroup> Groups { get; set; } = new();
        public List<EpisodeMastery> Counted { get; set; } = new();
        public List<VisionGate> Gates { get; set; } = new();
        public List<VisionMaterial> Materials { get; set; } = new();

        /// <summary>The big materials for what is still in the route.</summary>
        public IEnumerable<(string Name, int Count)> MaterialsFor(IEnumerable<string> groups) {
            var on = new HashSet<string>(groups.Concat(Always));
            return Materials.Select(m => (m.Name, m.Per.Where(p => on.Contains(p.Key)).Sum(p => p.Value))).Where(m => m.Item2 > 0);
        }
    }

    public enum GroupState { InRoute, LeftOut, Done }

    /// <summary>Where the player is with Vision: what the Vision tab shows.</summary>
    public sealed class VisionStatus {
        public List<(VisionGroup Group, GroupState State, int Left, int Total)> Groups { get; set; }
        /// <summary>Done of each episode's achievements; <c>IsDone</c> also when the step they are for is.</summary>
        public List<(EpisodeMastery Mastery, int Count, bool IsDone)> Episodes { get; set; }
        /// <summary>How many insights the game has counted, and how many it takes.</summary>
        public (int Done, int Needed) Insights { get; set; }

        public IEnumerable<string> InRoute => Groups.Where(g => g.State == GroupState.InRoute).Select(g => g.Group.Id);
    }
}
