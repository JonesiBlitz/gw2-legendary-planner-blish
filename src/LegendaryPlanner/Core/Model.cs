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

        /// <summary>"achievementId:bit", the name progress, ticks and notes use.</summary>
        [JsonIgnore] public string Key { get; set; }
    }

    public sealed class Collection {
        public int AchievementId { get; set; }
        public int Part { get; set; }
        public string Name { get; set; }
        public List<Step> Steps { get; set; } = new();
    }

    public sealed class Weapon {
        [JsonProperty("weapon")] public string Name { get; set; }
        public int Gen { get; set; }
        public List<Collection> Collections { get; set; } = new();
    }

    public sealed class Place {
        /// <summary>The map one trip covers.</summary>
        public string Area { get; set; }
        public string Waypoint { get; set; }
        public string Code { get; set; }
    }

    public sealed class RouteData {
        public DateTime GeneratedAt { get; set; }
        public List<Weapon> Weapons { get; set; } = new();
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
            return data;
        }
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
