using System;
using System.Linq;
using Blish_HUD.Controls;
using Microsoft.Xna.Framework;

namespace LegendaryPlanner.UI {

    /// <summary>
    /// A scrolling column that stays where you were reading when its size or content changes. Blish HUD's
    /// scroll bar goes back to the top then, for example when the window is resized or notes are unfolded.
    /// </summary>
    internal sealed class ScrollColumn : FlowPanel {
        /// <summary>Sizes work their way up from the text to the column one frame at a time.</summary>
        private const int FramesToSettle = 10;

        private (int Width, int Height, int Bottom) _shape;
        private int _settling;
        private Control _reading;
        private int _into;

        public override void UpdateContainer(GameTime gameTime) {
            base.UpdateContainer(gameTime);
            var bar = Parent?.Children.ToArray().OfType<Scrollbar>().FirstOrDefault(b => b.AssociatedContainer == this);
            if (bar == null) return;
            bar.Height = Math.Max(0, ContentRegion.Height - 20); // Blish HUD gives it the height from before the last change
            var shown = Children.ToArray().Where(c => c.Visible).ToList();
            var shape = (Width, Height, shown.Select(c => c.Bottom).DefaultIfEmpty(0).Max());
            if (shape != _shape) {
                _shape = shape;
                _settling = FramesToSettle;
            }
            if (_settling > 0) {
                _settling--;
                GoBack(bar);
            } else {
                _reading = shown.LastOrDefault(c => c.Top <= VerticalScrollOffset);
                _into = _reading == null ? 0 : VerticalScrollOffset - _reading.Top;
            }
        }

        private void GoBack(Scrollbar bar) {
            if (_reading == null || _reading.Parent != this) return;
            int hidden = _shape.Bottom - ContentRegion.Height;
            int wanted = Math.Min(_reading.Top + Math.Min(_into, _reading.Height), hidden);
            if (hidden <= 0 || wanted == VerticalScrollOffset) return;
            bar.ScrollDistance = (wanted + 0.5f) / hidden; // it rounds down
        }
    }
}
