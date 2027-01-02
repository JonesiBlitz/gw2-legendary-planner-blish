using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.Tests {

    internal static class TestData {
        public static readonly string Folder = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly RouteData Route = Read("route.json", RouteData.Load);
        public static readonly CraftedData Crafted = Read("crafted.json", CraftedData.Load);
        public static readonly Dictionary<string, Note> Notes = Read("notes.json", Note.Load);

        private static T Read<T>(string file, Func<Stream, T> load) {
            using var stream = File.OpenRead(Path.Combine(Folder, "ref", file));
            return load(stream);
        }

        public static Accessory Accessory(string name) => Route.Accessories.Single(a => a.Name == name);
        public static Weapon Weapon(string name) => Route.Weapons.Single(w => w.Name == name);
    }
}
