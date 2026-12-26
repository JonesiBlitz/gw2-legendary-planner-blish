using System;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    /// <summary>A tab that follows the session for as long as it is open.</summary>
    internal abstract class SessionView : View {
        protected Session Session { get; }

        protected SessionView(Session session) => Session = session;

        protected sealed override void Build(Container buildPanel) {
            BuildContent(buildPanel);
            Session.RouteChanged += OnRouteChanged;
            Session.StepsChanged += OnStepsChanged;
        }

        protected override void Unload() {
            Session.RouteChanged -= OnRouteChanged;
            Session.StepsChanged -= OnStepsChanged;
        }

        protected abstract void BuildContent(Container panel);
        protected virtual void OnRouteChanged() { }
        protected virtual void OnStepsChanged() { }
    }
}
