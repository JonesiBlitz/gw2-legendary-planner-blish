using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace LegendaryPlanner.Core {

    public static class Text {
        private static readonly Regex ChatCode = new(@"(\[&[A-Za-z0-9+/]+=*\])");

        /// <summary>Splits text at its chat codes, so each can be made click-to-copy.</summary>
        public static IEnumerable<(string Text, bool IsCode)> SplitCodes(string text) =>
            ChatCode.Split(text).Select((part, i) => (part, i % 2 == 1)).Where(x => x.part.Length > 0);

        public static string WikiUrl(string page) => "https://wiki.guildwars2.com/wiki/" + Uri.EscapeDataString(page.Replace(' ', '_'));

        /// <summary>The wiki page of a stop: "Ice Elemental (Snowden Drifts)" is ours, for one name in several places.</summary>
        public static string PageOf(string target) => Regex.Replace(target, @" \([^)]*\)$", "");

        public static string Count(int n, string word) => $"{n:N0} {word}{(n == 1 ? "" : "s")}";

        /// <summary>"A, B, C, D, E, F and 3 more"</summary>
        public static string Some(IReadOnlyCollection<string> names, int most = 6) =>
            string.Join(", ", names.Take(most)) + (names.Count > most ? $" and {names.Count - most} more" : "");

        /// <summary>The notes of some steps; steps with the same note are listed once, by all their names.</summary>
        public static List<(Note Note, List<(string Name, string Page)> Names)> GroupNotes(IEnumerable<Step> steps, IReadOnlyDictionary<string, Note> notes) =>
            steps.Select(s => (Step: s, Note: notes.TryGetValue(s.Key, out var n) ? n : null))
                .GroupBy(x => x.Note == null ? x.Step.Key : string.Join("\n", new[] { x.Note.Text, x.Note.Tip }.Concat(x.Note.How)))
                .Select(g => (g.First().Note, g.GroupBy(x => x.Step.Name).Select(n => (n.Key, n.Last().Note?.Page)).ToList()))
                .ToList();
    }
}
