# Legendary Precursor Planner

An unofficial [Blish HUD](https://blishhud.com/) module for Guild Wars 2. Pick the legendary
weapons you want and it plans one route through their precursor collections, so one boss, event
or map trip counts for as many weapons as possible. It also routes the legendary accessories Vision
and Aurora and the fractal backpack Ad Infinitum from nothing, with all their collections and
everything those need, such as the Season 4 skyscale, the Wayfarer's Henge or the crafting in between.

- **Weapons**: the 24 weapons with collections, and the 12 crafted Generation 2 ones.
- **Route**: every trip and stop in order, with the wiki's notes and tips, what to craft, buy or
  unlock before you go, and what to bring. Click a waypoint code to copy it for chat.
- **On this map**: what you can do on the map you are on now, and what comes later and why.
- **Crafted weapons**: a checklist with Tribute totals and who sells them.
- **Vision**, **Aurora** and **Ad Infinitum**: what it needs, what you have of it, and what to leave
  out of the route.
- "Unlock" lines have a box to tick for a collection book you have already used: the API doesn't
  always say so.
- Finished steps drop out through your account progress (optional) and the boxes you tick.

Recipe materials and inventory checks are left out on purpose; other sites do those better.

## Install

You need Guild Wars 2 on Windows. There is nothing to build: you download one file and put it in a
folder.

### 1. Get Blish HUD

Skip this if you already use it.

1. Download [Blish HUD](https://blishhud.com/) and extract the whole zip into a folder of its own,
   not the Guild Wars 2 folder.
2. In the game's graphics options, set **Resolution** to **Windowed Fullscreen**. Blish HUD can't
   draw over **Fullscreen**.
3. Run `Blish HUD.exe` once, then close it again. That creates the folders used below.

### 2. Add the module

1. Open the [latest release](../../releases/latest) and, under **Assets**, download
   `LegendaryPlanner.bhm`. The "Source code" files there are not what you need.
2. Close Blish HUD if it is running. It only looks for new modules when it starts.
3. Move the file into `Documents\Guild Wars 2\addons\blishhud\modules`. Don't unzip or open it.

### 3. Turn it on

1. Start Blish HUD and the game, and log in to a character.
2. Click the Blish HUD icon at the top left of the screen (or press Ctrl+Shift+B) and open the
   **Settings** tab.
3. Under **Manage Modules**, pick **Legendary Precursor Planner**.
4. To have finished steps drop out by themselves, tick both boxes under **API Permissions**. They
   can only be changed while the module is off.
5. Click **Enable Module**. It should then look like this:

   <img src="docs/images/enable-module.jpg" width="720" alt="Blish HUD settings: Legendary Precursor Planner picked under Manage Modules, enabled, with Account and Progression ticked">

6. This icon appears at the top left of the screen: <img src="docs/images/icon.png" height="32" alt="a gold star at the end of a path">
   Click it to open the planner, and again to close it. Escape leaves it open, so you can close the
   world map without losing it.

### 4. Add an API key (optional)

Without a key everything still works, but you tick off finished steps yourself. If another module
already reads your account, you probably have a key set up.

1. Create a key on [your ArenaNet account page](https://account.arena.net/applications), with at
   least **account**, **characters** and **progression** ticked. Blish HUD suggests ticking them
   all, because other modules may need the rest.
2. In Blish HUD's **Settings** tab, open **Manage API Keys**, paste the key and click **Register**.
3. In the planner's **Weapons** tab, click **Refresh my progress**. The time of the last read shows
   below the button.

A key can only read your account, not change anything. Still, paste it only into Blish HUD and never
send it to anyone, whoever asks.

### First use

The icons down the left side of the window are its tabs.

Drag the bottom right corner to resize the window; it remembers its size. Make it small to keep it
open while you play: below a certain size it leaves out the list of trips, and then the tabs, until about
one task is left. The **<** and **>** buttons go to another trip. Make it bigger to get the rest back.

1. **Weapons**: tick the weapons you want. The number is how many steps each has left.

   <img src="docs/images/weapons.jpg" width="720" alt="Weapons tab: a checkbox for each legendary weapon with the steps left, and the Refresh my progress button">

2. **Route**: work through the trips from top to bottom and tick each stop when it's done. Do what is
   under "Before you go" first. Click a `[&...]` code to copy it, then paste it in chat to find the
   waypoint. Orange names open the wiki.

   The route stays the same while you work through it, also after a restart. **Clear finished** only
   takes finished steps off it. A new one is planned when you pick other legendaries. If a shorter one turns
   up, **Use a shorter route** appears; until you click it, nothing moves.

   <img src="docs/images/route.jpg" width="720" alt="Route tab: the list of map trips on the left, and the stops of the picked trip with hints on the right">

3. **On this map**: what you can do on the map you are on now, and what is better left for later.

   <img src="docs/images/on-this-map.jpg" width="720" alt="On this map tab in Southsun Cove: the stops that can be done now, with waypoints and hints">

4. **Crafted weapons**: a checklist for the Generation 2 weapons that are crafted and have no route.

   <img src="docs/images/crafted-weapons.jpg" width="720" alt="Crafted weapons tab: Tribute and recipe totals, and the crafts for each weapon">

5. **Vision**, **Aurora** and **Ad Infinitum**: each big thing they need first, such as the Season 4
   skyscale and Rift Repair, the Wayfarer's Henge and the scavenger hunts for the Sentient Seed, or
   your personal fractal level. What you have already is marked done once your progress is read.
   Untick anything else you want to leave out of the route, or have and can't be checked. The tab also
   shows how far you are with the episode achievements, what takes days, and the main materials.

   For Vision II the game only says how many insights you kneeled at, not which, so tick those yourself.

6. **About**: how the planner works, and credits.

   <img src="docs/images/about.jpg" width="720" alt="About tab: how it works, credits and legal notes">

### Update

The planner tells you when a new version is out: a message when it starts, and a link in its
**Weapons** tab. To do that it asks GitHub for the latest version each time it starts; you can turn
that off with **Tell me about new versions** in the module's settings.

To update, close Blish HUD, download the new `LegendaryPlanner.bhm` and replace the old one in the `modules`
folder. If your browser named it `LegendaryPlanner (1).bhm`, delete the old file so only one is
left. Your weapons and ticks are kept.

### If something is wrong

| Problem | Try |
| --- | --- |
| The module isn't in the list | Check that the file ends in `.bhm` and is in the `modules` folder above, then restart Blish HUD. |
| Blish HUD doesn't show over the game | Set the game to Windowed Fullscreen. If the game runs as administrator, Blish HUD has to as well. |
| Your progress doesn't load | Check the key's permissions, and both boxes under **API Permissions**. Then click **Refresh my progress**. |
| Vision, Aurora or Ad Infinitum lists something you already have | Refresh your progress. If it is still there, untick it in its own tab, or tick the step off in the route. |
| A collection you unlocked still says "Unlock" | Tick its box. The game's API leaves some collections out. |
| Anything else with Blish HUD | See its [troubleshooting guide](https://blishhud.com/docs/user/troubleshooting/). |

To remove the module, close Blish HUD and delete the `.bhm`. Your weapons and ticks are in
`Documents\Guild Wars 2\addons\blishhud\legendary-planner`; delete that folder too if you don't
want them.

---

The rest of this page is for people who work on the module.

## Name

Keep the namespace (`jonesiblitz.legendaryplanner`) as it is. Blish HUD knows the module by it, so a
new one would count as a different module.

## Build

Needs the .NET SDK 8 or later on Windows. The .NET Framework reference files come from NuGet.

```powershell
dotnet build src/LegendaryPlanner -c Release
```

This makes `src\LegendaryPlanner\bin\Release\net472\LegendaryPlanner.bhm`.

To try it, follow [Add the module](#2-add-the-module) with that file. Close Blish HUD first: it keeps
loaded modules locked. Picked weapons and ticks are kept in
`addons\blishhud\legendary-planner\state.json`.

## Make a release

1. Raise the version in `manifest.json` and `LegendaryPlanner.csproj` (both in
   `src/LegendaryPlanner`), run the tests, build, then commit and push.
2. Create a GitHub release with the built file attached. The install steps above link to the latest
   release and expect this file name. Tag it `v` and the version: that is what the planner compares
   with its own version to tell players about it.

   ```powershell
   gh release create v0.1.13 "src\LegendaryPlanner\bin\Release\net472\LegendaryPlanner.bhm" --title "0.1.13" --notes "What changed"
   ```

## Tests

```powershell
dotnet test tests/LegendaryPlanner.Tests -c Release
```

They run without the game, on the module's own `.dll`:

- **Golden**: 60 cases where the C# planner has to match the website's JavaScript planner line for
  line: trips, stops, order, preparations and totals. Another 183 compare what the accessory tabs say.
- **Rules**: routes for other made-up progress, checked against the collection data. No step
  comes before what it needs, stages open in order, nothing is missing or listed twice.
- **Kept route**: finishing steps in any order leaves the rest of the route as it was, and a shorter
  one is found at any point along it. The module plans with `Planner.Shortest`, which weighs trips
  against stops; `Planner.Run` is the website's search, kept for the comparison above.
- The rest covers progress, the map view, the checklist, saved ticks and what is in the `.bhm`.

`tools/smoke/run.ps1` also runs the module in your installed Blish HUD, off screen and with
separate settings, and saves pictures of its window. Build it with `-c Smoke` first.

## Refresh the data

The module ships data made by the website repo (`gw2-wardrobe-expansions`, expected next to this
folder). After rebuilding it there:

```powershell
node tools/refresh-data.mjs
```

```powershell
node tools/make-golden.mjs
```

Then run the tests. Both scripts take the website's folder as an argument if it is elsewhere, and
only read from it. The first also gets map ids from the public Guild Wars 2 API.

`tools/more-needs.mjs` lists what steps need first where the website's data doesn't say so (the
jar to craft before a dragon, the pie before a prank). Both scripts apply it. If a route sends you
somewhere too early, add a rule there; a rule that no longer fits the data stops the refresh.

`tools/more-places.mjs` does the same for where steps are done. The website treats steps with the same
boss or event name as one stop, which is wrong when that name is found on several maps. If a stop
lists something from another map, correct it there. It also joins places the website has under two names
(a boss and its event), so they are one stop.

`tools/more-stops.mjs` adds the stops to fetch something that is handed in on another map, like the
Black Pearl for Peneloopee.

`tools/accessories.mjs` adds Vision, Aurora and Ad Infinitum from the website's `vision-data.js`,
`aurora-data.js` and `infinitum-data.js`, as if they were three more weapons. Their steps, order and
prerequisites are kept in the website repo (`src/visionRoute.mjs`, `auroraRoute.mjs` and `infinitumRoute.mjs`).

## Layout

| Folder | What |
| --- | --- |
| `src/LegendaryPlanner/Core` | Planner, progress and saved state; knows nothing of Blish HUD |
| `src/LegendaryPlanner/UI` | The window and its tabs |
| `src/LegendaryPlanner/ref` | Bundled data and icons |
| `docs/images` | Screenshots for this page |
| `tests` | Tests and the recorded JavaScript answers |
| `tools` | Data, golden file, icon and smoke test scripts |

## Credits

Steps, notes, tips and directions come from the
[Guild Wars 2 Wiki](https://wiki.guildwars2.com/), written by its contributors and shortened here,
under the [GNU Free Documentation License 1.3](https://www.gnu.org/licenses/fdl-1.3.html).

This is an unofficial fan tool and is not affiliated with ArenaNet or NCSoft. © ArenaNet LLC. All
rights reserved. NCSOFT, ArenaNet, Guild Wars, Guild Wars 2 and all associated logos and designs
are trademarks or registered trademarks of NCSOFT Corporation.

No licence has been chosen for the code yet.
