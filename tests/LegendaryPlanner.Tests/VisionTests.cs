using System;
using System.Collections.Generic;
using System.Linq;
using LegendaryPlanner.Core;
using Xunit;

namespace LegendaryPlanner.Tests {

    /// <summary>The accessory Vision: what the account shows, what the player switches off, and the route.</summary>
    public class VisionTests {
        private static readonly Weapon Vision = TestData.Weapon(VisionData.Name);
        private static readonly string[] OnlyVision = { VisionData.Name };
        private static readonly AchievementProgress Skyscale = new() { Id = 4745, Done = true };

        private static Progress With(IEnumerable<AchievementProgress> account = null, IEnumerable<string> ticks = null, params string[] off) => new(account, ticks, TestData.Route.Vision, off);
        private static GroupState State(Progress progress, string group) => progress.Vision(Vision).Groups.Single(g => g.Group.Id == group).State;
        private static List<Step> Left(Progress progress) => Vision.Collections.SelectMany(progress.StepsLeft).ToList();

        [Fact]
        public void WithASkyscaleAndRiftRepairNeitherIsInTheRoute() {
            Assert.Contains(Left(With()), s => s.Groups?.Contains("skyscale") == true);
            var both = With(new[] { Skyscale, AchievementProgress.OfMastery(VisionData.SkyscaleMastery, 1) });
            Assert.Equal((GroupState.Done, GroupState.Done), (State(both, "skyscale"), State(both, "rift")));
            Assert.DoesNotContain(Left(both), s => s.Groups?.All(g => g is "skyscale" or "rift") == true);
            Assert.Contains(Left(both), s => s.Name.StartsWith("Vision of Landscapes")); // the rifts themselves are still there
        }

        [Theory]
        [InlineData(0, GroupState.InRoute)] // the level before it
        [InlineData(1, GroupState.Done)]
        [InlineData(5, GroupState.Done)]
        public void RiftRepairIsTheSecondLevelOfItsMastery(int level, GroupState expected) =>
            Assert.Equal(expected, State(With(new[] { Skyscale, AchievementProgress.OfMastery(VisionData.SkyscaleMastery, level) }), "rift"));

        [Fact]
        public void EveryPrerequisiteCanBeSwitchedOff() {
            foreach (var g in TestData.Route.Vision.Groups.Where(g => g.Name != null)) {
                var off = With(null, null, g.Id);
                Assert.Equal(GroupState.LeftOut, State(off, g.Id));
                Assert.True(Left(off).Count < Left(With()).Count, g.Id);
                Assert.DoesNotContain(Left(off), s => s.Groups?.All(x => x == g.Id) == true);
                Assert.False(string.IsNullOrEmpty(g.Without));
            }
        }

        [Fact]
        public void AnyTwentyInsightsWillDo() {
            var insights = Vision.Collections.Single(c => c.Any != null);
            Assert.Equal(24, insights.Steps.Count);
            Assert.Equal(20, With().StepsLeft(insights).Count);
            var ticks = insights.Steps.Skip(18).Select(s => s.Key).ToList();
            Assert.Equal(14, With(null, ticks).StepsLeft(insights).Count);
            Assert.Empty(With(new[] { new AchievementProgress { Id = insights.AchievementId, Done = true } }).StepsLeft(insights));
            Assert.Equal(7, With(new[] { new AchievementProgress { Id = insights.AchievementId, Current = 7 } }).Vision(Vision).Insights.Done);
        }

        [Fact]
        public void EverythingAStepWaitsForExists() {
            var steps = Vision.Collections.SelectMany(c => c.Steps).ToList();
            var known = new HashSet<string>(steps.Select(s => s.Key).Concat(Vision.Collections.Select(c => c.AchievementId.ToString())));
            Assert.All(steps.Where(s => s.Waits != null).SelectMany(s => s.Waits), w => Assert.Contains(w, known));
            var groups = TestData.Route.Vision.Groups.Select(g => g.Id).ToList();
            Assert.All(steps.Where(s => s.Groups != null).SelectMany(s => s.Groups), g => Assert.Contains(g, groups));
            Assert.All(TestData.Route.Vision.Groups.SelectMany(g => g.Steps).Concat(TestData.Route.Vision.Counted.Select(c => c.Step)), k => Assert.Contains(k, known));
        }

        [Fact]
        public void TheRouteStartsWithWhatTakesDaysAndEndsAtTheInsights() {
            var plan = Planner.Shortest(With().Remaining(TestData.Route.Weapons, OnlyVision), TestData.Route, 50);
            Assert.Contains(plan.Trips[0].Stops, s => s.Target == "Yasna");
            Assert.Empty(plan.Trips.SelectMany(t => t.Unlock)); // Hobbs unlocks nothing for it
            var order = plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Steps).ToList();
            int insight = order.FindIndex(s => s.Stage.Part == 2), last = order.FindLastIndex(s => s.Stage.Part == 1);
            Assert.True(last < insight);
            Assert.Equal("Vision", Assert.Single(plan.AtTheEnd).Steps.Single().Name);
        }

        [Fact]
        public void WhatIsFetchedIsForTheSameCollection() {
            var plan = Planner.Run(With().Remaining(TestData.Route.Weapons, OnlyVision), TestData.Route, 2);
            var fetched = plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Fetches).ToList();
            Assert.NotEmpty(fetched);
            Assert.All(fetched, f => Assert.Equal(f.Step.For.Count, f.UsedFor.Count)); // "step 5" is in many collections
        }

        [Theory]
        [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)]
        public void RoutesKeepTheRulesWhateverIsDoneOrSwitchedOff(int seed) {
            var random = new Random(seed);
            var weapons = TestData.Route.Weapons.Where(w => w == Vision || random.NextDouble() < 0.1).ToList();
            var names = weapons.Select(w => w.Name).ToList();
            var ticks = weapons.SelectMany(w => w.Collections).SelectMany(c => c.Steps).Where(_ => random.NextDouble() < seed * 0.08).Select(s => s.Key).ToList();
            var account = Vision.Collections.Where(_ => random.NextDouble() < 0.15).Select(c => new AchievementProgress { Id = c.AchievementId, Done = true }).ToList();
            var off = TestData.Route.Vision.Groups.Where(_ => random.NextDouble() < 0.25).Select(g => g.Id).ToArray();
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
