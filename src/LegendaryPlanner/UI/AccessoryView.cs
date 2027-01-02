using System;
using System.Collections.Generic;
using System.Linq;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;
using Microsoft.Xna.Framework;

namespace LegendaryPlanner.UI {

    /// <summary>An accessory: which prerequisites the route includes, and everything that isn't a stop on a map.</summary>
    internal sealed class AccessoryView : SessionView {
        private readonly List<Action> _refresh = new();

        private readonly Accessory _accessory;
        private AccessoryStatus _status;

        public AccessoryView(Session session, Accessory accessory) : base(session) => _accessory = accessory;

        protected override void BuildContent() {
            int width = NewPage(12);
            Ui.Title(Page, width, $"{_accessory.Name}: what it needs");
            Ui.Write(Page, width, _accessory.Text.Intro);
            Section(Pick, true);
            Section(Switches);
            if (_accessory.Counted.Count > 0) Section(Episodes);
            Section(Days);
            Section(SecondStage);
            Section(Materials);
            Refresh();
        }

        /// <summary>A part of the page that is written again when something changes; the rest stays where it is. It always needs something in it: an empty one leaves a gap.</summary>
        /// <param name="always">Also shown to somebody who has the accessory.</param>
        private void Section(Action<FlowPanel, int> write, bool always = false) {
            var section = Ui.Column(Page, Page.Width - Ui.ScrollBar, 4);
            _refresh.Add(() => {
                foreach (var child in section.Children.ToArray()) child.Dispose();
                section.Visible = always || !_status.IsDone;
                if (section.Visible) write(section, section.Width);
            });
        }

        private void Pick(FlowPanel section, int width) {
            string name = _accessory.Name;
            if (_status.IsDone) Ui.Write(section, width, $"You have {name}, so there is nothing left to do for it.");
            else if (Session.State.Weapons.Contains(name)) Ui.Write(section, width, Ui.Fine(Session.Plan == null ? $"{name} is picked." : $"{name} is in your route: see the Route tab."));
            else Ui.Button(section, $"Add {name} to my route", () => Session.Choose(name, true), 190);
        }

        // ── Prerequisites ────────────────────────────────────────────────────

        private void Switches(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong("What to include", Ui.Heading));
            Ui.Write(section, width, Ui.Fine(Session.IsChecked
                ? "Read from your progress. Untick anything you want to leave out of the route."
                : "Not checked yet. Refresh your progress in the Weapons tab to have this filled in, or untick what you already have."));
            foreach (var (group, state, left, total) in _status.Groups) {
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

        private string Status(AccessoryGroup group, GroupState state, int left, int total) => state switch {
            GroupState.Done => ": done",
            GroupState.LeftOut => $": left out. {group.Without}",
            _ => ": in the route, " + (left == total ? Text.Count(total, "step") : $"{left} of {total} steps left") + (Session.IsUnknown(group) ? ". This couldn't be checked, so untick it if you have it." : ""),
        };

        // ── The rest ─────────────────────────────────────────────────────────

        private void Episodes(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong(_accessory.Text.Counted, Ui.Heading));
            foreach (var (mastery, count, done) in _status.Episodes) {
                string progress = done ? "done" : (Session.IsChecked ? $"{count} of {mastery.Count} achievements" : $"{mastery.Count} achievements") + (mastery.Or == null ? ", with no reward track to replace it" : $", or the {mastery.Or} in PvP or WvW");
                Ui.Write(section, width, Ui.Strong(mastery.Name, done ? Ui.Muted : null), Ui.Fine(": " + progress));
            }
        }

        private void Days(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong("Takes days, so start early", Ui.Heading));
            if (_status.Gates.Count == 0) Ui.Write(section, width, "Nothing that is still in your route.");
            foreach (string gate in _status.Gates) Ui.Write(section, width, "• " + gate);
        }

        private void SecondStage(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong(_accessory.Text.Second, Ui.Heading));
            if (_status.Insights is not var (done, needed)) Ui.Write(section, width, _accessory.Text.SecondText);
            else Ui.Write(section, width, $"Kneel at any {needed} of the 24 Season 4 mastery insights. {(Session.IsChecked ? $"You have done {done} so far. " : "")}The game keeps a count but not which ones, so tick them off in the route as you go.");
        }

        private void Materials(FlowPanel section, int width) {
            Ui.Write(section, width, Ui.Strong("Materials: the big ones", Ui.Heading));
            Ui.Write(section, width, string.Join(", ", _accessory.MaterialsFor(_status.InRoute).Select(m => $"{m.Count:N0} {m.Name}")) + ".");
            Ui.Write(section, width, Ui.Fine("For what is switched on above, whether or not you have bought some already. " + _accessory.Text.Materials));
        }

        private void Refresh() {
            _status = Session.StatusOf(_accessory);
            foreach (var refresh in _refresh) refresh();
        }

        protected override void OnRouteChanged() => Refresh();
        protected override void OnStepsChanged() => Refresh();
    }
}
