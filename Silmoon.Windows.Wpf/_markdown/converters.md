# WPF 转换器速查

[Converters](../Converters/) 中的类实现 `System.Windows.Data.IValueConverter`。先按[接入指南](README.md)声明 `xmlns:convert`，再按需注册资源。下面的示例用类名作为资源键。

```xml
<Window.Resources>
    <convert:EnumToNameValueArrayConverter x:Key="EnumToNameValueArrayConverter" />
    <convert:EnumDisplayConverter x:Key="EnumDisplayConverter" />
    <convert:VisibilityToBoolConverter x:Key="VisibilityToBoolConverter" />
    <convert:IntegerPlusConverter x:Key="IntegerPlusConverter" />
    <convert:DateTimeFormatConverter x:Key="DateTimeFormatConverter" />
    <convert:StringFormatConverter x:Key="StringFormatConverter" />
</Window.Resources>
```

## 常用绑定

`Status` 为非空枚举属性。选项由当前枚举值推导，`DisplayMemberPath` 显示名称，`SelectedValuePath` 取出枚举值，选择变化通过 `SelectedValue` 回写。这里可以直接绑定枚举属性，无需额外包装选中项。

```xml
<StackPanel>
    <ComboBox ItemsSource="{Binding Status, Mode=OneTime, Converter={StaticResource EnumToNameValueArrayConverter}}" DisplayMemberPath="Name" SelectedValuePath="Value" SelectedValue="{Binding Status, Mode=TwoWay}" />
    <TextBlock Text="{Binding Status, Converter={StaticResource EnumDisplayConverter}}" />
    <TextBlock Text="空闲" Visibility="{Binding IsBusy, Converter={StaticResource VisibilityToBoolConverter}, ConverterParameter=True}" />
    <TextBlock Text="{Binding CreatedAt, Converter={StaticResource DateTimeFormatConverter}, ConverterParameter='yyyy-MM-dd HH:mm'}" />
    <TextBlock Text="{Binding Amount, Converter={StaticResource StringFormatConverter}, ConverterParameter='合计 {0:N2}'}" />
</StackPanel>
```

下表的「单向」表示 `ConvertBack` 抛出 `NotImplementedException`。用于默认双向的属性时显式写 `Mode=OneWay`。回写列注明「重复正向」或「返回 null」的转换器也应当用于显示。

## 布尔、集合与可见性

| 类 | 正向行为 | 回写 |
| --- | --- | --- |
| [NotConverter](../Converters/NotConverter.cs) | 只对 `bool` 取反，其他输入原样返回 | 同样取反 |
| [VisibilityToBoolConverter](../Converters/VisibilityToBoolConverter.cs) | `true` → `Visible`，其余 → `Collapsed`。字符串参数 `True` 可反转 | `Visible` → `true`，其余 → `false`，同样支持反转 |
| [HasContentToVisibilityConverter](../Converters/HasContentToVisibilityConverter.cs) | `null`、空字符串、空集合或空序列 → `Collapsed`，其他输入 → `Visible` | 单向 |
| [NullToBoolConverter](../Converters/NullToBoolConverter.cs) | 非 `null` 即为 `true`，包括空字符串、`0` 和 `false` | 单向 |
| [NullOrDefaultToBoolConverter](../Converters/NullOrDefaultToBoolConverter.cs) | 调用 `!value.IsNullOrDefault()`。当前 `Silmoon 3.1.0` 按 `object` 调用时，装箱的 `0`、`false` 和空字符串都得到 `true` | 单向 |
| [IsNotNullOrEmptyConverter](../Converters/IsNotNullOrEmptyConverter.cs) | 仅非空字符串或 `Count > 0` 的 `System.Collections.ICollection` 为 `true` | 单向 |
| [IsNullOrEmptyConverter](../Converters/IsNullOrEmptyConverter.cs) | 上一条件取反。其他类型也返回 `true` | 单向 |
| [SelectedOneItemToBoolConverter](../Converters/SelectedOneItemToBoolConverter.cs) | `ICollection` 或 `IEnumerable<object>` 恰有一项时为 `true` | 单向 |

- `VisibilityToBoolConverter` 按字符串读取 `ConverterParameter`。写 `ConverterParameter=True` 即可，传入 `StaticValue.True` 会被忽略。
- 字符串按长度判断，一个空格也算有内容。只有 `HasContentToVisibilityConverter` 会对一般的非泛型 `IEnumerable` 进一步枚举判空。
- `SelectedOneItemToBoolConverter` 接受集合。传入 `SelectedItems.Count` 会得到 `false`。集合引用不变时，成员增减不一定重新执行转换器。需要即时更新菜单或按钮时，可在 `ContextMenuOpening` 或 `SelectionChanged` 读取实际数量。

## 枚举与选项

| 类 | 正向行为 | 回写 |
| --- | --- | --- |
| [DisplayNameConverter](../Converters/DisplayNameConverter.cs) | 枚举值调用 `GetDisplayName()`，其他值原样返回 | 重复正向 |
| [EnumDisplayConverter](../Converters/EnumDisplayConverter.cs) | 按成员名读取 `DisplayAttribute.Name`，未找到特性时返回 `ToString()`，输入 `null` 返回 `null` | 单向 |
| [EnumToNameValueArrayConverter](../Converters/EnumToNameValueArrayConverter.cs) | 根据一个枚举值生成该类型的 `NameValue<Enum>[]`，每项含 `Name` 和 `Value` | 单向 |
| [NameValueToEnumConverter](../Converters/NameValueToEnumConverter.cs) | 枚举值 → 单个 `NameValue<Enum>` | 取 `Value`。输入类型不匹配时取目标枚举的首个值，空枚举返回 `null` |

后两个转换器正向都要求传入具体枚举值。传入 `typeof(...)` 或 `null` 会抛出 `ArgumentException`。`NameValueToEnumConverter` 的回退分支要求目标类型是枚举。

## 数字、日期与文本

| 类 | 正向行为 | 回写 |
| --- | --- | --- |
| [IntegerPlusConverter](../Converters/IntegerPlusConverter.cs) | 加上 `ConverterParameter`，默认加 1。可用于从 1 开始的[列表序号](list-view.md#在列表内移动) | 减去同一偏移量 |
| [IsPositiveConverter](../Converters/IsPositiveConverter.cs) | 转为 `decimal` 后判断是否大于 0 | 单向 |
| [IsNegativeConverter](../Converters/IsNegativeConverter.cs) | 转为 `decimal` 后判断是否小于 0 | 单向 |
| [DateTimeFormatConverter](../Converters/DateTimeFormatConverter.cs) | `DateTime` 配非空格式字符串，按绑定文化格式化，否则原样返回 | 单向 |
| [TimeDescriptionConverter](../Converters/TimeDescriptionConverter.cs) | `DateTime` 调用 `GetDescription()`，其他输入原样返回 | 重复正向 |
| [StringFormatConverter](../Converters/StringFormatConverter.cs) | 用 `string.Format(culture, format, value)` 处理非空格式和非 `null` 值，否则原样返回 | 单向 |

`IntegerPlusConverter` 使用 `decimal` 运算，目标为 `short`、`ushort`、`int`、`uint`、`long`、`ulong`、`float`、`double` 或 `decimal` 时返回对应类型，其他目标返回字符串。输入 `null` 返回 `null`。遇到格式错误、无效转换或溢出时，该转换器保留原值，正负判断则返回 `false`。

## 图片与调试

| 类 | 正向行为 | 回写 |
| --- | --- | --- |
| [ByteArrayToImageSourceConverter](../Converters/ByteArrayToImageSourceConverter.cs) | `byte[]` → `ImageSource`，空数组或类型不匹配返回 `null` | 返回 `null` |
| [StreamToImageSourceConverter](../Converters/StreamToImageSourceConverter.cs) | `Stream` → 已加载并冻结的图像，空流或类型不匹配返回 `null` | 返回 `null` |
| [DebugConverter](../Converters/DebugConverter.cs) | `Debug.WriteLine` 输出绑定值并原样返回 | 同样输出并返回原值 |

图片转换器也可直接调用各自的静态方法 `ByteToImageSource`。流版本会恢复可定位流的原位置，不可定位流从当前位置读到末尾。输入流由调用方管理。非空但无法解码的图片仍可能抛出异常。调试转换器会写出原始值，避免用于敏感字段。
