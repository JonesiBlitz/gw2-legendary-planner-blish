using System;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    /// <summary>A tab that follows the session, and the size of the window, for as long as it is open.</summary>
    internal abstract class SessionView : View {
        private PlannerWindow _window;

        protected Session Session { get; }
        /// <summary>Where the tab goes; its ContentRegion is the room there is.</summary>
        protected Container Panel { get; private set; }
        /// <summary>The scrolling column most tabs consist of.</summary>
        protected FlowPanel Page { get; private set; }

        protected SessionView(Session session) => Session = session;

        protected sealed override void Build(Container buildPanel) {
            Panel = buildPanel;
            BuildContent();
            Session.RouteChanged += OnRouteChanged;
            Session.StepsChanged += OnStepsChanged;
            _window = buildPanel as PlannerWindow;
            if (_window == null) return;
            _window.LaidOut += OnLaidOut;
            OnLaidOut(); // in case the size changed while this was being built
        }

        protected override void Unload() {
            Session.RouteChanged -= OnRouteChanged;
            Session.StepsChanged -= OnStepsChanged;
            if (_window != null) _window.LaidOut -= OnLaidOut;
        }

        /// <summary>Starts the page over, empty.</summary>
        /// <returns>How wide its text can be.</returns>
        protected int NewPage(int gap) {
            Page?.Dispose();
            Page = Ui.Column(Panel, Panel.ContentRegion.Width, gap, Panel.ContentRegion.Height, true);
            return Page.Width - Ui.ScrollBar;
        }

        protected abstract void BuildContent();
        protected virtual void OnRouteChanged() { }
        protected virtual void OnStepsChanged() { }

        /// <summary>The window has another size.</summary>
        protected virtual void OnLaidOut() {
            if (Page != null) Ui.Fit(Page, Panel.ContentRegion.Width, Panel.ContentRegion.Height);
        }
    }
}
