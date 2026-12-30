using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace Silmoon.Windows.Wpf
{
    sealed class ListViewDropAdorner : Adorner
    {
        ListView ListView { get; }
        Panel Panel => (Panel)AdornedElement;
        ScrollViewer? ScrollViewer { get; }
        DispatcherTimer ScrollTimer { get; } = new() { Interval = TimeSpan.FromMilliseconds(100) };
        int[] Indices { get; }
        double CursorY { get; set; }
        double LineY { get; set; }
        int Offset { get; set; }
        int DropOffset { get; set; }

        public ListViewDropAdorner(ListView listView, ListViewItem row, int[] indices) : base((Panel)VisualTreeHelper.GetParent(row))
        {
            ListView = listView;
            Indices = indices;
            IsHitTestVisible = false;
            Visibility = Visibility.Hidden;
            ScrollViewer = (Panel as IScrollInfo)?.ScrollOwner;
            ScrollTimer.Tick += ScrollTimer_Tick;
        }
        public int Drag()
        {
            // 和拖动预览共用同一层，让后添加的插入线显示在预览上方。
            var layer = ListViewExtension.GetIsDragPreviewEnabled(ListView) ? AdornerLayer.GetAdornerLayer(ListView) : null;
            layer ??= AdornerLayer.GetAdornerLayer(Panel);
            if (layer == null || ScrollViewer == null) return 0;
            layer.Add(this);
            ScrollViewer.ScrollChanged += ScrollViewer_ScrollChanged;
            ListView.SetCurrentValue(AllowDropProperty, true);
            ListView.DragEnter += ListView_DragOver;
            ListView.DragOver += ListView_DragOver;
            ListView.DragLeave += ListView_DragLeave;
            ListView.Drop += ListView_DragOver;
            try
            {
                DragDrop.DoDragDrop(ListView, ListView, DragDropEffects.Move);
                return DropOffset;
            }
            finally
            {
                ScrollTimer.Stop();
                ListView.DragEnter -= ListView_DragOver;
                ListView.DragOver -= ListView_DragOver;
                ListView.DragLeave -= ListView_DragLeave;
                ListView.Drop -= ListView_DragOver;
                ListView.InvalidateProperty(AllowDropProperty);
                ScrollViewer.ScrollChanged -= ScrollViewer_ScrollChanged;
                layer.Remove(this);
            }
        }
        private void ListView_DragLeave(object sender, DragEventArgs e)
        {
            ScrollTimer.Stop();
            Visibility = Visibility.Hidden;
        }
        private void ListView_DragOver(object sender, DragEventArgs e)
        {
            e.Handled = true;
            var point = e.GetPosition(Panel);
            if (!new Rect(Panel.RenderSize).Contains(point))
            {
                ListView_DragLeave(sender, e);
                e.Effects = DragDropEffects.None;
                return;
            }
            CursorY = point.Y;
            ScrollTimer.IsEnabled = CursorY < 20 || CursorY > Panel.ActualHeight - 20;
            UpdateLine();
            e.Effects = DragDropEffects.Move;
            if (e.RoutedEvent == DragDrop.DropEvent) DropOffset = Offset;
        }
        private void ScrollTimer_Tick(object sender, EventArgs e)
        {
            if (CursorY < 20) ScrollViewer.LineUp();
            else ScrollViewer.LineDown();
        }
        private void ScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (ScrollTimer.IsEnabled) UpdateLine();
        }
        void UpdateLine()
        {
            int index = 0;
            foreach (ListViewItem row in Panel.Children)
            {
                var top = row.TranslatePoint(default, Panel).Y;
                if (top + row.ActualHeight < 0) continue;
                int rowIndex = ListView.ItemContainerGenerator.IndexFromContainer(row);
                if (rowIndex < 0) continue;
                index = rowIndex;
                LineY = top;
                if (CursorY < LineY + row.ActualHeight / 2) break;
                LineY += row.ActualHeight;
                index++;
            }
            Offset = index - Math.Clamp(index, Indices[0], Indices[^1] + 1);
            Visibility = Offset == 0 ? Visibility.Hidden : Visibility.Visible;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext drawingContext)
        {
            var brush = TryFindResource("AccentFillColorDefaultBrush") as Brush ?? SystemColors.HighlightBrush;
            drawingContext.DrawRectangle(brush, null, new Rect(0, Math.Clamp(LineY - 1, 0, ActualHeight - 2), ActualWidth, 2));
        }
    }
}
