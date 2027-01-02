using System;
using System.Collections.Generic;
using System.Linq;
using LegendaryPlanner.Core;
using Xunit;

namespace LegendaryPlanner.Tests {

    /// <summary>The accessories: what the account shows, what the player switches off, and the routes.</summary>
    public class AccessoryTests {
        private const int SkyscaleTrack = 21, GlidingTrack = 8, AncientMagicsTrack = 13, FractalTrack = 5;
        private static readonly Accessory Vision = TestData.Accessory("Vision"), Aurora = TestData.Accessory("Aurora"), Infinitum = TestData.Accessory("Ad Infinitum");
        private static readonly AchievementProgress Skyscale = Done(4745);

        private static AchievementProgress Done(int id) => new() { Id = id, Done = true };
        private static Progress With(IEnumerable<AchievementProgress> account = null, IEnumerable<string> ticks = null, params string[] off) => new(account, ticks, TestData.Route.Accessories, off);
        private static GroupState State(Progress progress, string group) => TestData.Route.Accessories.SelectMany(a => progress.StatusOf(a).Groups).Single(g => g.Group.Id == group).State;
        private static List<Step> Left(Progress progress, Accessory accessory) => accessory.Route.Collections.SelectMany(progress.StepsLeft).ToList();
        private static PlanInput Input(Progress progress, params Accessory[] chosen) => progress.Remaining(TestData.Route.Weapons, chosen.Select(a => a.Name).ToList());

        public static IEnumerable<object[]> Names => TestData.Route.Accessories.Select(a => new object[] { a.Name });

        // ── Vision ───────────────────────────────────────────────────────────

        [Fact]
        public void WithASkyscaleAndRiftRepairNeitherIsInTheRoute() {
            Assert.Contains(Left(With(), Vision), s => s.Groups?.Contains("skyscale") == true);
            var both = With(new[] { Skyscale, AchievementProgress.OfMastery(SkyscaleTrack, 1) });
            Assert.Equal((GroupState.Done, GroupState.Done), (State(both, "skyscale"), State(both, "rift")));
            Assert.DoesNotContain(Left(both, Vision), s => s.Groups?.All(g => g is "skyscale" or "rift") == true);
            Assert.Contains(Left(both, Vision), s => s.Name.StartsWith("Vision of Landscapes")); // the rifts themselves are still there
        }

        [Theory]
        [InlineData(0, GroupState.InRoute)] // the level before it
        [InlineData(1, GroupState.Done)]
        [InlineData(5, GroupState.Done)]
        public void RiftRepairIsTheSecondLevelOfItsMastery(int level, GroupState expected) =>
            Assert.Equal(expected, State(With(new[] { Skyscale, AchievementProgress.OfMastery(SkyscaleTrack, level) }), "rift"));

        [Fact]
        public void AnyTwentyInsightsWillDo() {
            var insights = Vision.Route.Collections.Single(c => c.Any != null);
            Assert.Equal(24, insights.Steps.Count);
            Assert.Equal(20, With().StepsLeft(insights).Count);
            var ticks = insights.Steps.Skip(18).Select(s => s.Key).ToList();
            Assert.Equal(14, With(null, ticks).StepsLeft(insights).Count);
            Assert.Empty(With(new[] { Done(insights.AchievementId) }).StepsLeft(insights));
            Assert.Equal(7, With(new[] { new AchievementProgress { Id = insights.AchievementId, Current = 7 } }).StatusOf(Vision).Insights.Value.Done);
        }

        [Fact]
        public void VisionStartsWithWhatTakesDays() {
            var plan = Planner.Shortest(Input(With(), Vision), TestData.Route, 50);
            Assert.Contains(plan.Trips[0].Stops, s => s.Target == "Yasna");
        }

        // ── Aurora ───────────────────────────────────────────────────────────

        [Theory]
        [InlineData(3, GroupState.InRoute)]
        [InlineData(4, GroupState.Done)]
        public void TheMasteriesOfAuroraAreTheFifthLevels(int level, GroupState expected) {
            var progress = With(new[] { AchievementProgress.OfMastery(GlidingTrack, level), AchievementProgress.OfMastery(AncientMagicsTrack, level) });
            Assert.Equal((expected, expected), (State(progress, "gliding"), State(progress, "magics")));
        }

        [Fact]
        public void WithTheSeedTheScavengerHuntsAreDone() {
            var progress = With(new[] { new AchievementProgress { Id = 3522, Bits = new List<int> { 0 } } });
            Assert.All(new[] { "journals", "tokens", "cin", "zinn" }, g => Assert.Equal(GroupState.Done, State(progress, g)));
            Assert.DoesNotContain(Left(progress, Aurora), s => s.Bit == "gleam");
            Assert.Contains(Left(progress, Aurora), s => s.Key == "3500:0");
        }

        [Fact]
        public void AnEpisodesAchievementCountsUntilItsCollectionIsOpen() {
            var mastery = Done(3050);
            Assert.DoesNotContain(Left(With(new[] { mastery }), Aurora), s => s.Key == "3500:0");
            // Open and not ticked off there: the skin hasn't been unlocked yet.
            Assert.Contains(Left(With(new[] { mastery, new AchievementProgress { Id = 3500, Unlocked = true } }), Aurora), s => s.Key == "3500:0");
        }

        [Fact]
        public void TheTrophiesComeAfterTheSeedAndTheElixirOnTheSameTrip() {
            var plan = Planner.Shortest(Input(With(), Aurora), TestData.Route, 50);
            int Trip(string key) => plan.Trips.FindIndex(t => t.Keys.Contains(key));
            int seed = Trip("3522:0");
            Assert.True(seed > 0);
            foreach (int id in new[] { 3071, 3075, 3060, 3129, 3383, 3429 })
                Assert.All(Aurora.Route.Collections.Single(c => c.AchievementId == id).Steps, s => Assert.True(Trip(s.Key) < seed, s.Key));
            foreach (int id in new[] { 3500, 3529, 3499, 3491, 3547, 3495 })
                Assert.All(Aurora.Route.Collections.Single(c => c.AchievementId == id).Steps.Where(s => s.Target != null), s => Assert.True(Trip(s.Key) >= seed, s.Key));
            Assert.Equal(Trip("3499:elixir"), Trip("3499:13")); // it is gone after the daily reset
            Assert.True(Trip("3522:gifts") <= Trip("3547:1")); // not sold any more once the last map collection is done
        }

        // ── Ad Infinitum ─────────────────────────────────────────────────────

        [Theory]
        [InlineData(0, GroupState.InRoute)] // Follows Advice only
        [InlineData(1, GroupState.Done)]
        public void AgonyChannelerIsTheSecondLevelOfItsMastery(int level, GroupState expected) =>
            Assert.Equal(expected, State(With(new[] { AchievementProgress.OfMastery(FractalTrack, level) }), "mastery"));

        [Theory]
        [InlineData(0, 5)] [InlineData(19, 5)] [InlineData(20, 4)] [InlineData(50, 1)] [InlineData(89, 1)] [InlineData(90, 0)] [InlineData(100, 0)]
        public void TheFractalLevelsReachedAreDone(int level, int left) {
            var progress = With(AchievementProgress.OfFractalLevel(level));
            Assert.Equal(left, progress.StatusOf(Infinitum).Groups.Single(g => g.Group.Id == "level").Left);
            Assert.Equal(left == 0 ? GroupState.Done : GroupState.InRoute, State(progress, "level"));
        }

        [Fact]
        public void EachBackpackIsCraftedShownAndOnlyThenSalvaged() {
            var plan = Planner.Shortest(Input(With(), Infinitum), TestData.Route, 50);
            int Stop(string key) => plan.Trips.FindIndex(t => t.Stops.Any(s => s.Steps.Any(x => x.Key == key)));
            int Before(string key) => plan.Trips.FindIndex(t => t.Finish.Concat(t.Make).Any(p => p.Steps.Any(x => x.Key == key)));
            foreach (int id in new[] { 2557, 2368 }) {
                Assert.InRange(Before($"{id}:craft"), 0, Stop($"{id}:kelvei"));
                Assert.True(Before($"{id}:salvage") > Stop($"{id}:kelvei"), $"{id}");
                Assert.InRange(Before($"{id}:salvage"), 0, Stop($"{id}:10"));
            }
            Assert.InRange(Before("2295:craft"), 0, Stop("2295:12"));
            Assert.DoesNotContain(Left(With(), Infinitum), s => s.Verb == "Salvage" && s.Name.Contains("Unbound"));
        }

        [Fact]
        public void AnOpenCollectionMeansTheBackpackBeforeItWasMade() {
            var progress = With(new[] { Done(2351), new AchievementProgress { Id = 2557, Unlocked = true } });
            Assert.DoesNotContain(Left(progress, Infinitum), s => s.Key is "2557:craft" or "2557:kelvei");
            Assert.Contains(Left(progress, Infinitum), s => s.Key == "2368:craft");
            // The last collection starts with its book, so with that the precursor is behind you.
            Assert.Equal(GroupState.Done, State(With(null, new[] { "2295:12" }), "precursor"));
        }

        // ── Each of them ─────────────────────────────────────────────────────

        [Theory, MemberData(nameof(Names))]
        public void OnceItIsMadeNothingIsNeeded(string name) {
            var accessory = TestData.Accessory(name);
            var progress = With(new[] { Done(accessory.Made) });
            Assert.Empty(Left(progress, accessory));
            var status = progress.StatusOf(accessory);
            Assert.True(status.IsDone);
            Assert.Empty(status.Gates);
            Assert.All(status.Groups, g => Assert.Equal(GroupState.Done, g.State));
            Assert.All(TestData.Route.Accessories.Where(a => a != accessory), a => Assert.NotEmpty(Left(progress, a)));
        }

        [Theory, MemberData(nameof(Names))]
        public void EveryPrerequisiteCanBeSwitchedOff(string name) {
            var accessory = TestData.Accessory(name);
            foreach (var g in accessory.Groups.Where(g => g.Name != null)) {
                var off = With(null, null, g.Id);
                Assert.Equal(GroupState.LeftOut, State(off, g.Id));
                Assert.True(Left(off, accessory).Count < Left(With(), accessory).Count, g.Id);
                Assert.DoesNotContain(Left(off, accessory), s => s.Groups?.All(x => x == g.Id) == true);
                Assert.False(string.IsNullOrEmpty(g.Without));
            }
        }

        [Theory, MemberData(nameof(Names))]
        public void EverythingItNamesExists(string name) {
            var accessory = TestData.Accessory(name);
            var steps = accessory.Route.Collections.SelectMany(c => c.Steps).ToList();
            var known = new HashSet<string>(steps.Select(s => s.Key).Concat(accessory.Route.Collections.Select(c => c.AchievementId.ToString())));
            Assert.All(steps.Where(s => s.Waits != null).SelectMany(s => s.Waits), w => Assert.Contains(w, known));
            var groups = accessory.Groups.Select(g => g.Id).ToList();
            Assert.All(steps.Where(s => s.Groups != null).SelectMany(s => s.Groups), g => Assert.Contains(g, groups));
            Assert.All(accessory.Groups.SelectMany(g => g.Steps).Concat(accessory.Counted.Select(c => c.Step)).Concat(accessory.Gates.Where(g => g.Steps != null).SelectMany(g => g.Steps)), k => Assert.Contains(k, known));
            Assert.All(new[] { accessory.Text.Intro, accessory.Text.Second, accessory.Text.Materials }, t => Assert.False(string.IsNullOrEmpty(t)));
            Assert.Equal(accessory.Counted.Count == 0, string.IsNullOrEmpty(accessory.Text.Counted));
            Assert.True(accessory.Text.SecondText != null || accessory.Route.Collections.Any(c => c.Any != null));
            Assert.NotEqual(0, accessory.Made);
        }

        [Theory, MemberData(nameof(Names))]
        public void TheStagesComeInOrderAndThenTheMysticForge(string name) {
            var plan = Planner.Shortest(Input(With(), TestData.Accessory(name)), TestData.Route, 50);
            Assert.Empty(plan.Trips.SelectMany(t => t.Unlock)); // Hobbs unlocks nothing for it
            var order = plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Steps).ToList();
            Assert.Equal(order.OrderBy(s => s.Stage.Part).Select(s => s.Key), order.Select(s => s.Key));
            Assert.Equal(name, Assert.Single(plan.AtTheEnd).Steps.Single().Name);
        }

        [Theory, MemberData(nameof(Names))]
        public void WhatIsFetchedIsForTheSameCollection(string name) {
            var plan = Planner.Run(Input(With(), TestData.Accessory(name)), TestData.Route, 2);
            var fetched = plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Fetches).ToList();
            Assert.NotEmpty(fetched);
            Assert.All(fetched, f => Assert.Equal(f.Step.For.Count, f.UsedFor.Count)); // "step 5" is in many collections
        }

        [Theory]
        [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)] [InlineData(9)]
        public void RoutesKeepTheRulesWhateverIsDoneOrSwitchedOff(int seed) {
            var random = new Random(seed);
            // All but one of them, or all.
            var chosen = TestData.Route.Accessories.Where((_, i) => seed % 4 != i).ToList();
            var weapons = TestData.Route.Weapons.Where(w => chosen.Any(a => a.Route == w) || (!w.IsAccessory && random.NextDouble() < 0.1)).ToList();
            var names = weapons.Select(w => w.Name).ToList();
            var ticks = weapons.SelectMany(w => w.Collections).SelectMany(c => c.Steps).Where(_ => random.NextDouble() < seed * 0.08).Select(s => s.Key).ToList();
            var account = chosen.SelectMany(a => a.Route.Collections.Where(c => c.AchievementId != a.Made)).Where(_ => random.NextDouble() < 0.15).Select(c => Done(c.AchievementId)).ToList();
            var off = chosen.SelectMany(a => a.Groups).Where(_ => random.NextDouble() < 0.25).Select(g => g.Id).ToArray();
            var progress = With(account, ticks, off);
            var plan = Planner.Shortest(progress.Remaining(TestData.Route.Weapons, names), TestData.Route, 20);
            RuleTests.Check(progress, names, plan);

            // Going on with it gives the same order without what was finished since.
            foreach (string key in plan.Trips.Take(5).SelectMany(t => t.Keys)) ticks.Add(key);
            progress = With(account, ticks, off);
            var after = Planner.Continue(progress.Remaining(TestData.Route.Weapons, names), TestData.Route, plan.Order);
            Assert.NotNull(after);
            RuleTests.Check(progress, names, after);
            List<string> Order(Plan p) => p.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Steps).Select(s => s.Key).ToList();
            var left = progress.KeysLeft(weapons);
            Assert.Equal(Order(plan).Where(left.Contains), Order(after));
        }
    }
}
