# Silmoon.Windows.Wpf 接入指南

| 需要实现的功能 | 推荐入口 |
| --- | --- |
| 给命令传布尔值 | [StaticValue](../StaticValue.cs) 和下方的按钮示例 |
| 点击 `ListView` 末行下方空白处清空选择，再按 `Ctrl+A` 全选 | [ClearSelectionOnBlankClick](list-view.md#选择和虚拟化) |
| 小列表需要稳定的行容器，按需关闭虚拟化 | [DisableVirtualization](list-view.md#选择和虚拟化) |
| 用按钮或拖动调整 `ListView` 中选中行的顺序 | [MoveSelectedItems 和 IsDragReorderEnabled](list-view.md#在列表内移动) |
| 从 `ListView` 拖出多个选中项，交给另一个列表处理 | [ListViewExtension.IsDragPreviewEnabled 和目标列表的 Drop](list-view.md#拖到另一个列表) |
| 从 `DataGrid`、`ListBox`、`ListView` 拖出单项，自定义数据和效果 | [DragExtension 起拖、预览和取消](drag.md) |
| 已自行调用 `DoDragDrop`，只需要单行预览 | [DragPreviewExtension.ShowDragPreview](list-view.md#自定义拖放的单行预览) |
| 根据状态改变显示、绑定枚举、格式化或显示图片 | [转换器速查和示例](converters.md) |
| 修改共享库 | [项目协作指南](../AGENTS.md) |

## 引用项目

[项目文件](../Silmoon.Windows.Wpf.csproj) 面向 `net10.0-windows`，开启 `UseWPF`，直接引用 `Silmoon` 和 `Silmoon.Extensions`。使用方也要启用 WPF，并选择兼容的 Windows 目标框架。以下示例假定应用项目目录和类库目录同级，其他布局按实际位置调整相对路径。

```xml
<ItemGroup>
    <ProjectReference Include="..\Silmoon.Windows.Wpf\Silmoon.Windows.Wpf.csproj" />
</ItemGroup>
```

## 声明命名空间和资源

`silmoon` 用于附加属性和静态值，`convert` 用于转换器。示例把资源放在窗口中。若多个窗口共用，把相应的转换器移到 `App.xaml` 的 `Application.Resources`，并在该文件声明 `xmlns:convert`。资源键由应用注册。

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:silmoon="clr-namespace:Silmoon.Windows.Wpf;assembly=Silmoon.Windows.Wpf" xmlns:convert="clr-namespace:Silmoon.Windows.Wpf.Converters;assembly=Silmoon.Windows.Wpf">
    <Window.Resources>
        <convert:NotConverter x:Key="NotConverter" />
    </Window.Resources>
    <DockPanel>
        <StackPanel DockPanel.Dock="Top" Orientation="Horizontal">
            <Button Content="打开全部" Command="{Binding OpenCommand}" CommandParameter="{x:Static silmoon:StaticValue.True}" />
            <Button Content="打开选中项" Command="{Binding OpenCommand}" CommandParameter="{x:Static silmoon:StaticValue.False}" />
        </StackPanel>
        <ListView x:Name="ItemsList" ItemsSource="{Binding Items}" IsEnabled="{Binding IsBusy, Converter={StaticResource NotConverter}}" SelectionMode="Extended" silmoon:ListViewExtension.ClearSelectionOnBlankClick="True" />
    </DockPanel>
</Window>
```

窗口的数据上下文提供 `Items`、`IsBusy` 和 `OpenCommand`。本例约定传 `true` 时处理全部，传 `false` 时处理选中项。按钮只传布尔值，命令处理代码需另行获取选中项，例如读取 `ItemsList.SelectedItems`。

`CommandParameter` 的类型是 `object`。直接写 `CommandParameter="False"` 得到字符串，`{x:Static silmoon:StaticValue.False}` 传递的才是布尔值。声明类型本身就是 `bool` 的属性可以直接写 `True` 或 `False`。转换器参数要按各自的实现传入，例如 `VisibilityToBoolConverter` 读取的是字符串。

当 `IsBusy` 为 `false` 时，左键点击 `ItemsList` 末行下方的空白处即可聚焦列表并清空选择。接着按 `Ctrl+A`，WPF 会选中该列表的全部项目。无需先选中一行，也无需绑定全选命令。

## 在现有应用中查例子

若本机同时有 `Silmoon.MetaTrader.Client` 仓库，可在其 `Silmoon.MetaTrader.ClientApp` 项目按文件名查找实际调用。共享库可以独立构建。

| 文件 | 查看内容 |
| --- | --- |
| `App.xaml`、`MainWindow.xaml` | 转换器资源、`StaticValue` 和账号列表的 `ClearSelectionOnBlankClick` |
| `Forms/CEV4/CEV4ConfigEditWindow.xaml` 与代码隐藏 | 轮次序号、多选上移下移、拖动排序和预览 |
| `Forms/CEV4/CEV4ListWindow.xaml` 与代码隐藏 | 从配置列表拖到实例列表，接收端检查来源并创建实例 |

单项拖动可参考 `Silmoon.Trading.Client` 仓库的 `Silmoon.Trading.Client.UserClient/MainWindow.xaml` 和代码隐藏。报价表 `MarketList` 用 `DragExtension` 处理手势和单行预览。`Market_DragStarting` 准备本次图表拖放令牌，`Market_DragCompleted` 清理令牌和图表提示。接收端负责会话校验与图表切换。
