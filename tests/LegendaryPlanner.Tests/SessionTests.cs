using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using LegendaryPlanner.Core;
using Xunit;

namespace LegendaryPlanner.Tests {

    /// <summary>The window's behaviour, with a queue standing in for Blish HUD's UI thread.</summary>
    public sealed class SessionTests : IDisposable {
        private readonly BlockingCollection<Action> _ui = new();
        private readonly SavedState _state = new();
        private readonly Session _session;
        private int _saves;

        public SessionTests() => _session = new Session(TestData.Route, TestData.Crafted, TestData.Notes, _state, _ => _saves++, _ui.Add);

        public void Dispose() => _session.Dispose();

        private void WaitForPlan() {
            while (_session.IsPlanning) {
                Assert.True(_ui.TryTake(out var action, TimeSpan.FromSeconds(30)), "The planner never answered");
                action();
            }
        }

        private static AchievementProgress Finished(Collection c) => new() { Id = c.AchievementId, Done = true };

        [Fact]
        public void PickingAWeaponPlansAndSaves() {
            _session.Choose("Bolt", true);
            Assert.True(_session.IsPlanning);
            WaitForPlan();
            Assert.Null(_session.PlanError);
            Assert.NotEmpty(_session.Plan.Trips);
            Assert.Equal(2, _saves); // the pick, then the route
            Assert.Equal(0, _session.NextTrip());
        }

        [Fact]
        public void OnlyTheLastPickCounts() {
            _session.Choose("Bolt", true);
            _session.Choose("Howler", true);
            _session.Choose("Bolt", false);
            WaitForPlan();
            Assert.All(_session.Plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Serves), s => Assert.Equal("Howler", s.Weapon));
        }

        [Fact]
        public void TickingKeepsTheRouteUntilRebuilt() {
            _session.Choose("Bolt", true);
            WaitForPlan();
            var plan = _session.Plan;
            var keys = plan.Trips[0].Keys.ToList();
            _session.Tick(keys, true);
            Assert.Same(plan, _session.Plan);
            Assert.True(_session.IsStale);
            Assert.True(_session.IsDone(keys));
            Assert.Equal(1, _session.NextTrip());
            _session.Tick(keys, false);
            Assert.False(_session.IsDone(keys));
            _session.Tick(keys, true);
            _session.Rebuild();
            WaitForPlan();
            Assert.False(_session.IsStale);
            Assert.DoesNotContain(_session.Plan.Trips.SelectMany(t => t.Keys), keys.Contains);
        }

        [Fact]
        public void AccountProgressCannotBeUnticked() {
            var c = TestData.Weapon("Bolt").Collections[0];
            _session.SetProgress(new[] { Finished(c) }, true);
            Assert.True(_session.IsDone(c.Steps.Select(s => s.Key)));
            Assert.False(_session.CanTick(new[] { c.Steps[0].Key }));
            Assert.True(_session.CanTick(new[] { TestData.Weapon("Bolt").Collections[1].Steps[0].Key }));
        }

        [Fact]
        public void LaterAutomaticProgressOnlyMarksTheRoute() {
            _session.Choose("Bolt", true);
            WaitForPlan();
            var plan = _session.Plan;
            var c = TestData.Weapon("Bolt").Collections[0];
            _session.SetProgress(new[] { Finished(c) }, false);
            Assert.Same(plan, _session.Plan);
            Assert.True(_session.IsStale);
            _session.SetProgress(new[] { Finished(c), new AchievementProgress { Id = 1, Done = true } }, true);
            Assert.Same(plan, _session.Plan); // nothing new
            Assert.Equal(c.AchievementId, _state.Progress.Single().Id); // other achievements aren't kept
            _session.SetProgress(null, true);
            WaitForPlan();
            Assert.NotSame(plan, _session.Plan);
            Assert.Null(_state.ProgressAt);
        }

        [Fact]
        public void TickingACraftLeavesTheRouteAlone() {
            _session.Choose(new[] { "Bolt", "Eureka" });
            WaitForPlan();
            var eureka = TestData.Crafted.Weapons.Single(w => w.Name == "Eureka");
            Assert.True(_session.NeedsTributes);
            _session.Tick(eureka.Crafts.Select(eureka.KeyOf), true);
            Assert.False(_session.IsStale);
            Assert.False(_session.NeedsTributes);
        }

        [Fact]
        public void AnUnlockTickedByHandStaysOffTheList() {
            _session.Choose(new[] { "Frostfang", "Chuka and Champawat" });
            WaitForPlan();
            var before = _session.Plan;
            foreach (string weapon in _state.Weapons) {
                var stage = before.Trips.SelectMany(t => t.Unlock).Single(s => s.Weapon == weapon && s.Part == 1);
                Assert.False(_session.IsUnlocked(stage));
                _session.Tick(_session.UnlockKeys(stage), true);
                Assert.True(_session.IsUnlocked(stage));
            }
            Assert.False(_session.IsStale); // the route goes the same way
            _session.Rebuild();
            WaitForPlan();
            Assert.DoesNotContain(_session.Plan.Trips.SelectMany(t => t.Unlock), s => s.Part == 1);
            Assert.Contains(_session.Plan.Trips.SelectMany(t => t.Unlock), s => s.Weapon == "Frostfang" && s.Part == 3);
            Assert.Equal(before.Trips.SelectMany(t => t.Stops).Select(s => s.Target), _session.Plan.Trips.SelectMany(t => t.Stops).Select(s => s.Target));

            _session.Tick(_session.UnlockKeys(new Stage("Frostfang", 1)), false);
            _session.Rebuild();
            WaitForPlan();
            Assert.Contains(_session.Plan.Trips.SelectMany(t => t.Unlock), s => s.Weapon == "Frostfang" && s.Part == 1);
        }

        [Fact]
        public void CraftedWeaponsAloneNeedNoRoute() {
            _session.Choose("Eureka", true);
            Assert.False(_session.IsPlanning);
            Assert.Null(_session.Plan);
            Assert.False(_session.HasCollectionWeapon);
        }

        private static List<string> Order(Session session) => session.Plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Steps).Select(s => s.Key).ToList();

        [Fact]
        public void ARestartShowsTheSameRouteWithoutWhatIsDone() {
            _session.Choose(new[] { "Bolt", "Frostfang", "HOPE" });
            WaitForPlan();
            var before = Order(_session);
            _session.Tick(_session.Plan.Trips[0].Stops[0].Steps.Select(s => s.Key).ToList(), true);

            using var restarted = new Session(TestData.Route, TestData.Crafted, TestData.Notes, _state, _ => { }, _ui.Add);
            restarted.Rebuild();
            Assert.False(restarted.IsPlanning); // it is there at once
            Assert.Equal(before.Where(restarted.Left.Contains), Order(restarted));

            // Then the account's own progress comes in.
            var bolt = TestData.Weapon("Bolt").Collections[0];
            restarted.SetProgress(new[] { Finished(bolt) }, true);
            Assert.False(restarted.IsPlanning);
            Assert.Equal(before.Where(restarted.Left.Contains), Order(restarted));
        }

        [Fact]
        public void OnlyOtherWeaponsMakeANewRoute() {
            _session.Choose("Bolt", true);
            WaitForPlan();
            var route = _state.Route;
            _session.Choose("Eureka", true); // crafted: nothing to visit
            Assert.False(_session.IsPlanning);
            Assert.Same(route, _state.Route);
            _session.Choose("Howler", true);
            Assert.True(_session.IsPlanning);
            WaitForPlan();
            Assert.NotSame(route, _state.Route);
        }

        [Fact]
        public void AShorterRouteIsOfferedAndOnlyUsedWhenAsked() {
            // Following a route from a single try, where the real search does hundreds.
            var names = new[] { "Bolt", "Frostfang", "HOPE", "Howler", "Kudzu", "Quip" };
            _state.Weapons.UnionWith(names);
            _state.Route = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, names), TestData.Route, 0).Order;
            _session.Rebuild();
            Assert.False(_session.IsPlanning);
            var plan = _session.Plan;
            Assert.Null(_session.Shorter);
            Assert.True(_ui.TryTake(out var found, TimeSpan.FromSeconds(30)), "No shorter route was found");
            found();
            Assert.Same(plan, _session.Plan);
            var shorter = _session.Shorter;
            Assert.True(shorter.Trips >= 0 && shorter.Stops >= 0 && shorter.Trips + shorter.Stops > 0);
            _session.UseShorter();
            Assert.Equal(plan.Summary.Trips - shorter.Trips, _session.Plan.Summary.Trips);
            Assert.Equal(plan.Summary.Stops - shorter.Stops, _session.Plan.Summary.Stops);
            Assert.Null(_session.Shorter);
        }

        private static readonly AchievementProgress[] NoAchievements = new AchievementProgress[0];

        private static readonly Accessory Vision = TestData.Accessory("Vision");

        private GroupState State(string group) => _session.StatusOf(Vision).Groups.Single(g => g.Group.Id == group).State;

        [Fact]
        public void SwitchingAPrerequisiteOffAndOnKeepsTheRoute() {
            _session.Choose(Vision.Name, true);
            WaitForPlan();
            var before = Order(_session);
            _session.Include("skyscale", false);
            Assert.False(_session.IsPlanning); // it only gets shorter
            Assert.Equal(GroupState.LeftOut, State("skyscale"));
            var without = Order(_session);
            Assert.True(without.Count < before.Count);
            Assert.Equal(before.Where(without.Contains), without);
            _session.Include("skyscale", true);
            Assert.False(_session.IsPlanning);
            Assert.Equal(before, Order(_session));
        }

        [Fact]
        public void MasteriesAreAskedForOnlyWhenNothingIsKnown() {
            var rift = Vision.Groups.Single(g => g.Id == "rift");
            Assert.False(_session.IsChecked);
            Assert.False(_session.IsUnknown(rift));
            _session.SetProgress(NoAchievements, true);
            Assert.True(_session.IsChecked);
            Assert.True(_session.IsUnknown(rift));
            Assert.False(_session.IsUnknown(Vision.Groups.Single(g => g.Id == "skyscale")));
            _session.SetProgress(NoAchievements, true, NoAchievements); // none trained is an answer too
            Assert.False(_session.IsUnknown(rift));
            Assert.Equal(GroupState.InRoute, State("rift"));

            _session.SetProgress(NoAchievements, true, new[] { AchievementProgress.OfMastery(21, 1), AchievementProgress.OfMastery(1, 5) });
            Assert.Equal(GroupState.Done, State("rift"));
            Assert.Single(_state.Progress); // other masteries aren't kept
            _session.SetProgress(NoAchievements, true); // no answer this time
            Assert.Equal(GroupState.Done, State("rift"));
            Assert.False(_session.IsUnknown(rift));
            _session.SetProgress(null, true);
            Assert.Empty(_state.Progress);
            Assert.False(_session.IsChecked);
        }

        [Fact]
        public void TheFractalLevelIsAskedForOnlyWhenItIsNotKnown() {
            var infinitum = TestData.Accessory("Ad Infinitum");
            AccessoryGroup Group(string id) => infinitum.Groups.Single(g => g.Id == id);
            GroupState Level() => _session.StatusOf(infinitum).Groups.Single(g => g.Group.Id == "level").State;
            _session.SetProgress(NoAchievements, true, NoAchievements);
            Assert.True(_session.IsUnknown(Group("level")));
            Assert.False(_session.IsUnknown(Group("mastery")));
            _session.SetProgress(NoAchievements, true, null, 30);
            Assert.False(_session.IsUnknown(Group("level")));
            Assert.True(_session.IsUnknown(Group("mastery")));
            Assert.Equal(GroupState.InRoute, Level());
            Assert.Equal(new[] { -1020, -1027 }, _state.Progress.Select(a => a.Id)); // only the levels that matter are kept
            _session.SetProgress(NoAchievements, true, NoAchievements, 100);
            Assert.Equal(GroupState.Done, Level());
            _session.SetProgress(NoAchievements, true); // no answer this time
            Assert.Equal(GroupState.Done, Level());
            Assert.False(_session.IsUnknown(Group("level")));
        }

        [Fact]
        public void ProgressFromAnOlderVersionIsNotCalledChecked() {
            var gliding = TestData.Accessory("Aurora").Groups.Single(g => g.Id == "gliding");
            _state.ProgressAt = DateTime.UtcNow;
            _state.ProgressVersion = 2; // had Rift Repair's track, but not Aurora's
            _state.Progress = new List<AchievementProgress> { AchievementProgress.OfMastery(21, 1) };
            Assert.False(_session.IsChecked);
            _session.SetProgress(NoAchievements, true); // now the masteries can't be read
            Assert.True(_session.IsChecked);
            Assert.True(_session.IsUnknown(gliding));
            _session.SetProgress(NoAchievements, true); // nor the next time
            Assert.True(_session.IsUnknown(gliding));
            Assert.Equal(GroupState.Done, State("rift"));
            _session.SetProgress(NoAchievements, true, NoAchievements);
            Assert.False(_session.IsUnknown(gliding));
        }

        [Fact]
        public void WhatSaysAnAccessoryIsMadeIsKept() {
            _session.SetProgress(TestData.Route.Accessories.Select(a => new AchievementProgress { Id = a.Made, Done = true }), true);
            Assert.All(TestData.Route.Accessories, a => Assert.True(_session.StatusOf(a).IsDone));
        }

        [Fact]
        public void AllWeaponsLeavesTheAccessoriesAlone() => Assert.DoesNotContain(_session.AllWeapons, TestData.Route.IsAccessory);

        [Fact]
        public void NothingArrivesAfterDispose() {
            bool told = false;
            _session.Choose("Bolt", true);
            _session.RouteChanged += () => told = true;
            _session.Dispose();
            while (_ui.TryTake(out var action, 300)) action();
            Assert.False(told);
        }
    }
}
