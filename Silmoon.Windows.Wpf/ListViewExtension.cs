using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace Silmoon.Windows.Wpf
{
    public static class ListViewExtension
    {
        public static readonly DependencyProperty ClearSelectionOnBlankClickProperty = DependencyProperty.RegisterAttached("ClearSelectionOnBlankClick", typeof(bool), typeof(ListViewExtension), new PropertyMetadata(false, OnClearSelectionOnBlankClickChanged));
        public static bool GetClearSelectionOnBlankClick(ListView listView) => (bool)listView.GetValue(ClearSelectionOnBlankClickProperty);
        public static void SetClearSelectionOnBlankClick(ListView listView, bool value) => listView.SetValue(ClearSelectionOnBlankClickProperty, value);

        public static readonly DependencyProperty DisableVirtualizationProperty = DependencyProperty.RegisterAttached("DisableVirtualization", typeof(bool), typeof(ListViewExtension), new PropertyMetadata(false, OnDisableVirtualizationChanged));
        public static bool GetDisableVirtualization(ListView listView) => (bool)listView.GetValue(DisableVirtualizationProperty);
        public static void SetDisableVirtualization(ListView listView, bool value) => listView.SetValue(DisableVirtualizationProperty, value);

        public static readonly DependencyProperty IsDragReorderEnabledProperty = DependencyProperty.RegisterAttached("IsDragReorderEnabled", typeof(bool), typeof(ListViewExtension), new PropertyMetadata(false, OnDragChanged));
        public static bool GetIsDragReorderEnabled(ListView listView) => (bool)listView.GetValue(IsDragReorderEnabledProperty);
        public static void SetIsDragReorderEnabled(ListView listView, bool value) => listView.SetValue(IsDragReorderEnabledProperty, value);

        /// <summary>预览选中行。单独启用时以 ListView 本身为数据执行 Copy，同时启用 IsDragReorderEnabled 时在列表内排序。</summary>
        public static readonly DependencyProperty IsDragPreviewEnabledProperty = DependencyProperty.RegisterAttached("IsDragPreviewEnabled", typeof(bool), typeof(ListViewExtension), new PropertyMetadata(false, OnDragChanged));
        public static bool GetIsDragPreviewEnabled(ListView listView) => (bool)listView.GetValue(IsDragPreviewEnabledProperty);
        public static void SetIsDragPreviewEnabled(ListView listView, bool value) => listView.SetValue(IsDragPreviewEnabledProperty, value);

        sealed record DragStart(ListViewItem Row, Point Position, Point Anchor);
        static readonly DependencyProperty DragStartProperty = DependencyProperty.RegisterAttached("DragStart", typeof(DragStart), typeof(ListViewExtension));

        static void OnClearSelectionOnBlankClickChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var listView = (ListView)d;
            if ((bool)e.NewValue) listView.PreviewMouseDown += ListView_ClearSelectionOnBlankClick;
            else listView.PreviewMouseDown -= ListView_ClearSelectionOnBlankClick;
        }
        static void ListView_ClearSelectionOnBlankClick(object sender, MouseButtonEventArgs e)
        {
            var listView = (ListView)sender;
            if (e.ChangedButton is not (MouseButton.Left or MouseButton.Right)) return;
            if (listView.ContainerFromElement((DependencyObject)e.OriginalSource) is not null) return;
            if (listView.ItemContainerGenerator.ContainerFromIndex(listView.Items.Count - 1) is ListViewItem lastRow && e.GetPosition(lastRow).Y >= lastRow.ActualHeight) listView.UnselectAll();
        }
        static void OnDisableVirtualizationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue) d.SetValue(ItemsControl.ItemsPanelProperty, new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel))));
            else d.ClearValue(ItemsControl.ItemsPanelProperty);
        }
        static void OnDragChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var listView = (ListView)d;
            var otherProperty = e.Property == IsDragReorderEnabledProperty ? IsDragPreviewEnabledProperty : IsDragReorderEnabledProperty;
            if ((bool)listView.GetValue(otherProperty)) return;
            if ((bool)e.NewValue)
            {
                listView.PreviewMouseDown += ListView_PreviewMouseDown;
                listView.PreviewMouseMove += ListView_PreviewMouseMove;
                listView.PreviewMouseLeftButtonUp += ListView_PreviewMouseLeftButtonUp;
            }
            else
            {
                listView.PreviewMouseDown -= ListView_PreviewMouseDown;
                listView.PreviewMouseMove -= ListView_PreviewMouseMove;
                listView.PreviewMouseLeftButtonUp -= ListView_PreviewMouseLeftButtonUp;
                if (listView.GetValue(DragStartProperty) != null) listView.ReleaseMouseCapture();
                listView.ClearValue(DragStartProperty);
            }
        }
        static void ListView_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            var listView = (ListView)sender;
            listView.ClearValue(DragStartProperty);
            if (e.ChangedButton != MouseButton.Left || e.ClickCount != 1 || Keyboard.Modifiers != ModifierKeys.None) return;
            if (listView.ContainerFromElement((DependencyObject)e.OriginalSource) is not ListViewItem row) return;
            listView.SetValue(DragStartProperty, new DragStart(row, e.GetPosition(listView), e.GetPosition(row)));
            if (row.IsSelected && listView.SelectedItems.Count > 1)
            {
                listView.CaptureMouse();
                e.Handled = true;
            }
        }
        static void ListView_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            var listView = (ListView)sender;
            if (e.LeftButton != MouseButtonState.Pressed || listView.GetValue(DragStartProperty) is not DragStart start) return;
            var delta = e.GetPosition(listView) - start.Position;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            listView.ClearValue(DragStartProperty);
            listView.ReleaseMouseCapture();
            var indices = GetSelectedIndices(listView);
            if (indices.Length == 0) return;
            using var preview = GetIsDragPreviewEnabled(listView) ? ShowDragPreview(listView, start, indices) : null;
            if (GetIsDragReorderEnabled(listView)) MoveSelectedItems(listView, 0, start.Row, indices);
            else DragDrop.DoDragDrop(listView, listView, DragDropEffects.Copy);
        }
        static DragPreviewAdorner? ShowDragPreview(ListView listView, DragStart start, int[] indices)
        {
            var layer = AdornerLayer.GetAdornerLayer(listView);
            if (layer == null) return null;
            var capacity = Math.Max(1, (int)((layer.ActualHeight - 2) / start.Row.ActualHeight));
            var position = Array.IndexOf(indices, listView.ItemContainerGenerator.IndexFromContainer(start.Row));
            var first = Math.Clamp(position - capacity / 2, 0, Math.Max(0, indices.Length - capacity));
            var rows = indices.Skip(first).Take(capacity).Select(index => GetPreviewRow(listView, index, start.Row)).ToArray();
            var width = listView.View is GridView view ? view.Columns.Sum(x => x.ActualWidth) : start.Row.ActualWidth;
            return new DragPreviewAdorner(layer, listView, rows, start.Row, start.Anchor, indices.Length, width);
        }
        static ListViewItem GetPreviewRow(ListView listView, int index, ListViewItem sample)
        {
            if (listView.ItemContainerGenerator.ContainerFromIndex(index) is ListViewItem { ActualHeight: > 0 } row) return row;

            // 虚拟化的行只在预览中生成，不滚动原列表。
            var item = listView.Items[index];
            var preview = new ListViewItem { Content = item, DataContext = item, ContentTemplate = sample.ContentTemplate, ContentTemplateSelector = sample.ContentTemplateSelector, Style = sample.Style, Template = sample.Template, Foreground = sample.Foreground, IsSelected = true, UseLayoutRounding = sample.UseLayoutRounding };
            if (listView.View is GridView view) GridView.SetColumnCollection(preview, view.Columns);
            preview.Measure(sample.RenderSize);
            preview.Arrange(new Rect(sample.RenderSize));
            return preview;
        }
        static void ListView_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var listView = (ListView)sender;
            if (listView.GetValue(DragStartProperty) is DragStart start && listView.SelectedItems.Count > 1)
            {
                listView.ReleaseMouseCapture();
                listView.UnselectAll();
                start.Row.IsSelected = true;
                start.Row.Focus();
            }
            listView.ClearValue(DragStartProperty);
        }

        static int[] GetSelectedIndices(ListView listView)
        {
            if (listView.SelectedItems.Count == listView.Items.Count) return Enumerable.Range(0, listView.Items.Count).ToArray();
            return listView.SelectedItems.Cast<object>().Select(listView.Items.IndexOf).Order().ToArray();
        }
        public static void MoveSelectedItems(this ListView listView, int offset) => MoveSelectedItems(listView, offset, null, GetSelectedIndices(listView));
        static void MoveSelectedItems(ListView listView, int offset, ListViewItem? dragRow, int[] indices)
        {
            if (indices.Length == 0) return;
            if ((listView.ItemsSource ?? listView.Items) is not IList { IsReadOnly: false, IsFixedSize: false } items) return;
            if (listView.Items.SortDescriptions.Count > 0 || listView.Items.Filter != null || listView.Items.Groups != null) return;
            if (dragRow != null) offset = new ListViewDropAdorner(listView, dragRow, indices).Drag();
            offset = Math.Clamp(offset, -indices[0], items.Count - 1 - indices[^1]);
            if (offset == 0) return;
            if (offset > 0) Array.Reverse(indices);
            var move = items.GetType().GetMethod("Move", [typeof(int), typeof(int)])?.CreateDelegate<Action<int, int>>(items);
            foreach (int index in indices)
            {
                if (move != null) move(index, index + offset);
                else
                {
                    var item = items[index];
                    items.RemoveAt(index);
                    items.Insert(index + offset, item);
                }
            }
            if (items is not INotifyCollectionChanged) listView.Items.Refresh();
            if (move == null)
            {
                if (listView.SelectionMode == SelectionMode.Single) listView.SelectedIndex = indices[0] + offset;
                else
                {
                    foreach (int index in indices)
                    {
                        listView.SelectedItems.Add(items[index + offset]);
                    }
                }
            }
            listView.ScrollIntoView(items[indices[0] + offset]);
        }
    }
}
