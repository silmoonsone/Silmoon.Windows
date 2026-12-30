# ListView 选择、排序与拖放

在原生 `ListView` 上按需启用 [ListViewExtension](../ListViewExtension.cs)。在窗口或用户控件的根标签上声明 `xmlns:silmoon="clr-namespace:Silmoon.Windows.Wpf;assembly=Silmoon.Windows.Wpf"`。四个附加属性默认都是 `False`，项目引用见[接入指南](README.md#引用项目)。

## 选择和虚拟化

让用户点击末行下方的空白处后直接按 `Ctrl+A` 全选，在目标列表上设置 `SelectionMode` 和 `ClearSelectionOnBlankClick` 即可。窗口中有多个列表时，分别设置。

```xml
<ListView x:Name="ItemsList" ItemsSource="{Binding Items}" SelectionMode="Extended" silmoon:ListViewExtension.ClearSelectionOnBlankClick="True" />
```

如果列表已使用 `Extended` 模式，也可以在 C# 中调用 `ListViewExtension.SetClearSelectionOnBlankClick(ItemsList, true);`。其余附加属性同样提供对应的 `Get…` 和 `Set…` 方法。

- `ClearSelectionOnBlankClick` 在鼠标左键或右键按下时判断位置。命中末行下方空白处时，先调用 `Focus()`，再调用 `UnselectAll()`。即使原来没有选中项，键盘焦点也会移到列表。
- `SelectionMode="Extended"` 让 WPF 处理原生 `Ctrl+A`。无需在窗口拦截按键或手写 `SelectAll()`。只需要点空白处清空选择时，可保留原有选择模式。
- 点击列头、行内空白或行间隙不会触发该扩展的清空操作。列表为空或末行容器尚未生成时，该扩展也不会主动聚焦或清空选择。

若全选仍作用于上一个控件，先检查点击后 `ItemsList.IsKeyboardFocusWithin` 是否为 `true`。若焦点已在列表内，再检查选择模式以及窗口是否在 `PreviewKeyDown` 中拦截了 `Ctrl+A`。

小型可编辑列表需要稳定的行容器时，可单独设置 `silmoon:ListViewExtension.DisableVirtualization="True"`。它会将 `ItemsPanel` 替换为普通 `StackPanel`，关闭时会清除 `ItemsPanel` 的本地值。使用自定义面板时留意这一点。长列表可保留虚拟化，拖动预览能单独生成屏幕外的选中行。

## 选择拖动模式

多选复制和排序使用下表中的 `ListViewExtension` 开关。保持 `DragExtension.IsDragEnabled` 为默认值 `False`。开启它会优先进入[单项拖动模式](drag.md)，跳过下表的复制与排序逻辑。两种模式各有自己的 `IsDragPreviewEnabled`，注意附加属性所属的类。

| `IsDragReorderEnabled` | `IsDragPreviewEnabled` | 拖动结果 |
| --- | --- | --- |
| False | False | 扩展不接管拖动 |
| False | True | 显示预览，以源 `ListView` 为数据发起 `Copy`，由目标处理 |
| True | False | 列表内 `Move`，显示插入线并支持边缘自动滚动 |
| True | True | 列表内 `Move`，同时显示多行预览和插入线 |

需要多选时设置 `SelectionMode="Extended"`。先用 Ctrl 或 Shift 选好，再松开修饰键，按住任意已选行拖动。达到系统拖动阈值才起拖。按下后直接松开会回到单选。

## 在列表内移动

以下示例的 `Rows` 是可写的 `ObservableCollection<T>`。按钮和拖动复用同一套移动规则。窗口根元素已声明 `xmlns:silmoon`。

```xml
<DockPanel>
    <StackPanel DockPanel.Dock="Top" Orientation="Horizontal">
        <Button Content="上移" Click="MoveUpButton_Click" />
        <Button Content="下移" Click="MoveDownButton_Click" />
    </StackPanel>
    <ListView x:Name="RowsList" ItemsSource="{Binding Rows}" SelectionMode="Extended" silmoon:ListViewExtension.ClearSelectionOnBlankClick="True" silmoon:ListViewExtension.IsDragReorderEnabled="True" silmoon:ListViewExtension.IsDragPreviewEnabled="True" />
</DockPanel>
```

代码隐藏文件引入 `using Silmoon.Windows.Wpf;` 和 `using System.Windows;`。只需要按钮移动时也可单独调用 `MoveSelectedItems`。

```csharp
private void MoveUpButton_Click(object sender, RoutedEventArgs e) => RowsList.MoveSelectedItems(-1);
private void MoveDownButton_Click(object sender, RoutedEventArgs e) => RowsList.MoveSelectedItems(1);
```

- 移动作用于 `ItemsSource`，未设置时使用 `Items`。要求集合实现可写、非固定长度的 `System.Collections.IList`，且视图顺序与源集合一致。检测到 `SortDescriptions` 非空、`Filter` 或 `Groups` 非 null 时会跳过移动。单独设置 `ListCollectionView.CustomSort` 可能绕过检查，此时不要启用排序或调用移动方法，否则可能移动源集合中的另一项。
- 部分选中时通过 `Items.IndexOf` 定位行，预览和移动都依赖这个索引。若两项按 `Equals` 相等，选中后一项也可能定位到第一项。允许重名时，用能区分每行的数据对象绑定列表。
- 选中行整体移动相同的偏移量。选中第 2、4 行后下移一次，变为第 3、5 行。若末行已选，继续下移时整组选中行都留在原位。拖动到所选行首尾之间也不移动。
- 优先调用集合的 `Move(int, int)`，否则使用 `RemoveAt` 和 `Insert`。缺少 `INotifyCollectionChanged` 时会刷新列表。保存顺序由使用方处理。

若需要从 1 开始的行号，可给 `ListView` 添加 `AlternationCount="{Binding Items.Count, RelativeSource={RelativeSource Self}}"`，再在 `GridView` 中使用已注册的 [IntegerPlusConverter](converters.md)。

```xml
<GridViewColumn Header="序号" Width="60" DisplayMemberBinding="{Binding (ItemsControl.AlternationIndex), RelativeSource={RelativeSource AncestorType=ListViewItem}, Converter={StaticResource IntegerPlusConverter}}" />
```

## 拖到另一个列表

源列表只开启 `ListViewExtension.IsDragPreviewEnabled`。接收端设置 `AllowDrop`，用 `DragEnter` 和 `DragOver` 确认是否接受，在 `Drop` 中执行一次操作。数据对象携带源 `ListView`，选中项从它的 `SelectedItems` 取得。无需在源窗口再订阅鼠标事件或调用 `DoDragDrop`。这个分支不会触发通用的 `DragStarting` 和 `DragCompleted`。

```xml
<Grid>
    <Grid.RowDefinitions>
        <RowDefinition />
        <RowDefinition />
    </Grid.RowDefinitions>
    <ListView x:Name="SourceList" ItemsSource="{Binding Names}" SelectionMode="Extended" silmoon:ListViewExtension.IsDragPreviewEnabled="True" />
    <ListView x:Name="TargetList" Grid.Row="1" AllowDrop="True" DragEnter="TargetList_DragOver" DragOver="TargetList_DragOver" Drop="TargetList_Drop" />
</Grid>
```

下面的 `Names` 是字符串集合，目标列表直接使用 `Items`。代码隐藏文件引入 `System.Windows` 和 `System.Windows.Controls`。实际目标已经绑定 `ItemsSource` 时，在 `Drop` 中修改对应集合或调用业务方法。

```csharp
private void TargetList_DragOver(object sender, DragEventArgs e)
{
    e.Effects = e.Data.TryGetData<ListView>(out var source) && source == SourceList ? DragDropEffects.Copy : DragDropEffects.None;
    e.Handled = true;
}

private void TargetList_Drop(object sender, DragEventArgs e)
{
    if (!e.Data.TryGetData<ListView>(out var source) || source != SourceList) return;
    foreach (string name in source.SelectedItems)
    {
        TargetList.Items.Add(name);
    }
    e.Handled = true;
}
```

`Copy` 只声明拖放效果。若操作会改变源选择，先用 `var names = source.SelectedItems.Cast<string>().ToArray();` 固定本次选中项，需引入 `System.Linq`。若还要求按源列表顺序处理且各项可区分，可在 `ToArray()` 前加 `.OrderBy(source.Items.IndexOf)`。

## 预览与插入线

[DragPreviewAdorner](../DragPreviewAdorner.cs) 起拖时按列表顺序生成一次快照，鼠标始终对准按下时在行内的位置。预览按装饰层高度和起拖行高度估算容纳行数。超过容量时仅展示起拖行附近的选中行，徽标仍显示选中总数。未生成的行使用起拖行模板临时渲染，依赖真实祖先控件的模板需额外验证。

[ListViewDropAdorner](../ListViewDropAdorner.cs) 处理插入线、滚动和目标偏移量。鼠标靠近面板上下边缘时自动滚动。两个开关都启用时，插入线显示在预览上方。

- 看不到预览时，检查列表上方是否有 `AdornerLayer`。自定义窗口模板可用 `AdornerDecorator` 包裹内容。
- 按钮能移动但拖动排序没有反应时，检查 `IsDragReorderEnabled` 和上面的[模式选择](#选择拖动模式)。拖动排序还需要装饰层和行所在面板的 `IScrollInfo.ScrollOwner`，按钮调用 `MoveSelectedItems` 无需这两项。
- 预览从当前主题查找 `SolidBackgroundFillColorTertiaryBrush`、`SurfaceStrokeColorFlyoutBrush`、`AccentFillColorDefaultBrush` 和 `TextOnAccentFillColorPrimaryBrush`。缺少对应资源时使用系统画刷。

## 自定义拖放的单行预览

如果控件已经自行调用 `DragDrop.DoDragDrop`，可以用 [ShowDragPreview](../DragPreviewExtension.cs) 给这次拖动加一张快照。它是 `FrameworkElement` 的扩展方法，只显示传入的一行。若希望省去按下、移动阈值、抓取点和清理代码，单项拖动可改用 [DragExtension](drag.md)，多选拖动使用上面的 [ListView 附加属性](#选择拖动模式)。启用自动起拖后移除手写起拖和预览调用。

引入 `Silmoon.Windows.Wpf`、`System.Windows` 和 `System.Windows.Controls`。鼠标按下时用 `e.GetPosition(row)` 保存相对行的坐标 `anchor`。达到拖动阈值后调用一次下方方法，传入当前已布局的行和原有拖放数据。预览和 `DoDragDrop` 使用同一个 `source`，这样预览能收到该控件的 `PreviewGiveFeedback`。

```csharp
private static DragDropEffects DragRow(DataGrid source, DataGridRow row, Point anchor, object data)
{
    using var preview = source.ShowDragPreview(row, anchor);
    return DragDrop.DoDragDrop(source, data, DragDropEffects.Copy);
}
```

- 数据格式、允许的效果和接收条件由应用决定。示例中的 `Copy` 可以换成原有的拖放效果。
- 返回值为 `IDisposable?`。源控件缺少 `AdornerLayer` 或行的宽高任一为零时返回 `null`，示例仍会执行拖放。预览只在源装饰层范围内显示。
- `using` 在放下、取消或异常退出时移除快照并解除事件订阅。若要在接收端开始异步操作前提前移除预览，可将返回值保存到字段，在接收端和起拖方的 `finally` 调用同一个清理方法，执行 `preview?.Dispose();` 后置空。

## 验证清单

1. 让焦点先落在文本框或另一个列表。目标列表有数据但没有选中项，左键点击末行下方空白处，直接按 `Ctrl+A`，应只全选目标列表。
2. 选中第 1、3、5 行，右键点行间隙应保留多选。再右键点末行下方空白处，打开菜单时应已清空选择。
3. 重新选中第 1、3、5 行，从第 3 行中间起拖，检查预览顺序、抓取位置和总数。再选一行屏幕外的数据，检查源列表未因生成预览而滚动。
4. 跨列表放下只处理一次，来源不匹配时拒绝。按 Esc 取消后预览消失，原集合不变。
5. 排序时检查插入线、边缘滚动、上下边界和非连续选择间距。轮流开关两个拖动属性，确认不会重复处理同一次操作。
6. 在自行发起拖放的表格中从不同列抓取一行，检查行内定位、窗口边缘和接收端的原始数据。放下或取消后确认预览已移除。
