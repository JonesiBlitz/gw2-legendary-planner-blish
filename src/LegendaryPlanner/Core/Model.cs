using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace LegendaryPlanner.Core {

    // The bundled data, as tools/refresh-data.mjs writes it to ref/*.json.

    public sealed class Need {
        public string Name { get; set; }
        /// <summary>How you get it ("craft", "buy"), or null when it comes from another step.</summary>
        public string How { get; set; }
        /// <summary>A step to finish first that gives you nothing to bring.</summary>
        public bool After { get; set; }
    }

    public sealed class Step {
        /// <summary>The API's bit number, or a name for an extra stop that isn't a collection step.</summary>
        public string Bit { get; set; }
        public string Name { get; set; }
        /// <summary>The boss, event, NPC or place to visit; null for something you make or buy.</summary>
        public string Target { get; set; }
        public List<Need> Needs { get; set; } = new();
        public string Verb { get; set; }
        public string Extra { get; set; }
        /// <summary>For an extra stop: the steps that use what you fetch there.</summary>
        public List<string> For { get; set; }
        /// <summary>
        /// Order between collections that share a stage: an achievement id for all of its steps, or
        /// "achievementId:bit" for one. Null where the order comes from <see cref="Needs"/> alone.
        /// </summary>
        public List<string> Waits { get; set; }
        /// <summary>The prerequisites of an accessory it is part of; it is only to do while one of them is.</summary>
        public List<string> Groups { get; set; }
        /// <summary>Achievements that show it has been done, once one of them is open.</summary>
        public List<int> Gone { get; set; }
        /// <summary>An achievement or step that shows it is done while its own collection isn't open yet.</summary>
        public string DoneBy { get; set; }

        /// <summary>"achievementId:bit", the name progress, ticks and notes use.</summary>
        [JsonIgnore] public string Key { get; set; }
    }

    public sealed class Collection {
        public int AchievementId { get; set; }
        public int Part { get; set; }
        public string Name { get; set; }
        /// <summary>Any this many of its steps will do.</summary>
        public int? Any { get; set; }
        public List<Step> Steps { get; set; } = new();
    }

    public sealed class Weapon {
        [JsonProperty("weapon")] public string Name { get; set; }
        /// <summary>The generation; 0 for an accessory.</summary>
        public int Gen { get; set; }
        [JsonIgnore] public bool IsAccessory => Gen == 0;
        public List<Collection> Collections { get; set; } = new();
    }

    public sealed class Place {
        /// <summary>The map one trip covers.</summary>
        public string Area { get; set; }
        public string Waypoint { get; set; }
        public string Code { get; set; }
        /// <summary>Its wiki page, where the stop's own name doesn't say.</summary>
        public string Page { get; set; }
    }

    public sealed class RouteData {
        public DateTime GeneratedAt { get; set; }
        /// <summary>The weapons with collections and, as if they were some too, the accessories.</summary>
        public List<Weapon> Weapons { get; set; } = new();
        public List<Accessory> Accessories { get; set; } = new();
        public Dictionary<string, Place> Places { get; set; } = new();
        /// <summary>Waypoint names in the order the JavaScript planner sorts them; "~" stands for none.</summary>
        public List<string> WaypointOrder { get; set; } = new();
        public Dictionary<string, List<int>> MapIds { get; set; } = new();
        /// <summary>Stops without a map of their own that are a map themselves.</summary>
        public Dictionary<string, List<int>> TargetMapIds { get; set; } = new();

        public static RouteData Load(Stream json) {
            var data = Json.Read<RouteData>(json);
            foreach (var c in data.Weapons.SelectMany(w => w.Collections))
                foreach (var s in c.Steps) s.Key = $"{c.AchievementId}:{s.Bit}";
            foreach (var a in data.Accessories) a.Route = data.Weapons.Single(w => w.Name == a.Name);
            return data;
        }

        public bool IsAccessory(string name) => Accessories.Any(a => a.Name == name);

        /// <summary>The wiki page of a stop: "Ice Elemental (Snowden Drifts)" is ours, for one name in several places.</summary>
        public string PageOf(string target) => Places[target].Page ?? Text.WithoutPlace(target);
    }

    public sealed class Note {
        [JsonProperty("note")] public string Text { get; set; }
        public string Tip { get; set; }
        public List<string> How { get; set; } = new();
        /// <summary>The step's wiki page.</summary>
        public string Page { get; set; }

        public static Dictionary<string, Note> Load(Stream json) => Json.Read<Dictionary<string, Note>>(json);
    }

    internal static class Json {
        public static T Read<T>(Stream json) {
            using var reader = new JsonTextReader(new StreamReader(json));
            return new JsonSerializer().Deserialize<T>(reader);
        }
    }
}
