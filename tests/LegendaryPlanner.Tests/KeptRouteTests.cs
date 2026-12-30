using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LegendaryPlanner.Core;
using Xunit;

namespace LegendaryPlanner.Tests {

    /// <summary>Finishing steps only takes them out of the route.</summary>
    public class KeptRouteTests {
        private static List<string> Stops(Plan plan) => plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Steps).Select(s => s.Key).ToList();
        private static PlanInput Left(IEnumerable<string> ticks, ICollection<string> names) => new Progress(null, ticks).Remaining(TestData.Route.Weapons, names);

        [Theory]
        [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)]
        public void WhatIsLeftKeepsItsOrder(int seed) {
            var random = new Random(seed);
            var names = TestData.Route.Weapons.Where(_ => random.NextDouble() < 0.4).Select(w => w.Name).DefaultIfEmpty("Bolt").ToList();
            var plan = Planner.Run(Left(new string[0], names), TestData.Route, 20);
            var ticks = new HashSet<string>();
            // Trips from the top, mostly, with parts of a few others: what somebody does who follows the route.
            for (int round = 0; round < 6; round++) {
                var before = Planner.Continue(Left(ticks, names), TestData.Route, plan.Order);
                Assert.NotNull(before);
                if (before.Trips.Count < 4) break;
                foreach (string key in before.Trips.Take(1 + random.Next(3)).SelectMany(t => t.Keys)) ticks.Add(key);
                foreach (string key in before.Trips.Skip(3).SelectMany(t => t.Stops).SelectMany(s => s.Steps).Select(s => s.Key).Where(_ => random.NextDouble() < 0.05)) ticks.Add(key);

                var after = Planner.Continue(Left(ticks, names), TestData.Route, plan.Order);
                Assert.NotNull(after);
                var left = new Progress(null, ticks).KeysLeft(TestData.Route.Weapons);
                Assert.Equal(Stops(before).Where(left.Contains), Stops(after));
                Assert.True(after.Trips.Count <= before.Trips.Count);
                RuleTests.Check(new Progress(null, ticks), names, after);
            }
        }

        [Theory]
        [InlineData(0)] [InlineData(2)] [InlineData(5)] [InlineData(15)] [InlineData(40)] [InlineData(80)]
        public void AShorterRouteIsFoundAnywhereAlongTheWay(int finished) {
            // The website's search, which cares about stops first, leaves trips to save.
            var names = TestData.Route.Weapons.Select(w => w.Name).Take(20).ToList();
            var order = Planner.Run(Left(new string[0], names), TestData.Route, 100).Order;
            var ticks = Planner.Continue(Left(new string[0], names), TestData.Route, order).Trips.Take(finished).SelectMany(t => t.Keys).ToList();
            var kept = Planner.Continue(Left(ticks, names), TestData.Route, order);
            var shorter = Planner.Shortest(Left(ticks, names), TestData.Route, 2000, kept.Summary.Trips, kept.Summary.Stops);
            Assert.NotNull(shorter);
            Assert.True(shorter.Summary.Trips < kept.Summary.Trips, $"{shorter.Summary.Trips} trips instead of {kept.Summary.Trips}");
            Assert.True(shorter.Summary.Stops <= kept.Summary.Stops, $"{shorter.Summary.Stops} stops instead of {kept.Summary.Stops}");
            RuleTests.Check(new Progress(null, ticks), names, shorter);
        }

        [Fact]
        public void NothingIsFoundWithinImpossibleLimits() {
            Assert.Null(Planner.Shortest(Left(new string[0], new[] { "Bolt" }), TestData.Route, 20, mostTrips: 1));
            Assert.Null(Planner.Shortest(Left(new string[0], new[] { "Bolt" }), TestData.Route, 20, mostStops: 1));
        }

        [Fact]
        public void AnUnfinishedMapStaysNext() {
            var names = new[] { "Bolt", "Frostfang", "HOPE", "Kudzu" };
            var plan = Planner.Run(Left(new string[0], names), TestData.Route, 20);
            int i = plan.Trips.FindIndex(t => t.Stops.Count > 2);
            var done = plan.Trips.Take(i).SelectMany(t => t.Keys).Concat(plan.Trips[i].Finish.Concat(plan.Trips[i].Make).SelectMany(p => p.Steps).Select(s => s.Key)).Concat(plan.Trips[i].Stops[0].Steps.Select(s => s.Key)).ToList();
            var after = Planner.Continue(Left(done, names), TestData.Route, plan.Order);
            Assert.Equal(plan.Trips[i].Area, after.Trips[0].Area);
            Assert.Equal(plan.Trips[i].Stops.Skip(1).Select(s => s.Target), after.Trips[0].Stops.Take(plan.Trips[i].Stops.Count - 1).Select(s => s.Target));
            Assert.Equal(i, after.Trips[0].Number);
        }

        [Fact]
        public void AStepThatIsUntickedGoesBackToItsPlace() {
            var names = new[] { "Bolt", "Howler" };
            var plan = Planner.Run(Left(new string[0], names), TestData.Route, 20);
            var same = Planner.Continue(Left(new string[0], names), TestData.Route, plan.Order);
            var step = plan.Trips[2].Stops[0].Steps[0].Key;
            Assert.DoesNotContain(step, Stops(Planner.Continue(Left(new[] { step }, names), TestData.Route, plan.Order)));
            Assert.Equal(Stops(same), Stops(Planner.Continue(Left(new string[0], names), TestData.Route, plan.Order)));
        }

        [Fact]
        public void ARouteThatNoLongerFitsIsNotKept() {
            var names = new[] { "Nevermore", "Bolt" };
            var plan = Planner.Run(Left(new string[0], names), TestData.Route, 20);
            Assert.Null(Planner.Continue(Left(new string[0], new[] { "Nevermore", "Howler" }), TestData.Route, plan.Order)); // steps it doesn't have
            plan.Order.Trips.Reverse();
            Assert.Null(Planner.Continue(Left(new string[0], names), TestData.Route, plan.Order)); // later stages first
            plan.Order.Trips.Reverse();
            plan.Order.Trips[0][0].Target = "Somewhere else";
            Assert.Null(Planner.Continue(Left(new string[0], names), TestData.Route, plan.Order)); // the step moved in newer data
        }

        [Fact]
        public void TheRouteIsReadBackFromItsFile() {
            string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            try {
                var plan = Planner.Run(Left(new string[0], new[] { "Bolt" }), TestData.Route, 5);
                new SavedState { Route = plan.Order }.Save(file);
                var read = SavedState.Load(file).Route;
                Assert.Equal(plan.Order.Weapons, read.Weapons);
                Assert.Equal(Stops(Planner.Continue(Left(new string[0], new[] { "Bolt" }), TestData.Route, plan.Order)), Stops(Planner.Continue(Left(new string[0], new[] { "Bolt" }), TestData.Route, read)));
                File.WriteAllText(file, "{\"Weapons\":[\"Bolt\"],\"Route\":{\"Weapons\":[\"Bolt\"],\"Trips\":[null]}}");
                Assert.Null(SavedState.Load(file).Route);
                Assert.Contains("Bolt", SavedState.Load(file).Weapons);
                File.WriteAllText(file, "{\"Weapons\":[\"Bolt\"]}"); // from before there was one
                Assert.Null(SavedState.Load(file).Route);
            } finally {
                File.Delete(file);
            }
        }
    }
}
