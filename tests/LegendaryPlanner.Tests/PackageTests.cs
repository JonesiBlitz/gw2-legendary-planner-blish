using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using LegendaryPlanner.Core;
using Newtonsoft.Json.Linq;
using Xunit;

namespace LegendaryPlanner.Tests {

    /// <summary>The .bhm that was just built, as Blish HUD will find it.</summary>
    public class PackageTests {
        private static string Bhm() {
            // tests/LegendaryPlanner.Tests/bin/<configuration>/net472 -> src/LegendaryPlanner/bin/<configuration>/net472
            var here = new DirectoryInfo(TestData.Folder);
            string path = Path.Combine(here.Parent.Parent.Parent.Parent.Parent.FullName, "src", "LegendaryPlanner", "bin", here.Parent.Name, "net472", "LegendaryPlanner.bhm");
            Assert.True(File.Exists(path), $"{path} wasn't built");
            return path;
        }

        [Fact]
        public void ItHoldsTheModuleAndNothingOfBlishHud() {
            using var zip = ZipFile.OpenRead(Bhm());
            var names = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).Where(n => !n.EndsWith("/")).ToList();
            Assert.Equal(new[] { "LegendaryPlanner.dll" }, names.Where(n => n.EndsWith(".dll") || n.EndsWith(".exe")));
            foreach (string file in new[] { "manifest.json", "ref/route.json", "ref/notes.json", "ref/crafted.json" }) Assert.Contains(file, names);
        }

        [Fact]
        public void TheManifestFitsTheAssembly() {
            using var zip = ZipFile.OpenRead(Bhm());
            using var reader = new StreamReader(zip.GetEntry("manifest.json").Open());
            string text = reader.ReadToEnd();
            var manifest = JObject.Parse(text);
            var assembly = typeof(Planner).Assembly.GetName();
            Assert.Equal(assembly.Name + ".dll", (string)manifest["package"]);
            Assert.Equal(assembly.Version.ToString(3), (string)manifest["version"]);
            Assert.All(new[] { "account", "progression" }, p => Assert.True((bool)manifest["api_permissions"][p]["optional"]));
            Assert.DoesNotContain("@", text); // no email addresses
        }
    }
}
