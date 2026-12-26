using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace LegendaryPlanner.Core {

    // The Generation 2 weapons without collections: a checklist, nothing to route. The only
    // tie to a map is the vendors who sell Tributes (shards) for that map's currency.

    public sealed class Craft {
        public string Item { get; set; }
        /// <summary>What Hobbs asks for the recipe; null for the gift, made in the Mystic Forge.</summary>
        public string SheetCost { get; set; }
        public List<string> Disciplines { get; set; } = new();
        public int Rating { get; set; }
        public int Shards { get; set; }

        public string How => SheetCost == null ? "Mystic Forge" : $"buy its recipe from Hobbs ({SheetCost}), then craft ({string.Join(" or ", Disciplines)} {Rating})";
    }

    public sealed class CraftedWeapon {
        [JsonProperty("weapon")] public string Name { get; set; }
        public string Shard { get; set; }
        public string Tribute { get; set; }
        public int TributeCost { get; set; }
        /// <summary>Three tiers of the precursor, then the gift.</summary>
        public List<Craft> Crafts { get; set; } = new();

        public string KeyOf(Craft craft) => $"craft:{Name}:{craft.Item}";
        public List<Craft> Left(ICollection<string> ticks) => Crafts.Where(c => !ticks.Contains(KeyOf(c))).ToList();
    }

    public sealed class Vendor {
        [JsonProperty("vendor")] public string Name { get; set; }
        public List<string> Zones { get; set; } = new();
        public string Currency { get; set; }

        [JsonIgnore] public string Label => $"{Name} ({Currency})";
    }

    public sealed class CraftedTotals {
        public int Tributes { get; set; }
        public int MapCurrency { get; set; }
        /// <summary>Recipe sheet costs added up by currency.</summary>
        public List<(string Currency, int Amount)> Sheets { get; set; }
    }

    public sealed class CraftedData {
        public List<CraftedWeapon> Weapons { get; set; } = new();
        public List<Vendor> Vendors { get; set; } = new();

        public static CraftedData Load(Stream json) => Json.Read<CraftedData>(json);

        [JsonIgnore] public IEnumerable<string> Currencies => Vendors.Select(v => v.Currency).Distinct();

        /// <summary>"Itzel Mastery Vendor (Airship Part)" for each Tribute vendor on a map of the route.</summary>
        public List<string> VendorsIn(string area) => Vendors.Where(v => v.Zones.Contains(area)).Select(v => v.Label).ToList();

        public static CraftedTotals Totals(IEnumerable<CraftedWeapon> weapons, ICollection<string> ticks) {
            var totals = new CraftedTotals();
            var sheets = new List<(string Currency, int Amount)>();
            foreach (var w in weapons)
                foreach (var craft in w.Left(ticks)) {
                    totals.Tributes += craft.Shards;
                    totals.MapCurrency += craft.Shards * w.TributeCost;
                    foreach (Match m in Regex.Matches(craft.SheetCost ?? "", @"([\d,]+) ([^+]+)")) // "5 Spirit Shard + 10,003 Karma"
                        sheets.Add((m.Groups[2].Value.Trim(), int.Parse(m.Groups[1].Value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture)));
                }
            totals.Sheets = sheets.GroupBy(s => s.Currency).Select(g => (g.Key, g.Sum(s => s.Amount))).ToList();
            return totals;
        }
    }
}
