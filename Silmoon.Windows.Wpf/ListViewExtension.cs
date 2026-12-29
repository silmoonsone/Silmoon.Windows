using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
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

        public static readonly DependencyProperty IsDragReorderEnabledProperty = DependencyProperty.RegisterAttached("IsDragReorderEnabled", typeof(bool), typeof(ListViewExtension), new PropertyMetadata(false, OnIsDragReorderEnabledChanged));
        public static bool GetIsDragReorderEnabled(ListView listView) => (bool)listView.GetValue(IsDragReorderEnabledProperty);
        public static void SetIsDragReorderEnabled(ListView listView, bool value) => listView.SetValue(IsDragReorderEnabledProperty, value);

        sealed record DragStart(ListViewItem Row, Point Position);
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
        static void OnIsDragReorderEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var listView = (ListView)d;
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
                listView.ClearValue(DragStartProperty);
            }
        }
        static void ListView_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            var listView = (ListView)sender;
            listView.ClearValue(DragStartProperty);
            if (e.ChangedButton != MouseButton.Left || e.ClickCount != 1 || Keyboard.Modifiers != ModifierKeys.None) return;
            if (listView.ContainerFromElement((DependencyObject)e.OriginalSource) is not ListViewItem row) return;
            listView.SetValue(DragStartProperty, new DragStart(row, e.GetPosition(listView)));
            if (row.IsSelected && listView.SelectedItems.Count > 1) e.Handled = true;
        }
        static void ListView_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            var listView = (ListView)sender;
            if (e.LeftButton != MouseButtonState.Pressed || listView.GetValue(DragStartProperty) is not DragStart start) return;
            var delta = e.GetPosition(listView) - start.Position;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            listView.ClearValue(DragStartProperty);
            listView.ReleaseMouseCapture();
            MoveSelectedItems(listView, 0, start.Row);
        }
        static void ListView_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var listView = (ListView)sender;
            if (listView.GetValue(DragStartProperty) is DragStart start && listView.SelectedItems.Count > 1)
            {
                listView.UnselectAll();
                start.Row.IsSelected = true;
                start.Row.Focus();
            }
            listView.ClearValue(DragStartProperty);
        }

        public static void MoveSelectedItems(this ListView listView, int offset) => MoveSelectedItems(listView, offset, null);
        static void MoveSelectedItems(ListView listView, int offset, ListViewItem? dragRow)
        {
            if (listView.SelectedItems.Count == 0) return;
            if ((listView.ItemsSource ?? listView.Items) is not IList { IsReadOnly: false, IsFixedSize: false } items) return;
            if (listView.Items.SortDescriptions.Count > 0 || listView.Items.Filter != null || listView.Items.Groups != null) return;
            var indices = listView.SelectedItems.Cast<object>().Select(listView.Items.IndexOf).Order().ToArray();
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
