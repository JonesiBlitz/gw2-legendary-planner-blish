using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendaryPlanner {

    // Runs inside Blish HUD, in the "Smoke" build only. Clicks through the module's own window
    // and saves what Blish HUD draws to the folder in LEGENDARY_PLANNER_SMOKE.
    public partial class LegendaryPlannerModule {
        private string _folder;

        partial void StartSmokeTest() {
            _folder = Environment.GetEnvironmentVariable("LEGENDARY_PLANNER_SMOKE");
            if (string.IsNullOrEmpty(_folder)) return;
            if (File.Exists(Path.Combine(_folder, "smoke.log"))) {
                // Switched off and on again by the first run.
                Say($"second load: {_session.State.Weapons.Count} weapons and {_session.State.Ticks.Count} ticks kept");
                _window.Show();
                bool same = File.ReadAllLines(Path.Combine(_folder, "order.txt")).SequenceEqual(Order());
                Say($"route kept: {same}, there at once: {!_session.IsPlanning}");
                if (!same) throw new InvalidOperationException("The route changed after a restart");
                Say($"window size kept: {_window.Size.X}x{_window.Size.Y}");
                Say("done");
            } else _ = Smoke();
        }

        private System.Collections.Generic.List<string> Order() => _session.Plan.Trips.SelectMany(t => t.Stops).SelectMany(s => s.Steps).Select(s => s.Key).ToList();

        private void Say(string line) => File.AppendAllText(Path.Combine(_folder, "smoke.log"), line + Environment.NewLine);

        private async Task Smoke() {
            try {
                Mute();
                await OnMain(() => {
                    _window.Location = new Point(10, 10);
                    _window.Show();
                });
                await Task.Delay(2500); // Blish HUD downloads its window art the first time
                await Picture("1-weapons-empty");

                bool kept = await PressEscape();
                Say($"after Escape: window open {_window.Visible}, key kept from the game {kept}");
                if (!_window.Visible || kept) throw new InvalidOperationException("Escape went to the window, not the game");
                await OnMain(() => _window.CanCloseWithEscape = true);
                kept = await PressEscape();
                Say($"the same with Escape allowed to close it: window open {_window.Visible}, key kept from the game {kept}");
                if (_window.Visible || !kept) throw new InvalidOperationException("The Escape check doesn't reach Blish HUD");
                await OnMain(() => {
                    _window.CanCloseWithEscape = false;
                    _window.Show();
                });

                foreach (string name in new[] { "Frostfang", "Howler", "Bolt", "HOPE", "Eureka" }) await OnMain(() => Click(Find<Checkbox>(c => c.Text.StartsWith(name + " "))));
                await Planned();
                await Picture("2-weapons-picked");

                await Open("Route");
                await Picture("3-route");
                await OnMain(() => Click(Find<Checkbox>(c => c.BasicTooltipText?.Contains("Unlock") == true)));
                await Picture("3b-unlock-ticked");
                Say($"stale after an unlock: {_session.IsStale}");
                int jar = _session.Plan.Trips.FindIndex(t => t.Make.Any(m => m.Steps.Any(x => x.Name == "Destroyer Jar")));
                await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith($"{jar + 1}. "))));
                await Picture("3c-make-the-jar");
                await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith("4. "))));
                await Picture("4-trip-4");
                await OnMain(() => Click(Find<Checkbox>(c => c.BasicTooltipText?.StartsWith("Mark as done") == true && !c.BasicTooltipText.Contains("Unlock"))));
                await Picture("5-ticked");
                Say($"stale after a tick: {_session.IsStale}, ticks saved: {_session.State.Ticks.Count}");
                var order = Order();
                int number = _session.Plan.Trips[_window.SelectedTrip].Number;
                await OnMain(() => Click(Find<StandardButton>(b => b.Text == "Clear finished")));
                await Planned();
                bool same = order.Where(_session.Left.Contains).SequenceEqual(Order());
                Say($"finished steps cleared: {order.Count - Order().Count}, the rest in the same order: {same}, trip {number + 1} still open: {_session.Plan.Trips[_window.SelectedTrip].Number == number}");
                if (!same || _session.IsStale) throw new InvalidOperationException("Clearing finished steps changed the route");
                await Picture("5b-cleared");
                int prepared = _session.Plan.Trips.FindIndex(t => t.Finish.Count > 0);
                await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith($"{prepared + 1}. "))));
                await Picture("6-before-you-go");
                await OnMain(() => FollowLink("Full notes"));
                await Picture("6b-full-notes");

                await Open("On this map");
                Say($"map {GameService.Gw2Mumble.CurrentMap.Id}: {_session.Guide.NameOf(GameService.Gw2Mumble.CurrentMap.Id)}");
                await Picture("7-on-this-map");
                await Open("Crafted weapons");
                await Picture("8-crafted");
                await Open("About");
                await Picture("9-about");

                string release = await Core.UpdateCheck.ReadAsync();
                Say($"this is {Core.UpdateCheck.Current}; newer on GitHub: {Core.UpdateCheck.NewerThan(Core.UpdateCheck.Current, release) ?? "none"}; seen from 0.0.1: {Core.UpdateCheck.NewerThan(new Version(0, 0, 1), release)}");
                await Open("Weapons");
                await OnMain(() => _session.SetNewVersion("9.9.9"));
                await Picture("9b-new-version");
                await Open("About");
                await Picture("9c-new-version-about");

                await Vision();
                await Aurora();
                await AdInfinitum();
                await Open("Weapons");
                await OnMain(() => Click(Find<StandardButton>(b => b.Text == "Select all weapons")));
                var watch = System.Diagnostics.Stopwatch.StartNew();
                await Planned();
                Say($"everything planned in {watch.ElapsedMilliseconds} ms: {_session.Plan.Summary.Trips} trips, {_session.Plan.Summary.Stops} stops");
                watch.Restart();
                await OnMain(() => _window.SelectedTab = _window.Tabs.Single(t => t.Name == "Route"));
                Say($"route tab with {_session.Plan.Trips.Count} trips shown in {watch.ElapsedMilliseconds} ms");
                await Picture("10-everything");
                foreach (string target in new[] { "Champion Alpha Wolf", "The Wreck of the Golden Vanity", "Tirzie the Painter" }) {
                    int trip = _session.Plan.Trips.FindIndex(t => t.Stops.Any(s => s.Target == target));
                    await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith($"{trip + 1}. "))));
                    await Task.Delay(300);
                    await OnMain(() => ScrollTo(Find<Checkbox>(c => c.BasicTooltipText?.Contains(target) == true)));
                    await Picture("10b-ingredient-" + target.Split(' ').Last().ToLowerInvariant());
                }

                await Resizing();

                File.WriteAllLines(Path.Combine(_folder, "order.txt"), Order().Where(_session.Left.Contains));
                await OnMain(() => {
                    var manager = GameService.Module.Modules.Single(m => m.ModuleInstance == this);
                    int Mine() => GameService.Graphics.SpriteScreen.GetDescendants().Count(c => c is UI.PlannerWindow || (c is CornerIcon i && i.IconName == _icon.IconName));
                    int before = Mine();
                    manager.Disable();
                    Say($"window and icon: {before} before switching off, {Mine()} after");
                    if (!manager.TryEnable()) throw new InvalidOperationException("It didn't come back on");
                });
            } catch (Exception e) {
                Say("FAILED " + e);
            }
        }

        /// <summary>The accessory Vision: its tab, a switch, and its route. Leaves only the weapons picked.</summary>
        private async Task Vision() {
            await Open("Vision");
            await Picture("9d-vision-not-picked");
            var picked = _session.State.Weapons.ToList();
            await OnMain(() => Click(Find<StandardButton>(b => b.Text == "Add Vision to my route")));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            await Planned();
            int all = Order().Count;
            Say($"Vision planned in {watch.ElapsedMilliseconds} ms: {_session.Plan.Summary.Trips} trips, {_session.Plan.Summary.Stops} stops");
            await Picture("9e-vision");
            await OnMain(() => Click(Find<Checkbox>(c => c.BasicTooltipText?.Contains("skyscale") == true)));
            await Planned();
            Say($"without the skyscale: {_session.Plan.Summary.Trips} trips, {Order().Count} of {all} steps");
            if (Order().Count >= all) throw new InvalidOperationException("The switch did nothing");
            await Picture("9f-vision-no-skyscale");
            await OnMain(() => ScrollTo(Find<FormattedLabel>(l => l.Parent is FlowPanel p && p.Parent is UI.ScrollColumn && p.Top > 300)));
            await Picture("9g-vision-scrolled");
            // An account with the skyscale, where the masteries couldn't be read.
            await OnMain(() => _session.SetProgress(new[] { new Core.AchievementProgress { Id = 4745, Done = true }, new Core.AchievementProgress { Id = 3988, Current = 12 }, new Core.AchievementProgress { Id = 4771, Current = 7 } }, true));
            await Planned();
            await Picture("9g2-vision-checked");
            await OnMain(() => _session.SetProgress(null, true));
            await OnMain(() => _session.Choose(new[] { "Vision" }));
            await Planned();
            await Open("Route");
            await Picture("9h-vision-route");
            int buy = _session.Plan.Trips.FindIndex(t => t.Stops.Any(s => s.Fetches.Any()));
            await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith($"{buy + 1}. "))));
            await Picture("9i-vision-fetch");
            await OnMain(() => Click(Find<MenuItem>(m => m.Text == "Finish up")));
            await Picture("9j-vision-finish");
            await Open("Weapons");
            await Picture("9k-vision-picked");
            await OnMain(() => _session.Choose(picked));
            await Planned();
        }

        /// <summary>The same for Aurora, with an account that is part of the way and one that has it. Leaves only the weapons picked.</summary>
        private async Task Aurora() {
            var picked = _session.State.Weapons.ToList();
            await Open("Aurora");
            await Picture("9l-aurora-not-picked");
            await OnMain(() => _session.Choose(new[] { "Aurora" }));
            await Planned();
            Say($"Aurora: {_session.Plan.Summary.Trips} trips, {_session.Plan.Summary.Stops} stops, {Order().Count} steps");
            await OnMain(() => ScrollTo(Find<FormattedLabel>(l => l.Parent is FlowPanel p && p.Parent is UI.ScrollColumn && p.Top > 300)));
            await Picture("9m-aurora-scrolled");
            await Open("Route");
            int seed = _session.Plan.Trips.FindIndex(t => t.Make.Any(m => m.Steps.Any(s => s.Name == "Sentient Seed")));
            await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith($"{seed + 1}. "))));
            await Picture("9n-aurora-seed");
            await Open("Aurora");
            await OnMain(() => _session.SetProgress(new[] { new Core.AchievementProgress { Id = 3522, Current = 1, Bits = new List<int> { 0 } }, new Core.AchievementProgress { Id = 3436, Done = true }, new Core.AchievementProgress { Id = 3050, Current = 7 } }, true));
            await Planned();
            await Picture("9o-aurora-checked");
            await OnMain(() => _session.SetProgress(new[] { new Core.AchievementProgress { Id = 9863, Done = true } }, true));
            if (_session.Plan != null || _session.IsPlanning || _session.PlanError != null) throw new InvalidOperationException("There is a route for an accessory the account has");
            await Picture("9p-aurora-made");
            await OnMain(() => _session.SetProgress(null, true));
            await OnMain(() => _session.Choose(picked));
            await Planned();
        }

        /// <summary>The same for the backpack Ad Infinitum. Leaves only the weapons picked.</summary>
        private async Task AdInfinitum() {
            var picked = _session.State.Weapons.ToList();
            await Open("Ad Infinitum");
            await OnMain(() => _session.Choose(new[] { "Ad Infinitum" }));
            await Planned();
            Say($"Ad Infinitum: {_session.Plan.Summary.Trips} trips, {_session.Plan.Summary.Stops} stops, {Order().Count} steps");
            await Picture("9q-ad-infinitum");
            await OnMain(() => ScrollTo(Find<FormattedLabel>(l => l.Parent is FlowPanel p && p.Parent is UI.ScrollColumn && p.Top > 300)));
            await Picture("9r-ad-infinitum-scrolled");
            await Open("Route");
            int salvage = _session.Plan.Trips.FindIndex(t => t.Make.Any(m => m.Steps.Any(s => s.Key == "2557:salvage")));
            await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith($"{salvage + 1}. "))));
            await Picture("9s-ad-infinitum-salvage");
            await Open("Ad Infinitum");
            await OnMain(() => _session.SetProgress(new[] { new Core.AchievementProgress { Id = 2351, Done = true }, new Core.AchievementProgress { Id = 2557, Unlocked = true } }, true, new[] { Core.AchievementProgress.OfMastery(5, 1) }, 50));
            await Planned();
            await Picture("9t-ad-infinitum-checked");
            await OnMain(() => _session.SetProgress(null, true));
            await OnMain(() => _session.Choose(picked));
            await Planned();
        }

        /// <summary>Drags the window through a few sizes, and checks that the text stays where it was scrolled to.</summary>
        private async Task Resizing() {
            var full = _window.Size;
            // A trip with enough on it to scroll through.
            int longest = Enumerable.Range(0, _session.Plan.Trips.Count).OrderByDescending(i => _session.Plan.Trips[i].Stops.Count).First();
            await OnMain(() => Click(Find<MenuItem>(m => m.Text.StartsWith($"{longest + 1}. "))));
            await Task.Delay(500);
            UI.ScrollColumn Trip() => _window.GetDescendants().OfType<UI.ScrollColumn>().Last();
            Control Reading() => Trip().Children.Last(c => c.Visible && c.Top <= Trip().VerticalScrollOffset);
            Scrollbar Bar() => Trip().Parent.Children.OfType<Scrollbar>().Single(b => b.AssociatedContainer == Trip());
            await OnMain(() => Bar().ScrollDistance = 0.5f);
            await Task.Delay(500);
            var reading = Reading();
            Say($"trip {longest + 1}: {Trip().Children.Count} rows, reading row {Trip().Children.ToList().IndexOf(reading)}");
            foreach (var (name, size) in new[] {
                ("11-wide", new Point(1150, 700)), ("12-narrow", new Point(480, 600)), ("13-flat", new Point(800, 260)),
                ("14-one-task", new Point(380, 230)), ("15-smallest", new Point(1, 1)), ("16-full-again", full),
            }) {
                var watch = new System.Diagnostics.Stopwatch();
                await OnMain(() => {
                    watch.Start();
                    Drag(size);
                    watch.Stop();
                });
                await Task.Delay(500);
                Say($"{name}: asked {size.X}x{size.Y}, got {_window.Size.X}x{_window.Size.Y} in {watch.ElapsedMilliseconds} ms, {_window.Tabs.Count} tabs, same row: {Reading() == reading}");
                if (Reading() != reading) throw new InvalidOperationException("Resizing lost the place");
                if (Trip().Width + Trip().Left > _window.ContentRegion.Width) throw new InvalidOperationException("The trip is wider than the window");
                foreach (var bar in _window.GetDescendants().OfType<Scrollbar>().Where(b => b.Visible))
                    if (bar.Height != bar.AssociatedContainer.ContentRegion.Height - 20) throw new InvalidOperationException("A scroll bar has the wrong height");
                await Picture(name);
            }
            if (_window.Size != full || _window.Tabs.Count != 8 || _window.SelectedTab.Name != "Route") throw new InvalidOperationException("The window didn't come back as it was");

            foreach (string tab in new[] { "Weapons", "On this map", "Crafted weapons", "Vision", "Aurora", "Ad Infinitum", "About" }) {
                await Open(tab);
                await OnMain(() => Drag(new Point(420, 420)));
                await Picture("17-small-" + tab.ToLowerInvariant().Replace(' ', '-'));
                await OnMain(() => Drag(full));
            }

            // One task: at the top of a trip, ticked, on to the next trip, and from another tab.
            await Open("Route");
            await OnMain(() => {
                Drag(new Point(380, 230));
                Click(Find<StandardButton>(b => b.Text == ">"));
            });
            await Picture("18-next-trip");
            if (_window.SelectedTrip != longest + 1) throw new InvalidOperationException("The > button didn't go to the next trip");
            await OnMain(() => Click(Find<Checkbox>(c => c.Enabled && c.BasicTooltipText?.StartsWith("Mark as done") == true)));
            await Picture("19-ticked");
            await OnMain(() => Click(Find<Checkbox>(c => c.Enabled && !c.Checked && c.BasicTooltipText?.StartsWith("Mark as done") == true && !c.BasicTooltipText.Contains("Unlock"))));
            await Picture("19b-out-of-date");
            await OnMain(() => Find<StandardButton>(b => b.Text == "Clear done"));
            await OnMain(() => Drag(full));
            await Open("On this map");
            await OnMain(() => {
                Drag(new Point(380, 230));
                _window.OpenTrip(2);
            });
            await Picture("20-opened-from-the-map");
            if (_window.SelectedTab.Name != "Route" || _window.Tabs.Count != 0) throw new InvalidOperationException("A trip can't be opened from a small window");
        }

        /// <summary>What dragging the corner does, up to letting go; no real mouse involved.</summary>
        private void Drag(Point size) {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var resizing = typeof(WindowBase2).GetProperty("Resizing", any);
            resizing.SetValue(_window, true);
            _window.Size = (Point)typeof(WindowBase2).GetMethod("HandleWindowResize", any).Invoke(_window, new object[] { size });
            typeof(WindowBase2).GetMethod("OnGlobalMouseRelease", any).Invoke(_window, new object[] { null, new MouseEventArgs(MouseEventType.LeftMouseButtonReleased) });
            if ((bool)resizing.GetValue(_window)) throw new InvalidOperationException("Still resizing after letting go");
        }

        /// <summary>Somebody may be sitting at this computer.</summary>
        private static void Mute() {
            var audio = GameService.GameIntegration.Audio;
            foreach (var field in audio.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic)) {
                if (field.GetValue(audio) is SettingEntry<bool> useGameVolume) useGameVolume.Value = false;
                if (field.GetValue(audio) is SettingEntry<float> volume) volume.Value = 0;
            }
        }

        private async Task Planned() {
            for (int i = 0; i < 300 && _session.IsPlanning; i++) await Task.Delay(100);
            if (_session.Plan == null) throw new InvalidOperationException("No route: " + _session.PlanError);
        }

        private async Task Open(string tab) {
            await OnMain(() => _window.SelectedTab = _window.Tabs.Single(t => t.Name == tab));
            for (int i = 0; i < 100 && _window.Children.Count == 0; i++) await Task.Delay(20);
            await Task.Delay(300); // it is filled in the background
        }

        private T Find<T>(Func<T, bool> wanted) where T : Control => _window.GetDescendants().OfType<T>().First(wanted);

        private void ScrollTo(Control control) {
            var row = control;
            while (row.Parent is not UI.ScrollColumn) row = row.Parent;
            var column = row.Parent;
            int hidden = column.Children.Max(c => c.Bottom) - column.ContentRegion.Height;
            if (hidden > 0) Find<Scrollbar>(b => b.AssociatedContainer == column).ScrollDistance = Math.Min(1f, (float)row.Top / hidden);
        }

        /// <summary>What a mouse click ends up calling; no real mouse involved.</summary>
        private static void Click(Control control) {
            foreach (var (name, type) in new[] { ("OnLeftMouseButtonPressed", MouseEventType.LeftMouseButtonPressed), ("OnLeftMouseButtonReleased", MouseEventType.LeftMouseButtonReleased) })
                typeof(Control).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(control, new object[] { new MouseEventArgs(type) });
        }

        /// <summary>
        /// What Blish HUD does on an Escape press; no real keyboard involved. Returns whether it keeps the
        /// key to itself instead of letting the game have it.
        /// </summary>
        private static async Task<bool> PressEscape() {
            bool kept = false;
            await OnMain(() => {
                var process = typeof(KeyboardHandler).GetMethod("ProcessInput", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                bool Send(KeyboardEventType type) => (bool)process.Invoke(GameService.Input.Keyboard, new object[] { type, Microsoft.Xna.Framework.Input.Keys.Escape });
                kept = Send(KeyboardEventType.KeyDown);
                Send(KeyboardEventType.KeyUp);
            });
            await Task.Delay(1000); // a closing window fades out first
            return kept;
        }

        /// <summary>Follows the first link with this text. Blish HUD keeps a label's parts to itself.</summary>
        private void FollowLink(string text) {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var label in _window.GetDescendants().OfType<FormattedLabel>())
                foreach (var field in typeof(FormattedLabel).GetFields(any).Where(f => f.FieldType != typeof(string)))
                    if (field.GetValue(label) is System.Collections.IEnumerable parts)
                        foreach (object part in parts)
                            if (part?.GetType().GetProperty("Text", any)?.GetValue(part) as string == text) {
                                ((Action)part.GetType().GetProperty("Link", any).GetValue(part))();
                                return;
                            }
            throw new InvalidOperationException("No link says " + text);
        }

        private static async Task OnMain(Action action) {
            var done = new TaskCompletionSource<bool>();
            GameService.Overlay.QueueMainThreadUpdate(_ => {
                try {
                    action();
                    done.SetResult(true);
                } catch (Exception e) {
                    done.SetException(e);
                }
            });
            await done.Task;
        }

        private async Task Picture(string name) {
            await Task.Delay(250);
            var done = new TaskCompletionSource<bool>();
            GameService.Graphics.QueueMainThreadRender(device => {
                try {
                    // Queued renders run after the interface is drawn and before it is shown.
                    int width = device.PresentationParameters.BackBufferWidth, height = device.PresentationParameters.BackBufferHeight;
                    var pixels = new Color[width * height];
                    device.GetBackBufferData(pixels);
                    for (int i = 0; i < pixels.Length; i++) pixels[i].A = 255;
                    using var texture = new Texture2D(device, width, height);
                    texture.SetData(pixels);
                    using var file = File.Create(Path.Combine(_folder, name + ".png"));
                    texture.SaveAsPng(file, width, height);
                    done.SetResult(true);
                } catch (Exception e) {
                    done.SetException(e);
                }
            });
            await done.Task;
        }
    }
}
