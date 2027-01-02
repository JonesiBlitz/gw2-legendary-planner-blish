using System.Collections.Generic;
using System.Linq;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;
using Microsoft.Xna.Framework;

namespace LegendaryPlanner.UI {

    /// <summary>The trips on the left, the picked one on the right.</summary>
    internal sealed class RouteView : SessionView {
        private const int ListWidth = 250;
        private const int TopHeight = 34;

        private readonly PlannerWindow _window;
        private readonly List<MenuItem> _items = new();
        private readonly List<TickRow> _rows = new();
        private Plan _shown;
        private Panel _content;
        private Panel _top;
        private FlowPanel _list;
        private FormattedLabel _title;
        private FlowPanel _trip;

        public RouteView(Session session, PlannerWindow window) : base(session) => _window = window;

        protected override void BuildContent() => Show();

        private Plan Plan => Session.Plan;

        private void Show() {
            _content?.Dispose();
            _items.Clear();
            _rows.Clear();
            _trip = null;
            _shown = Plan;
            var size = Panel.ContentRegion.Size;
            _content = new Panel { Size = size, Parent = Panel };

            if (Plan == null) {
                Ui.Write(_content, size.X, Message());
                return;
            }

            _top = new Panel { Size = new Point(size.X, TopHeight), Parent = _content };
            _list = Ui.Column(_content, ListWidth, 0, size.Y - TopHeight, true);
            _list.Top = TopHeight;
            _list.Visible = !_window.IsSmall;
            var menu = new Menu { Width = ListWidth - Ui.ScrollBar, HeightSizingMode = SizingMode.AutoSize, MenuItemHeight = 26, CanSelect = true, Parent = _list };
            for (int i = 0; i < Plan.Trips.Count; i++) AddItem(menu, i, $"{i + 1}. {Plan.Trips[i].Area}");
            if (Plan.AtTheEnd.Count > 0) AddItem(menu, Plan.Trips.Count, "Finish up");
            _window.SelectedTrip = MathHelper.Clamp(_window.SelectedTrip, 0, _items.Count - 1);
            Refresh();
            ShowTop();
            ShowTrip();
        }

        /// <summary>A small window has no list: just the trip, and buttons to go to another.</summary>
        protected override void OnLaidOut() {
            if (Plan == null || _trip == null) {
                Show();
                return;
            }
            _content.Size = Panel.ContentRegion.Size;
            _top.Width = _content.Width;
            _list.Visible = !_window.IsSmall;
            _list.Height = _content.Height - TopHeight;
            _title.Visible = !_window.IsSmall;
            _trip.Left = TripLeft;
            Ui.Fit(_trip, _content.Width - TripLeft, _content.Height - TopHeight);
            ShowTop();
        }

        private int TripLeft => _window.IsSmall ? 0 : ListWidth + 10;

        private void ShowTop() {
            _top.ClearChildren();
            if (_window.IsSmall) {
                int trip = _window.SelectedTrip;
                Ui.Button(_top, "<", () => Select(trip - 1), 30).Enabled = trip > 0;
                var next = Ui.Button(_top, ">", () => Select(trip + 1), 30);
                next.Left = 34;
                next.Enabled = trip + 1 < _items.Count;
                int room = _top.Width - 74;
                if (Session.IsStale) {
                    var clear = Ui.Button(_top, "Clear done", Session.Rebuild, 90);
                    clear.Left = _top.Width - clear.Width;
                    clear.BasicTooltipText = "Take finished steps off the route. The rest stays in the same order.";
                    room -= clear.Width + 6;
                }
                _ = new Label { Text = _items[trip].Text, TextColor = Ui.Heading, Font = Blish_HUD.GameService.Content.DefaultFont16, Location = new Point(74, 3), Size = new Point(room, 20), Parent = _top };
            } else if (Session.IsStale) {
                Ui.Button(_top, "Clear finished", Session.Rebuild, 130);
                Ui.Write(_top, _top.Width - 150, "Takes finished steps off the route. The rest stays in the same order.").Location = new Point(145, 5);
            } else {
                int room = _top.Width;
                if (Session.Shorter is { } shorter) {
                    var use = Ui.Button(_top, "Use a shorter route", Session.UseShorter, 160);
                    use.Left = room - use.Width;
                    use.BasicTooltipText = $"{Text.Count(shorter.Trips, "trip")} and {Text.Count(shorter.Stops, "stop")} fewer than this one. The order will be different.";
                    room = use.Left - 10;
                }
                Ui.Write(_top, room, Summary(room).ToArray()).Top = 5;
            }
        }

        private void AddItem(Menu menu, int index, string text) {
            var item = new MenuItem(text) { Parent = menu };
            item.Click += (_, _) => Select(index);
            _items.Add(item);
        }

        private void Select(int index) {
            if (index == _window.SelectedTrip && _trip != null) return;
            _window.SelectedTrip = index;
            Refresh();
            ShowTop();
            ShowTrip();
        }

        private Span Message() {
            if (Session.IsPlanning) return "Working out your route…";
            if (Session.PlanError != null) return $"Couldn't build the route: {Session.PlanError}";
            if (Session.HasCollectionWeapon) return "Nothing left to do for what you picked.";
            return Session.State.Weapons.Count > 0
                ? "The weapons you picked are crafted ones: see the Crafted weapons tab."
                : "Pick one or more legendaries in the Weapons tab to get a route.";
        }

        private IEnumerable<Span> Summary(int room) {
            var s = Plan.Summary;
            yield return Ui.Strong($"{Text.Count(s.Trips, "map trip")}, {Text.Count(s.Stops, "stop")}");
            if (room > 580 && s.Weapons > 1 && Session.ChosenAccessories.Count == 0 && s.TripsSeparately > s.Trips) yield return Ui.Fine($"   One weapon at a time: {Text.Count(s.TripsSeparately, "trip")}, {Text.Count(s.StopsSeparately, "stop")}.");
        }

        // ── One trip ─────────────────────────────────────────────────────────

        private void ShowTrip() {
            _trip?.Dispose();
            _rows.Clear();
            _trip = Ui.Column(_content, _content.Width - TripLeft, 10, _content.Height - TopHeight, true);
            _trip.Location = new Point(TripLeft, TopHeight);
            int width = _trip.Width - Ui.ScrollBar;
            int index = _window.SelectedTrip;

            if (index >= Plan.Trips.Count) {
                _title = Title(width, "Finish up");
                foreach (var p in Plan.AtTheEnd) Prepare(width, "Finish", p);
                return;
            }

            var trip = Plan.Trips[index];
            _title = Title(width, $"Trip {index + 1} · {trip.Area}");
            var sellers = Session.NeedsTributes ? Session.Crafted.VendorsIn(trip.Area) : new List<string>();
            if (sellers.Count > 0) Ui.Write(_trip, width, Ui.Fine($"Tributes for your crafted weapons are also sold here: {string.Join(", ", sellers)}."));

            if (trip.Finish.Count + trip.Unlock.Count + trip.Make.Count > 0) {
                Ui.Write(_trip, width, Ui.Strong("Before you go", Ui.Heading));
                foreach (var p in trip.Finish) Prepare(width, "Finish", p);
                foreach (var stage in trip.Unlock) Unlock(width, stage);
                foreach (var p in trip.Make) Prepare(width, Session.Route.IsAccessory(p.Stage.Weapon) ? "First, for" : "Make for", p); // also things to buy or wait for
                Ui.Write(_trip, width, Ui.Strong("Then, on the map", Ui.Heading));
            }
            foreach (var stop in trip.Stops) _rows.Add(StopRow.Add(_trip, width, Session, stop));

            if (index + 1 < _items.Count) Ui.Button(_trip, "Next trip", () => Select(index + 1));
        }

        /// <summary>Left out of a small window, which has it above the trip.</summary>
        private FormattedLabel Title(int width, string text) {
            var title = Ui.Title(_trip, width, text);
            title.Visible = !_window.IsSmall;
            return title;
        }

        /// <summary>A collection to unlock; ticked by hand when the API doesn't say it already is.</summary>
        private void Unlock(int width, Stage stage) {
            var row = new TickRow(_trip, width, Session, Session.UnlockKeys(stage), $"Unlock {stage}", () => Session.IsUnlocked(stage));
            _rows.Add(row);
            Ui.Write(row.Body, row.BodyWidth, Ui.Strong($"Unlock {stage}"));
        }

        /// <summary>Things to craft or buy, each with its own box.</summary>
        private void Prepare(int width, string lead, Preparation p) {
            Ui.Write(_trip, width, Ui.Strong($"{lead} {p.Stage}"));
            foreach (var step in p.Steps) _rows.Add(MakeRow.Add(_trip, width, Session, step));
        }

        // ── Keeping up ───────────────────────────────────────────────────────

        private void Refresh() {
            for (int i = 0; i < _items.Count; i++) {
                var keys = i < Plan.Trips.Count ? Plan.Trips[i].Keys : Plan.AtTheEnd.SelectMany(p => p.Steps).Select(s => s.Key);
                _items[i].TextColor = i == _window.SelectedTrip ? Ui.Heading : Session.IsDone(keys) ? new Color(110, 110, 110) : Color.White;
            }
            foreach (var row in _rows) row.Refresh();
        }

        protected override void OnRouteChanged() {
            // The same route gone out of date: leave the list where it was scrolled to.
            if (Plan != null && Plan == _shown) ShowTop();
            else Show();
        }

        protected override void OnStepsChanged() {
            if (Plan != null && _trip != null) Refresh();
        }
    }
}
