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

        public static readonly DependencyProperty IsDragReorderEnabledProperty = DependencyProperty.RegisterAttached("IsDragReorderEnabled", typeof(bool), typeof(ListViewExtension), new PropertyMetadata(false, DragExtension.OnDragChanged));
        public static bool GetIsDragReorderEnabled(ListView listView) => (bool)listView.GetValue(IsDragReorderEnabledProperty);
        public static void SetIsDragReorderEnabled(ListView listView, bool value) => listView.SetValue(IsDragReorderEnabledProperty, value);

        /// <summary>预览选中行。单独启用时以 ListView 本身为数据执行 Copy，同时启用 IsDragReorderEnabled 时在列表内排序。</summary>
        public static readonly DependencyProperty IsDragPreviewEnabledProperty = DependencyProperty.RegisterAttached("IsDragPreviewEnabled", typeof(bool), typeof(ListViewExtension), new PropertyMetadata(false, DragExtension.OnDragChanged));
        public static bool GetIsDragPreviewEnabled(ListView listView) => (bool)listView.GetValue(IsDragPreviewEnabledProperty);
        public static void SetIsDragPreviewEnabled(ListView listView, bool value) => listView.SetValue(IsDragPreviewEnabledProperty, value);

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
            if (listView.ItemContainerGenerator.ContainerFromIndex(listView.Items.Count - 1) is ListViewItem lastRow && e.GetPosition(lastRow).Y >= lastRow.ActualHeight)
            {
                listView.Focus();
                listView.UnselectAll();
            }
        }
        static void OnDisableVirtualizationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue) d.SetValue(ItemsControl.ItemsPanelProperty, new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel))));
            else d.ClearValue(ItemsControl.ItemsPanelProperty);
        }
        internal static void DragSelectedItems(ListView listView, ListViewItem row, Point anchor)
        {
            var indices = GetSelectedIndices(listView);
            if (indices.Length == 0) return;
            using var preview = GetIsDragPreviewEnabled(listView) ? ShowDragPreview(listView, row, anchor, indices) : null;
            if (GetIsDragReorderEnabled(listView)) MoveSelectedItems(listView, 0, row, indices);
            else DragDrop.DoDragDrop(listView, listView, DragDropEffects.Copy);
        }
        static DragPreviewAdorner? ShowDragPreview(ListView listView, ListViewItem row, Point anchor, int[] indices)
        {
            var layer = AdornerLayer.GetAdornerLayer(listView);
            if (layer == null) return null;
            var capacity = Math.Max(1, (int)((layer.ActualHeight - 2) / row.ActualHeight));
            var position = Array.IndexOf(indices, listView.ItemContainerGenerator.IndexFromContainer(row));
            var first = Math.Clamp(position - capacity / 2, 0, Math.Max(0, indices.Length - capacity));
            var rows = indices.Skip(first).Take(capacity).Select(index => GetPreviewRow(listView, index, row)).ToArray();
            var width = listView.View is GridView view ? view.Columns.Sum(x => x.ActualWidth) : row.ActualWidth;
            return new DragPreviewAdorner(layer, listView, rows, row, anchor, indices.Length, width);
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
