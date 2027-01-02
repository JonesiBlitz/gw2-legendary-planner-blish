using System;
using System.Collections.Generic;
using System.Linq;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    /// <summary>Pick legendaries, and load what the account has already done.</summary>
    internal sealed class WeaponsView : SessionView {
        private readonly Action _readProgress;
        private readonly List<Action> _refresh = new();
        private readonly List<Panel> _cells = new();
        private Label _status;
        private StandardButton _clear;
        private bool _refreshing;
        private bool _sure;

        public WeaponsView(Session session, Action readProgress) : base(session) => _readProgress = readProgress;

        protected override void BuildContent() {
            int width = NewPage(8);
            var page = Page;

            var news = Ui.Column(page, width);
            _refresh.Add(() => {
                news.Visible = Session.NewVersion != null;
                if (news.Visible && news.Children.Count == 0) Ui.NewVersion(news, news.Width, Session.NewVersion);
            });

            Ui.Title(page, width, "1. Pick your legendaries");
            Group(page, width, "Generation 1", Session.Route.Weapons.Where(w => w.Gen == 1).Select(w => (w.Name, Left(w))));
            Group(page, width, "Generation 2", Session.Route.Weapons.Where(w => w.Gen == 2).Select(w => (w.Name, Left(w))));
            Group(page, width, "Generation 2, crafted: a checklist instead of a route", Session.Crafted.Weapons.Select(w => (w.Name, LeftToCraft(w))));
            Group(page, width, "Accessories and backpack: with everything they need first, see their own tabs", Session.Route.Weapons.Where(w => w.IsAccessory).Select(w => (w.Name, Left(w))));
            var all = Ui.Row(page, width);
            Ui.Button(all, "Select all weapons", () => Session.Choose(Session.AllWeapons.Concat(Session.ChosenAccessories.Select(a => a.Name)).ToList()), 170);
            Ui.Button(all, "Clear", () => Session.Choose(Enumerable.Empty<string>()));

            Ui.Title(page, width, "2. Your progress (optional)");
            var buttons = Ui.Row(page, width);
            Ui.Button(buttons, "Refresh my progress", _readProgress, 180);
            _clear = Ui.Button(buttons, "", ClearTicks, 220);
            _status = new Label { Width = width, WrapText = true, AutoSizeHeight = true, TextColor = Ui.Muted, Parent = page };
            _refresh.Add(ShowStatus);
            Refresh();
        }

        private Func<int> Left(Weapon w) => () => Session.CountLeft(w);
        private Func<int> LeftToCraft(CraftedWeapon w) => () => w.Left(Session.State.Ticks).Count;

        private void Group(Container page, int width, string title, IEnumerable<(string Name, Func<int> Left)> weapons) {
            Ui.Write(page, width, Ui.Strong(title));
            var grid = Ui.Row(page, width, CellGap);
            foreach (var (name, left) in weapons) {
                var cell = new Panel { Width = CellWidth(width), Height = 20, Parent = grid }; // a checkbox is only as wide as its text
                _cells.Add(cell);
                var box = new Checkbox { Height = 20, Parent = cell };
                box.CheckedChanged += (_, e) => {
                    if (!_refreshing) Session.Choose(name, e.Checked);
                };
                _refresh.Add(() => {
                    int n = left();
                    box.Text = n > 0 ? $"{name} ({n} left)" : $"{name} (done)";
                    box.Checked = Session.State.Weapons.Contains(name);
                });
            }
        }

        private const int CellGap = 4;

        /// <summary>As many weapons side by side as fit.</summary>
        private static int CellWidth(int width) {
            int columns = Math.Max(1, width / 240);
            return (width - CellGap * (columns - 1)) / columns;
        }

        protected override void OnLaidOut() {
            base.OnLaidOut();
            foreach (var cell in _cells) cell.Width = CellWidth(Page.Width - Ui.ScrollBar);
        }

        private void ShowStatus() {
            var at = Session.State.ProgressAt;
            string loaded = at == null
                ? "No progress loaded: every step counts as still to do, unless you tick it."
                : $"Progress read {at.Value.ToLocalTime():g}. The API can lag a few minutes behind the game.";
            if (at != null && Session.ChosenAccessories.Count > 0 && !Session.IsChecked) loaded += $" That was before {Session.ChosenAccessories.Last().Name} could be checked here, so refresh it to see what you already have.";
            _status.Text = Session.ProgressMessage == null ? loaded : $"{Session.ProgressMessage}\n{loaded}";
            int ticks = Session.State.Ticks.Count;
            _clear.Text = _sure ? "Really? They can't be got back" : $"Clear my ticks ({ticks})";
            _clear.Enabled = ticks > 0;
        }

        /// <summary>Hand ticks exist nowhere else, so it takes a second click.</summary>
        private void ClearTicks() {
            bool sure = _sure;
            _sure = !sure;
            if (sure) Session.ClearTicks();
            else ShowStatus();
        }

        private void Refresh() {
            _refreshing = true;
            foreach (var refresh in _refresh) refresh();
            _refreshing = false;
        }

        protected override void OnRouteChanged() => Refresh();
        protected override void OnStepsChanged() => Refresh();
    }
}
