using System;
using System.Collections.Generic;
using System.Linq;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    /// <summary>One thing to craft or buy: what, and where the recipe comes from; the rest of its notes folded away.</summary>
    internal static class MakeRow {
        public static TickRow Add(Container parent, int width, Session session, Step step, Stage? stage = null) {
            session.Notes.TryGetValue(step.Key, out var note);
            var row = new TickRow(parent, width, session, new[] { step.Key }, step.Name);

            var title = new List<Span> { Ui.Strong($"{step.Verb} "), Ui.Wiki(note?.Page ?? step.Name, step.Name, bold: true) };
            if (!string.IsNullOrEmpty(step.Extra)) title.Add($" {step.Extra}");
            if (stage != null) title.Add(Ui.Fine($"  for {stage}"));
            Ui.Write(row.Body, row.BodyWidth, title);
            if (note == null) return row;

            bool IsRecipe(string line) => line.StartsWith("Craft ", StringComparison.Ordinal);
            if (!string.IsNullOrEmpty(note.Text)) Ui.Write(row.Body, row.BodyWidth, Ui.WithCodes(note.Text));
            foreach (string line in note.How.Where(IsRecipe)) Ui.Write(row.Body, row.BodyWidth, Ui.WithCodes(line, Ui.Muted));
            if (string.IsNullOrEmpty(note.Tip) && note.How.All(IsRecipe)) return row;

            FlowPanel more = null;
            Ui.Write(row.Body, row.BodyWidth, Ui.Link("Full notes", () => {
                if (more == null) {
                    more = Ui.Column(row.Body, row.BodyWidth, 3);
                    if (!string.IsNullOrEmpty(note.Tip)) Ui.Write(more, row.BodyWidth, new[] { Ui.Strong("Tip: ") }.Concat(Ui.WithCodes(note.Tip)));
                    foreach (string line in note.How.Where(l => !IsRecipe(l))) Ui.Write(more, row.BodyWidth, Ui.WithCodes("• " + line, Ui.Muted));
                } else {
                    more.Dispose();
                    more = null;
                }
            }));
            return row;
        }
    }
}
