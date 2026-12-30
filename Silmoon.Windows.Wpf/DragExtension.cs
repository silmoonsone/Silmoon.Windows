using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Silmoon.Windows.Wpf
{
    public sealed class ItemDragStartingEventArgs(object item) : RoutedEventArgs(DragExtension.DragStartingEvent)
    {
        public object Item { get; } = item;
        public object? Data { get; set; } = item;
        public DragDropEffects AllowedEffects { get; set; } = DragDropEffects.Copy;
        public bool Cancel { get; set; }
        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) => ((EventHandler<ItemDragStartingEventArgs>)genericHandler)(genericTarget, this);
    }

    public static class DragExtension
    {
        public static readonly DependencyProperty IsDragEnabledProperty = DependencyProperty.RegisterAttached("IsDragEnabled", typeof(bool), typeof(DragExtension), new PropertyMetadata(false, OnDragChanged));
        public static bool GetIsDragEnabled(ItemsControl source) => (bool)source.GetValue(IsDragEnabledProperty);
        public static void SetIsDragEnabled(ItemsControl source, bool value) => source.SetValue(IsDragEnabledProperty, value);

        public static readonly DependencyProperty IsDragPreviewEnabledProperty = DependencyProperty.RegisterAttached("IsDragPreviewEnabled", typeof(bool), typeof(DragExtension), new PropertyMetadata(false));
        public static bool GetIsDragPreviewEnabled(ItemsControl source) => (bool)source.GetValue(IsDragPreviewEnabledProperty);
        public static void SetIsDragPreviewEnabled(ItemsControl source, bool value) => source.SetValue(IsDragPreviewEnabledProperty, value);

        public static readonly RoutedEvent DragStartingEvent = EventManager.RegisterRoutedEvent("DragStarting", RoutingStrategy.Direct, typeof(EventHandler<ItemDragStartingEventArgs>), typeof(DragExtension));
        public static void AddDragStartingHandler(ItemsControl source, EventHandler<ItemDragStartingEventArgs> handler) => source.AddHandler(DragStartingEvent, handler);
        public static void RemoveDragStartingHandler(ItemsControl source, EventHandler<ItemDragStartingEventArgs> handler) => source.RemoveHandler(DragStartingEvent, handler);

        public static readonly RoutedEvent DragCompletedEvent = EventManager.RegisterRoutedEvent("DragCompleted", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(DragExtension));
        public static void AddDragCompletedHandler(ItemsControl source, RoutedEventHandler handler) => source.AddHandler(DragCompletedEvent, handler);
        public static void RemoveDragCompletedHandler(ItemsControl source, RoutedEventHandler handler) => source.RemoveHandler(DragCompletedEvent, handler);

        sealed record DragStart(FrameworkElement Row, object Item, Point Position, Point Anchor, bool Custom, bool KeepSelection)
        {
            public bool Captured { get; set; }
            public bool Started { get; set; }
            public IDisposable? Preview { get; set; }
        }
        static readonly DependencyProperty DragStartProperty = DependencyProperty.RegisterAttached("DragStart", typeof(DragStart), typeof(DragExtension));

        internal static void OnDragChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var source = (ItemsControl)d;
            source.CancelDrag();
            source.PreviewMouseDown -= Source_PreviewMouseDown;
            source.MouseDown -= Source_MouseDown;
            source.PreviewMouseMove -= Source_PreviewMouseMove;
            source.PreviewMouseLeftButtonUp -= Source_PreviewMouseLeftButtonUp;
            source.Unloaded -= Source_Unloaded;
            if (!GetIsDragEnabled(source) && !(source is ListView list && (ListViewExtension.GetIsDragPreviewEnabled(list) || ListViewExtension.GetIsDragReorderEnabled(list)))) return;
            source.PreviewMouseDown += Source_PreviewMouseDown;
            source.MouseDown += Source_MouseDown;
            source.PreviewMouseMove += Source_PreviewMouseMove;
            source.PreviewMouseLeftButtonUp += Source_PreviewMouseLeftButtonUp;
            source.Unloaded += Source_Unloaded;
        }
        static void Source_Unloaded(object sender, RoutedEventArgs e) => ((ItemsControl)sender).CancelDrag();
        static void Source_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            var source = (ItemsControl)sender;
            if (source.GetValue(DragStartProperty) is DragStart { Started: true }) return;
            source.CancelDrag();
            if (e.ChangedButton != MouseButton.Left || e.ClickCount != 1 || Keyboard.Modifiers != ModifierKeys.None) return;
            if (source.ContainerFromElement((DependencyObject)e.OriginalSource) is not FrameworkElement row) return;
            var item = source.ItemContainerGenerator.ItemFromContainer(row);
            if (item == null || item == DependencyProperty.UnsetValue || item == System.Windows.Data.CollectionView.NewItemPlaceholder) return;
            var custom = GetIsDragEnabled(source);
            var keepSelection = !custom && source is ListView { SelectedItems.Count: > 1 } && row is ListViewItem { IsSelected: true };
            var start = new DragStart(row, item, e.GetPosition(source), e.GetPosition(row), custom, keepSelection);
            source.SetValue(DragStartProperty, start);
            if (keepSelection)
            {
                start.Captured = source.CaptureMouse();
                e.Handled = true;
            }
        }
        static void Source_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var source = (ItemsControl)sender;
            // 已聚焦的只读单元格可能不捕获鼠标，快速拖出表格时首个移动事件就会发给目标控件。
            if (Mouse.Captured == null && source.GetValue(DragStartProperty) is DragStart { Custom: true, Started: false } start) start.Captured = Mouse.Capture(source, CaptureMode.SubTree);
        }
        static void Source_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var source = (ItemsControl)sender;
            if (source.GetValue(DragStartProperty) is not DragStart { Started: false } start) return;
            source.CancelDrag();
            if (start.KeepSelection && source is ListView list && start.Row is ListViewItem row && ReferenceEquals(list.ItemContainerGenerator.ItemFromContainer(row), start.Item))
            {
                list.UnselectAll();
                row.IsSelected = true;
                row.Focus();
            }
        }
        static void Source_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            var source = (ItemsControl)sender;
            if (source.GetValue(DragStartProperty) is not DragStart { Started: false } start) return;
            if (e.LeftButton != MouseButtonState.Pressed) { source.CancelDrag(); return; }
            var delta = e.GetPosition(source) - start.Position;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            try
            {
                if (source.IsMouseCaptured) source.ReleaseMouseCapture();
                if (!ReferenceEquals(source.GetValue(DragStartProperty), start) || !ReferenceEquals(source.ItemContainerGenerator.ItemFromContainer(start.Row), start.Item)) return;
                start.Started = true;
                source.PreviewQueryContinueDrag += Source_PreviewQueryContinueDrag;
                if (start.Custom) DragItem(source, start);
                else if (source is ListView list && start.Row is ListViewItem row) ListViewExtension.DragSelectedItems(list, row, start.Anchor);
            }
            finally
            {
                if (start.Started) source.PreviewQueryContinueDrag -= Source_PreviewQueryContinueDrag;
                if (ReferenceEquals(source.GetValue(DragStartProperty), start)) source.CancelDrag();
            }
        }
        static void DragItem(ItemsControl source, DragStart start)
        {
            var args = new ItemDragStartingEventArgs(start.Item);
            source.RaiseEvent(args);
            if (args.Cancel || args.Data == null || args.AllowedEffects == DragDropEffects.None || !ReferenceEquals(source.GetValue(DragStartProperty), start)) return;
            if (GetIsDragPreviewEnabled(source)) start.Preview = source.ShowDragPreview(start.Row, start.Anchor);
            DragDrop.DoDragDrop(source, args.Data, args.AllowedEffects);
        }
        static void Source_PreviewQueryContinueDrag(object sender, QueryContinueDragEventArgs e)
        {
            if (((ItemsControl)sender).GetValue(DragStartProperty) is DragStart { Started: true }) return;
            e.Action = DragAction.Cancel;
            e.Handled = true;
        }
        public static void CancelDrag(this ItemsControl source)
        {
            if (source.GetValue(DragStartProperty) is not DragStart start) return;
            source.ClearValue(DragStartProperty);
            if (start.Captured && source.IsMouseCaptured) source.ReleaseMouseCapture();
            start.Preview?.Dispose();
            if (start.Started && start.Custom) source.RaiseEvent(new RoutedEventArgs(DragCompletedEvent));
        }
    }
}
