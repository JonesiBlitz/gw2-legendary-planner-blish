using System;
using System.Collections.Generic;
using System.Linq;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;
using Microsoft.Xna.Framework;

namespace LegendaryPlanner.UI {

    /// <summary>The accessory Vision: which prerequisites the route includes, and everything that isn't a stop on a map.</summary>
    internal sealed class VisionView : SessionView {
        private readonly List<Action> _refresh = new();

        public VisionView(Session session) : base(session) { }

        protected override void BuildContent() {
            int width = NewPage(12);
            Ui.Title(Page, width, "Vision: what it needs");
            Ui.Write(Page, width, "Vision needs all six episodes of Living World Season 4, with the story finished. The route takes you through the rest, then to Vision II.");
            Section(Pick);
            Section(Switches);
            Section(Episodes);
            Section(Days);
            Section(Insights);
            Section(Materials);
            Refresh();
        }

        /// <summary>A part of the page that is written again when something changes; the rest stays where it is. It always needs something in it: an empty one leaves a gap.</summary>
        private void Section(Action<FlowPanel, int> write) {
            var section = Ui.Column(Page, Page.Width - Ui.ScrollBar, 4);
            _refresh.Add(() => {
                foreach (var child in section.Children.ToArray()) child.Dispose();
                write(section, section.Width);
            });
        }

        private void Pick(FlowPanel section, int width) {
            if (Session.HasVision) Ui.Write(section, width, Ui.Fine(Session.Plan == null ? "Vision is picked." : "Vision is in your route: see the Route tab."));
            else Ui.Button(section, "Add Vision to my route", () => Session.Choose(VisionData.Name, true), 190);
        }

        // ── Prerequisites ────────────────────────────────────────────────────

        private void Switches(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong("What to include", Ui.Heading));
            Ui.Write(section, width, Ui.Fine(Session.IsVisionChecked
                ? "Read from your progress. Untick anything you want to leave out of the route."
                : "Not checked yet. Refresh your progress in the Weapons tab to have this filled in, or untick what you already have."));
            foreach (var (group, state, left, total) in Session.Vision.Groups) {
                var row = new Panel { Width = width, HeightSizingMode = SizingMode.AutoSize, Parent = section };
                int indent = 24;
                if (state != GroupState.Done) {
                    var box = new Checkbox { Width = indent, Height = 20, Checked = state == GroupState.InRoute, BasicTooltipText = $"Include in the route: {group.Name}", Parent = row };
                    box.CheckedChanged += (_, e) => Session.Include(group.Id, e.Checked);
                }
                var text = Ui.Write(row, width - indent, Ui.Strong(group.Name, state == GroupState.Done ? Ui.Muted : null), Ui.Fine(Status(group, state, left, total)));
                text.Left = indent;
            }
        }

        private string Status(VisionGroup group, GroupState state, int left, int total) => state switch {
            GroupState.Done => ": done",
            GroupState.LeftOut => $": left out. {group.Without}",
            _ => ": in the route, " + (left == total ? Text.Count(total, "step") : $"{left} of {total} steps left") + (Session.IsUnknown(group) ? ". This couldn't be checked, so untick it if you have it." : ""),
        };

        // ── The rest ─────────────────────────────────────────────────────────

        private void Episodes(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong("Episode achievements, one set per map", Ui.Heading));
            foreach (var (mastery, count, done) in Session.Vision.Episodes) {
                string progress = done ? "done" : (Session.IsVisionChecked ? $"{count} of {mastery.Count} achievements" : $"{mastery.Count} achievements") + (mastery.Or == null ? ", with no reward track to replace it" : $", or the {mastery.Or} in PvP or WvW");
                Ui.Write(section, width, Ui.Strong(mastery.Name, done ? Ui.Muted : null), Ui.Fine(": " + progress));
            }
        }

        private void Days(FlowPanel section, int width) {
            var on = Session.Vision.InRoute.ToList();
            var gates = Session.Route.Vision.Gates.Where(g => on.Contains(g.Group)).ToList();
            Ui.Write(section, width, Ui.Strong("Takes days, so start early", Ui.Heading));
            if (gates.Count == 0) Ui.Write(section, width, "Nothing that is still in your route.");
            foreach (var gate in gates) Ui.Write(section, width, "• " + gate.Text);
        }

        private void Insights(FlowPanel section, int width) {
            var (done, needed) = Session.Vision.Insights;
            Ui.Write(section, width, Ui.Strong("Vision II", Ui.Heading));
            Ui.Write(section, width, $"Kneel at any {needed} of the 24 Season 4 mastery insights. {(Session.IsVisionChecked ? $"You have done {done} so far. " : "")}The game keeps a count but not which ones, so tick them off in the route as you go.");
        }

        private void Materials(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong("Materials: the big ones", Ui.Heading));
            Ui.Write(section, width, string.Join(", ", Session.Route.Vision.MaterialsFor(Session.Vision.InRoute).Select(m => $"{m.Count:N0} {m.Name}")) + ".");
            Ui.Write(section, width, Ui.Fine("For what is switched on above, whether or not you have bought some already. The Mystic Tribute, the Gift of the Mists, the Gift of Energy and ordinary crafting parts come on top."));
        }

        private void Refresh() {
            foreach (var refresh in _refresh) refresh();
        }

        protected override void OnRouteChanged() => Refresh();
        protected override void OnStepsChanged() => Refresh();
    }
}
