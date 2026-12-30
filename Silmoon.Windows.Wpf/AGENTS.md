# Silmoon.Windows.Wpf 协作指南

本目录是供 WPF 应用引用的类库。先读[接入与示例](_markdown/README.md)，再按任务查下表。从工作区和暂存区确认正在使用的实现，尤其注意尚未跟踪的新文件。

| 任务 | 先看哪里 |
| --- | --- |
| XAML 命名空间、资源注册、布尔命令参数 | [接入指南](_markdown/README.md) · [StaticValue.cs](StaticValue.cs) |
| 空白取消选择、虚拟化、多选移动、拖动排序、跨列表复制 | [ListView 用法和验证](_markdown/list-view.md) · [ListViewExtension.cs](ListViewExtension.cs) |
| 自行发起拖放的 `DataGrid` 等控件 | [单行预览](_markdown/list-view.md#自定义拖放的单行预览) · [DragPreviewExtension.cs](DragPreviewExtension.cs) |
| 拖动快照、鼠标定位、数量徽标 | [DragPreviewAdorner.cs](DragPreviewAdorner.cs) |
| 插入线、边缘滚动、放下位置 | [ListViewDropAdorner.cs](ListViewDropAdorner.cs) |
| 选用或增加绑定转换器 | [转换器速查](_markdown/converters.md) · [Converters](Converters/) |

## 维护边界

- 在原生 `ListView` 上通过 `silmoon:ListViewExtension` 按需启用行为。`ClearSelectionOnBlankClick` 只在点击末行下方空白时清空选择，点击行间隙时保留多选。`DisableVirtualization` 用普通 `StackPanel` 替换列表面板，长列表优先保留虚拟化。
- `IsDragPreviewEnabled` 和 `IsDragReorderEnabled` 共用一套起拖事件。单开预览走跨列表 `Copy`，开启排序走列表内 `Move`。按钮通过 `MoveSelectedItems(offset)` 复用移动逻辑。改动任一开关时检查四种组合。
- 已自行调用 `DragDrop.DoDragDrop` 的控件可用 `DragPreviewExtension.ShowDragPreview` 单独显示一行。保留调用方的数据格式和拖放效果，用 `using` 或 `finally` 释放预览。同一次拖动只选一个起拖入口。
- 预览和插入线属于内部实现。保留按下时的行内坐标、多选顺序和完整计数。放下或取消后清理事件、鼠标捕获、计时器和装饰层。接收端自行判断来源和执行业务操作。
- 转换器使用 `Silmoon.Windows.Wpf.Converters` 下的 WPF `IValueConverter`，类名以 `Converter` 结尾。修改前核对 `ConvertBack`、空值和参数类型，保留现有 XAML 资源键的兼容性。主题资源与窗口业务逻辑由使用方管理。
- 延续已有 C# 写法，局部改动。XAML 同一个起始标签的属性放在一行。新建或实改的 C#、XAML 和 Markdown 使用 UTF-8 BOM、CRLF。

## 构建与交接

在本目录执行 `dotnet build .\Silmoon.Windows.Wpf.csproj`。改动公开接口时再编译一个实际引用它的 WPF 项目。拖动相关改动用模拟数据核对[交互清单](_markdown/list-view.md#验证清单)，转换器改动按[速查表](_markdown/converters.md)验证正向和反向行为。

按任务查找项目和解决方案的 `_skills/`、`_markdown/`。某一目录不存在时才回退到对应的 `.skills/` 或 `.markdown/`。

使用方法、限制和可复现的验证步骤写进 `_markdown/` 对应专题，入口变动同步更新本文件。共享文档使用相对链接和脱敏示例。本机专用笔记使用 `*.local.md`，写入前用 `git check-ignore -v` 和 `git ls-files` 确认已忽略且未跟踪，不能仅凭目录名判断。
