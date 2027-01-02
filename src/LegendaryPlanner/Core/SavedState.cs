using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace LegendaryPlanner.Core {

    /// <summary>Picked weapons, hand ticks, switches and the last progress read, kept in one small file.</summary>
    public sealed class SavedState {
        public HashSet<string> Weapons { get; set; } = new();
        /// <summary>"achievementId:bit" for collection steps, "craft:weapon:item" for the crafted weapons.</summary>
        public HashSet<string> Ticks { get; set; } = new();
        public DateTime? ProgressAt { get; set; }
        public List<AchievementProgress> Progress { get; set; } = new();
        /// <summary>Goes up when more of the account's progress is kept than before.</summary>
        public int ProgressVersion { get; set; }
        /// <summary>The game gave no answer about the masteries, so some switches couldn't be checked.</summary>
        public bool MasteriesUnknown { get; set; }
        /// <summary>Likewise for the personal fractal level.</summary>
        public bool FractalLevelUnknown { get; set; }
        /// <summary>The prerequisites of the accessories the player left out. Saved under the name it had when there was only Vision.</summary>
        [JsonProperty("VisionOff")] public HashSet<string> LeftOut { get; set; } = new();
        /// <summary>The route being followed; null until one is planned.</summary>
        public KeptRoute Route { get; set; }

        /// <summary>
        /// An unreadable file is set aside as "….bad" rather than overwritten: hand ticks can't
        /// be got back from anywhere else.
        /// </summary>
        public static SavedState Load(string path) {
            if (!File.Exists(path)) return new SavedState();
            try {
                var state = JsonConvert.DeserializeObject<SavedState>(File.ReadAllText(path)) ?? throw new JsonException("The file is empty.");
                state.Weapons ??= new HashSet<string>();
                state.Ticks ??= new HashSet<string>();
                state.Progress ??= new List<AchievementProgress>();
                state.LeftOut ??= new HashSet<string>();
                if (state.Route?.IsWhole == false) state.Route = null;
                return state;
            } catch (JsonException) {
                File.Copy(path, path + ".bad", true);
                return new SavedState();
            }
        }

        /// <summary>Written beside the old file and swapped in, so a crash can't leave half a file.</summary>
        public void Save(string path) {
            string fresh = path + ".new";
            File.WriteAllText(fresh, JsonConvert.SerializeObject(this));
            if (File.Exists(path)) File.Replace(fresh, path, null);
            else File.Move(fresh, path);
        }
    }
}
