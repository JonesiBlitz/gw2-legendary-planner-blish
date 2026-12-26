using System.Collections.Generic;
using System.Linq;
using Blish_HUD;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    /// <summary>What the route has for the map you are on, from the game's Mumble data.</summary>
    internal sealed class HereView : SessionView {
        private readonly PlannerWindow _window;
        private readonly List<TickRow> _rows = new();
        private Container _panel;
        private FlowPanel _page;
        private Plan _shown;

        public HereView(Session session, PlannerWindow window) : base(session) => _window = window;

        protected override void BuildContent(Container panel) {
            _panel = panel;
            GameService.Gw2Mumble.CurrentMap.MapChanged += OnMapChanged;
            Show();
        }

        protected override void Unload() {
            GameService.Gw2Mumble.CurrentMap.MapChanged -= OnMapChanged;
            base.Unload();
        }

        private void OnMapChanged(object sender, ValueEventArgs<int> e) => Show();

        private void Show() {
            _page?.Dispose();
            _rows.Clear();
            _shown = Session.Plan;
            _page = Ui.Column(_panel, _panel.ContentRegion.Width, 10, _panel.ContentRegion.Height, true);
            int width = _page.Width - Ui.ScrollBar;

            int map = GameService.Gw2Mumble.CurrentMap.Id;
            string name = Session.Guide.NameOf(map);
            Ui.Title(_page, width, name ?? "This map");

            if (Session.NeedsTributes) {
                var sellers = Session.Guide.TributeVendorsOn(map);
                if (sellers.Count > 0) Ui.Write(_page, width, Ui.Fine($"Tributes for your crafted weapons are sold here: {string.Join(", ", sellers)}."));
            }

            if (Session.Plan == null) {
                Ui.Write(_page, width, Session.IsPlanning ? "Working out your route…" : "There is no route yet. Pick weapons in the Weapons tab.");
                return;
            }

            var stops = Session.Guide.StopsOn(Session.Plan, map, Session.Left);
            var ready = stops.Where(s => s.Ready).ToList();
            var make = stops.Where(s => !s.Ready && s.MakeFirst.Count > 0).ToList();
            var later = stops.Where(s => !s.Ready && s.MakeFirst.Count == 0).ToList();
            if (ready.Count > 0) Ui.Write(_page, width, Ui.Strong("You can do these now", Ui.Heading));
            else Ui.Write(_page, width, stops.Count > 0 ? "Nothing on this map can be done right away." : "Your route has nothing left on this map.");
            foreach (var s in ready) Add(width, s);

            if (make.Count > 0) Ui.Write(_page, width, Ui.Strong("Craft or get something first, then do these", Ui.Heading));
            foreach (var s in make) Add(width, s);

            int next = Session.NextTrip();
            if (ready.Count == 0 && next >= 0) Ui.Write(_page, width, "Next on your route: ", Ui.Link($"trip {next + 1}, {Session.Plan.Trips[next].Area}", () => _window.OpenTrip(next)));

            if (later.Count == 0) return;
            Ui.Write(_page, width, Ui.Strong("Later on this map", Ui.Heading));
            foreach (var s in later)
                Ui.Write(_page, width, TripLink(s), "  ", Ui.Wiki(Text.PageOf(s.Stop.Target), s.Stop.Target), Ui.Fine($"  Waits for: {Text.Some(s.WaitingFor)}"));
        }

        private void Add(int width, StopHere here) {
            var blockers = here.Blockers.ToList();
            bool partly = here.Partly && blockers.Count > 0;
            Ui.Write(_page, width, TripLink(here), Ui.Fine(partly ? $"  Now it counts for {string.Join(", ", here.ReadyFor)} only. The route comes later, for the others too, after: {Text.Some(blockers)}" : ""));
            foreach (var (stage, step) in here.MakeFirst) _rows.Add(MakeRow.Add(_page, width, Session, step, stage));
            _rows.Add(StopRow.Add(_page, width, Session, here.Stop));
        }

        private Span TripLink(StopHere here) => Ui.Link($"Trip {here.TripIndex + 1}", () => _window.OpenTrip(here.TripIndex));

        protected override void OnRouteChanged() {
            if (Session.Plan == null || Session.Plan != _shown) Show();
        }

        // Ticked rows are only dimmed, so nothing jumps while you are ticking.
        protected override void OnStepsChanged() {
            foreach (var row in _rows) row.Refresh();
        }
    }
}
