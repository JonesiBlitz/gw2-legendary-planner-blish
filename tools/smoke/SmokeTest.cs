using System;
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
                Say("done");
            } else _ = Smoke();
        }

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
                await OnMain(() => Click(Find<StandardButton>(b => b.Text == "Rebuild route")));
                await Planned();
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

                await Open("Weapons");
                await OnMain(() => Click(Find<StandardButton>(b => b.Text == "Select all")));
                var watch = System.Diagnostics.Stopwatch.StartNew();
                await Planned();
                Say($"everything planned in {watch.ElapsedMilliseconds} ms: {_session.Plan.Summary.Trips} trips, {_session.Plan.Summary.Stops} stops");
                watch.Restart();
                await Open("Route");
                Say($"route tab with {_session.Plan.Trips.Count} trips shown in {watch.ElapsedMilliseconds} ms");
                await Picture("10-everything");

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

        private Task Open(string tab) => OnMain(() => _window.SelectedTab = _window.Tabs.Single(t => t.Name == tab));

        private T Find<T>(Func<T, bool> wanted) where T : Control => _window.GetDescendants().OfType<T>().First(wanted);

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
