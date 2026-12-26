using Blish_HUD.Controls;
using LegendaryPlanner.Core;

namespace LegendaryPlanner.UI {

    internal sealed class AboutView : SessionView {
        public AboutView(Session session) : base(session) { }

        protected override void BuildContent(Container panel) {
            var page = Ui.Column(panel, panel.ContentRegion.Width, 10, panel.ContentRegion.Height, true);
            int width = page.Width - Ui.ScrollBar;

            Ui.Title(page, width, "How it works");
            Ui.Write(page, width, "Lines up the precursor collections so one boss or event counts for as many weapons as possible, and each trip to a map does everything it can there. Fewest stops come first, then fewest trips. Work through the trips from top to bottom, doing what is under \"Before you go\" first.");
            Ui.Write(page, width, "Click a [&…] code to copy it, paste it in chat and click it there to open the map. Orange names open the wiki in your browser.");
            Ui.Write(page, width, "Boss timers and daily limits aren't considered, and a few ordering rules may be missing, so check a stop's wiki page if it looks out of order. You also need the Legendary Crafting mastery for each collection, unlocked from Grandmaster Craftsman Hobbs in Lion's Arch.");

            Ui.Title(page, width, "Version");
            if (Session.NewVersion != null) Ui.NewVersion(page, width, Session.NewVersion);
            else Ui.Write(page, width, $"You have version {UpdateCheck.Current}. New ones are on the ", Ui.Web(UpdateCheck.DownloadPage, "download page"), ".");

            Ui.Title(page, width, "Credits");
            Ui.Write(page, width, "Steps, notes, tips and directions come from the ", Ui.Web("https://wiki.guildwars2.com/", "Guild Wars 2 Wiki"), ", written by its contributors and shortened here. That text is available under the ", Ui.Web("https://www.gnu.org/licenses/fdl-1.3.html", "GNU Free Documentation License 1.3"), " (", Ui.Wiki("Guild Wars 2 Wiki:Copyrights", "the wiki's terms"), "). Each step's name links to its page.");
            Ui.Write(page, width, Ui.Fine($"Collection data from {Session.Route.GeneratedAt:d MMMM yyyy}."));

            Ui.Title(page, width, "Unofficial fan module");
            Ui.Write(page, width, "This is an unofficial fan tool and is not affiliated with ArenaNet or NCSoft.");
            Ui.Write(page, width, Ui.Fine("© ArenaNet LLC. All rights reserved. NCSOFT, ArenaNet, Guild Wars, Guild Wars 2, GW2 and all associated logos, designs, and composite marks are trademarks or registered trademarks of NCSOFT Corporation. All other trademarks are the property of their respective owners."));
        }
    }
}
