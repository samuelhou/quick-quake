using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace QuickQuake
{
    // Two columns, one extra row on either side. Keep a real ListBoxItem per map
    // so selection, keyboard navigation and automation behave like the list.
    public sealed class TilePanel : VirtualizingPanel, IScrollInfo
    {
        const double RowHeight = 124;
        int first;
        double offset, extent;
        Size viewport;

        protected override Size MeasureOverride(Size available)
        {
            var owner = ItemsControl.GetItemsOwner(this);
            if (owner == null) return new Size();
            int count = owner.Items.Count;
            extent = ((count + 1) / 2) * RowHeight;
            viewport = new Size(Double.IsInfinity(available.Width) ? 300 : available.Width,
                Double.IsInfinity(available.Height) ? extent : available.Height);
            offset = Clamp(offset);
            if (ScrollOwner != null) ScrollOwner.InvalidateScrollInfo();

            first = Math.Max(0, (int)(offset / RowHeight) - 1) * 2;
            int end = Math.Min(count, ((int)Math.Ceiling((offset + viewport.Height) / RowHeight) + 1) * 2);
            var children = InternalChildren;
            var generator = ItemContainerGenerator;
            for (int i = children.Count - 1; i >= 0; i--)
            {
                var at = new GeneratorPosition(i, 0);
                int index = generator.IndexFromGeneratorPosition(at);
                if (index >= first && index < end) continue;
                generator.Remove(at, 1);
                RemoveInternalChildRange(i, 1);
            }
            if (end <= first) return viewport;
            var start = generator.GeneratorPositionFromIndex(first);
            using (generator.StartAt(start, GeneratorDirection.Forward, true))
            {
                for (int index = first; index < end; index++)
                {
                    bool created;
                    var child = (UIElement)generator.GenerateNext(out created);
                    if (child == null) break;
                    if (created)
                    {
                        InsertInternalChild(index - first, child);
                        generator.PrepareItemContainer(child);
                    }
                    child.Measure(new Size(viewport.Width / 2, RowHeight));
                }
            }
            return viewport;
        }

        protected override Size ArrangeOverride(Size size)
        {
            for (int i = 0; i < InternalChildren.Count; i++)
                InternalChildren[i].Arrange(new Rect((i % 2) * size.Width / 2,
                    ((first + i) / 2) * RowHeight - offset, size.Width / 2, RowHeight));
            return size;
        }

        protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
        {
            base.OnItemsChanged(sender, args);
            if (args.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
                offset = 0;
            InvalidateMeasure();
        }

        protected override void BringIndexIntoView(int index)
        {
            double top = (index / 2) * RowHeight;
            if (top < offset) SetVerticalOffset(top);
            else if (top + RowHeight > offset + viewport.Height)
                SetVerticalOffset(top + RowHeight - viewport.Height);
        }

        public Rect MakeVisible(Visual visual, Rect rectangle)
        {
            if (visual == null || !IsAncestorOf(visual)) return Rect.Empty;
            var bounds = visual.TransformToAncestor(this).TransformBounds(rectangle);
            double previous = offset;
            if (bounds.Top < 0) SetVerticalOffset(offset + bounds.Top);
            else if (bounds.Bottom > viewport.Height) SetVerticalOffset(offset + bounds.Bottom - viewport.Height);
            bounds.Offset(0, previous - offset);
            return Rect.Intersect(bounds, new Rect(viewport));
        }

        double Clamp(double value) { return Math.Max(0, Math.Min(value, extent - viewport.Height)); }
        public void SetVerticalOffset(double value)
        {
            double next = Clamp(value);
            if (next == offset) return;
            offset = next;
            if (ScrollOwner != null) ScrollOwner.InvalidateScrollInfo();
            InvalidateMeasure();
        }
        public ScrollViewer ScrollOwner { get; set; }
        public bool CanVerticallyScroll { get; set; }
        public bool CanHorizontallyScroll { get; set; }
        public double VerticalOffset { get { return offset; } }
        public double HorizontalOffset { get { return 0; } }
        public double ExtentHeight { get { return extent; } }
        public double ExtentWidth { get { return viewport.Width; } }
        public double ViewportHeight { get { return viewport.Height; } }
        public double ViewportWidth { get { return viewport.Width; } }
        public void LineUp() { SetVerticalOffset(offset - RowHeight / 3); }
        public void LineDown() { SetVerticalOffset(offset + RowHeight / 3); }
        public void MouseWheelUp() { SetVerticalOffset(offset - RowHeight); }
        public void MouseWheelDown() { SetVerticalOffset(offset + RowHeight); }
        public void PageUp() { SetVerticalOffset(offset - viewport.Height); }
        public void PageDown() { SetVerticalOffset(offset + viewport.Height); }
        public void LineLeft() { }
        public void LineRight() { }
        public void MouseWheelLeft() { }
        public void MouseWheelRight() { }
        public void PageLeft() { }
        public void PageRight() { }
        public void SetHorizontalOffset(double value) { }
    }
}
