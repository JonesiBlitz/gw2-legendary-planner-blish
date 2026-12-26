using System;
using System.Collections.Generic;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Modules.Managers;
using LegendaryPlanner.Core;
using Microsoft.Xna.Framework;

namespace LegendaryPlanner.UI {

    /// <summary>The module's window: one tab per view.</summary>
    internal sealed class PlannerWindow : TabbedWindow2 {
        private readonly List<AsyncTexture2D> _icons = new();

        /// <summary>The trip the route tab shows; kept here so it survives switching tabs.</summary>
        public int SelectedTrip { get; set; }

        private readonly Tab _route;

        public PlannerWindow(Session session, ContentsManager contents, Action readProgress)
            // The background of Blish HUD's own window, and the area inside its frame, right of the tabs.
            : base(AsyncTexture2D.FromAssetId(155985), new Rectangle(40, 26, 913, 691), new Rectangle(100, 71, 809, 605)) {
            Parent = Blish_HUD.GameService.Graphics.SpriteScreen;
            Title = "Legendary precursors";
            Id = "LegendaryPlannerWindow";
            SavesPosition = true;
            // It stays open beside the game; Escape is usually meant for the world map.
            CanCloseWithEscape = false;
            Location = new Point(200, 150);

            Tab Add(string icon, string name, Func<IView> view) {
                var texture = (AsyncTexture2D)contents.GetTexture(icon);
                _icons.Add(texture);
                var tab = new Tab(texture, view, name);
                Tabs.Add(tab);
                return tab;
            }
            Add("tab-weapons.png", "Weapons", () => new WeaponsView(session, readProgress));
            _route = Add("tab-route.png", "Route", () => new RouteView(session, this));
            Add("tab-here.png", "On this map", () => new HereView(session, this));
            Add("tab-crafted.png", "Crafted weapons", () => new CraftedView(session));
            Add("tab-about.png", "About", () => new AboutView(session));

            Subtitle = SelectedTab?.Name;
            TabChanged += (_, e) => Subtitle = e.NewValue?.Name;
            session.RouteChanged += OnRouteChanged;
            Disposed += (_, _) => session.RouteChanged -= OnRouteChanged;

            void OnRouteChanged() {
                if (session.IsPlanning) SelectedTrip = 0;
            }
        }

        public void OpenTrip(int index) {
            SelectedTrip = index;
            SelectedTab = _route;
        }

        protected override void DisposeControl() {
            foreach (var icon in _icons) icon.Dispose();
            base.DisposeControl();
        }
    }
}
