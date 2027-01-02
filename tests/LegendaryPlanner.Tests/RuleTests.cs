using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using LegendaryPlanner.Core;
using Xunit;

namespace LegendaryPlanner.Tests {

    /// <summary>
    /// The rules a route has to keep, checked against the collection data itself rather than
    /// the planner's own bookkeeping, for made-up progress the golden files don't have.
    /// </summary>
    public class RuleTests {

        public static IEnumerable<object[]> Seeds => Enumerable.Range(1, 12).Select(i => new object[] { i });

        [Theory]
        [MemberData(nameof(Seeds))]
        public void RoutesKeepTheRules(int seed) {
            var random = new Random(seed);
            var names = TestData.Route.Weapons.Where(_ => random.NextDouble() < 0.35).Select(w => w.Name).DefaultIfEmpty("Bolt").ToList();
            var ticks = TestData.Route.Weapons.SelectMany(w => w.Collections).SelectMany(c => c.Steps).Where(_ => random.NextDouble() < seed % 4 * 0.2).Select(s => s.Key).ToList();
            var progress = new Progress(null, ticks);
            Check(progress, names, Planner.Run(progress.Remaining(TestData.Route.Weapons, names), TestData.Route, 20));
        }

        [Fact]
        public void TheFullSetKeepsTheRules() {
            var names = TestData.Route.Weapons.Select(w => w.Name).ToList();
            Check(new Progress(), names, Planner.Run(new Progress().Remaining(TestData.Route.Weapons, names), TestData.Route, 5));
        }

        internal static void Check(Progress progress, List<string> names, Plan plan) {
            // When each step is done: (trip, 0 before it / 1 on it, position).
            var when = new Dictionary<string, (int Trip, int Phase, int Position)>();
            int position = 0;
            for (int i = 0; i < plan.Trips.Count; i++) {
                var trip = plan.Trips[i];
                Assert.NotEmpty(trip.Stops);
                foreach (var s in trip.Finish.SelectMany(p => p.Steps)) when.Add(s.Key, (i, 0, position++));
                foreach (var s in trip.Make.SelectMany(p => p.Steps)) when.Add(s.Key, (i, 0, position++));
                foreach (var stop in trip.Stops) {
                    Assert.Equal(trip.Area, TestData.Route.Places[stop.Target].Area);
                    Assert.NotEmpty(stop.Steps);
                    foreach (var s in stop.Steps) {
                        Assert.Equal(stop.Target, s.Step.Target);
                        when.Add(s.Key, (i, 1, position));
                    }
                    position++;
                }
            }
            foreach (var s in plan.AtTheEnd.SelectMany(p => p.Steps)) when.Add(s.Key, (plan.Trips.Count, 0, position++));

            // Every step left is there, once (Add throws on a second), and nothing else.
            Assert.Equal(progress.KeysLeft(TestData.Route.Weapons.Where(w => names.Contains(w.Name))).OrderBy(k => k), when.Keys.OrderBy(k => k));

            foreach (var w in TestData.Route.Weapons.Where(w => names.Contains(w.Name))) {
                var stages = w.Collections.GroupBy(c => c.Part).OrderBy(g => g.Key).Select(g => g.SelectMany(progress.StepsLeft).ToList()).Where(s => s.Count > 0).ToList();

                // A stage only opens on a later trip than the one before it was finished on.
                for (int i = 1; i < stages.Count; i++) {
                    var last = stages[i - 1].Max(s => when[s.Key]);
                    var first = stages[i].Min(s => when[s.Key]);
                    Assert.True(last.CompareTo(first) < 0, $"{w.Name}: a stage opens before the one before it is finished");
                    if (last.Phase == 1) Assert.True(last.Trip < first.Trip, $"{w.Name}: a stage opens on the trip that finishes the one before it");
                }

                foreach (var steps in stages) {
                    var byName = steps.GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.Last());
                    IEnumerable<Step> Needed(Step s) => s.Needs.Where(n => byName.ContainsKey(n.Name) && !n.Name.StartsWith("Completed ")).Select(n => byName[n.Name])
                        .Concat(steps.Where(o => s.Waits?.Any(x => o.Key == x || o.Key.StartsWith(x + ":")) == true));
                    bool Reaches(Step from, Step to, HashSet<Step> seen) => seen.Add(from) && Needed(from).Any(n => n == to || Reaches(n, to, seen));
                    foreach (var s in steps)
                        foreach (var need in Needed(s).Where(n => n != s && !Reaches(n, s, new HashSet<Step>()))) // two steps that mention each other have no order
                            Assert.True(when[need.Key].CompareTo(when[s.Key]) <= 0, $"{w.Name}: {s.Name} comes before {need.Name}, which it needs");
                }
            }
        }

        [Fact]
        public void TheRavenStaffStepsComeInOrder() {
            var names = new[] { "Nevermore" };
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, names), TestData.Route, 20);
            var order = plan.Trips.SelectMany(t => t.Finish.Concat(t.Make).SelectMany(p => p.Steps).Concat(t.Stops.SelectMany(s => s.Steps.Select(x => x.Step)))).Concat(plan.AtTheEnd.SelectMany(p => p.Steps)).Select(s => s.Name).ToList();
            int At(string name) {
                int i = order.IndexOf(name);
                Assert.True(i >= 0, name + " is missing");
                return i;
            }
            Assert.True(At("The Hatching") < At("Prepare Raven"));
            Assert.True(At("Prepare Raven") < At("Primed Raven"));
            Assert.True(At("Primed Raven") < At("Combine Raven and Spirit"));
        }

        [Fact]
        public void EssencesAreCaughtInACraftedJarBeforeTheyAreDistilled() {
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, new[] { "Frostfang" }), TestData.Route, 20);
            var order = plan.Trips.SelectMany(t => t.Finish.Concat(t.Make).SelectMany(p => p.Steps).Concat(t.Stops.SelectMany(s => s.Steps.Select(x => x.Step)))).Select(s => s.Name).ToList();
            foreach (var (jar, dragon) in new[] { ("Destroyer", "Primordus"), ("Corrupted", "Jormag"), ("Evergreen", "Mordremoth"), ("Crystal", "Kralkatorrik"), ("Vile", "Zhaitan") }) {
                int made = order.IndexOf($"{jar} Jar"), filled = order.IndexOf($"Essence of {dragon}"), distilled = order.IndexOf($"Distilled Essence of {dragon}");
                Assert.True(made >= 0 && made < filled && filled < distilled, $"{dragon}: jar {made}, essence {filled}, distilled {distilled}");
            }
        }

        [Fact]
        public void TheTigersAreTrackedEntryByEntry() {
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, new[] { "Chuka and Champawat" }), TestData.Route, 20);
            var stops = plan.Trips.SelectMany(t => t.Stops).Select(s => s.Steps.Select(x => x.Step.Name).ToList()).ToList();
            int At(string name) => stops.FindIndex(s => s.Contains(name));
            Assert.True(At("Hunter's Journal") >= 0);
            Assert.True(At("Hunter's Journal") < At("Hunter's Journal: Entry 1"));
            for (int i = 2; i <= 19; i++) Assert.True(At($"Hunter's Journal: Entry {i - 1}") <= At($"Hunter's Journal: Entry {i}"), $"entry {i} comes too early");
            for (int i = 1; i <= 15; i++) Assert.True(At("Naturalist's Journal") < At($"Naturalist's Journal: Entry {i}"), $"entry {i} comes before the book");
            Assert.True(At("Naturalist's Journal: Entry 8") < At("Naturalist's Journal: Entry 9"));
        }

        [Theory]
        [InlineData("Quip", "Prank Knut", "Confetti Pouch")]
        [InlineData("Quip", "Prank Tequatl", "Trickster's Cream Pie")]
        [InlineData("HOPE", "Beetle Juice", "M-PEC")]
        [InlineData("HOPE", "Alkaline Solution", "Nuhoch Saliva")]
        [InlineData("The Bifrost", "The Jotun Star", "The Theign Star Fragment")]
        [InlineData("The Minstrel", "Ode to Ascalon", "Learn the Minstrel's Song")]
        public void WhatTheWikiOnlyMentionsIsNeededToo(string weapon, string step, string need) =>
            Assert.Contains(TestData.Route.Weapons.Single(w => w.Name == weapon).Collections.SelectMany(c => c.Steps).Single(s => s.Name == step).Needs, n => n.Name == need);

        [Theory]
        [InlineData("Kamohoali'i Kotaki", "Sawtooth Shark Tooth", "Southsun Cove")]
        [InlineData("Kamohoali'i Kotaki", "Freshwater Shark Tooth", "Kessex Hills")]
        [InlineData("Frostfang", "Gendarran Living Ice", "Gendarran Fields")]
        [InlineData("Chuka and Champawat", "Hunter's Journal: Entry 4", "Caledon Forest")]
        [InlineData("Chuka and Champawat", "Hunter's Journal: Entry 13", "Diessa Plateau")]
        [InlineData("Bolt", "Bottle of Oola Energy", "Metrica Province")]
        [InlineData("Howler", "Chicken Pelt", "Queensdale")]
        public void AStepIsOnItsOwnMapEvenIfAnotherHasTheSameEnemy(string weapon, string step, string map) =>
            Assert.Equal(map, TestData.Route.Places[TestData.Weapon(weapon).Collections.SelectMany(c => c.Steps).Single(s => s.Name == step).Target].Area);

        // Done on two maps, or the note names a map for another reason.
        private static readonly HashSet<string> OtherMapsToo = new() {
            "Love of Shinies", "True Love of the Dwarves", // fetched on one map, brought to another
            "Watered with Oasis Water", "Watered with Pure Grove Water", "Watered with Ancient Waters of Hope", "Watered with Mineral Water", // the same: the garden is the last stop
            "Hunter's Journal: Entry 2", "Hunter's Journal: Entry 6", "Hunter's Journal: Entry 11", "Naturalist's Journal: Entry 2", // tracks to the next map
            "Notes on Heat Stone Usage", // its recipe
            "Moa Egg Omelet", "Salamander Drake Broodmother Scale", // on several maps
            "Agonized Ooze", // the fractal lobby
            "Ice of the Air", // on either of two maps
            // Found elsewhere, as their own stops say, and given to the skyscale in Sun's Refuge.
            "Masticated Tasty Dried Cat's Paw", "Masticated Tasty Dried Bark", "Masticated Tasty Dried Eel", "Masticated Tasty Dried Hoof",
            "Used Hardy Ball", "Used Bird Whistle", "Used Heavy-Duty Dolyak Blanket",
            "Tasty Dried Cat's Paw", "Tasty Dried Bark", "Tasty Dried Eel", "Tasty Dried Hoof", // in front of the gate to the next map
        };

        [Fact]
        public void NoStopIsOnAnotherMapThanItsNoteSays() {
            var wrong =
                from step in TestData.Route.Weapons.SelectMany(w => w.Collections).SelectMany(c => c.Steps)
                where step.Target != null && !OtherMapsToo.Contains(step.Name)
                let area = TestData.Route.Places[step.Target].Area
                let named = TestData.Route.MapIds.Keys.Where(TestData.Notes[step.Key].Text.Contains).ToList()
                where named.Count > 0 && !named.Contains(area)
                select $"{step.Name}: the stop is in {area}, the note says {string.Join(", ", named)}";
            Assert.Empty(wrong);
        }

        [Theory]
        [InlineData("The Dreamer", "Black Pearl", "Cursed Shore", "Quaggan Love")]
        [InlineData("The Dreamer", "Shiny Orb", "Cursed Shore", "Love of Shinies")]
        [InlineData("The Dreamer", "Stein of Ancient Deldrimor Ale", "Dredgehaunt Cliffs", "True Love of the Dwarves")]
        [InlineData("The Dreamer", "Red Iris Flower", "Fractals of the Mists", "Love of an Ascalonian Girl")]
        [InlineData("Nevermore", "Red Iris Flower", "Fractals of the Mists", "Bring the Red Iris Flower to Rest")]
        [InlineData("Incinerator", "Mordrem Thrasher Gas Bladder", "The Silverwastes", "Unstable Miasma")]
        [InlineData("Kudzu", "Tequatl's Bone Meal", "Sparkfly Fen", "Fertilized with Tequatl's Bone Meal")]
        [InlineData("Kudzu", "Water Bucket", "Gendarran Fields", "Bucket of Oasis Water")]
        [InlineData("Kudzu", "Bucket of Oasis Water", "Dry Top", "Watered with Oasis Water")]
        public void WhatYouHandInIsFetchedOnAnEarlierStop(string weapon, string item, string map, string step) {
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, new[] { weapon }), TestData.Route, 20);
            var stops = plan.Trips.SelectMany(t => t.Stops.Select(s => (t.Area, Stop: s))).ToList();
            // In the same stage: Kudzu has a Red Iris Flower in more than one.
            var user = TestData.Weapon(weapon).Collections.SelectMany(c => c.Steps).Single(s => s.Name == step);
            var fetch = TestData.Weapon(weapon).Collections.Single(c => c.Steps.Contains(user)).Steps.Single(s => s.Name == item);
            int fetched = stops.FindIndex(s => s.Stop.Steps.Any(x => x.Step.Key == fetch.Key)), used = stops.FindIndex(s => s.Stop.Steps.Any(x => x.Step.Key == user.Key));
            Assert.True(fetched >= 0 && fetched < used, $"{item} is fetched at stop {fetched}, used at {used}");
            Assert.Equal(map, stops[fetched].Area);
            Assert.Contains(stops[used].Stop.Bring, b => b.Name == item);
        }

        [Fact]
        public void AStopToFetchSomethingGoesWithTheStepItIsFor() {
            var dreamer = TestData.Weapon("The Dreamer").Collections.Single(c => c.Steps.Any(s => s.Name == "Quaggan Love"));
            var pearl = dreamer.Steps.Single(s => s.Name == "Black Pearl");
            var love = dreamer.Steps.Single(s => s.Name == "Quaggan Love");
            Assert.Contains(pearl, new Progress().StepsLeft(dreamer));
            Assert.DoesNotContain(pearl, new Progress(ticks: new[] { love.Key }).StepsLeft(dreamer));
            Assert.DoesNotContain(pearl, new Progress(ticks: new[] { pearl.Key }).StepsLeft(dreamer));
        }

        [Theory]
        [InlineData("The Flameseeker Prophecies", "The Breachmaker", "Twilight", "Scarlet's Demise")]
        [InlineData("The Flameseeker Prophecies", "The Breachmaker", "Bolt", "Ley-Line Overcharged Quartz")]
        [InlineData("The Predator", "Mai Trin Airship Weapons Manual", "HOPE", "Aetherized Capacitor")]
        [InlineData("Meteorlogicus", "Underworld Dominance", "The Moot", "Dance for Grenth")]
        [InlineData("HOPE", "Ley-Line Crystal Charge", "Astralaria", "Ley-Line Hub Energy")]
        public void OnePlaceIsOneStopWhateverItIsCalled(string weapon, string step, string otherWeapon, string otherStep) {
            string At(string w, string s) => TestData.Weapon(w).Collections.SelectMany(c => c.Steps).Single(x => x.Name == s).Target;
            Assert.Equal(At(weapon, step), At(otherWeapon, otherStep));
        }

        [Fact]
        public void TheBreachmakerIsExaminedForBothWeaponsAtOnce() {
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, new[] { "The Flameseeker Prophecies", "Twilight" }), TestData.Route, 20);
            var stop = Assert.Single(plan.Trips.SelectMany(t => t.Stops), s => s.Target.Contains("Breachmaker"));
            Assert.Equal(new[] { "Scarlet's Demise", "The Breachmaker" }, stop.Steps.Select(x => x.Step.Name).OrderBy(n => n));
        }

        [Fact]
        public void ARecipeYouBuyIsStillACraft() {
            foreach (var s in TestData.Route.Weapons.SelectMany(w => w.Collections).SelectMany(c => c.Steps).Where(s => s.Verb == "Buy"))
                Assert.DoesNotContain("the recipe", TestData.Notes[s.Key].Text, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void APlanCanBeCancelled() {
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();
            var input = new Progress().Remaining(TestData.Route.Weapons, new[] { "Bolt" });
            Assert.Throws<OperationCanceledException>(() => Planner.Run(input, TestData.Route, cancel: cancel.Token));
        }
    }
}
