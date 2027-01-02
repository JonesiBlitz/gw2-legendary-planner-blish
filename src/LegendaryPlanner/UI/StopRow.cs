using System.Collections.Generic;
using System.Linq;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    /// <summary>One stop: where, what to bring, what it ticks off and how to do it.</summary>
    internal static class StopRow {
        public static TickRow Add(Container parent, int width, Session session, Stop stop) {
            var row = new TickRow(parent, width, session, stop.Steps.Select(s => s.Key).ToList(), stop.Target);

            var title = new List<Span> { Ui.Wiki(session.Route.PageOf(stop.Target), stop.Target, bold: true) };
            if (stop.ReturnVisit) title.Add(Ui.Fine(" (return visit)"));
            Ui.Write(row.Body, row.BodyWidth, title, Blish_HUD.ContentService.FontSize.Size16);

            if (stop.Waypoint != null) Ui.Write(row.Body, row.BodyWidth, stop.Waypoint + "  ", Ui.CopyCode(stop.Code, stop.Waypoint));
            var bring = stop.Bring.Where(b => !b.After).Select(b => string.IsNullOrEmpty(b.How) ? b.Name : $"{b.Name} ({b.How})").ToList();
            var after = stop.Bring.Where(b => b.After).Select(b => b.Name).ToList();
            if (bring.Count > 0) Ui.Write(row.Body, row.BodyWidth, Ui.Strong("Bring: "), string.Join(", ", bring));
            if (after.Count > 0) Ui.Write(row.Body, row.BodyWidth, Ui.Strong("Only after: "), Text.Some(after));
            var ticksOff = session.TicksOff(stop);
            if (ticksOff.Count > 0) Ui.Write(row.Body, row.BodyWidth, Ui.Fine($"Ticks off {string.Join(", ", ticksOff)}"));
            foreach (var fetch in stop.Fetches) Ui.Write(row.Body, row.BodyWidth, Ui.Fine($"Get {fetch.Step.Name}, needed for {Text.Some(fetch.UsedFor)} ({(session.Route.IsAccessory(fetch.Weapon) ? fetch.Collection : fetch.Stage.ToString())}). It isn't on the game's own list."));
            Ui.Notes(row.Body, row.BodyWidth, session, stop.Steps.Select(s => s.Step));
            return row;
        }
    }
}
