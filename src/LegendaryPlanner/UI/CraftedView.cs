using System.Collections.Generic;
using System.Linq;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    /// <summary>
    /// The Generation 2 weapons without collections: what is left to craft, Tribute totals and
    /// who sells them. Recipe materials are left to the wiki and crafting sites.
    /// </summary>
    internal sealed class CraftedView : SessionView {
        private readonly List<TickRow> _rows = new();
        private Container _panel;
        private FlowPanel _page;
        private Label _totals;
        private List<CraftedWeapon> _shown;

        public CraftedView(Session session) : base(session) { }

        protected override void BuildContent(Container panel) {
            _panel = panel;
            Show();
        }

        private void Show() {
            _page?.Dispose();
            _rows.Clear();
            _totals = null;
            _page = Ui.Column(_panel, _panel.ContentRegion.Width, 8, _panel.ContentRegion.Height, true);
            int width = _page.Width - Ui.ScrollBar;
            Ui.Title(_page, width, "Crafted weapons: your checklist");
            Ui.Write(_page, width, Ui.Fine("These Generation 2 precursors have no collections or events. Each is three crafts in a row (a recipe can only be bought once you own the item before it), then the gift. Buy Tributes from any vendor below and craft them into shards. Each craft links to its wiki page for the materials."));

            var chosen = _shown = Session.ChosenCrafted;
            if (chosen.Count == 0) {
                Ui.Write(_page, width, "Pick a crafted weapon in the Weapons tab to get its checklist.");
                return;
            }

            _totals = new Label { Width = width, WrapText = true, AutoSizeHeight = true, Parent = _page };
            foreach (var w in chosen) {
                Ui.Write(_page, width, Ui.Wiki(w.Name, bold: true), Ui.Fine($"   Each {w.Shard} takes one {w.Tribute}, which costs {w.TributeCost} map currency."));
                foreach (var craft in w.Crafts) {
                    string key = w.KeyOf(craft);
                    var row = new TickRow(_page, width, Session, new[] { key }, craft.Item, () => Session.State.Ticks.Contains(key));
                    Ui.Write(row.Body, row.BodyWidth, Ui.Wiki(craft.Item), $": {craft.How}");
                    _rows.Add(row);
                }
            }

            Ui.Write(_page, width, Ui.Strong("Where to buy Tributes", Ui.Heading));
            foreach (string currency in Session.Crafted.Currencies)
                Ui.Write(_page, width, Ui.Strong(currency + ": "), string.Join("; ", Session.Crafted.Vendors.Where(v => v.Currency == currency).Select(v => v.Zones.Count > 0 ? $"{v.Name} ({string.Join(", ", v.Zones)})" : v.Name)));
            ShowTotals();
        }

        private void ShowTotals() {
            var t = CraftedData.Totals(Session.ChosenCrafted, Session.State.Ticks);
            string sheets = string.Join(", ", t.Sheets.Select(s => $"{s.Amount:N0} {s.Currency}"));
            _totals.Text = t.Tributes == 0
                ? "Everything is made."
                : $"Tributes: {t.Tributes:N0}, costing {t.MapCurrency:N0} map currency (you can mix them)." + (sheets.Length > 0 ? $"\nRecipe sheets: {sheets}." : "");
        }

        protected override void OnRouteChanged() {
            if (!_shown.SequenceEqual(Session.ChosenCrafted)) Show();
        }

        protected override void OnStepsChanged() {
            foreach (var row in _rows) row.Refresh();
            if (_totals != null) ShowTotals();
        }
    }
}
