using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LegendaryPlanner.Core;
using Xunit;

namespace LegendaryPlanner.Tests {

    public class ProgressTests {
        private static readonly Weapon Howler = TestData.Weapon("Howler");
        private static Collection First => Howler.Collections[0];

        [Fact]
        public void FinishedStepsDropOut() {
            var bits = First.Steps.Where(s => s.For == null).Take(3).Select(s => int.Parse(s.Bit)).ToList();
            var progress = new Progress(new[] { new AchievementProgress { Id = First.AchievementId, Bits = bits } });
            Assert.Equal(new Progress().CountLeft(Howler) - 3, progress.CountLeft(Howler));
            Assert.DoesNotContain(progress.StepsLeft(First), s => bits.Select(b => b.ToString()).Contains(s.Bit));
        }

        [Fact]
        public void AFinishedCollectionHasNothingLeft() {
            Assert.Empty(new Progress(new[] { new AchievementProgress { Id = First.AchievementId, Done = true } }).StepsLeft(First));
        }

        [Fact]
        public void AnExtraStopGoesOnceTheStepsUsingItAreDone() {
            var extra = First.Steps.First(s => s.For != null);
            Assert.Contains(extra, new Progress().StepsLeft(First));
            Assert.DoesNotContain(extra, new Progress(null, extra.For.Select(b => $"{First.AchievementId}:{b}")).StepsLeft(First));
            Assert.DoesNotContain(extra, new Progress(null, new[] { extra.Key }).StepsLeft(First));
        }

        [Fact]
        public void UnlockedOrPartlyDoneCollectionsCountAsStarted() {
            var progress = new Progress(new[] { new AchievementProgress { Id = First.AchievementId, Unlocked = true } }, new[] { Howler.Collections[1].Steps[0].Key });
            Assert.Equal(Howler.Collections.Take(2).Select(c => c.AchievementId), progress.Remaining(TestData.Route.Weapons, new[] { "Howler" }).Started.OrderBy(i => Howler.Collections.FindIndex(c => c.AchievementId == i)));
        }

        [Fact]
        public void AFinishedWeaponIsLeftOut() {
            var done = Howler.Collections.Select(c => new AchievementProgress { Id = c.AchievementId, Done = true });
            Assert.Empty(new Progress(done).Remaining(TestData.Route.Weapons, new[] { "Howler" }).Weapons);
        }
    }

    public class StopTests {
        private static Stop At(string target, params string[] weapons) =>
            Planner.Run(new Progress().Remaining(TestData.Route.Weapons, weapons), TestData.Route, 2).Trips.SelectMany(t => t.Stops).Single(s => s.Target == target);

        [Fact]
        public void AnIngredientSaysWhatItIsForAndTicksNothingOff() {
            var wolf = At("Champion Alpha Wolf", "Howler");
            Assert.Empty(wolf.TicksOff);
            var spirit = Assert.Single(wolf.Fetches);
            Assert.Equal("Alpha Wolf Spirit", spirit.Step.Name);
            Assert.Equal("Howler I", spirit.Stage.ToString());
            Assert.Equal(new[] { "Wolf Totem" }, spirit.UsedFor);
        }

        [Fact]
        public void AStopCanTickOffOneWeaponAndFetchForAnother() {
            var wreck = At("The Wreck of the Golden Vanity", "Sunrise", "The Dreamer");
            Assert.Equal(new[] { "Sunrise III" }, wreck.TicksOff.Select(s => s.ToString()));
            Assert.Equal(new[] { "Black Pearl", "Shiny Orb" }, wreck.Fetches.Select(f => f.Step.Name).OrderBy(n => n));
        }

        [Fact]
        public void EveryStopSaysWhatItIsFor() {
            var all = TestData.Route.Weapons.Select(w => w.Name).ToList();
            foreach (var stop in Planner.Run(new Progress().Remaining(TestData.Route.Weapons, all), TestData.Route, 2).Trips.SelectMany(t => t.Stops)) {
                Assert.All(stop.Fetches, f => Assert.NotEmpty(f.UsedFor));
                Assert.All(stop.Serves, s => Assert.True(stop.TicksOff.Contains(s) || stop.Fetches.Any(f => f.Stage.Equals(s)), $"{stop.Target}: {s}"));
            }
        }
    }

    public class MapGuideTests {
        private static readonly MapGuide Guide = new(TestData.Route, TestData.Crafted);

        [Fact]
        public void EveryMapHasAnId() {
            foreach (var place in TestData.Route.Places.Values.Where(p => p.Area != "Instances and other places" && !p.Area.StartsWith("Crystal Desert, wherever")))
                Assert.NotEmpty(TestData.Route.MapIds[place.Area]);
            foreach (string zone in TestData.Crafted.Vendors.SelectMany(v => v.Zones)) Assert.NotEmpty(TestData.Route.MapIds[zone]);
            Assert.Equal("Queensdale", Guide.NameOf(15));
            Assert.Equal("Lion's Arch", Guide.NameOf(50));
            Assert.Equal("Fractals of the Mists", Guide.NameOf(872));
            Assert.Equal("Obsidian Sanctum", Guide.NameOf(899));
            Assert.Null(Guide.NameOf(0));
        }

        [Fact]
        public void EveryStopOfTheMapIsListedOnce() {
            var weapons = TestData.Route.Weapons.Select(w => w.Name).ToList();
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, weapons), TestData.Route, 2);
            var left = new Progress().KeysLeft(TestData.Route.Weapons);
            foreach (var map in TestData.Route.MapIds)
                Assert.Equal(plan.Trips.Where(t => t.Area == map.Key).Sum(t => t.Stops.Count), Guide.StopsOn(plan, map.Value[0], left).Count);
        }

        [Fact]
        public void AStopIsReadyExactlyWhenItsStageAndNeedsAreDone() {
            // Following the route in order, whatever comes next must be ready.
            var weapons = new[] { "Nevermore", "Howler", "Bolt" };
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, weapons), TestData.Route, 5);
            var ticks = new HashSet<string>();
            int waited = 0;
            for (int i = 0; i < plan.Trips.Count; i++) {
                var trip = plan.Trips[i];
                foreach (var s in trip.Finish.Concat(trip.Make).SelectMany(p => p.Steps)) ticks.Add(s.Key);
                foreach (var stop in trip.Stops) {
                    if (TestData.Route.MapIds.TryGetValue(trip.Area, out var ids)) {
                        var here = Guide.StopsOn(plan, ids[0], new Progress(null, ticks).KeysLeft(TestData.Route.Weapons));
                        var next = here.Single(h => h.Stop == stop);
                        Assert.True(next.ReadyFor.Count == stop.Serves.Count, $"{stop.Target} (trip {i + 1}) waits for {string.Join(", ", next.WaitingFor)}");
                        Assert.Empty(next.WaitingFor);
                        Assert.All(here.Where(h => !h.Ready), h => Assert.NotEmpty(h.WaitingFor));
                        waited += here.Count(h => !h.Ready);
                    }
                    foreach (var s in stop.Steps) ticks.Add(s.Key);
                }
            }
            Assert.True(waited > 0, "Nothing ever had to wait, so this proved nothing");
        }

        [Fact]
        public void TheMapViewSaysWhatToCraftFirst() {
            var plan = Planner.Run(new Progress().Remaining(TestData.Route.Weapons, new[] { "Frostfang" }), TestData.Route, 5);
            int map = TestData.Route.MapIds["Mount Maelstrom"][0];
            StopHere Boss(params string[] ticks) => Guide.StopsOn(plan, map, new Progress(null, ticks).KeysLeft(TestData.Route.Weapons)).Single(s => s.Stop.Target == "Megadestroyer");
            var before = Boss();
            Assert.False(before.Ready);
            var (stage, jar) = Assert.Single(before.MakeFirst);
            Assert.Equal("Frostfang I", stage.ToString());
            Assert.Equal("Destroyer Jar", jar.Name);
            Assert.Empty(before.Blockers);
            var after = Boss(jar.Key);
            Assert.True(after.Ready);
            Assert.Empty(after.MakeFirst);
        }

        [Fact]
        public void TributeVendorsAreFoundByMap() {
            Assert.Contains("Provisioner Anlana (Unbound Magic)", Guide.TributeVendorsOn(1203));
            Assert.Empty(Guide.TributeVendorsOn(15));
        }
    }

    public class CraftedTests {
        [Fact]
        public void TotalsCountOnlyWhatIsLeft() {
            var claw = TestData.Crafted.Weapons.Single(w => w.Name == "Claw of the Khan-Ur");
            Assert.Equal(4, claw.Crafts.Count);
            var all = CraftedData.Totals(new[] { claw }, new string[0]);
            Assert.Equal(290, all.Tributes); // 30 + 60 + 100, and 100 for the gift
            Assert.Equal(290 * 15, all.MapCurrency);
            Assert.Equal(new[] { ("Karma", 30009), ("gold", 5), ("Spirit Shard", 10) }, all.Sheets);
            var later = CraftedData.Totals(new[] { claw }, new[] { claw.KeyOf(claw.Crafts[0]) });
            Assert.Equal(260, later.Tributes);
            Assert.DoesNotContain(later.Sheets, s => s.Currency == "gold");
        }

        [Fact]
        public void NoRecipeMaterialsAreShipped() {
            Assert.DoesNotContain("ingredients", File.ReadAllText(Path.Combine(TestData.Folder, "ref", "crafted.json")));
            // Hand-in lists in the notes: "10 Bronze Horns" or "Bronze Sword Hilt (10)", several in a row.
            foreach (var note in TestData.Notes.Values)
                for (int i = 2; i < note.How.Count; i++)
                    Assert.False(note.How.Skip(i - 2).Take(3).All(l => Regex.IsMatch(l, @"^\d[\d,]*x? [A-Z]|(Hilt|Blade|Haft|Core|Horn|Barrel|Frame|Stave|Shaft|Head|Boss|Backing)s? \(\d+\)$")), $"{note.Page}: {note.How[i]}");
        }
    }

    public class TextTests {
        [Fact]
        public void ChatCodesAreFoundInText() {
            Assert.Equal(new[] { ("Near ", false), ("[&BFsCAAA=]", true), (" in the cave", false) }, Text.SplitCodes("Near [&BFsCAAA=] in the cave"));
            Assert.Equal(new[] { ("[&BFsCAAA=]", true) }, Text.SplitCodes("[&BFsCAAA=]"));
        }

        [Fact]
        public void WikiLinksAreEscaped() {
            Assert.Equal("https://wiki.guildwars2.com/wiki/Rising_Stars_%28trophy%29", Text.WikiUrl("Rising Stars (trophy)"));
            Assert.Equal("Ice Elemental", TestData.Route.PageOf("Ice Elemental (Snowden Drifts)"));
            Assert.All(TestData.Notes.Values.Where(n => n.Page != null), n => {
                // Not Uri.IsWellFormedUriString: it rejects an escaped dash together with an apostrophe, which is fine.
                string url = Text.WikiUrl(n.Page);
                Assert.Matches(@"^https://wiki\.guildwars2\.com/wiki/[\w%.'()!*~-]+$", url);
                Assert.DoesNotMatch(@"[^\x21-\x7e]", url);
                Assert.Equal(n.Page, Uri.UnescapeDataString(new Uri(url).AbsoluteUri.Substring("https://wiki.guildwars2.com/wiki/".Length)).Replace('_', ' '));
            });
        }

        [Fact]
        public void EveryStepHasANote() {
            Assert.All(TestData.Route.Weapons.SelectMany(w => w.Collections).SelectMany(c => c.Steps), s => Assert.True(TestData.Notes.ContainsKey(s.Key), s.Name));
        }

        [Fact]
        public void TheSameNoteIsListedOnce() {
            var steps = new[] { new Step { Name = "A", Key = "1:0" }, new Step { Name = "B", Key = "1:1" }, new Step { Name = "C", Key = "1:2" } };
            var notes = new Dictionary<string, Note> { ["1:0"] = new Note { Text = "x" }, ["1:1"] = new Note { Text = "y" }, ["1:2"] = new Note { Text = "x" } };
            var groups = Text.GroupNotes(steps, notes);
            Assert.Equal(new[] { "A", "C" }, groups[0].Names.Select(n => n.Name));
            Assert.Equal(2, groups.Count);
        }
    }

    public class SavedStateTests : IDisposable {
        private readonly string _folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "legendary-planner-" + Guid.NewGuid().ToString("N"))).FullName;
        private string PathOf => Path.Combine(_folder, "state.json");

        public void Dispose() => Directory.Delete(_folder, true);

        [Fact]
        public void ItComesBackAsSaved() {
            var state = new SavedState { ProgressAt = new DateTime(2026, 12, 25, 1, 2, 3, DateTimeKind.Utc) };
            state.Weapons.Add("Kamohoali'i Kotaki");
            state.Ticks.Add("2355:alpha-wolf-spirit");
            state.Save(PathOf);
            state.Ticks.Add("2355:1");
            state.Progress.Add(new AchievementProgress { Id = 5, Bits = new List<int> { 1, 2 } });
            state.Save(PathOf); // over an existing file
            var back = SavedState.Load(PathOf);
            Assert.Equal(state.Weapons, back.Weapons);
            Assert.Equal(state.Ticks, back.Ticks);
            Assert.Equal(state.ProgressAt, back.ProgressAt);
            Assert.Equal(new[] { 1, 2 }, back.Progress.Single().Bits);
        }

        [Fact]
        public void ABrokenFileIsSetAside() {
            File.WriteAllText(PathOf, "{ \"Ticks\": [ \"1:2\"");
            Assert.Empty(SavedState.Load(PathOf).Ticks);
            Assert.Contains("1:2", File.ReadAllText(PathOf + ".bad"));
        }
    }
}
