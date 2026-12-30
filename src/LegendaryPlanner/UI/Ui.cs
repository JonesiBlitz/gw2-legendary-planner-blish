using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Controls;
using LegendaryPlanner.Core;
using Microsoft.Xna.Framework;

namespace LegendaryPlanner.UI {

    /// <summary>A stretch of text; with <see cref="OnClick"/> it is a link.</summary>
    internal sealed class Span {
        public string Text;
        public Color Color = Color.White;
        public bool Bold;
        public Action OnClick;

        public static implicit operator Span(string text) => new() { Text = text };
    }

    /// <summary>The pieces the tabs are made of.</summary>
    internal static class Ui {
        private static readonly Logger Logger = Logger.GetLogger(typeof(Ui));

        public static readonly Color Muted = new(170, 170, 170);
        public static readonly Color Heading = new(255, 224, 140);
        private static readonly Color Code = new(140, 220, 255);
        private static readonly Color Page = new(255, 200, 120);
        private static readonly Color Hover = Color.White;

        /// <summary>Room for the scroll bar beside a column of text.</summary>
        public const int ScrollBar = 20;

        // ── Text ─────────────────────────────────────────────────────────────

        public static Span Fine(string text) => new() { Text = text, Color = Muted };
        public static Span Strong(string text, Color? color = null) => new() { Text = text, Bold = true, Color = color ?? Color.White };
        public static Span Link(string text, Action onClick) => new() { Text = text, Color = Code, OnClick = onClick };
        public static Span Wiki(string page, string text = null, bool bold = false) => new() { Text = text ?? page, Color = Page, Bold = bold, OnClick = () => Open(Text.WikiUrl(page)) };
        public static Span Web(string url, string text) => new() { Text = text, Color = Page, OnClick = () => Open(url) };
        public static Span CopyCode(string code, string place) => new() { Text = code, Color = Code, OnClick = () => _ = Copy(code, place) };

        /// <summary>Text whose chat codes copy themselves when clicked.</summary>
        public static IEnumerable<Span> WithCodes(string text, Color? color = null) =>
            Text.SplitCodes(text).Select(p => p.IsCode ? CopyCode(p.Text, "that place") : new Span { Text = p.Text, Color = color ?? Color.White });

        /// <summary>Wrapped text, as wide as asked and as tall as it needs.</summary>
        public static FormattedLabel Write(Container parent, int width, IEnumerable<Span> spans, ContentService.FontSize size = ContentService.FontSize.Size14) {
            var builder = new FormattedLabelBuilder().SetWidth(width).AutoSizeHeight().Wrap().SetVerticalAlignment(VerticalAlignment.Top);
            foreach (var span in spans)
                builder.CreatePart(span.Text, part => {
                    part.SetFontSize(size).SetTextColor(span.Color);
                    if (span.Bold) part.MakeBold();
                    if (span.OnClick != null) part.SetLink(span.OnClick).SetHoverColor(Hover);
                });
            var label = builder.Build();
            label.Parent = parent;
            return label;
        }

        public static FormattedLabel Write(Container parent, int width, params Span[] spans) => Write(parent, width, (IEnumerable<Span>)spans);

        public static FormattedLabel Title(Container parent, int width, string text) => Write(parent, width, new[] { Strong(text, Heading) }, ContentService.FontSize.Size18);

        /// <summary>That there is a newer version, and where to get it.</summary>
        public static void NewVersion(Container parent, int width, string version) =>
            Write(parent, width, Strong($"Version {version} is out.   ", Heading), Web(UpdateCheck.DownloadPage, "Open the download page"), Fine(" (you have " + UpdateCheck.Current + ")"));

        // ── Layout ───────────────────────────────────────────────────────────

        /// <summary>A column whose children stack from the top; as tall as they are unless a height is given.</summary>
        public static FlowPanel Column(Container parent, int width, int gap = 6, int? height = null, bool scroll = false) {
            var panel = scroll ? new ScrollColumn() : new FlowPanel();
            panel.FlowDirection = ControlFlowDirection.SingleTopToBottom;
            panel.ControlPadding = new Vector2(0, gap);
            panel.Width = width;
            panel.CanScroll = scroll;
            panel.Parent = parent;
            if (height is int h) panel.Height = h;
            else panel.HeightSizingMode = SizingMode.AutoSize;
            return panel;
        }

        /// <summary>Gives a column another size; everything in it gets as much wider or narrower, and the text wraps again.</summary>
        public static void Fit(FlowPanel column, int width, int height) {
            int by = width - column.Width;
            column.Size = new Point(width, height);
            if (by != 0) Widen(column, by);
        }

        private static void Widen(Container container, int by) {
            foreach (var child in container.Children.ToArray()) {
                if (child is not (FormattedLabel or Label or Panel)) continue;
                child.Width += by;
                if (child is Panel panel) Widen(panel, by);
            }
        }

        /// <summary>Children side by side, wrapping onto new lines.</summary>
        public static FlowPanel Row(Container parent, int width, int gap = 8) => new() {
            FlowDirection = ControlFlowDirection.LeftToRight,
            ControlPadding = new Vector2(gap, 4),
            Width = width,
            HeightSizingMode = SizingMode.AutoSize,
            Parent = parent,
        };

        public static StandardButton Button(Container parent, string text, Action onClick, int width = 150) {
            var button = new StandardButton { Text = text, Width = width, Parent = parent };
            button.Click += (_, _) => onClick();
            return button;
        }

        // ── Links and the clipboard ──────────────────────────────────────────

        private static void Open(string url) {
            try {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            } catch (Exception e) {
                Logger.Warn(e, "Couldn't open {url}", url);
                ScreenNotification.ShowNotification("Couldn't open your browser", ScreenNotification.NotificationType.Error);
            }
        }

        private static async Task Copy(string code, string place) {
            bool copied = false;
            try {
                copied = await ClipboardUtil.WindowsClipboardService.SetTextAsync(code);
            } catch (Exception e) {
                Logger.Warn(e, "Couldn't copy a chat code.");
            }
            GameService.Overlay.QueueMainThreadUpdate(_ => {
                if (copied) ScreenNotification.ShowNotification($"Copied {place}: paste it in chat and click it");
                else ScreenNotification.ShowNotification("Couldn't copy: the clipboard is in use", ScreenNotification.NotificationType.Error);
            });
        }

        // ── Steps ────────────────────────────────────────────────────────────

        /// <summary>The wiki's note, tip and directions for some steps.</summary>
        public static void Notes(Container parent, int width, Session session, IEnumerable<Step> steps) {
            foreach (var (note, names) in Text.GroupNotes(steps, session.Notes)) {
                var title = new List<Span>();
                foreach (var (name, page) in names) {
                    if (title.Count > 0) title.Add(" · ");
                    title.Add(page == null ? Strong(name) : Wiki(page, name));
                }
                Write(parent, width, title);
                if (note == null) continue;
                Write(parent, width, WithCodes(note.Text));
                if (!string.IsNullOrEmpty(note.Tip)) Write(parent, width, new[] { Strong("Tip: ") }.Concat(WithCodes(note.Tip)));
                foreach (string line in note.How) Write(parent, width, WithCodes("• " + line, Muted));
            }
        }
    }

    /// <summary>A box to tick with text beside it; dimmed once everything it stands for is done.</summary>
    internal sealed class TickRow {
        private const int Box = 24;

        private readonly Session _session;
        private readonly IReadOnlyCollection<string> _keys;
        private readonly Func<bool> _isDone;
        private readonly Checkbox _box;
        private bool _refreshing;

        /// <summary>Where the row's text goes.</summary>
        public FlowPanel Body { get; }
        public int BodyWidth => Body.Width;

        /// <param name="isDone">For crafts and unlocks, which aren't collection steps.</param>
        public TickRow(Container parent, int width, Session session, IReadOnlyCollection<string> keys, string what, Func<bool> isDone = null) {
            _session = session;
            _keys = keys;
            _isDone = isDone;
            var row = new Panel { Width = width, HeightSizingMode = SizingMode.AutoSize, Parent = parent };
            _box = new Checkbox { Width = Box, Height = 20, BasicTooltipText = $"Mark as done: {what}", Parent = row };
            Body = Ui.Column(row, width - Box, 3);
            Body.Left = Box;
            Refresh();
            _box.CheckedChanged += (_, e) => {
                if (!_refreshing) _session.Tick(_keys, e.Checked);
            };
        }

        public void Refresh() {
            bool done = _isDone?.Invoke() ?? _session.IsDone(_keys);
            _refreshing = true;
            _box.Checked = done;
            _refreshing = false;
            _box.Enabled = _isDone != null || _session.CanTick(_keys);
            Body.Opacity = done ? 0.45f : 1f;
        }
    }
}
