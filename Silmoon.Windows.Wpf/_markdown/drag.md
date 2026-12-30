# ItemsControl 单项拖动

[DragExtension](../DragExtension.cs) 适合从 `DataGrid`、`ListBox` 或 `ListView` 拖出按下的那一项。共享库负责判断起拖、保留行内抓取点、调用 `DoDragDrop` 和清理预览。应用决定传什么数据、允许什么操作以及放下后做什么。

- `DragExtension.IsDragEnabled="True"` 开启单项拖动。默认传递按下行的数据项，允许 `Copy`。
- `DragExtension.IsDragPreviewEnabled="True"` 为单项拖动附加行快照。两个属性默认均为 `False`，只开预览不会起拖。行尺寸无效或找不到装饰层时仍可拖动。
- 需要多选复制或列表内排序时，使用 [ListViewExtension](list-view.md#选择拖动模式)，保持 `DragExtension.IsDragEnabled` 关闭。两种模式一起开启时单项模式优先。
- 已自行调用 `DoDragDrop` 且只想增加预览时，使用 [ShowDragPreview](list-view.md#自定义拖放的单行预览)。同一次拖动只保留一个起拖入口。

## 从报价表拖出一项

按[接入指南](README.md)声明 `xmlns:silmoon`。下面用字符串集合 `Names` 模拟品种名称。拖到下方区域时显示名称，空白名称禁止起拖。

```xml
<StackPanel>
    <DataGrid x:Name="NamesGrid" Height="160" ItemsSource="{Binding Names}" IsReadOnly="True" AutoGenerateColumns="False" SelectionMode="Single" silmoon:DragExtension.IsDragEnabled="True" silmoon:DragExtension.IsDragPreviewEnabled="True" silmoon:DragExtension.DragStarting="NamesGrid_DragStarting" silmoon:DragExtension.DragCompleted="NamesGrid_DragCompleted">
        <DataGrid.Columns>
            <DataGridTextColumn Header="品种" Binding="{Binding}" />
        </DataGrid.Columns>
    </DataGrid>
    <TextBlock x:Name="DropHint" Visibility="Hidden" Text="拖到下方区域后松开" />
    <Border Background="Transparent" MinHeight="60" AllowDrop="True" DragEnter="Target_Drag" DragOver="Target_Drag" Drop="Target_Drag">
        <TextBlock x:Name="ResultText" Text="在此放下品种" />
    </Border>
</StackPanel>
```

窗口代码隐藏引入 `System.Windows` 和 `Silmoon.Windows.Wpf`。将以下成员放进窗口类。

```csharp
private const string NameFormat = "Example.SymbolName";

private void NamesGrid_DragStarting(object sender, ItemDragStartingEventArgs e)
{
    if (e.Item is not string name || string.IsNullOrWhiteSpace(name))
    {
        e.Cancel = true;
        return;
    }
    e.Data = new DataObject(NameFormat, name);
    DropHint.Visibility = Visibility.Visible;
}

private void NamesGrid_DragCompleted(object sender, RoutedEventArgs e) => DropHint.Visibility = Visibility.Hidden;

private void Target_Drag(object sender, DragEventArgs e)
{
    e.Handled = true;
    e.Effects = DragDropEffects.None;
    if ((e.AllowedEffects & DragDropEffects.Copy) == 0 || !e.Data.TryGetData<string>(NameFormat, out var name)) return;
    e.Effects = DragDropEffects.Copy;
    if (e.RoutedEvent == DragDrop.DropEvent) ResultText.Text = name;
}
```

## 事件和取消

1. 不按修饰键，单次按下鼠标左键时记录行和抓取点。单项模式下，若未处理的 `MouseDown` 冒泡到源控件且 `Mouse.Captured` 为空，扩展会用 `CaptureMode.SubTree` 捕获鼠标。任一方向达到系统拖动阈值后，释放源控件的鼠标捕获，再检查手势和行对应的数据项。此时已取消或行已被回收就直接结束。
2. `DragStarting` 和 `DragCompleted` 都是直接路由事件，挂在源控件上。起拖时从 `e.Item` 读取按下的项，同步设置 `e.Data` 和 `e.AllowedEffects`。`e.Cancel = true`、数据为 `null` 或效果为 `None` 都会阻止进入系统拖放。
3. `DragCompleted` 用于清理本次令牌和界面提示。进入 `DragStarting` 后即使拒绝或取消，也会收到清理通知。未达到阈值时没有这两个事件。是否成功由接收端的 `Drop` 判断，异步处理前先读取并校验所需数据。
4. 切换账户或关闭窗口时可调用 `NamesGrid.CancelDrag();`。控件卸载时也会取消。已进入系统拖放时，两种模式都会在下一次 `PreviewQueryContinueDrag` 请求取消。单项预览在取消时清除，多选预览随列表的拖放调用退出而释放。`ListViewExtension` 的多选路径不触发上述两个事件。

## 验证清单

- 单击、双击、按住 Ctrl 或 Shift 选择、未达阈值即松开都不应误起拖。释放捕获时同步调用 `CancelDrag()`，确认不会先收到完成事件再收到开始事件。
- 先单击聚焦 `DataGrid` 的一个只读单元格，再从同一单元格快速越过表格边界拖放，确认首次移动就越界时也能起拖。
- 分别从行内不同位置开始拖动，核对指针对齐。拖到有效区域只处理一次，拖到外部、按 Esc、拒绝起拖或卸载控件后均不残留提示或预览。
- 在多选 `ListView` 上启用单项模式再关闭，核对原有[复制与排序](list-view.md#验证清单)恢复，取消后下一次拖动仍可用。
