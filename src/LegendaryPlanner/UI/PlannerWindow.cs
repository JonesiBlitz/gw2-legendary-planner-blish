using System;
using System.Collections.Generic;
using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Modules.Managers;
using LegendaryPlanner.Core;
using Microsoft.Xna.Framework;

namespace LegendaryPlanner.UI {

    /// <summary>
    /// The module's window: one tab per view. It can be dragged down to about one task, to keep open
    /// beside the game; what doesn't fit then (the tabs, the list of trips, the wide edges) is left out.
    /// </summary>
    internal sealed class PlannerWindow : TabbedWindow2 {
        private static readonly Point Smallest = new(340, 180);
        /// <summary>Below this the window is small: see <see cref="IsSmall"/>.</summary>
        private const int FullWidth = 700;
        /// <summary>The tabs need this much height.</summary>
        private const int FullHeight = 422;

        private readonly List<AsyncTexture2D> _icons = new();
        private readonly List<Tab> _tabs = new();

        /// <summary>The trip the route tab shows; kept here so it survives switching tabs.</summary>
        public int SelectedTrip { get; set; }

        /// <summary>Too small for more than the steps themselves.</summary>
        public bool IsSmall => Width < FullWidth || !HasTabs;
        private bool HasTabs => Height >= FullHeight;

        /// <summary>The room for the tabs' content changed.</summary>
        public event Action LaidOut;

        private readonly Tab _route;

        public PlannerWindow(Session session, ContentsManager contents, Action readProgress)
            // The background of Blish HUD's own window, and the area inside its frame, right of the tabs.
            : base(AsyncTexture2D.FromAssetId(155985), new Rectangle(40, 26, 913, 691), new Rectangle(100, 71, 809, 605)) {
            Parent = GameService.Graphics.SpriteScreen;
            Id = "LegendaryPlannerWindow";
            SavesPosition = true;
            CanResize = true;
            SavesSize = true;
            // It stays open beside the game; Escape is usually meant for the world map.
            CanCloseWithEscape = false;
            Location = new Point(200, 150);

            Tab Add(string icon, string name, Func<IView> view) {
                var texture = (AsyncTexture2D)contents.GetTexture(icon);
                _icons.Add(texture);
                // Numbered, so they keep their order when they are taken away and put back.
                var tab = new Tab(texture, view, name) { OrderPriority = _tabs.Count + 1 };
                _tabs.Add(tab);
                Tabs.Add(tab);
                return tab;
            }
            Add("tab-weapons.png", "Weapons", () => new WeaponsView(session, readProgress));
            _route = Add("tab-route.png", "Route", () => new RouteView(session, this));
            Add("tab-here.png", "On this map", () => new HereView(session, this));
            Add("tab-crafted.png", "Crafted weapons", () => new CraftedView(session));
            foreach (var accessory in session.Route.Accessories) Add($"tab-{accessory.Name.ToLowerInvariant().Replace(' ', '-')}.png", accessory.Name, () => new AccessoryView(session, accessory));
            Add("tab-about.png", "About", () => new AboutView(session));

            Plan shown = null;
            ShowTitle();
            TabChanged += (_, _) => ShowTitle();
            session.RouteChanged += OnRouteChanged;
            Disposed += (_, _) => session.RouteChanged -= OnRouteChanged;

            void OnRouteChanged() {
                if (session.Plan == shown) return;
                // On the same route, stay on the trip you were on, or go to the next one if it is finished.
                if (session.Plan == null || shown?.Order != session.Plan.Order || SelectedTrip >= shown.Trips.Count) SelectedTrip = 0;
                else {
                    int number = shown.Trips[SelectedTrip].Number;
                    SelectedTrip = Math.Max(0, session.Plan.Trips.FindIndex(t => t.Number >= number));
                }
                shown = session.Plan;
            }
        }

        public void OpenTrip(int index) {
            SelectedTrip = index;
            if (HasTabs) SelectedTab = _route;
            else if (SelectedTab != _route) {
                Tabs.Add(_route); // the first one to be added is also opened
                Tabs.Remove(_route);
            }
        }

        public override void Show() {
            base.Show();
            Size = Fit(Size); // it may have been saved on a bigger screen
        }

        protected override Point HandleWindowResize(Point newSize) => Fit(newSize);

        private static Point Fit(Point size) {
            var screen = GameService.Graphics.SpriteScreen.Size;
            return new Point(MathHelper.Clamp(size.X, Smallest.X, Math.Max(Smallest.X, screen.X)), MathHelper.Clamp(size.Y, Smallest.Y, Math.Max(Smallest.Y, screen.Y)));
        }

        protected override void OnResized(ResizedEventArgs e) {
            base.OnResized(e);
            int left = HasTabs ? 60 : 16;
            var (top, right, bottom) = IsSmall ? (52, 22, 20) : (100, 44, 41);
            ContentRegion = new Rectangle(left, top, Width - left - right, Height - top - bottom);
            ShowTabs();
            ShowTitle();
            LaidOut?.Invoke();
        }

        /// <summary>Blish HUD always draws the tabs there are, so without room there are none. The open one stays open.</summary>
        private void ShowTabs() {
            ShowSideBar = HasTabs;
            if (!HasTabs) foreach (var tab in _tabs) Tabs.Remove(tab);
            else if (Tabs.Count < _tabs.Count) {
                Tabs.Add(SelectedTab); // the first one to be added is also opened
                foreach (var tab in _tabs) if (tab != SelectedTab) Tabs.Add(tab);
            }
        }

        private void ShowTitle() {
            Title = IsSmall ? SelectedTab?.Name : "Legendary planner";
            Subtitle = IsSmall ? null : SelectedTab?.Name;
        }

        protected override void DisposeControl() {
            foreach (var icon in _icons) icon.Dispose();
            base.DisposeControl();
        }
    }
}
