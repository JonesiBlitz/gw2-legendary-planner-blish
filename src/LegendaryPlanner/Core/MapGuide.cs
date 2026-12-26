using System.Collections.Generic;
using System.Linq;

namespace LegendaryPlanner.Core {

    /// <summary>A stop on the current map, and whether you could do it right now.</summary>
    public sealed class StopHere {
        public int TripIndex { get; set; }
        public Stop Stop { get; set; }
        /// <summary>Weapon stages this stop would tick something off for right now.</summary>
        public List<Stage> ReadyFor { get; set; }
        /// <summary>What the others are waiting for: "finish Bolt I", "Wolf Totem".</summary>
        public List<string> WaitingFor { get; set; }
        /// <summary>What to craft or buy to do more here; possible right away, wherever you are. In order.</summary>
        public List<(Stage Stage, Step Step)> MakeFirst { get; set; }
        /// <summary>What it waits for that you can't just make.</summary>
        public IEnumerable<string> Blockers => WaitingFor.Except(MakeFirst.Select(m => m.Step.Name));

        public bool Ready => ReadyFor.Count > 0;
        /// <summary>Going now is possible, but the route waits so that one visit counts for more weapons.</summary>
        public bool Partly => Ready && ReadyFor.Count < Stop.Serves.Count;
    }

    /// <summary>What the route has for the map you are on.</summary>
    public sealed class MapGuide {
        private readonly RouteData _data;
        private readonly CraftedData _crafted;

        public MapGuide(RouteData data, CraftedData crafted) {
            _data = data;
            _crafted = crafted;
        }

        /// <summary>The map's name in the route's words, or null when no stop is there.</summary>
        public string NameOf(int mapId) =>
            _data.MapIds.Where(m => m.Value.Contains(mapId)).Select(m => m.Key).FirstOrDefault()
            ?? _data.TargetMapIds.Where(m => m.Value.Contains(mapId)).Select(m => m.Key).FirstOrDefault();

        private bool IsOn(Trip trip, Stop stop, int mapId) =>
            (_data.MapIds.TryGetValue(trip.Area, out var ids) && ids.Contains(mapId)) || (_data.TargetMapIds.TryGetValue(stop.Target, out var own) && own.Contains(mapId));

        /// <param name="left">Keys of the steps still to do, from <see cref="Progress.KeysLeft"/>.</param>
        public List<StopHere> StopsOn(Plan plan, int mapId, ISet<string> left) {
            // Stages with something left, extra stops aside: the first of a weapon is the open one.
            var extra = new HashSet<string>(_data.Weapons.SelectMany(w => w.Collections).SelectMany(c => c.Steps).Where(s => s.For != null).Select(s => s.Key));
            var openPart = _data.Weapons.ToDictionary(
                w => w.Name,
                w => w.Collections.Where(c => c.Steps.Any(s => left.Contains(s.Key) && !extra.Contains(s.Key))).Select(c => c.Part).DefaultIfEmpty(int.MaxValue).Min());

            var found = new List<StopHere>();
            for (int i = 0; i < plan.Trips.Count; i++)
                foreach (var stop in plan.Trips[i].Stops.Where(s => IsOn(plan.Trips[i], s, mapId) && s.Steps.Any(x => left.Contains(x.Key)))) {
                    var here = new StopHere { TripIndex = i, Stop = stop, ReadyFor = new List<Stage>(), WaitingFor = new List<string>(), MakeFirst = new List<(Stage, Step)>() };
                    foreach (var stage in stop.Serves) {
                        if (openPart[stage.Weapon] < stage.Part) {
                            here.WaitingFor.Add($"finish {new Stage(stage.Weapon, openPart[stage.Weapon])}");
                            continue;
                        }
                        // Ready as soon as one of its steps has everything it needs.
                        var steps = StepsFor(stop, stage).Where(k => left.Contains(k)).ToList();
                        if (steps.Count == 0) continue;
                        var own = new HashSet<string>(steps);
                        var missing = steps.Select(k => plan.WaitsFor[k].Where(d => left.Contains(d.Key) && !own.Contains(d.Key)).Select(d => d.Name).ToList()).ToList();
                        if (missing.Any(m => m.Count == 0)) here.ReadyFor.Add(stage);
                        else here.WaitingFor.AddRange(missing.SelectMany(m => m));
                        foreach (string key in steps)
                            if (ToMake(plan, key, left, own) is { } make) here.MakeFirst.AddRange(make.Select(s => (stage, s)));
                    }
                    here.WaitingFor = here.WaitingFor.Distinct().ToList();
                    here.MakeFirst = here.MakeFirst.Distinct().ToList();
                    found.Add(here);
                }
            return found;
        }

        /// <summary>What a step still needs, earliest first; null when some of it takes a visit elsewhere.</summary>
        private static List<Step> ToMake(Plan plan, string key, ISet<string> left, ISet<string> own) {
            var make = new List<Step>();
            bool Collect(string k) {
                foreach (var need in plan.WaitsFor[k].Where(d => left.Contains(d.Key) && !own.Contains(d.Key) && !make.Contains(d))) {
                    if (need.Target != null || !Collect(need.Key)) return false;
                    make.Add(need);
                }
                return true;
            }
            return Collect(key) ? make : null;
        }

        private IEnumerable<string> StepsFor(Stop stop, Stage stage) {
            var ids = new HashSet<int>(_data.Weapons.First(w => w.Name == stage.Weapon).Collections.Where(c => c.Part == stage.Part).Select(c => c.AchievementId));
            return stop.Steps.Where(s => s.Weapon == stage.Weapon && ids.Contains(int.Parse(s.Key.Split(':')[0]))).Select(s => s.Key);
        }

        /// <summary>"Itzel Mastery Vendor (Airship Part)" for each Tribute vendor on this map.</summary>
        public List<string> TributeVendorsOn(int mapId) =>
            _crafted.Vendors.Where(v => v.Zones.Any(z => _data.MapIds.TryGetValue(z, out var ids) && ids.Contains(mapId))).Select(v => v.Label).ToList();
    }
}
