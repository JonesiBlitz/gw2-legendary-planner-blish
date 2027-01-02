using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace LegendaryPlanner.Core {

    /// <summary>
    /// Route planning for the legendary precursor collections: a port of the website's
    /// web/legendary-core.js that gives the same answer for the same input.
    ///
    /// Each weapon is a chain: stage II opens after stage I is finished. Overlap is ranked:
    ///   1. the same boss, event, NPC or place: one visit serves every weapon whose open
    ///      stage needs it, so a weapon that is ahead is held until others arrive;
    ///   2. the same nearest waypoint: listed together within a trip;
    ///   3. the same map: done in one trip instead of travelling back.
    /// Finding the best order is a hard scheduling problem, so this keeps the best of many
    /// randomised greedy runs: fewest stops first, then fewest trips.
    ///
    /// To stay identical to the JavaScript, the random numbers have to be drawn in the same
    /// order and every list walked in the same order. Tasks and visits are numbered, because
    /// the search is far too slow with sets of strings.
    /// </summary>
    public static class Planner {

        private const int Runs = 600;
        /// <summary>Changing maps counts for as much as this many stops.</summary>
        private const int TripWork = 2;
        private const int TripTries = 8;

        // ── Order inside a stage ─────────────────────────────────────────────

        /// <summary>Order the wiki describes in prose rather than by naming an item: a step, and what it waits for.</summary>
        private static readonly (Regex Step, Regex WaitsFor)[] ProseOrder = {
            (new Regex("^The Hatching$"), new Regex("^(Blessed by Raven|Consecrated by Raven|(Chaos|Artesian|Ley-Line|Forgotten|Mineral) Treatment|Incubation Box|Spider Silk Insulation|Warming Stone)$")),
            (new Regex("^(Flight Lessons|Feed .* Raven Chick)"), new Regex("^The Hatching$")),
            (new Regex("^Prepare Raven$"), new Regex("^(Flight Lessons|Feed .* Raven Chick|Bird House|Nesting Materials)")),
            (new Regex("^Primed Raven$"), new Regex("^Prepare Raven$")),
            (new Regex("^Combine Raven and Spirit$"), new Regex("^(Primed Raven|Raven's Power|Tamed Spirit)$")),
        };

        /// <summary>Items a step gives you under a different name from the step.</summary>
        private static readonly Dictionary<string, string[]> HandsOut = new() { ["The Hatching"] = new[] { "Raven Chick" } };

        /// <summary>A step, with what the planner works out about it.</summary>
        private sealed class Node {
            public Step Step;
            public Collection Collection;
            public List<Node> Deps = new();
            /// <summary>Every step needed before this one, earliest first.</summary>
            public List<Node> Ancestors;
            /// <summary>Number of the target, or of "target#2" when the same place is needed again only after going elsewhere.</summary>
            public int Task = -1;
        }

        /// <summary>The numbered tasks. A return visit is a task of its own at the same place.</summary>
        private sealed class Tasks {
            private readonly Dictionary<(string Target, int Visit), int> _ids = new();
            public readonly List<string> Target = new();
            public readonly List<int> Visit = new();

            public int Id(string target, int visit) {
                if (_ids.TryGetValue((target, visit), out int id)) return id;
                _ids[(target, visit)] = id = Target.Count;
                Target.Add(target);
                Visit.Add(visit);
                return id;
            }
        }

        private sealed class StageInfo {
            public int Id;
            public int Weapon;
            public int Part;
            public List<Node> Nodes;
            /// <summary>The stage's tasks in step order.</summary>
            public int[] Targets;
            /// <summary>Task -> tasks of this stage that must be visited right before it.</summary>
            public Dictionary<int, int[]> After = new();
            /// <summary>Tasks that need something made first.</summary>
            public HashSet<int> Made;
            public bool Started;
        }

        private sealed class Chain {
            public string Weapon;
            public StageInfo[] Stages;
            /// <summary>Task -> the last stage that has it, or -1.</summary>
            public int[] Last;
        }

        private sealed class Visit {
            public int Index;
            public int Task;
            public StageInfo[] Serves;
        }

        private sealed class TripVisits {
            /// <summary>Its place in the route it was kept from.</summary>
            public int Number;
            public int Area;
            public List<Visit> Visits;
        }

        /// <summary>Give each step the other steps of its stage that it can't be done without.</summary>
        private static void Link(List<Node> nodes) {
            var byName = new Dictionary<string, Node>();
            foreach (var n in nodes) byName[n.Step.Name] = n;
            // What `Waits` can name: one step, or all of a collection.
            var byKey = nodes.Select(n => (Key: n.Step.Key, Node: n)).Concat(nodes.Select(n => (Key: n.Collection.AchievementId.ToString(), Node: n))).ToLookup(x => x.Key, x => x.Node);
            foreach (var n in nodes) {
                var named = n.Step.Needs.Where(x => byName.ContainsKey(x.Name)).Select(x => byName[x.Name]).ToList();
                foreach (var (step, waitsFor) in ProseOrder)
                    if (step.IsMatch(n.Step.Name)) named.AddRange(nodes.Where(o => waitsFor.IsMatch(o.Step.Name)));
                n.Deps = named.Where(d => d != n && !d.Step.Name.StartsWith("Completed ", StringComparison.Ordinal)).Concat((n.Step.Waits ?? new List<string>()).SelectMany(w => byKey[w]).Where(d => d != n)).Distinct().ToList();
            }

            var finished = new Dictionary<Node, bool>(); // break loops: two steps that each mention the other
            void Walk(Node n) {
                finished[n] = false;
                foreach (var d in n.Deps.ToArray()) {
                    if (!finished.TryGetValue(d, out bool closed)) Walk(d);
                    else if (!closed) n.Deps.Remove(d);
                }
                finished[n] = true;
            }
            foreach (var n in nodes)
                if (!finished.ContainsKey(n)) Walk(n);
            foreach (var n in nodes) FindAncestors(n);
        }

        private static List<Node> FindAncestors(Node node) {
            if (node.Ancestors != null) return node.Ancestors;
            var found = new List<Node>();
            var seen = new HashSet<Node>();
            void Collect(Node n) {
                foreach (var d in n.Deps) {
                    if (seen.Contains(d)) continue;
                    Collect(d);
                    if (seen.Add(d)) found.Add(d);
                }
            }
            Collect(node);
            return node.Ancestors = found;
        }

        /// <summary>
        /// Whether something has to be made for a step, so that it can't follow right after another stop.
        /// With <see cref="Step.Waits"/>, what an earlier stop was made ready with doesn't count again: that is
        /// done by then. (Without, it does. It is stricter than it has to be, but the website does the same.)
        /// </summary>
        private static bool NeedsMaking(Node n) => (n.Step.Waits == null ? n.Ancestors : n.Deps).Any(d => d.Step.Target == null);

        /// <summary>Only what has to come right before each task: whatever that waits for in turn goes without saying.</summary>
        private static Dictionary<int, int[]> Directly(Dictionary<int, HashSet<int>> after) => after.ToDictionary(x => x.Key, x => {
            var further = new HashSet<int>(x.Value.SelectMany(b => after[b]));
            return x.Value.Where(t => !further.Contains(t)).ToArray();
        });

        /// <summary>These steps with everything they need before them.</summary>
        private static List<Node> InOrder(IEnumerable<Node> nodes) => nodes.SelectMany(n => n.Ancestors.Concat(new[] { n })).Distinct().ToList();

        private static void SplitReturns(List<Node> nodes, Tasks tasks) {
            var next = new Dictionary<int, HashSet<int>>(); // task -> tasks that wait for it
            bool Reaches(int from, int to, HashSet<int> seen) =>
                from == to || (seen.Add(from) && next.TryGetValue(from, out var after) && after.Any(n => Reaches(n, to, seen)));

            // HOPE IV: Atlalli gives you a flask, and later takes the mixtures you made with it.
            bool MadeBetween(Node n, int task) => n.Ancestors.Any(a => a.Step.Target == null && a.Ancestors.Any(x => x.Task == task));

            foreach (var n in InOrder(nodes)) {
                if (n.Step.Target == null) continue;
                var before = n.Ancestors.Where(a => a.Task >= 0).Select(a => a.Task).Distinct().ToList();
                int visit = 1;
                int task = tasks.Id(n.Step.Target, visit);
                while (before.Any(b => b != task && Reaches(task, b, new HashSet<int>())) || MadeBetween(n, task)) task = tasks.Id(n.Step.Target, ++visit);
                n.Task = task;
                foreach (int b in before.Where(b => b != task)) {
                    if (!next.TryGetValue(b, out var after)) next[b] = after = new HashSet<int>();
                    after.Add(task);
                }
            }
        }

        private static StageInfo MakeStage(int id, int weapon, int part, List<Node> nodes, bool started) {
            var after = new Dictionary<int, HashSet<int>>();
            foreach (var n in nodes.Where(n => n.Task >= 0)) {
                if (!after.TryGetValue(n.Task, out var set)) after[n.Task] = set = new HashSet<int>();
                set.UnionWith(n.Ancestors.Where(a => a.Task >= 0 && a.Task != n.Task).Select(a => a.Task));
            }
            return new StageInfo {
                Id = id,
                Weapon = weapon,
                Part = part,
                Nodes = nodes,
                Targets = nodes.Where(n => n.Task >= 0).Select(n => n.Task).Distinct().ToArray(),
                After = Directly(after),
                Made = new HashSet<int>(nodes.Where(n => n.Task >= 0 && NeedsMaking(n)).Select(n => n.Task)),
                Started = started,
            };
        }

        // ── Scheduling ───────────────────────────────────────────────────────

        /// <summary>The website's generator, bit for bit, so both draw the same numbers.</summary>
        private sealed class Seeded {
            private int _seed;

            public Seeded(int seed) => _seed = seed;

            public double Next() {
                unchecked {
                    _seed += 0x6d2b79f5;
                    int t = (_seed ^ (int)((uint)_seed >> 15)) * (1 | _seed);
                    t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;
                    return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
                }
            }
        }

        /// <summary>Level 1: decide which stages share each visit.</summary>
        private sealed class VisitMerger {
            private readonly Chain[] _chains;
            private readonly int[] _at;
            private readonly int[] _left; // tasks left in each open stage
            private readonly bool[][] _remaining; // left in the open stage
            private readonly bool[][] _pending; // the part of it that can be done now
            private readonly int[] _now; // task -> weapons it is pending for
            private readonly int[] _ahead; // task -> weapons that still have it, now or later
            private readonly int[] _seen;
            private int _round;

            public VisitMerger(Chain[] chains, int taskCount) {
                _chains = chains;
                _at = new int[chains.Length];
                _left = new int[chains.Length];
                _remaining = chains.Select(_ => new bool[taskCount]).ToArray();
                _pending = chains.Select(_ => new bool[taskCount]).ToArray();
                _now = new int[taskCount];
                _ahead = new int[taskCount];
                _seen = new int[taskCount];
            }

            private void Advance(int w) {
                var stages = _chains[w].Stages;
                var remaining = _remaining[w];
                while (_left[w] == 0 && _at[w] + 1 < stages.Length) {
                    var opened = stages[++_at[w]].Targets;
                    foreach (int t in opened) remaining[t] = true;
                    _left[w] = opened.Length;
                }
                var stage = stages[_at[w]];
                var pending = _pending[w];
                foreach (int t in stage.Targets) {
                    bool can = remaining[t];
                    if (can)
                        foreach (int d in stage.After[t])
                            if (remaining[d]) {
                                can = false;
                                break;
                            }
                    if (can == pending[t]) continue;
                    pending[t] = can;
                    _now[t] += can ? 1 : -1;
                }
            }

            private void Go(int task, List<Visit> visits) {
                if (_now[task] == 0) return;
                var serves = new List<int>(_now[task]);
                for (int w = 0; w < _chains.Length; w++)
                    if (_pending[w][task]) serves.Add(w);
                visits.Add(new Visit { Index = visits.Count, Task = task, Serves = serves.Select(w => _chains[w].Stages[_at[w]]).ToArray() });
                foreach (int w in serves) {
                    _remaining[w][task] = false;
                    _left[w]--;
                    _pending[w][task] = false;
                    _now[task]--;
                    if (_chains[w].Last[task] <= _at[w]) _ahead[task]--;
                }
                foreach (int w in serves) Advance(w);
            }

            public List<Visit> Run(Seeded random, double noise) {
                Array.Clear(_ahead, 0, _ahead.Length);
                for (int w = 0; w < _chains.Length; w++) {
                    _at[w] = -1;
                    _left[w] = 0;
                    foreach (int t in _chains[w].Stages.SelectMany(s => s.Targets).Distinct()) _ahead[t]++;
                    Advance(w);
                }
                var visits = new List<Visit>();
                var free = new List<int>();
                for (;;) {
                    free.Clear();
                    _round++;
                    bool any = false;
                    int best = -1;
                    double bestScore = double.NegativeInfinity;
                    for (int w = 0; w < _chains.Length; w++) {
                        var pending = _pending[w];
                        foreach (int t in _chains[w].Stages[_at[w]].Targets) {
                            if (!pending[t] || _seen[t] == _round) continue;
                            _seen[t] = _round;
                            any = true;
                            int now = _now[t];
                            // Nobody left to wait for, so going now can't cost an extra visit.
                            if (_ahead[t] == now) {
                                free.Add(t);
                                continue;
                            }
                            double score = (double)now / _ahead[t] + noise * random.Next();
                            if (score > bestScore) {
                                best = t;
                                bestScore = score;
                            }
                        }
                    }
                    if (!any) return visits;
                    if (free.Count > 0)
                        foreach (int t in free) Go(t, visits);
                    else Go(best, visits);
                }
            }
        }

        /// <summary>Levels 2 and 3: order those visits into as few single-map trips as possible.</summary>
        private sealed class TripGrouper {
            private readonly List<Visit> _visits;
            private readonly int[] _area; // visit -> map
            private readonly bool[] _needsNothingMade;
            private readonly int[] _total; // map -> visits
            private readonly int[] _open; // stage -> visits
            private readonly int[] _blockers; // visit -> stages and visits it waits for
            private readonly List<int>[] _waitForVisit; // visit -> visits that wait for it, once per reason
            private readonly List<int>[] _waitForStage; // stage -> visits that wait for all of it, once per reason

            public TripGrouper(List<Visit> visits, int[] areaOfTask, int areaCount, int stageCount) {
                _visits = visits;
                _area = visits.Select(v => areaOfTask[v.Task]).ToArray();
                _needsNothingMade = visits.Select(v => v.Serves.All(s => !s.Made.Contains(v.Task))).ToArray();
                _total = new int[areaCount];
                foreach (int a in _area) _total[a]++;
                _open = new int[stageCount];
                _blockers = new int[visits.Count];
                _waitForVisit = visits.Select(_ => new List<int>()).ToArray();
                _waitForStage = Enumerable.Range(0, stageCount).Select(_ => new List<int>()).ToArray();

                var visitOf = new Dictionary<(int Stage, int Task), int>();
                var stagesOf = new Dictionary<int, HashSet<StageInfo>>();
                foreach (var v in visits)
                    foreach (var s in v.Serves) {
                        _open[s.Id]++;
                        visitOf[(s.Id, v.Task)] = v.Index;
                        if (!stagesOf.TryGetValue(s.Weapon, out var set)) stagesOf[s.Weapon] = set = new HashSet<StageInfo>();
                        set.Add(s);
                    }
                foreach (var v in visits)
                    foreach (var s in v.Serves) {
                        foreach (var earlier in stagesOf[s.Weapon].Where(e => e.Part < s.Part)) {
                            _waitForStage[earlier.Id].Add(v.Index);
                            _blockers[v.Index]++;
                        }
                        foreach (int d in s.After[v.Task]) {
                            _waitForVisit[visitOf[(s.Id, d)]].Add(v.Index);
                            _blockers[v.Index]++;
                        }
                    }
            }

            public List<TripVisits> Run(Seeded random, double noise) {
                int count = _visits.Count;
                var blockers = (int[])_blockers.Clone();
                var open = (int[])_open.Clone();
                var total = (int[])_total.Clone();
                var ready = new int[total.Length];
                var areas = new List<int>();
                var remaining = Enumerable.Range(0, count).ToArray();
                int left = count;
                var taken = new bool[count];
                var trips = new List<TripVisits>();

                void Finish(int v) {
                    foreach (int x in _waitForVisit[v]) blockers[x]--;
                }

                while (left > 0) {
                    // Maps in the order their first ready visit comes, as in the original.
                    foreach (int a in areas) ready[a] = 0;
                    areas.Clear();
                    for (int i = 0; i < left; i++) {
                        int v = remaining[i];
                        if (blockers[v] == 0 && ready[_area[v]]++ == 0) areas.Add(_area[v]);
                    }
                    int best = -1;
                    double bestScore = double.NegativeInfinity;
                    foreach (int a in areas) {
                        double score = (double)ready[a] / total[a] + ready[a] * 0.001 + noise * random.Next();
                        if (score > bestScore) {
                            best = a;
                            bestScore = score;
                        }
                    }
                    if (best < 0) throw new InvalidOperationException("The remaining stops all wait for each other.");

                    var trip = new List<int>();
                    void Take(bool first) {
                        int from = trip.Count;
                        for (int i = 0; i < left; i++) {
                            int v = remaining[i];
                            if (_area[v] == best && !taken[v] && blockers[v] == 0 && (first || _needsNothingMade[v])) trip.Add(v);
                        }
                        for (int i = from; i < trip.Count; i++) taken[trip[i]] = true;
                        for (int i = from; i < trip.Count; i++) Finish(trip[i]);
                    }
                    Take(true);
                    // Anything those unlock on the same map, with nothing to craft in between, comes too.
                    for (int before = 0; before != trip.Count;) {
                        before = trip.Count;
                        Take(false);
                    }

                    trips.Add(new TripVisits { Area = best, Visits = trip.Select(v => _visits[v]).ToList() });
                    // A stage finished on this trip only opens the next one after it: you craft in between.
                    foreach (int v in trip)
                        foreach (var s in _visits[v].Serves)
                            if (--open[s.Id] == 0)
                                foreach (int x in _waitForStage[s.Id]) blockers[x]--;
                    total[best] -= trip.Count;
                    int kept = 0;
                    for (int i = 0; i < left; i++)
                        if (!taken[remaining[i]]) remaining[kept++] = remaining[i];
                    left = kept;
                }
                return trips;
            }
        }

        /// <summary>The least work, within these limits; null when nothing found is.</summary>
        private static List<TripVisits> LeastWork(Chain[] chains, int[] areaOfTask, int areaCount, int stageCount, int runs, int mostTrips, int mostStops, CancellationToken cancel) {
            var random = new Seeded(1);
            var merger = new VisitMerger(chains, areaOfTask.Length);
            List<TripVisits> best = null;
            int least = int.MaxValue;
            for (int i = 0; i <= runs; i++) {
                cancel.ThrowIfCancellationRequested();
                var visits = merger.Run(random, i == 0 ? 0 : i % 2 == 1 ? 0.15 : 0.6);
                if (visits.Count > mostStops) continue;
                var grouper = new TripGrouper(visits, areaOfTask, areaCount, stageCount);
                int here = int.MaxValue;
                for (int j = 0; j < TripTries; j++) {
                    // Most visits are clearly no good after a try of each kind.
                    if (j == 2 && best != null && here > least + least / 20) break;
                    var trips = grouper.Run(random, j % 2 == 1 ? 0.05 : 0.25);
                    int work = TripWork * trips.Count + visits.Count;
                    here = Math.Min(here, work);
                    if (trips.Count > mostTrips || work >= least) continue;
                    best = trips;
                    least = work;
                }
            }
            return best;
        }

        private static (List<Visit> Visits, List<TripVisits> Trips) Best(Chain[] chains, int[] areaOfTask, int areaCount, int stageCount, int runs, CancellationToken cancel) {
            var random = new Seeded(1);
            var merger = new VisitMerger(chains, areaOfTask.Length);
            List<Visit> bestVisits = null;
            List<TripVisits> bestTrips = null;
            for (int i = 0; i <= runs; i++) {
                cancel.ThrowIfCancellationRequested();
                double noise = i == 0 ? 0 : i % 2 == 1 ? 0.15 : 0.6;
                var visits = merger.Run(random, noise);
                if (bestVisits != null && visits.Count > bestVisits.Count) continue;
                // Trip order is much noisier than visit count, so try several for each.
                var grouper = new TripGrouper(visits, areaOfTask, areaCount, stageCount);
                for (int j = 0; j < TripTries; j++) {
                    var trips = grouper.Run(random, j % 2 == 1 ? 0.05 : 0.25);
                    if (bestVisits != null && visits.Count >= bestVisits.Count && trips.Count >= bestTrips.Count) continue;
                    bestVisits = visits;
                    bestTrips = trips;
                }
            }
            return (bestVisits, bestTrips);
        }

        // ── Preparation ──────────────────────────────────────────────────────

        /// <summary>
        /// Walks the trips in order and works out what has to happen before each: stages to
        /// finish (craft, buy, salvage) before the next can open, and things to make for a stop.
        /// </summary>
        private sealed class Preparer {
            private readonly Chain[] _chains;
            private readonly HashSet<Node> _listed = new();
            private readonly HashSet<int> _opened = new();

            public Preparer(Chain[] chains) => _chains = chains;

            /// <summary>Workshop steps (nothing to visit) not yet listed, earliest requirement first.</summary>
            private void List(List<Preparation> into, StageInfo stage, IEnumerable<Node> nodes) {
                var fresh = InOrder(nodes).Where(n => n.Step.Target == null && _listed.Add(n)).Select(n => n.Step).ToList();
                if (fresh.Count > 0) into.Add(new Preparation { Stage = Name(stage), Steps = fresh });
            }

            private Stage Name(StageInfo s) => new(_chains[s.Weapon].Weapon, s.Part);

            public void Before(TripVisits trip, Trip into) {
                into.Finish = new List<Preparation>();
                into.Unlock = new List<Stage>();
                into.Make = new List<Preparation>();
                foreach (var v in trip.Visits)
                    foreach (var stage in v.Serves) {
                        foreach (var earlier in _chains[stage.Weapon].Stages.Where(s => s.Part < stage.Part)) List(into.Finish, earlier, earlier.Nodes);
                        if (_opened.Add(stage.Id) && !stage.Started) into.Unlock.Add(Name(stage));
                        List(into.Make, stage, stage.Nodes.Where(n => n.Task == v.Task).SelectMany(n => n.Ancestors));
                    }
            }

            public List<Preparation> AtTheEnd() {
                var end = new List<Preparation>();
                foreach (var s in _chains.SelectMany(c => c.Stages)) List(end, s, s.Nodes);
                return end;
            }
        }

        /// <summary>Things to have with you at a stop.</summary>
        private static List<Need> Carry(Visit visit) {
            var items = new List<Need>();
            foreach (var stage in visit.Serves) {
                var steps = stage.Nodes.Where(n => n.Task == visit.Task).Select(n => n.Step).ToList();
                var gained = new HashSet<string>(steps.SelectMany(s => HandsOut.TryGetValue(s.Name, out var more) ? more.Concat(new[] { s.Name }) : new[] { s.Name }));
                // An item that is itself a step comes from earlier in the route, so no "craft" or "buy".
                var collected = new HashSet<string>(stage.Nodes.Select(n => n.Step.Name));
                foreach (var need in steps.SelectMany(s => s.Needs).Where(n => !gained.Contains(n.Name))) {
                    string how = collected.Contains(need.Name) ? null : need.How;
                    var known = items.FirstOrDefault(i => i.Name == need.Name);
                    if (known == null) items.Add(new Need { Name = need.Name, How = how, After = need.After });
                    else known.How = how;
                }
            }
            return items;
        }

        // ── Entry point ──────────────────────────────────────────────────────

        /// <param name="input">From <see cref="Progress.Remaining"/>; not changed.</param>
        /// <param name="runs">Randomised attempts; the website uses the same default.</param>
        public static Plan Run(PlanInput input, RouteData data, int runs = Runs, CancellationToken cancel = default) =>
            Search(input, data, (chains, areaOfTask, areas, stages) => Best(chains, areaOfTask, areas, stages, runs, cancel).Trips);

        /// <summary>
        /// <see cref="Run"/> does what the website does: the fewest stops, whatever that costs in trips.
        /// This weighs one against the other. Null when it finds nothing with at most this many of each.
        /// </summary>
        public static Plan Shortest(PlanInput input, RouteData data, int runs, int mostTrips = int.MaxValue, int mostStops = int.MaxValue, CancellationToken cancel = default) =>
            Search(input, data, (chains, areaOfTask, areas, stages) => LeastWork(chains, areaOfTask, areas, stages, runs, mostTrips, mostStops, cancel));

        private static Plan Search(PlanInput input, RouteData data, Func<Chain[], int[], int, int, List<TripVisits>> best) {
            var tasks = new Tasks();
            var all = Chains(input, tasks, nodes => SplitReturns(nodes, tasks));
            var areaNames = Enumerable.Range(0, tasks.Target.Count).Select(t => data.Places[tasks.Target[t]].Area).Distinct().ToList();
            var areaOfTask = Enumerable.Range(0, tasks.Target.Count).Select(t => areaNames.IndexOf(data.Places[tasks.Target[t]].Area)).ToArray();
            var trips = best(all, areaOfTask, areaNames.Count, all.Sum(c => c.Stages.Length));
            if (trips == null) return null;
            var plan = Write(all, tasks, trips, data, visits => InTrip(visits, tasks, data), t => tasks.Visit[t] > 1);
            plan.Order = KeptRoute.Of(plan, input.Weapons.Select(w => w.Name));
            return plan;
        }

        /// <summary>
        /// A route planned earlier, without what has been finished since; everything else stays in its place.
        /// Null when that can't be done: there are steps it doesn't have, or the data changed so that its order is wrong.
        /// </summary>
        public static Plan Continue(PlanInput input, RouteData data, KeptRoute order) {
            // Every stop is a task of its own, so that a stop is never joined with a later one.
            var tasks = new Tasks();
            var stopOf = new Dictionary<string, (KeptRoute.Stop Stop, int Number)>();
            foreach (var stop in order.Trips.SelectMany(t => t))
                foreach (string key in stop.Steps) {
                    if (stopOf.ContainsKey(key)) return null;
                    stopOf[key] = (stop, stopOf.Count);
                }
            var returns = new HashSet<int>();
            var taskOf = new Dictionary<KeptRoute.Stop, int>();
            bool known = true;
            var all = Chains(input, tasks, nodes => {
                foreach (var n in nodes.Where(n => n.Step.Target != null)) {
                    if (!stopOf.TryGetValue(n.Step.Key, out var at) || at.Stop.Target != n.Step.Target) {
                        known = false;
                        return;
                    }
                    if (!taskOf.TryGetValue(at.Stop, out int task)) {
                        taskOf[at.Stop] = task = tasks.Id(at.Stop.Target, at.Number);
                        if (at.Stop.ReturnVisit) returns.Add(task);
                    }
                    n.Task = task;
                }
            });
            if (!known) return null;

            var stages = all.SelectMany(c => c.Stages).ToList();
            var serves = stages.SelectMany(s => s.Targets.Select(t => (Task: t, Stage: s))).ToLookup(x => x.Task, x => x.Stage);
            var trips = new List<TripVisits>();
            for (int i = 0; i < order.Trips.Count; i++) {
                var visits = order.Trips[i].Where(taskOf.ContainsKey).Select(s => new Visit { Task = taskOf[s], Serves = serves[taskOf[s]].ToArray() }).ToList();
                if (visits.Count == 0) continue;
                if (visits.Select(v => data.Places[tasks.Target[v.Task]].Area).Distinct().Count() > 1) return null;
                trips.Add(new TripVisits { Number = i, Visits = visits });
            }
            if (!InOrder(all, trips)) return null;

            // Two trips to one map with only finished ones between them are one trip, if nothing has to be made in between.
            for (int i = 0; i + 1 < trips.Count;) {
                var (one, two) = (trips[i], trips[i + 1]);
                string Target(Visit v) => tasks.Target[v.Task];
                if (data.Places[Target(one.Visits[0])].Area == data.Places[Target(two.Visits[0])].Area && !one.Visits.Select(Target).Intersect(two.Visits.Select(Target)).Any()) {
                    var joined = trips.ToList();
                    joined[i] = new TripVisits { Number = one.Number, Visits = one.Visits.Concat(two.Visits).ToList() };
                    joined.RemoveAt(i + 1);
                    if (InOrder(all, joined)) {
                        trips = joined;
                        continue;
                    }
                }
                i++;
            }
            var plan = Write(all, tasks, trips, data, visits => visits, returns.Contains);
            for (int i = 0; i < trips.Count; i++) plan.Trips[i].Number = trips[i].Number;
            plan.Order = order;
            return plan;
        }

        /// <summary>Whether every step comes after what it needs, and every stage opens on a later trip than the one before it ends.</summary>
        private static bool InOrder(Chain[] chains, List<TripVisits> trips) {
            var when = new Dictionary<int, (int Trip, int Position)>();
            for (int i = 0; i < trips.Count; i++)
                for (int j = 0; j < trips[i].Visits.Count; j++) when[trips[i].Visits[j].Task] = (i, j);
            foreach (var c in chains) {
                int lastTrip = -1; // of the stages before
                foreach (var stage in c.Stages.Where(s => s.Targets.Length > 0)) {
                    if (stage.Targets.Min(t => when[t].Trip) <= lastTrip) return false;
                    lastTrip = stage.Targets.Max(t => when[t].Trip);
                    foreach (var n in stage.Nodes.Where(n => n.Task >= 0))
                        foreach (var a in n.Ancestors) {
                            if (a.Task >= 0 && a.Task != n.Task && when[a.Task].CompareTo(when[n.Task]) > 0) return false;
                            // Crafting is done before a trip, so what goes into it can't come from the same one.
                            if (a.Task < 0 && a.Ancestors.Any(x => x.Task >= 0 && when[x.Task].Trip >= when[n.Task].Trip)) return false;
                        }
                }
            }
            return true;
        }

        /// <param name="assign">Gives the steps of one stage their tasks.</param>
        private static Chain[] Chains(PlanInput input, Tasks tasks, Action<List<Node>> assign) {
            var chains = new List<Chain>();
            int stageCount = 0;
            foreach (var w in input.Weapons) {
                var stages = new List<StageInfo>();
                foreach (int part in w.Collections.Select(c => c.Part).Distinct().OrderBy(p => p)) {
                    var collections = w.Collections.Where(c => c.Part == part).ToList();
                    var nodes = collections.SelectMany(c => c.Steps.Select(s => new Node { Step = s, Collection = c })).ToList();
                    Link(nodes);
                    assign(nodes);
                    stages.Add(MakeStage(stageCount++, chains.Count, part, nodes, collections.All(c => input.Started.Contains(c.AchievementId))));
                }
                chains.Add(new Chain { Weapon = w.Name, Stages = stages.ToArray() });
            }
            foreach (var c in chains) {
                c.Last = Enumerable.Repeat(-1, tasks.Target.Count).ToArray();
                for (int i = 0; i < c.Stages.Length; i++)
                    foreach (int t in c.Stages[i].Targets) c.Last[t] = i;
            }

            return chains.ToArray();
        }

        /// <summary>Stops that wait on another stop in the same trip go below it; the rest is grouped by waypoint.</summary>
        private static List<Visit> InTrip(List<Visit> visits, Tasks tasks, RouteData data) {
            var depth = new Dictionary<Visit, int>();
            foreach (var v in visits) {
                var waits = depth.Where(o => v.Serves.Any(s => o.Key.Serves.Contains(s) && s.After[v.Task].Contains(o.Key.Task))).ToList();
                depth[v] = waits.Count > 0 ? waits.Max(o => o.Value) + 1 : 0;
            }
            return visits.OrderBy(v => depth[v]).ThenBy(v => data.WaypointOrder.IndexOf(data.Places[tasks.Target[v.Task]].Waypoint ?? "~")).ToList();
        }

        /// <summary>The trips in words, with what to do before each.</summary>
        private static Plan Write(Chain[] all, Tasks tasks, List<TripVisits> trips, RouteData data, Func<List<Visit>, List<Visit>> inTrip, Func<int, bool> isReturn) {
            Place PlaceOf(int task) => data.Places[tasks.Target[task]];
            var preparer = new Preparer(all);
            var route = new List<Trip>();
            foreach (var trip in trips) {
                var made = new Trip {
                    Number = route.Count,
                    Area = PlaceOf(trip.Visits[0].Task).Area,
                    Stops = inTrip(trip.Visits).Select(v => new Stop {
                        Target = tasks.Target[v.Task],
                        ReturnVisit = isReturn(v.Task),
                        Waypoint = PlaceOf(v.Task).Waypoint,
                        Code = PlaceOf(v.Task).Code,
                        Bring = Carry(v),
                        Serves = v.Serves.Select(s => new Stage(all[s.Weapon].Weapon, s.Part)).ToList(),
                        Steps = v.Serves.SelectMany(s => s.Nodes.Where(n => n.Task == v.Task).Select(n => new CoveredStep {
                            Weapon = all[s.Weapon].Weapon,
                            Stage = new Stage(all[s.Weapon].Weapon, s.Part),
                            Collection = n.Collection.Name,
                            Step = n.Step,
                            UsedFor = n.Step.For == null ? null : s.Nodes.Where(u => u.Collection == n.Collection && n.Step.For.Contains(u.Step.Bit)).Select(u => u.Step.Name).ToList(),
                        })).ToList(),
                    }).ToList(),
                };
                preparer.Before(trip, made);
                route.Add(made);
            }

            var stagesOfAll = all.SelectMany(c => c.Stages).ToList();
            return new Plan {
                Summary = new PlanSummary {
                    Weapons = all.Length,
                    Stops = trips.Sum(t => t.Visits.Count),
                    StopsSeparately = stagesOfAll.Sum(s => s.Targets.Select(t => tasks.Target[t]).Distinct().Count()),
                    StopsMinimum = stagesOfAll.SelectMany(s => s.Targets).Distinct().Count(),
                    Trips = trips.Count,
                    TripsSeparately = stagesOfAll.Sum(s => s.Targets.Select(t => PlaceOf(t).Area).Distinct().Count()),
                },
                Trips = route,
                AtTheEnd = preparer.AtTheEnd(),
                WaitsFor = stagesOfAll.SelectMany(s => s.Nodes).ToDictionary(n => n.Step.Key, n => n.Deps.Select(d => d.Step).ToList()),
            };
        }
    }
}
