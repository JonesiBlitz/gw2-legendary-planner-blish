using System.Collections.Generic;
using System.Linq;

namespace LegendaryPlanner.Core {

    /// <summary>
    /// The order of a planned route, saved so that finishing steps only takes them out of it. Planning
    /// what is left from scratch gives a very different route, often a longer one.
    /// It keeps the finished steps too: one that is unticked goes back to where it was.
    /// </summary>
    public sealed class KeptRoute {
        public sealed class Stop {
            public string Target { get; set; }
            public bool ReturnVisit { get; set; }
            public List<string> Steps { get; set; }
        }

        /// <summary>The weapons with collections it was planned for.</summary>
        public HashSet<string> Weapons { get; set; }
        public List<List<Stop>> Trips { get; set; }

        public static KeptRoute Of(Plan plan, IEnumerable<string> weapons) => new() {
            Weapons = new HashSet<string>(weapons),
            Trips = plan.Trips.Select(t => t.Stops.Select(s => new Stop { Target = s.Target, ReturnVisit = s.ReturnVisit, Steps = s.Steps.Select(x => x.Key).ToList() }).ToList()).ToList(),
        };

        /// <summary>False for a file somebody edited or that was cut short.</summary>
        internal bool IsWhole => Weapons != null && Trips != null && Trips.All(t => t != null && t.All(s => s?.Target != null && s.Steps != null));
    }
}
