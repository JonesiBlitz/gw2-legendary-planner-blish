using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LegendaryPlanner.Core;
using Newtonsoft.Json;
using Xunit;

namespace LegendaryPlanner.Tests {

    /// <summary>
    /// The C# planner has to give the website's answer, line for line: every trip, stop, order,
    /// preparation, item to bring and total. The files come from tools/make-golden.mjs, which
    /// runs the website's own planner.
    /// </summary>
    public class GoldenTests {
        private sealed class Case {
            public List<string> Weapons { get; set; }
            public List<AchievementProgress> Progress { get; set; }
            public List<string> Ticks { get; set; }
            public List<string> Off { get; set; }
            public int Runs { get; set; }
        }

        [Fact]
        public void EveryCaseMatchesTheJavaScriptPlanner() {
            var files = Directory.GetFiles(Path.Combine(TestData.Folder, "Golden"), "*.txt");
            Assert.True(files.Length >= 30, $"Only {files.Length} golden files found");
            var differences = files.AsParallel().WithDegreeOfParallelism(System.Math.Min(6, System.Environment.ProcessorCount)).Select(Compare).Where(d => d != null).OrderBy(d => d).ToList();
            Assert.True(differences.Count == 0, string.Join("\n\n", differences));
        }

        private sealed class CardCase {
            public sealed class Answer {
                public int Left { get; set; }
                public int? Kneels { get; set; }
                public List<string> Groups { get; set; }
                public List<string> Gates { get; set; }
                public List<string> Materials { get; set; }
            }
            public string Accessory { get; set; }
            public List<AchievementProgress> Progress { get; set; }
            public List<string> Ticks { get; set; }
            public List<string> Off { get; set; }
            public Answer Card { get; set; }
        }

        [Fact]
        public void TheAccessoryTabsSayWhatTheWebsiteSays() {
            var cases = JsonConvert.DeserializeObject<List<CardCase>>(File.ReadAllText(Path.Combine(TestData.Folder, "Golden", "accessory-cards.json")));
            Assert.Equal(new[] { "Vision", "Aurora", "Ad Infinitum" }, cases.Select(c => c.Accessory).Distinct());
            Assert.True(cases.Count >= 100);
            var states = new Dictionary<GroupState, string> { [GroupState.Done] = "done", [GroupState.InRoute] = "on", [GroupState.LeftOut] = "off" };
            foreach (var c in cases) {
                var accessory = TestData.Accessory(c.Accessory);
                var progress = new Progress(c.Progress, c.Ticks, TestData.Route.Accessories, c.Off);
                var status = progress.StatusOf(accessory);
                Assert.Equal(c.Card.Groups, status.Groups.Select(g => $"{g.Group.Id} {states[g.State]} {g.Left}/{g.Total}"));
                Assert.Equal(c.Card.Materials, accessory.MaterialsFor(status.InRoute).Select(m => $"{m.Count} {m.Name}"));
                Assert.Equal(c.Card.Gates, status.Gates);
                Assert.Equal((c.Card.Left, c.Card.Kneels), (progress.CountLeft(accessory.Route), status.Insights?.Done));
                Assert.Equal(c.Card.Left == 0, status.IsDone);
            }
        }

        private static string Compare(string file) {
            var lines = File.ReadAllLines(file);
            var c = JsonConvert.DeserializeObject<Case>(lines[0]);
            var input = new Progress(c.Progress, c.Ticks, TestData.Route.Accessories, c.Off).Remaining(TestData.Route.Weapons, c.Weapons);
            var actual = Describe(Planner.Run(input, TestData.Route, c.Runs)).ToList();
            var expected = lines.Skip(1).ToList();
            for (int i = 0; i < System.Math.Max(actual.Count, expected.Count); i++) {
                string want = i < expected.Count ? expected[i] : "(nothing)";
                string got = i < actual.Count ? actual[i] : "(nothing)";
                if (want != got) return $"{Path.GetFileName(file)}, line {i + 2}:\n  JavaScript: {want}\n  C#:         {got}";
            }
            return null;
        }

        private static IEnumerable<string> Describe(Plan plan) {
            string Serves(IEnumerable<Stage> stages) => string.Join(", ", stages.Select(s => $"{s.Weapon}/{s.Part}"));
            string Listing(Preparation p) => $"{p.Stage.Weapon}/{p.Stage.Part} | {string.Join(" ", p.Steps.Select(s => s.Key))} | {string.Join(" · ", p.ByAction().Select(a => $"{a.Verb}: {a.Names}"))}";
            var x = plan.Summary;
            yield return $"summary weapons={x.Weapons} stops={x.Stops}/{x.StopsSeparately} minimum={x.StopsMinimum} trips={x.Trips}/{x.TripsSeparately}";
            foreach (var t in plan.Trips) {
                yield return $"trip {t.Area}";
                foreach (var p in t.Finish) yield return $"  finish {Listing(p)}";
                if (t.Unlock.Count > 0) yield return $"  unlock {Serves(t.Unlock)}";
                foreach (var p in t.Make) yield return $"  make {Listing(p)}";
                foreach (var s in t.Stops)
                    yield return $"  stop {s.Target}{(s.ReturnVisit ? " (return)" : "")} | {s.Waypoint ?? "-"} {s.Code ?? "-"} | {Serves(s.Serves)} | {string.Join(" ", s.Steps.Select(k => k.Key))} | {string.Join(", ", s.Bring.Select(b => string.IsNullOrEmpty(b.How) ? b.Name : $"{b.Name} ({b.How})"))}";
            }
            foreach (var p in plan.AtTheEnd) yield return $"end {Listing(p)}";
        }
    }
}
