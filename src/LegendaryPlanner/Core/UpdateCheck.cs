using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace LegendaryPlanner.Core {

    /// <summary>Asks GitHub for the latest release: Blish HUD only knows about updates of modules in its own repo.</summary>
    public static class UpdateCheck {
        public const string DownloadPage = "https://github.com/JonesiBlitz/gw2-legendary-planner-blish/releases/latest";
        private const string Latest = "https://api.github.com/repos/JonesiBlitz/gw2-legendary-planner-blish/releases/latest";

        /// <summary>The version this module was built as.</summary>
        public static Version Current { get; } = Parse(typeof(UpdateCheck).Assembly.GetName().Version.ToString());

        /// <summary>GitHub's description of the latest release. Sends nothing but the module's name.</summary>
        public static async Task<string> ReadAsync() {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("LegendaryPlanner"); // GitHub refuses requests without one
            return await client.GetStringAsync(Latest).ConfigureAwait(false);
        }

        /// <summary>The release's version if it is newer than <paramref name="current"/>, else null.</summary>
        public static string NewerThan(Version current, string release) {
            var version = Parse((string)JObject.Parse(release)["tag_name"]);
            return version > current ? version.ToString() : null;
        }

        /// <summary>"v0.1.2", "0.1.2" and "0.1.2.0" are the same version.</summary>
        private static Version Parse(string text) =>
            Version.TryParse(text?.TrimStart('v'), out var v) ? new Version(v.Major, v.Minor, Math.Max(v.Build, 0)) : null;
    }
}
