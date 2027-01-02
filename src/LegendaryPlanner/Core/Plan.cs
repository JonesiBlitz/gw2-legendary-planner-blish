using System.Collections.Generic;
using System.Linq;

namespace LegendaryPlanner.Core {

    // What the planner answers.

    public readonly struct Stage {
        private static readonly string[] Roman = { "", "I", "II", "III", "IV" };

        public string Weapon { get; }
        public int Part { get; }

        public Stage(string weapon, int part) {
            Weapon = weapon;
            Part = part;
        }

        public override string ToString() => $"{Weapon} {Roman[Part]}";
    }

    /// <summary>Things to make or buy for one weapon stage.</summary>
    public sealed class Preparation {
        public Stage Stage { get; set; }
        public List<Step> Steps { get; set; }

        /// <summary>[("Craft", "A, B"), ("Buy", "C (Requires 100 Obsidian Shards)")]</summary>
        public IEnumerable<(string Verb, string Names)> ByAction() =>
            Steps.GroupBy(s => s.Verb).Select(g => (g.Key, string.Join(", ", g.Select(s => string.IsNullOrEmpty(s.Extra) ? s.Name : $"{s.Name} {s.Extra}"))));
    }

    /// <summary>A collection step a stop ticks off, or something to fetch there for one.</summary>
    public sealed class CoveredStep {
        public string Weapon { get; set; }
        public Stage Stage { get; set; }
        /// <summary>The name of the collection it is in.</summary>
        public string Collection { get; set; }
        public Step Step { get; set; }
        /// <summary>For something to fetch: the steps still left that use it. Null for a step on the game's own list.</summary>
        public List<string> UsedFor { get; set; }
        public string Key => Step.Key;
    }

    public sealed class Stop {
        public string Target { get; set; }
        /// <summary>The same place again, for something that only opens later.</summary>
        public bool ReturnVisit { get; set; }
        public string Waypoint { get; set; }
        public string Code { get; set; }
        public List<Need> Bring { get; set; }
        public List<Stage> Serves { get; set; }
        public List<CoveredStep> Steps { get; set; }

        /// <summary>The stages with a step on the game's own list here.</summary>
        public IEnumerable<Stage> TicksOff => Serves.Where(stage => Steps.Any(s => s.UsedFor == null && s.Stage.Equals(stage)));
        /// <summary>What to fetch here that the game's list doesn't show.</summary>
        public IEnumerable<CoveredStep> Fetches => Steps.Where(s => s.UsedFor != null);
    }

    /// <summary>One visit to one map, with what to do before setting off.</summary>
    public sealed class Trip {
        /// <summary>Its place in the route as it was first planned, which stays the same when earlier trips are finished.</summary>
        public int Number { get; set; }
        public string Area { get; set; }
        public List<Preparation> Finish { get; set; }
        public List<Stage> Unlock { get; set; }
        public List<Preparation> Make { get; set; }
        public List<Stop> Stops { get; set; }

        public IEnumerable<string> Keys => Finish.Concat(Make).SelectMany(p => p.Steps).Select(s => s.Key).Concat(Stops.SelectMany(s => s.Steps).Select(s => s.Key));
    }

    public sealed class PlanSummary {
        public int Weapons { get; set; }
        public int Stops { get; set; }
        public int StopsSeparately { get; set; }
        public int StopsMinimum { get; set; }
        public int Trips { get; set; }
        public int TripsSeparately { get; set; }
    }

    public sealed class Plan {
        /// <summary>The order it follows.</summary>
        public KeptRoute Order { get; set; }
        public PlanSummary Summary { get; set; }
        public List<Trip> Trips { get; set; }
        public List<Preparation> AtTheEnd { get; set; }
        /// <summary>For each step, the steps of its stage it has to wait for.</summary>
        public Dictionary<string, List<Step>> WaitsFor { get; set; }
    }
}
