# Silmoon.Windows.Wpf 接入指南

| 需要实现的功能 | 推荐入口 |
| --- | --- |
| 给命令传布尔值 | [StaticValue](../StaticValue.cs) 和下方的按钮示例 |
| 给原生列表加行为 | [ListView 附加属性、移动和拖放](list-view.md) |
| 为已有拖放逻辑的 `DataGrid` 等控件增加单行预览 | [DragPreviewExtension.ShowDragPreview](list-view.md#自定义拖放的单行预览) |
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

窗口的数据上下文提供 `Items`、`IsBusy` 和 `OpenCommand`。本例约定命令的 `bool` 参数为 `true` 时处理全部，为 `false` 时处理选中项。这个含义由命令决定。

`CommandParameter` 的类型是 `object`。直接写 `CommandParameter="False"` 得到字符串，`{x:Static silmoon:StaticValue.False}` 传递的才是布尔值。声明类型本身就是 `bool` 的属性可以直接写 `True` 或 `False`。转换器参数要按各自的实现传入，例如 `VisibilityToBoolConverter` 读取的是字符串。

## 在现有应用中查例子

若本机同时有 `Silmoon.MetaTrader.Client` 仓库，可在其 `Silmoon.MetaTrader.ClientApp` 项目按文件名查找实际调用。共享库可以独立构建。

| 文件 | 查看内容 |
| --- | --- |
| `App.xaml`、`MainWindow.xaml` | 转换器资源、`StaticValue` 和列表空白取消选择 |
| `Forms/CEV4/CEV4ConfigEditWindow.xaml` 与代码隐藏 | 轮次序号、多选上移下移、拖动排序和预览 |
| `Forms/CEV4/CEV4ListWindow.xaml` 与代码隐藏 | 从配置列表拖到实例列表，接收端检查来源并创建实例 |

自定义拖放可参考 `Silmoon.Trading.Client` 仓库的 `Silmoon.Trading.Client.UserClient/MainWindow.xaml.cs`。报价表在 `BeginSymbolDrag` 中为 `DataGridRow` 创建预览，在 `EndSymbolDrag` 中释放。拖放令牌、会话校验和图表切换由应用处理。
