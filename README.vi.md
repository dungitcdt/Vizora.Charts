# Vizora.Charts 1.25.0

[English](README.md) · **Tiếng Việt** · [Thư viện hình ảnh](#thư-viện-hình-ảnh)

Vizora.Charts hỗ trợ WinForms và WPF trên .NET Framework 4.8 cùng nền tảng web trên .NET 8 với D3.js. Cả ba dùng chung ChartModel, cấu hình hiển thị và dữ liệu.

![Hiệu ứng hiển thị và đổi dữ liệu của Vizora.Charts](Motion.gif)

## Web với D3.js

Chạy [demo web](samples/Vizora.Charts.Samples.Web) với SDK và runtime .NET 8 rồi mở [localhost:5247](http://127.0.0.1:5247/). Có 64 mẫu dùng chung dữ liệu với desktop. D3 được đóng gói sẵn, chạy demo không cần Node.js hay CDN.

```powershell
dotnet run --project samples/Vizora.Charts.Samples.Web -- --urls http://127.0.0.1:5247
```

### Angular 21

Xem [thư viện TypeScript và demo Angular 21](web/README.md). Chạy lần lượt `cd web`, `npm ci` và `npm start` để thử 16 mẫu cơ bản và 31 mẫu mở rộng về biến thể, phân tích, dữ liệu và tương tác ngay trên trình duyệt.

### Blazor Interactive Server

Thêm tham chiếu [Vizora.Charts.Web](src/Vizora.Charts.Web) vào dự án ASP.NET Core. Bật static files và Interactive Server theo [Program.cs](samples/Vizora.Charts.Samples.Web/Program.cs). Khởi tạo model riêng cho từng người dùng bên trong component tương tác.

```razor
@page "/sales"
@using Vizora.Charts
@using Vizora.Charts.Web
@using static Microsoft.AspNetCore.Components.Web.RenderMode
@rendermode InteractiveServer

<ChartControl Model="sales" Style="height:400px;width:100%" />

@code {
    private readonly ChartModel sales = new() { Title = "Sales" };

    protected override void OnInitialized()
    {
        sales.Series.Add(new ColumnSeries
        {
            Name = "Revenue",
            Items = new[] { new ChartPoint("Q1", 18), new ChartPoint("Q2", 27) }
        });
    }
}
```

Biểu đồ tự cập nhật theo model và kích thước vùng chứa. Nhấp để chọn hoặc đi sâu vào nhóm, kéo để di chuyển, giữ Shift và cuộn để thu phóng, nhấn Home để đặt lại. Component hỗ trợ `PointSelected`, `Execute(ChartCommand)` và `DownloadSvgAsync()`. Server tính bố cục và xác định điểm dữ liệu dưới con trỏ. D3 tạo chuyển động cho từng chuỗi khi mở (1 giây) và chuyển từ hình cũ sang hình mới khi cập nhật dữ liệu tương thích (720 ms). Đặt `Animate="false"` để tắt. Biểu đồ không tự chạy hiệu ứng khi trình duyệt bật chế độ giảm chuyển động. Dùng nút **Phát lại**, `ReplayAsync()` hoặc `replay(host)` trong JavaScript để chủ động phát lại. Tệp SVG tải xuống luôn chứa trạng thái cuối. Độ rộng chữ được ước tính nên ngắt dòng có thể khác desktop. Designer và `ChartExport.Pdf` vẫn dành cho .NET Framework 4.8.

### HTML hoặc MVC

Trả về `Results.Ok(ChartFrame.Create(model, width, height))` từ Minimal API với JSON camelCase mặc định của ASP.NET Core. Ví dụ dưới đây dùng API của demo. Bản HTML này vẽ ảnh chụp dữ liệu tại thời điểm gọi API. Khi dữ liệu thay đổi, gọi lại API và `render`. Dùng Blazor để tương tác với điểm dữ liệu.

```html
<div id="sales" style="height:400px"></div>
<script type="module">
    import { render, download } from "./_content/Vizora.Charts.Web/vizora.js";
    const response = await fetch("/api/charts/2?width=960&height=400");
    if (!response.ok) throw new Error("Chart request failed");
    render(document.querySelector("#sales"), await response.json());
</script>
```

Xem [hướng dẫn kiểm thử và đóng gói D3](tools/web/README.md).

## Căn theo pixel (1.23)

Trong cả hai demo, mở **Hiệu ứng → Pixel Snapping**. Thử mẫu nhiều cột ở mức 125% và so sánh cạnh cột với ô màu chú thích. Designer và XML lưu thiết lập trên model. Các control dùng chung model cũng dùng chung chế độ.

```csharp
chart.PixelSnapping = PixelSnappingMode.Auto;
```

- **Auto** (mặc định) căn cạnh cố định và nét ngang, dọc theo pixel vật lý. Cạnh đang chuyển động sẽ được căn khi hiệu ứng kết thúc.
- **None** giữ cách vẽ cũ.
- **Always** căn các cạnh được hỗ trợ ở mọi khung hình. Chuyển động chậm có thể nhảy từng pixel.

Chữ, đường cong, tọa độ tương tác và tệp SVG/PDF giữ nguyên. Chạy chương trình kiểm thử với `--pixels` để đo màu pixel trên cả hai nền tảng ở mức 100%, 125%, 150%, 175% và 200%.

## Phân tích và xuất biểu đồ (1.22)

[Xem ảnh và chuyển động của 7 mẫu mới](#vizora-122)

Trong tab **Biểu đồ**, tìm **Range Area** ở nhóm Vùng, **Histogram** ở Cột, **Pareto** ở Kết hợp và **Bullet** ở Thanh. Các mẫu dùng biểu đồ riêng. Range Area nhận `ChartPoint.Range` hoặc cặp trường `LowMember` và `YMember` khi không xếp chồng. Histogram chia khoảng đều và tính giá trị lớn nhất vào khoảng cuối. Pareto cộng gộp nhóm trùng tên trước khi sắp xếp. Bullet dùng một mục tiêu cho mỗi chuỗi thanh không xếp chồng. Có thể thêm `StripLines` để tô các vùng đánh giá.

```csharp
var area = new AreaSeries
{
    Items = new[] { ChartPoint.Range("Mon", 18, 26), ChartPoint.Range("Tue", 21, 28) }
};
var histogram = ChartAnalysis.Histogram(new[] { 1d, 2, 2, 3, 4, 5 }, bins: 4);
var bullet = new BarSeries
{
    BulletTarget = 100, WidthRatio = .4,
    Items = new[] { new ChartPoint("North", 95), new ChartPoint("South", 106) }
};

var chart = new ChartModel();
var pareto = ChartAnalysis.Pareto(new[] { new ChartPoint("A", 20), new ChartPoint("B", 80) });
chart.Series.Add(pareto.Bars);
chart.Series.Add(pareto.Cumulative);
chart.AxisY2.Minimum = 0;
chart.AxisY2.Maximum = 100;
System.IO.File.WriteAllText("report.svg", ChartExport.Svg(chart));
System.IO.File.WriteAllBytes("report.pdf", ChartExport.Pdf(chart));
```

Trong **Tính năng → Tương tác**, chọn **Biểu đồ liên kết** rồi bấm một cột quý, hoặc chọn **Chọn khoảng thời gian** và kéo hai thanh trượt. Giữ `ChartLink` khi cửa sổ mở và gọi `Dispose()` khi đóng. Hàm cập nhật nhận model chi tiết và điểm được chọn hoặc null khi bỏ chọn. `ChartRangeSelector.Select(start, end)` dùng chỉ số từ 0, bao gồm cả hai đầu, dành cho các chuỗi Items có cùng khóa X theo thứ tự và không gắn DataSource. Gọi `Reset()` để khôi phục và tạo lại selector sau khi thay dữ liệu.

Bấm chuột phải vào biểu đồ chính để xuất model hiện tại, mặc định 1200 × 720 DIP. SVG và PDF chuyển chữ thành đường nét vector nên giữ hình dáng chữ nhưng không tìm kiếm được văn bản. Tệp không bao gồm mức zoom, trạng thái rê chuột hoặc biểu đồ chi tiết bên cạnh. Chạy chương trình kiểm thử với `--vector-preview` để xuất cả 64 cặp tệp vào `artifacts/vector`.

## Ngôn ngữ và nội dung tùy chỉnh

WinForms và WPF mặc định dùng tiếng Anh. Anh có thể đặt ngôn ngữ riêng cho từng biểu đồ trước khi mở cửa sổ thiết kế. Dùng `vi` hoặc `vi-VN` để chọn tiếng Việt. Các mã khác dùng tiếng Anh.

```csharp
var text = model.Localization;
text.Language = "vi-VN";
text[ChartTextKey.Back] = "‹ Về báo cáo";
text[ChartTextKey.TreeMapBack] = "‹ Nhóm cha";
text[ChartTextKey.NoData] = "Chưa có giao dịch";
text[ChartTextKey.DesignerApply] = "Lưu";
text.Reset(ChartTextKey.Back);

text.SetCustomText("Report.Export", "Xuất báo cáo");
var caption = text.GetCustomText("Report.Export");
```

`Back` thay đổi cả hai nút quay lại. Nếu đặt riêng `TreeMapBack`, Treemap ưu tiên nội dung đó. Nội dung tùy chỉnh được giữ khi đổi ngôn ngữ cho đến khi gọi `Reset(key)`. Chọn khóa có sẵn trong [ChartTextKey](src/Vizora.Charts.Core/ChartTextKey.cs). Khóa tự đặt độc lập với các khóa này. `GetCustomText` trả về tên khóa nếu chưa gán nội dung. Truyền `null` vào `SetCustomText` để xóa nội dung.

Cấu hình này thuộc ứng dụng và không lưu trong XML. Áp dụng XML lên model hiện có sẽ giữ cấu hình, tạo model mới từ XML sẽ dùng tiếng Anh. Tiêu đề, tên chuỗi, dữ liệu và định dạng số, ngày do ứng dụng cung cấp vẫn giữ nguyên. Khi tạo Histogram hoặc Pareto, có thể truyền thêm `model.Localization` để đặt tên chuỗi theo ngôn ngữ đã chọn.

## Thiết kế biểu đồ khi chạy

Nhấp chuột phải trên biểu đồ trong demo WinForms hoặc WPF, chọn **Thiết kế...**. Chỉnh tiêu đề, giao diện, chú thích và từng chuỗi trong bản xem trước. Bấm **XML...** để sửa hoặc **Sao chép** chuỗi XML. Có thể dán XML đã lưu rồi bấm **Xem trước**. **Áp dụng** đọc lại XML vào biểu đồ, còn **Hủy** bỏ bản nháp.

~~~csharp
string? xml = chart.ShowDesigner();
if (xml != null)
{
    System.IO.File.WriteAllText("design.xml", xml);
}
~~~

Mặc định Designer chỉ lưu thiết kế. Khi áp dụng cho biểu đồ đã có dữ liệu, số lượng, thứ tự và kiểu chuỗi phải khớp. Bấm **Kèm dữ liệu** trước khi mở XML để lưu cả các điểm. Khi áp dụng, XML có dữ liệu sẽ thay thế các điểm hiện tại.

~~~csharp
string design = ChartXml.Serialize(model, includeData: false);
ChartXml.Apply(model, design);

// Tạo lại biểu đồ dùng các kiểu chuỗi có sẵn trong thư viện.
string snapshot = ChartXml.Serialize(model, includeData: true);
ChartModel restored = ChartXml.Deserialize(snapshot);
~~~

XML lưu cấu hình của model và có thể kèm dữ liệu. Mã vẽ tùy chỉnh, hàm định dạng và thuộc tính của control như font chữ do ứng dụng cung cấp. Với chuỗi kế thừa như RoundedColumnSeries trong demo, dùng `Apply` trên model đã có đúng kiểu chuỗi.

## Báo cáo và tương tác

Trong tab **Tính năng**, chọn một trong các mẫu **Nhãn · tô màu theo số**, **Tooltip · đường dóng**, **Trục Y · chỉ tiêu** và **Drilldown · doanh thu**.

```csharp
var model = new ChartModel { SharedTooltip = true, Crosshair = true, ShowDataTable = true };
model.Legend.Interactive = true;
var sales = new ColumnSeries
{
    Name = "Doanh thu",
    Items = new[] { new ChartPoint("Jan", 84), new ChartPoint("Feb", -15) },
    ColorThreshold = 0,
    BelowThresholdColor = 0xE05263,
    AboveThresholdColor = 0x079B83
};
sales.DataLabel.Visible = true;
sales.DataLabel.Position = LabelPosition.OutsideEnd;
sales.DataLabel.Format = "+0;-0;0";
sales.PointColorProvider = p => p.Y > 80 ? 0x2563EB : (int?)null;
model.Series.Add(sales);
model.AxisY.Minimum = -40;
model.AxisY.Maximum = 120;
model.AxisY.Interval = 20;
model.AxisY.Title = "Doanh thu (nghìn đồng)";
model.ConstantLines.Add(new ConstantLine { Value = 75, Text = "Mục tiêu {value}" });
model.StripLines.Add(new StripLine { Start = 75, End = 100, Color = 0x079B83 });
```

- Dùng `DataLabel` cho cột, thanh, đường, vùng, điểm và bong bóng. Có thể chỉnh vị trí, góc xoay, khoảng đệm, bo góc, định dạng số và màu. Các nhãn chồng nhau được lược bớt trừ khi bật `AllowOverlap`. Cột khoảng tiếp tục dùng `RangeLabels`. Màu do `PointColorProvider` trả về được ưu tiên trước màu theo ngưỡng.
- Bấm chú thích để ẩn hoặc hiện chuỗi. Luôn giữ lại một chuỗi. Bấm số trang trong bảng để xem các hàng và cột còn lại. Tooltip chung lấy nhóm X gần nhất trên biểu đồ.
- Dùng `AxisX` để xoay, xuống dòng, giãn nhãn hoặc đảo chiều. Biểu đồ đứng hỗ trợ `AxisY` đến `AxisY4` tương ứng với `ValueAxis.Primary`, `Secondary`, `Third` và `Fourth`. Giới hạn đặt trực tiếp được ưu tiên trước provider. Trục logarit yêu cầu dữ liệu dương. Đường thống kê tính trung bình, trung vị, nhỏ nhất hoặc lớn nhất từ giá trị Y gốc của các chuỗi đang hiện. Bật `StripLine.OnXAxis` để tô dải theo X, dùng vị trí danh mục bắt đầu từ 0 hoặc giá trị X dạng số.
- Trong Designer, vào **Tổng quan** để thêm đường mốc hoặc dải giá trị. Chọn trang của mốc để chỉnh sửa hoặc xóa. XML lưu các tùy chọn thiết kế. Khi tạo model mới từ XML, cần gán lại các hàm và sự kiện.

Bấm đúp vào điểm hoặc chọn điểm rồi nhấn Enter. Trả về một cấp con để đi sâu. Nếu hàm trả về null thì chart gọi `DrillThrough` để ứng dụng mở chi tiết. Dùng nút Trở lại hoặc Backspace để lên một cấp. Các chuỗi gốc và DataSource được giữ nguyên.

```csharp
model.DrillDownProvider = info =>
{
    if (model.DrillDepth > 0)
    {
        return null;
    }
    var amount = info.Point.Y ?? 0;
    return new DrillLevel(info.Tooltip, new ColumnSeries
    {
        Name = "Kênh",
        Items = new[] { new ChartPoint("Cửa hàng", amount * .6), new ChartPoint("Web", amount * .4) }
    });
};
model.DrillThrough += info => System.Diagnostics.Debug.WriteLine(info.Tooltip);
```

## Màu nhãn dữ liệu

Ví dụ đổi màu nhãn âm trên một chuỗi Waterfall có `ShowValues = true`.

```csharp
series.LabelStyleProvider = label =>
{
    if (label.Point.Y < 0)
    {
        return new SeriesLabelStyle(textColor: 0x9F1239, backgroundColor: 0xFFE4E6);
    }

    return null;
};
```

Hàm nhận chuỗi, điểm dữ liệu gốc và nội dung nhãn đã định dạng qua `label.Series`, `label.Point` và `label.Text`. Màu dùng mã RGB 0xRRGGBB. Bỏ qua một màu để giữ mặc định cho màu đó, hoặc trả về `null` để giữ cả hai. Chỉ các nhãn dữ liệu đang hiển thị dùng hàm này. Nhãn trục, chú thích và tooltip giữ nguyên. Khi tạo model mới từ XML, gán lại hàm bằng code.

## Giới hạn trục Y

Đặt trục trái từ 20 đến 150 triệu và giữ trục phải tự động.

```csharp
model.YAxisMinimumProvider = (side, autoMin) =>
{
    if (side == YAxisSide.Left)
    {
        return 20_000_000;
    }

    return null;
};

model.YAxisMaximumProvider = (side, autoMax) =>
{
    if (side == YAxisSide.Left)
    {
        return 150_000_000;
    }

    return null;
};
```

Mỗi hàm nhận bên trục (`YAxisSide.Left` hoặc `YAxisSide.Right`) và giới hạn tự động trước khi chia theo đơn vị hiển thị. Có thể gán riêng từng hàm. Trả về `null` hoặc số không hữu hạn để giữ giới hạn đó tự động. Với trục phần trăm, 100 biểu thị 100%. Nếu Min ≥ Max, cả hai giới hạn của trục đó trở về tự động. Phần nằm ngoài giới hạn bị cắt khi vẽ. Gán lại hàm bằng code khi tạo model mới từ XML.

## Độ dài nhãn trục X

Đặt `model.XAxisLabelMaxLength = 9;` để hiển thị “Nông thủy sản Đồng Tháp” thành “Nông thủy...”. Giới hạn áp dụng sau khi định dạng nhãn và không tính ba dấu chấm. Tooltip giữ tên đầy đủ. Giá trị mặc định 0 chỉ tự co nhãn theo khoảng trống.

## Đơn vị hiển thị số

### Định dạng số và ngày (1.24)

Đặt bốn thuộc tính trên `ChartModel` hoặc chỉnh trong Designer tại **Tổng quan → Định dạng và đơn vị**. XML lưu cả bốn thuộc tính. Định dạng theo thiết lập vùng hiện tại của .NET.

```csharp
model.NumberFormat = "N1";
model.DateFormat = "d";
model.ScaledNumberFormat = "N2";
model.ScaleColumns = "*";
model.HideZeroValues = false;
```

Đặt `model.HideZeroValues = true` để ẩn giá trị dữ liệu bằng 0 trước khi chia và làm tròn. Mốc 0 trên trục và dữ liệu gốc được giữ nguyên.

Ví dụ, đặt `model.NumericScaleUnit = BravoNumericScaleUnitEnum.Million` và `model.ScaleColumns = "Revenue,Profit"` để chỉ chia hai cột này cho một triệu khi hiển thị. Dùng tên `YMember` gốc kể cả khi Pivot. Chuỗi không có trường Y dùng `Name`. Danh sách không phân biệt chữ hoa, chữ thường và nhận dấu phẩy hoặc chấm phẩy. Để trống để tắt chia số.

Khi một trục có cả cột được chia và cột giữ nguyên, vạch trục hiển thị số gốc. Nhãn dữ liệu, tooltip và bảng số liệu theo từng chuỗi. Khi tự vẽ, gọi `model.FormatSeriesValue(value, series)`. Hàm định dạng và định dạng riêng của nhãn được ưu tiên. Đặt `DateFormat` thành `HH:mm` nếu cần xem giờ phút trong ngày.

### Đơn vị chia

Trong WinForms và WPF, mở **Thiết kế... → Tổng quan → Đơn vị hiển thị** hoặc đặt trên model. Ví dụ sau hiển thị 2.500.000 thành 2,5 triệu theo định dạng tiếng Việt và giữ nguyên giá trị trục phụ.

```csharp
model.NumericScaleUnit = BravoNumericScaleUnitEnum.Million;
model.SecondaryNumericScaleUnit = BravoNumericScaleUnitEnum.None;
model.ValueFormatter = value => value.ToString("0.##") + " triệu";
```

Mặc định là `None`. Khi `SecondaryNumericScaleUnit` bằng `null`, trục phụ dùng đơn vị của biểu đồ. Trục giá trị, nhãn và tooltip chia số trước khi gọi formatter. Nếu formatter cũ đã chia số, hãy bỏ phép chia đó. Dữ liệu, tọa độ X, kích thước bong bóng và tỷ lệ phần trăm tính sẵn giữ nguyên. Khi tự vẽ, dùng `model.FormatValue(rawValue)`. Designer và XML lưu đơn vị. Hàm định dạng được gán bằng code.

## Bảng màu

Trong hai demo, mở **Thiết kế... → Tổng quan → Bảng màu chuỗi**. Ngoài Cổ điển, Đại dương và Hoàng hôn, anh có thể chọn sáu bộ dưới đây. Neon phù hợp với nền tối.

![Sáu bảng màu Aurora, Lagoon, Terra, Sorbet, Nordic và Neon kèm mã HEX](docs/images/palettes.png)

Áp dụng bảng màu sau khi thêm các chuỗi vào model. Dùng `ChartPalette.All` để liệt kê cả chín bộ.

```csharp
ChartPalette.Aurora.ApplyTo(model);
```

## Thư viện hình ảnh

Cả 31 mẫu dưới đây đều có trong demo WinForms và WPF. Bấm vào ảnh để xem ở kích thước đầy đủ.

### Vizora 1.22

Bảy mẫu mới đặt ảnh tĩnh từ WinForms cạnh GIF từ WPF. Trong **Linked Charts**, chọn một quý bên trái để xem doanh thu từng kênh bên phải. Trong **Range Selector**, hai thanh trượt giới hạn khoảng tháng hiển thị.

| Mẫu | Ảnh tĩnh · WinForms | Chuyển động · WPF |
| --- | --- | --- |
| **Range Area** | [![Nhiệt độ thấp nhất và cao nhất trong 14 ngày](docs/images/range-area.png)](docs/images/range-area.png) | [![Dải nhiệt độ thay đổi theo từng đợt dự báo](docs/images/range-area.gif)](docs/images/range-area.gif) |
| **Histogram** | [![Thời gian xử lý 500 đơn hàng chia thành tám khoảng](docs/images/histogram.png)](docs/images/histogram.png) | [![Số đơn hàng thay đổi theo từng khoảng năm phút](docs/images/histogram.gif)](docs/images/histogram.gif) |
| **Pareto** | [![Số lỗi và tỷ lệ tích lũy theo nguyên nhân](docs/images/pareto.png)](docs/images/pareto.png) | [![Cột số lỗi và đường tỷ lệ tích lũy cùng cập nhật](docs/images/pareto.gif)](docs/images/pareto.gif) |
| **Bullet Chart** | [![Kết quả bốn chi nhánh so với mục tiêu 100%](docs/images/bullet.png)](docs/images/bullet.png) | [![Thanh thực hiện thay đổi so với vạch chỉ tiêu cố định](docs/images/bullet.gif)](docs/images/bullet.gif) |
| **SVG / PDF** | [![Doanh thu tháng trong hai tệp vector mẫu](docs/images/vector-export.png)](docs/images/vector-export.png) | [![Biểu đồ doanh thu cập nhật trước khi xuất tệp](docs/images/vector-export.gif)](docs/images/vector-export.gif) |
| **Linked Charts** | [![Doanh thu từng kênh trong quý 2](docs/images/linked-charts.png)](docs/images/linked-charts.png) | [![Chọn từng quý để cập nhật doanh thu theo kênh](docs/images/linked-charts.gif)](docs/images/linked-charts.gif) |
| **Range Selector** | [![Doanh thu từ tháng 1 đến tháng 12 năm 2025](docs/images/range-selector.png)](docs/images/range-selector.png) | [![Hai thanh trượt thu hẹp dữ liệu từ ba năm xuống sáu tháng](docs/images/range-selector.gif)](docs/images/range-selector.gif) |

Mở biểu đồ doanh thu tháng đã xuất dưới dạng [SVG](docs/images/vector-export.svg) hoặc [PDF](docs/images/vector-export.pdf). GIF minh họa chuyển động của biểu đồ trong ứng dụng. Hai tệp xuất là ảnh tĩnh.

### Các mẫu biểu đồ khác

| Biểu đồ | Ảnh tĩnh | Hiển thị lần đầu và đổi dữ liệu |
| --- | --- | --- |
| **Radar** | [![So sánh sáu kỹ năng của hai nhóm](docs/images/radar.png)](docs/images/radar.png) | [![Chuyển động của biểu đồ Radar](docs/images/radar.gif)](docs/images/radar.gif) |
| **Biểu đồ nến** | [![Giá mở, cao nhất, thấp nhất và đóng theo ngày](docs/images/candlestick.png)](docs/images/candlestick.png) | [![Chuyển động của biểu đồ Biểu đồ nến](docs/images/candlestick.gif)](docs/images/candlestick.gif) |
| **Gauge nhiều giá trị** | [![Ba vòng đồng tâm ở mức 30, 50 và 70 trên thang 100](docs/images/multiple-values-gauge.png)](docs/images/multiple-values-gauge.png) | [![Chuyển động của biểu đồ Gauge nhiều giá trị](docs/images/multiple-values-gauge.gif)](docs/images/multiple-values-gauge.gif) |
| **Pie có nhãn bên ngoài** | [![Tỷ lệ đơn hàng theo vùng với đường nối đến các lát nhỏ](docs/images/pie-outside.png)](docs/images/pie-outside.png) | [![Chuyển động của biểu đồ Pie có nhãn bên ngoài](docs/images/pie-outside.gif)](docs/images/pie-outside.gif) |
| **Sankey** | [![Luồng đơn hàng qua hai kho](docs/images/sankey.png)](docs/images/sankey.png) | [![Các dải thay đổi độ dày khi số đơn thay đổi](docs/images/sankey.gif)](docs/images/sankey.gif) |
| **Heatmap** | [![Số đơn hàng theo ngày và giờ](docs/images/heatmap.png)](docs/images/heatmap.png) | [![Các ô chuyển màu khi số đơn thay đổi](docs/images/heatmap.gif)](docs/images/heatmap.gif) |
| **Funnel** | [![Phễu bán hàng](docs/images/funnel.png)](docs/images/funnel.png) | [![Phễu bán hàng · animation](docs/images/funnel.gif)](docs/images/funnel.gif) |
| **Waterfall** | [![Dòng tiền](docs/images/waterfall.png)](docs/images/waterfall.png) | [![Dòng tiền · animation](docs/images/waterfall.gif)](docs/images/waterfall.gif) |
| **Treemap** | [![Doanh thu theo nhóm sản phẩm](docs/images/treemap.png)](docs/images/treemap.png) | [![Các ô hiện ra và đổi diện tích theo doanh thu](docs/images/treemap.gif)](docs/images/treemap.gif) |

Trong demo Pie, bật **Nhãn ngoài** rồi chọn **Đường nối**. Bỏ chọn **Đường nối** để giữ nhãn bên ngoài và ẩn các đường nối.

### Các mẫu đường và vùng

| Biểu đồ | Ảnh tĩnh | Hiển thị lần đầu và đổi dữ liệu |
| --- | --- | --- |
| **Line · đường cong** | [![Đơn hàng theo tháng tại cửa hàng và website](docs/images/line-spline.png)](docs/images/line-spline.png) | [![Chuyển động và đổi dữ liệu của Line · đường cong](docs/images/line-spline.gif)](docs/images/line-spline.gif) |
| **Line · bậc thang** | [![Tồn kho cuối ngày của hai kênh bán hàng](docs/images/line-step.png)](docs/images/line-step.png) | [![Chuyển động và đổi dữ liệu của Line · bậc thang](docs/images/line-step.gif)](docs/images/line-step.gif) |
| **Area · đường cong** | [![Số đơn tại cửa hàng theo tháng](docs/images/area-spline.png)](docs/images/area-spline.png) | [![Chuyển động và đổi dữ liệu của Area · đường cong](docs/images/area-spline.gif)](docs/images/area-spline.gif) |
| **Area · xếp chồng** | [![Số đơn cộng dồn theo kênh bán hàng](docs/images/area-stacked.png)](docs/images/area-stacked.png) | [![Chuyển động và đổi dữ liệu của Area · xếp chồng](docs/images/area-stacked.gif)](docs/images/area-stacked.gif) |
| **Area · 100%** | [![Tỷ trọng đơn hàng từng kênh theo tháng](docs/images/area-percent.png)](docs/images/area-percent.png) | [![Chuyển động và đổi dữ liệu của Area · 100%](docs/images/area-percent.gif)](docs/images/area-percent.gif) |

### Cột, thanh và phễu

| Biểu đồ | Ảnh tĩnh | Hiển thị lần đầu và đổi dữ liệu |
| --- | --- | --- |
| **Column · bo góc** | [![Doanh thu từng khu vực bằng cột bo góc](docs/images/column-rounded.png)](docs/images/column-rounded.png) | [![Chuyển động và đổi dữ liệu của Column · bo góc](docs/images/column-rounded.gif)](docs/images/column-rounded.gif) |
| **Bar · viền** | [![Doanh thu từng khu vực bằng thanh ngang có viền](docs/images/bar-border.png)](docs/images/bar-border.png) | [![Chuyển động và đổi dữ liệu của Bar · viền](docs/images/bar-border.gif)](docs/images/bar-border.gif) |
| **Range Bar** | [![Khoảng lương theo vị trí](docs/images/range-bar.png)](docs/images/range-bar.png) | [![Đổi dữ liệu · Khoảng lương theo vị trí](docs/images/range-bar.gif)](docs/images/range-bar.gif) |
| **Range Column** | [![Nhiệt độ thấp nhất và cao nhất trong ngày](docs/images/range-column.png)](docs/images/range-column.png) | [![Đổi dữ liệu · Nhiệt độ thấp nhất và cao nhất trong ngày](docs/images/range-column.gif)](docs/images/range-column.gif) |
| **Funnel · cổ phễu** | [![Các bước bán hàng với cổ phễu thu hẹp](docs/images/funnel-neck.png)](docs/images/funnel-neck.png) | [![Chuyển động và đổi dữ liệu của Funnel · cổ phễu](docs/images/funnel-neck.gif)](docs/images/funnel-neck.gif) |
| **Pyramid** | [![Số khách hàng theo hạng thành viên](docs/images/pyramid.png)](docs/images/pyramid.png) | [![Chuyển động và đổi dữ liệu của Pyramid](docs/images/pyramid.gif)](docs/images/pyramid.gif) |

### Pie, Doughnut, OHLC và Radar

| Biểu đồ | Ảnh tĩnh | Hiển thị lần đầu và đổi dữ liệu |
| --- | --- | --- |
| **Pie · tách lát** | [![Các lát chi phí được tách theo khoản mục](docs/images/pie-exploded.png)](docs/images/pie-exploded.png) | [![Chuyển động và đổi dữ liệu của Pie · tách lát](docs/images/pie-exploded.gif)](docs/images/pie-exploded.gif) |
| **Doughnut · 180°** | [![Doanh thu theo kênh trên nửa vòng tròn](docs/images/doughnut-half.png)](docs/images/doughnut-half.png) | [![Chuyển động và đổi dữ liệu của Doughnut · 180°](docs/images/doughnut-half.gif)](docs/images/doughnut-half.gif) |
| **OHLC · thanh giá** | [![Thanh giá từng ngày với vạch mở và đóng cửa](docs/images/ohlc.png)](docs/images/ohlc.png) | [![Chuyển động và đổi dữ liệu của OHLC · thanh giá](docs/images/ohlc.gif)](docs/images/ohlc.gif) |
| **Radar · lưới tròn** | [![Năng lực hai nhóm trên lưới tròn](docs/images/radar-circle.png)](docs/images/radar-circle.png) | [![Chuyển động và đổi dữ liệu của Radar · lưới tròn](docs/images/radar-circle.gif)](docs/images/radar-circle.gif) |

## Cài từ gói NuGet cục bộ

Tại thư mục solution, chạy `.\release.ps1` để tạo các gói trong `artifacts/packages`. Thêm thư mục này vào nguồn NuGet của Visual Studio. Cài Vizora.Charts.WinForms hoặc Vizora.Charts.Wpf phiên bản 1.25.0. NuGet tự cài Vizora.Charts.Core từ cùng thư mục. Ví dụ PowerShell khi thư mục ứng dụng WinForms nằm cạnh thư mục Vizora.Charts

~~~powershell
dotnet add package Vizora.Charts.WinForms --version 1.25.0 --source "..\Vizora.Charts\artifacts\packages"
~~~

Ứng dụng WPF dùng lệnh tương tự với tên Vizora.Charts.Wpf. Để chuyển gói sang máy khác, sao chép cả ba tệp .nupkg. Hai ứng dụng kiểm tra trong tests/Smoke.WinForms và tests/Smoke.Wpf chỉ tham chiếu gói UI.

## Chạy thử

Mở Vizora.Charts.sln với Visual Studio hỗ trợ C# 10, workload .NET desktop development và .NET Framework 4.8 Developer Pack. Đặt Vizora.Charts.Samples.WinForms hoặc Vizora.Charts.Samples.Wpf làm Startup Project. Có thể build bằng .NET SDK trên Windows và chạy trực tiếp từ PowerShell tại thư mục solution.

~~~powershell
dotnet build Vizora.Charts.sln -c Release
.\samples\Vizora.Charts.Samples.WinForms\bin\Release\net48\Vizora.Charts.Samples.WinForms.exe
.\samples\Vizora.Charts.Samples.Wpf\bin\Release\net48\Vizora.Charts.Samples.Wpf.exe
~~~

Hai demo dùng chung Gallery.cs và cùng dữ liệu giả lập. Chọn chế độ ở đầu cửa sổ. Di chuột lên điểm hoặc cột, thay đổi kích thước và thử Đổi dữ liệu. Số lần bấm giống nhau cho cùng bộ số trên hai ứng dụng. Mẫu Line theo ngày để trống ngày 06/01 nhằm kiểm tra việc ngắt đường.

Cả hai demo mở sẵn **Column + Line**. Cây danh mục bên trái chia 64 mẫu thành hai tab. **Biểu đồ** có 53 mẫu theo loại biểu đồ. **Tính năng** có 11 mẫu về nguồn dữ liệu, định dạng, tương tác và hiệu năng. Nhấn **Ctrl+F** để tìm trên cả hai tab, có thể gõ không dấu. Nhấn **Enter** để mở kết quả đầu tiên hoặc **Esc** để xóa từ khóa.

Chọn **Xem trước** để xem biểu đồ toàn chiều rộng, **Thuộc tính** để chỉnh series, **Chú thích** để chỉnh legend hoặc **Hiệu ứng** để chỉnh chuyển động. Chọn **Line · 100.000 điểm** để thử dữ liệu lớn. Bấm vào biểu đồ để đặt tiêu điểm bàn phím. Nút Tối đổi bảng màu mà vẫn giữ mức zoom và lựa chọn.

### Hiệu ứng hiển thị và cập nhật dữ liệu

Khi mở demo, cột mọc từ mốc 0 và đường vẽ dần từ trái sang phải. Bấm **Phát lại** để xem lại hoặc **Đổi dữ liệu** để thử chuyển từ giá trị cũ sang giá trị mới. Ô **Chuyển động** điều khiển cả hai hiệu ứng, độc lập với **Rê chuột**. Chọn một chế độ khác để xem hiệu ứng riêng của thanh ngang, vùng, điểm, bong bóng hoặc lát tròn. Tệp Motion.gif trong thư mục solution minh họa hai chế độ.

Hai control có cùng API. Các giá trị mặc định được minh họa dưới đây. Trên WPF có thể bind ba thuộc tính cấu hình.

~~~csharp
chart.AnimationEnabled = true;
chart.InitialAnimationDuration = 650;
chart.UpdateAnimationDuration = 380;
chart.ReplayAnimation();
~~~

Thời lượng tính bằng mili giây. Đặt từng thời lượng bằng 0 để tắt riêng hiệu ứng đó. Đọc chart.IsAnimating để biết hiệu ứng đang chạy. Khi chạy, control tạm dừng nhận diện điểm dưới con trỏ. Lần bấm vào vùng biểu đồ trong lúc chuyển động sẽ kết thúc hiệu ứng. Khi cần vẽ tĩnh, đặt AnimationEnabled bằng false hoặc gọi ChartRenderer.Draw trực tiếp.

Gán lại series.Items hoặc thay đổi tập hợp model.Series để cập nhật biểu đồ. Nếu sửa trực tiếp phần tử của mảng, gọi model.Refresh(). Khi thay nhiều chuỗi, gọi model.BeginUpdate() rồi gọi model.EndUpdate() trong khối finally để gom thông báo.

Hai khung hình tương thích được ghép theo thứ tự chuỗi và thứ tự hình vẽ. Nếu có cập nhật liên tiếp, hiệu ứng chuyển tiếp từ khung hình gần nhất. Khi đổi loại biểu đồ hoặc số hình vẽ không khớp, phần bị thay đổi dùng lại hiệu ứng xuất hiện. Trục và nhãn dùng thang giá trị mới ngay khi cập nhật. Đổi tiêu đề, giao diện hoặc kích thước không tự phát lại hiệu ứng.

### Chú thích (Legend)

Mặc định, chú thích và nhãn trục X, Y, Y phụ dùng font của control. WinForms dùng `plot.Font`. WPF dùng `FontFamily`, `FontSize`, `FontWeight` và `FontStyle`. Cả hai có thể kế thừa font từ cửa sổ cha. Chỉ các thuộc tính được đặt riêng cho Legend mới ghi đè font chung. Gọi `model.Legend.ResetFont()` để khôi phục kế thừa, hoặc đặt `FontFamily = ""` hay `FontSize = 0` để khôi phục từng thuộc tính.

Hai demo dùng chung `ChartModel.Legend`. Bật **Chú thích**, chọn vị trí, phông, cỡ chữ, đậm hoặc nghiêng. Bật **Mẫu riêng** để thử ký hiệu tùy chỉnh.

~~~csharp
model.Legend = new ChartLegend
{
    Visible = true,
    Position = LegendPosition.Right,
    FontFamily = "Georgia",
    FontSize = 15,
    Bold = true,
    Italic = false
};
~~~

Đặt `model.Legend.Visible = false` để ẩn và trả lại diện tích cho biểu đồ. Các vị trí `Top`, `Bottom`, `Left`, `Right` dùng chú thích gọn. Mặc định `Auto` đặt chú thích phía trên biểu đồ Cartesian và giữ bảng giá trị, tỷ lệ của Pie/Doughnut khi đủ chỗ. Bấm một mục để chọn lát tròn. Tên dài được rút gọn và các mục không đủ chỗ được gộp thành số lượng.

Cỡ chữ tính bằng DIP. `TextColor` nhận màu RGB như `0x176F80` hoặc null để theo theme. Canvas tự viết có thể triển khai `IChartFontCanvas` để hỗ trợ họ chữ và chữ nghiêng.

Kế thừa `ChartLegend`, override `DrawMarker` để vẽ ký hiệu hoặc `DrawItem` để vẽ cả mục, sau đó gán instance cho `model.Legend`. Xem [DemoLegend.cs](samples/Vizora.Charts.Samples.Shared/DemoLegend.cs).

### Hiệu ứng khi rê chuột

Chọn **Column + Line** rồi rê chuột qua cột và điểm. Điểm có vòng sáng và đường dóng. Thanh và cột sáng dần. Với **Doughnut · doanh thu**, rê qua lát hoặc dòng trong bảng để thấy lát nở nhẹ. Rê ra ngoài để hiệu ứng tắt dần. Khi kéo, zoom, chọn hoặc đổi dữ liệu, control xóa lớp hiệu ứng cũ.

Ô **Rê chuột** trong hai demo bật hoặc tắt hiệu ứng cho từng control. Khi tắt, tooltip vẫn hoạt động. Dùng chung đoạn mã sau cho WinForms và WPF

~~~csharp
chartControl.HoverAnimationEnabled = true;
chartControl.HoverDuration = 160;
~~~

HoverDuration tính bằng mili giây, mặc định 160. Đặt bằng 0 để làm nổi ngay, hoặc đặt HoverAnimationEnabled bằng false để chỉ hiện tooltip. Trên WPF có thể bind cả hai thuộc tính. WinForms giữ một bitmap nền 32 bit theo kích thước control, WPF dùng một DrawingGroup riêng. Khi cập nhật trực tiếp mảng Items, gọi model.Refresh() để dựng lại lớp nền và vùng nhận chuột.

| Thao tác | Chuột hoặc phím |
|---|---|
| Phóng to hoặc thu nhỏ Cartesian từ 1× tới 32× | Cuộn tại điểm quan tâm, hoặc dùng + và − để zoom ở tâm |
| Di chuyển sau khi phóng to | Giữ chuột trái và kéo, hoặc Shift cùng phím mũi tên |
| Khôi phục toàn cảnh | Home, 0 hoặc Đặt lại |
| Chọn phần tử | Bấm vào điểm, cột, vùng có dữ liệu hoặc lát. Dùng mũi tên để duyệt các mục đang hiện theo thứ tự vẽ |
| Bỏ chọn | Esc, Bỏ chọn hoặc bấm lại phần tử |

Các control quản lý lựa chọn và vùng nhìn độc lập. Đặt lại giữ phần tử đã chọn. Gán model hoặc dữ liệu mới xóa lựa chọn và đưa vùng nhìn về toàn cảnh. Biểu đồ tròn giữ nguyên kích thước khi cuộn.

Trong mẫu **Doughnut · doanh thu**, bấm vào lát hoặc dòng trong bảng để chọn, bấm lại để bỏ chọn. Khi chọn, lát được mở rộng, dòng tương ứng được tô sáng và tâm Doughnut hiện giá trị đã chọn. Các ví dụ của mốc 4 nằm trong samples/Vizora.Charts.Samples.Shared/CircularGallery.cs.

| Chế độ mới | Nội dung kiểm tra |
|---|---|
| Doughnut · doanh thu | Chọn một kênh, bấm vào lỗ giữa để kiểm tra lựa chọn không thay đổi. |
| Pie · cơ cấu chi phí | Đối chiếu tỷ lệ trên lát, bảng và tooltip. |
| Pie · lát nhỏ | Hình tròn bắt đầu ở góc 25°. Chọn dòng Khác để xem lát 0,1% ở bộ dữ liệu ban đầu. |
| Doughnut · một lát | Một vòng kín 100%. Các mục có giá trị 0 được bỏ qua. |
| Pie · tổng bằng 0 | Bấm Đổi dữ liệu để chuyển qua lại giữa trạng thái trống và dữ liệu có giá trị. |

Các ví dụ Cartesian của mốc 3 nằm trong samples/Vizora.Charts.Samples.Shared/CartesianGallery.cs.

| Chế độ | Nội dung kiểm tra |
|---|---|
| Bar · nhóm | Hai quý cùng đơn vị, thanh âm và dương. Thu hẹp cửa sổ rồi di chuột lên thanh để đọc nhãn đầy đủ. |
| Column hoặc Bar · xếp chồng | Ba kênh đóng góp vào tổng từng tháng. |
| Column hoặc Bar · 100% | T04 có tổng bằng 0. Di chuột vào tháng khác để xem cả giá trị gốc và tỷ lệ. |
| Area · điểm thiếu | Dòng tiền chuyển dấu, ngắt vùng ở T06. |
| Scatter và Bubble | Trục X là chi phí, Y là doanh thu. Bubble dùng diện tích cho số đơn. |
| Column · 4 chuỗi, Y trái | So sánh 4 chi nhánh trong 6 tháng, mỗi tháng có 4 cột đặt cạnh nhau trên cùng trục Y trái. |
| Column + Line · 2 trục Y | Thang đo và định dạng tiền, phần trăm độc lập. |
| Column · nhóm xếp chồng | Hai vùng đặt cạnh nhau, mỗi vùng chia theo kênh bán hàng. |

Các mẫu cũ vẫn có trong danh sách. Chọn **Dải dự báo + Line** để xem min–max của tháng gần nhất hoặc **Dải min–max · điểm thiếu** để kiểm tra khoảng trống tháng 6.

## Tích hợp

Khi chuyển ứng dụng đang dùng tên thư viện cũ, thay tham chiếu project hoặc gói NuGet, cập nhật các lệnh `using` và khai báo XAML, sau đó build lại ứng dụng. Các kiểu dữ liệu như `ChartModel` và `ChartPoint` nằm trong namespace `Vizora.Charts` của assembly `Vizora.Charts.Core`. Hai control dùng namespace `Vizora.Charts.WinForms` và `Vizora.Charts.Wpf`.

Nếu tích hợp bằng mã nguồn, thêm project reference tới Vizora.Charts.Core và Vizora.Charts.WinForms hoặc Vizora.Charts.Wpf. Tạo Vizora.Charts.WinForms.ChartControl với Dock = DockStyle.Fill hoặc đặt control vào Grid trong WPF.

~~~xml
<vc:ChartControl xmlns:vc="clr-namespace:Vizora.Charts.Wpf;assembly=Vizora.Charts.Wpf" Model="{Binding Chart}" />
~~~

Ví dụ tạo model trong ứng dụng dùng namespace Vizora.Charts

~~~csharp
var model = new ChartModel { Title = "Doanh thu" };
model.Series.Add(new ColumnSeries {
    Name = "Thực hiện", Color = 0x3464DA,
    Items = new[] { new ChartPoint("T01", 80), new ChartPoint("T02", 115) }
});
model.Series.Add(new LineSeries {
    Name = "Kế hoạch", StrokeWidth = 3,
    Items = new[] { new ChartPoint("T01", 90), new ChartPoint("T02", 100) }
});
chartControl.Model = model;
~~~

Trong WPF có thể trả về model từ property Chart của ViewModel. Dùng ChartData.Map(rows, r => r.Month, r => r.Amount) để chuyển dữ liệu thành mảng điểm. X nhận string, double hoặc DateTime. Mọi series trên cùng biểu đồ phải dùng cùng kiểu X. Sắp xếp dữ liệu theo X trước khi gán nếu muốn nối đường theo thứ tự tăng dần. Mỗi chuỗi cột dùng một giá trị cho mỗi X. Dùng Y null để ngắt đoạn.

Gán lại Items trên UI thread để cập nhật. Nếu sửa trực tiếp phần tử trong mảng, gọi model.Refresh(). Có thể gom nhiều thay đổi bằng BeginUpdate() và EndUpdate() trong finally. ValueFormatter tùy biến giá trị trục Y và tooltip, LabelFormatter tùy biến nhãn X.

### Điều khiển vùng nhìn và lựa chọn

~~~csharp
model.Theme = ChartTheme.Dark;
chartControl.SelectionChanged += (_, _) =>
{
    var selected = chartControl.SelectedPoint;
    if (selected != null)
        System.Diagnostics.Debug.WriteLine(selected.Tooltip);
};
chartControl.ViewChanged += (_, _) =>
    System.Diagnostics.Debug.WriteLine(chartControl.ZoomFactor);
~~~

Sau lần vẽ đầu, dùng Zoom(1.25), ZoomAt(1.25, x, y), Pan(dx, dy), ResetView(), SelectPointAt(x, y), ClearSelection() hoặc Execute(ChartCommand.Next). Tọa độ dùng DIP tính từ góc trái trên của control. Pan nhận độ dịch của nội dung. SelectedPoint trả về Series, Point gốc và Tooltip. WPF hỗ trợ binding một chiều SelectedPoint và SelectedSlice. Ví dụ Text="{Binding ElementName=Plot, Path=SelectedPoint.Tooltip, Mode=OneWay}".

ChartTheme.Light và ChartTheme.Dark là các cấu hình có sẵn. Để tùy biến, tạo ChartTheme với màu nền, chữ, chữ phụ, lưới, đường cơ sở, vùng chọn và dãy màu chuỗi. Series.Color đặt trực tiếp được ưu tiên hơn màu mặc định. Pie và Doughnut có Colors riêng. Backend đồ họa tùy chỉnh nên triển khai IClipCanvas để giới hạn nét vẽ trong vùng biểu đồ khi phóng to.

## Liên kết nguồn dữ liệu

Trong hai demo, chọn **DataSource · bảng dữ liệu**, bật **Thuộc tính** và bấm **Sửa dữ liệu...**. Sửa ô rồi chuyển dòng, nhập vào dòng cuối để thêm hoặc chọn đầu dòng và nhấn Delete để xóa. Mỗi tháng cần có tên riêng.

```csharp
var rows = new System.Data.DataTable();
rows.Columns.Add("Month", typeof(string));
rows.Columns.Add("Sales", typeof(decimal));
rows.Columns.Add("Target", typeof(decimal));
rows.Rows.Add("Jan", 75m, 80m);
rows.Rows.Add("Feb", 92m, 88m);

var model = new ChartModel();
model.Series.Add(new ColumnSeries
{
    Name = "Sales",
    XMember = "Month",
    YMember = "Sales"
});
model.Series.Add(new LineSeries
{
    Name = "Target",
    XMember = "Month",
    YMember = "Target"
});
model.DataSource = rows;
chart.Model = model;
rows.Rows[0]["Sales"] = 98m;
```

Có thể gán nguồn qua `chart.DataSource` của WinForms hoặc liên kết WPF như dưới đây. Nếu dùng cách này, chỉ định nguồn ở control. `RevenueChart` là model đã khai báo các chuỗi, `Rows` là nguồn dữ liệu trên ViewModel.

```xml
<vc:ChartControl Model="{Binding RevenueChart}" DataSource="{Binding Rows}" />
```

- `DataTable`, `DataView`, `BindingSource`, `BindingList<T>` và `ObservableCollection<T>` tự cập nhật theo thông báo của nguồn. Với đối tượng trong danh sách, triển khai `INotifyPropertyChanged` để thông báo khi sửa thuộc tính. Sau khi thay đổi `List<T>` thông thường, gọi `model.RefreshData()`. Chỉnh nguồn trên luồng giao diện. Dùng `BeginUpdate()` và `EndUpdate()` cho nhiều thay đổi cùng lúc.
- Để trống `XMember` để đánh số từ 1. Giá trị Y null hoặc `DBNull` tạo điểm trống. Với Range, dùng `LowMember` và `YMember` cho cận dưới và cận trên. Dùng `PointSelector` để tự tạo `ChartPoint` cho OHLC, Bubble hoặc dữ liệu nhiều trường. Chuỗi không khai báo `YMember` hay `PointSelector` vẫn dùng `Items` trực tiếp.
- Xem `model.DataBindingError` khi sai tên trường hoặc kiểu dữ liệu. XML lưu tên trường và tùy chọn lưu điểm dữ liệu. Gán lại nguồn và hàm `PointSelector` khi khôi phục liên kết. Khi áp XML vào biểu đồ đang liên kết, nguồn hiện tại quyết định giá trị.

## Pivot với DataSource

Chọn **Pivot · doanh thu vùng** trong demo rồi bấm **Sửa dữ liệu...**. T1 có hai dòng Miền Bắc (58 và 32). Chọn `Sum` để xem 90 hoặc `Average` để xem 45. Thêm một khu vực mới và chuyển dòng để xem chuỗi và chú thích tự cập nhật.

```csharp
var chartModel = new ChartModel();
chartModel.Series.Add(new ColumnSeries
{
    Name = "Revenue",
    XMember = "Month",
    PivotMember = "Region",
    YMember = "Sales",
    PivotAggregation = PivotAggregation.Sum,
    PivotMissingAsZero = false
});
chartModel.DataSource = new[]
{
    new { Month = "T1", Region = "North", Sales = 58m },
    new { Month = "T1", Region = "North", Sales = 32m },
    new { Month = "T1", Region = "South", Sales = 75m },
    new { Month = "T2", Region = "South", Sales = 95m }
};
chart.Model = chartModel;
```

- `PivotMember` là tên trường dùng để tách nhóm. Để trống để tắt Pivot. Chỉnh kiểu chung trên `Series`, đọc các chuỗi hiển thị qua `DisplaySeries`. Các nhóm và nhãn danh mục giữ thứ tự xuất hiện. Ngày và số được xếp tăng dần.
- `Sum`, `Average`, `Min`, `Max` bỏ qua giá trị null. `Count` đếm giá trị khác null. Mặc định ô thiếu để trống, bật `PivotMissingAsZero` để thay bằng 0.
- Dùng với Column, Bar, Line, Area, Scatter, Bubble và Radar khi có một trường giá trị. Không kết hợp với `LowMember` hay `PointSelector`. Giới hạn mỗi mẫu là 1 triệu ô (số nhóm nhân số mốc X). XML có thể lưu cả kết quả đã tổng hợp. Gắn lại DataSource để tính lại khi thay đổi cấu hình.

## Nến, Gauge và nhãn Pie

Gán prices hoặc progress vào thuộc tính Model của control WinForms hoặc WPF. Mỗi nến nhận mốc thời gian hoặc danh mục, tiếp theo là giá mở, cao nhất, thấp nhất và đóng. GaugeSeries kế thừa PieSeries. Mỗi điểm tạo một vòng từ trong ra ngoài, tính độc lập theo Maximum.

```csharp
var prices = new ChartModel();
prices.Series.Add(new CandlestickSeries
{
    Items = new[]
    {
        new ChartPoint("Mon", 100, 115, 98, 110),
        new ChartPoint("Tue", 110, 112, 96, 102)
    }
});

var progress = new ChartModel();
progress.Series.Add(new GaugeSeries
{
    Maximum = 100,
    Items = new[]
    {
        new ChartPoint("Vanesa", 30),
        new ChartPoint("Charles", 50),
        new ChartPoint("Ana", 70)
    }
});
```

Với PieSeries và DoughnutSeries, đặt `LabelPosition = PieLabelPosition.Outside` để đưa phần trăm ra ngoài. Đặt `ShowLeaderLines = false` để ẩn đường nối mà vẫn giữ nhãn. Mặc định nhãn nằm bên trong và đường nối được bật khi chuyển ra ngoài.

Mặc định khi rê chuột, lát Pie và Doughnut dịch ra ngoài 10 px. Đặt `HoverMode = PieHoverMode.PushOut` và chỉnh `PushOutDistance` theo đơn vị pixel độc lập với DPI. Chart giới hạn khoảng đẩy theo không gian còn trống. Chọn `PieHoverMode.Outline` để dùng hiệu ứng viền cũ hoặc `PieHoverMode.None` để chỉ hiện tooltip. `ExplodeDistance` vẫn điều chỉnh khoảng tách cố định giữa các lát.

Đường phân cách Pie và Doughnut mặc định có `SeparatorWidth = 2` và `SeparatorColor = null` (theo màu nền chart). Đặt độ rộng bằng 0 để tắt. Ví dụ màu tùy chỉnh là `SeparatorColor = 0x334155` trên .NET hoặc `separatorColor: '#334155'` trên TypeScript. Đường phân cách tự thu hẹp với lát nhỏ và ẩn khi các lát đã tách rời.

## Đường, vùng và bảng thuộc tính

Chọn **Line · Spline**, **Line · Step**, **Area · Spline**, **Area · xếp chồng** hoặc **Area · 100%**. Bật **Thuộc tính** để chỉnh trực tiếp một chuỗi hoặc chọn **Tất cả chuỗi**. Ô trống khi chọn nhiều chuỗi có thể do mỗi chuỗi đang dùng một giá trị khác nhau.

```csharp
var line = new LineSeries
{
    LineType = LineType.Spline,
    Tension = 0.25,
    DashStyle = Vizora.Charts.DashStyle.Dash,
    StrokeWidth = 2,
    ShowMarkers = true,
    MarkerType = MarkerType.Diamond,
    MarkerSize = 10,
    Items = new[] { new ChartPoint("A", 10), new ChartPoint("B", 24), new ChartPoint("C", 15) }
};
```

`LineType` gồm `Straight` (mặc định), `Spline`, `Step` (giữa), `StepBefore` (đầu) và `StepAfter` (cuối). `Tension` từ 0 đến 1 điều chỉnh tiếp tuyến Spline. `AreaSeries` kế thừa các thuộc tính này và có thêm `FillOpacity` (0–255), `Stacking` (`None`, `Stacked`, `Percent`). Dùng cùng các mốc X theo thứ tự cho các vùng xếp chồng. Chọn `Percent` cho toàn bộ chuỗi trên cùng trục Y.

## Tùy chỉnh các mẫu biểu đồ

Các mẫu dưới đây trong hai demo dùng các Series có sẵn. Mở **Thuộc tính** để thử trực tiếp hoặc **Thiết kế...** để lưu XML.

| Mẫu | Tùy chỉnh |
|---|---|
| Column · bo góc, Bar · viền | `WidthRatio` trong (0, 1], `CornerRadius`, `BorderWidth` và `BorderColor`. Viền vẽ vào trong. Đặt độ dày bằng 0 để ẩn. |
| Funnel · cổ phễu, Pyramid | `Shape` chọn Funnel hoặc Pyramid. Khi cả `NeckWidth` và `NeckHeight` bằng 0, phễu dùng độ rộng theo giá trị. Khi có cổ hoặc dùng Pyramid, chiều cao tầng tỷ lệ với giá trị. Độ rộng cổ từ 0 đến 1, chiều cao từ 0 đến dưới 1. Nếu chỉ đặt chiều cao, độ rộng tự tính từ tầng cuối. |
| Pie · tách lát, Doughnut · 180° | `StartAngle` và `SweepAngle` tính bằng độ. Đặt cả hai bằng 180 cho nửa trên. `ExplodeDistance` tách các lát, `CornerRadius` bo góc và `HoleRatio` chỉnh tỷ lệ bán kính trong của Doughnut. |
| OHLC · thanh giá | `DisplayMode = CandleDisplayMode.OHLC` vẽ giá mở bên trái và đóng bên phải. Chọn `Candlestick` để trở lại dạng nến. |
| Radar · lưới tròn | `GridShape` của chuỗi đầu tiên chọn lưới Polygon hoặc Circle. Chỉnh `MarkerType` và `FillOpacity` riêng từng chuỗi. |

## Range Bar và Range Column

Dùng `ChartPoint.Range` cho danh mục, số hoặc ngày. `BarSeries` vẽ thanh ngang và `ColumnSeries` vẽ cột đứng. Hai đầu khoảng phải hữu hạn và `low <= high`. Giữ `Stacking = StackMode.None`.

```csharp
var model = new ChartModel();
model.Series.Add(new ColumnSeries
{
    Name = "Temperature",
    RangeLabels = RangeLabelMode.Bounds,
    CornerRadius = 6,
    Items = new[]
    {
        ChartPoint.Range("Mon", 18, 27),
        ChartPoint.Range("Tue", 20, 31)
    }
});
```

Trong hai mẫu cuối, chỉnh `RangeLabels` thành `None` để ẩn, `Bounds` để hiện hai đầu hoặc `Span` để hiện độ chênh. Nếu khoảng quá ngắn để ghi nhãn, rê chuột lên thanh để xem đủ thông tin.

## Funnel

Chọn **Funnel · phễu bán hàng** trong demo. Dùng một chuỗi độc lập với tên giai đoạn riêng biệt, giá trị không âm và ít nhất một giá trị dương. Thứ tự trong `Items` quyết định thứ tự từ trên xuống. Độ rộng đầu mỗi tầng tỷ lệ với số lượng ở bước đó.

```csharp
var model = new ChartModel();
model.Series.Add(new FunnelSeries
{
    StageGap = 4,
    Items = new[]
    {
        new ChartPoint("Leads", 100),
        new ChartPoint("Trials", 60),
        new ChartPoint("Sales", 15)
    }
});
```

Ví dụ này hiển thị 100%, 60% và 25%. Tỷ lệ tính theo bước ngay trước, dấu “—” cho biết mẫu số bằng 0. Tùy chỉnh `Colors`, `StageGap`, `ShowLabels`, `ShowValues` và `ShowPercentages` trong Designer hoặc override `StageColor` và `DrawStage` để thay đổi cách vẽ.

## Waterfall

Chọn **Waterfall · dòng tiền** trong demo. Mỗi danh mục có tên riêng và được tính theo thứ tự trong `Items`. Cột đầu kỳ là tùy chọn. Giá trị dương làm tăng số dư, giá trị âm làm giảm số dư. Tổng phụ và tổng cuối kỳ tự tính từ số dư hiện tại.

```csharp
var model = new ChartModel();
model.Series.Add(new WaterfallSeries
{
    Items = new[]
    {
        ChartPoint.WaterfallStart("Opening", 120),
        new ChartPoint("Sales", 95),
        new ChartPoint("Stock", -65),
        ChartPoint.WaterfallSubtotal("Midyear"),
        new ChartPoint("Payroll", -44),
        ChartPoint.WaterfallTotal("Closing")
    }
});
```

Ví dụ trên cho tổng phụ 150 và số dư cuối kỳ 106. Trong **Thiết kế...**, chỉnh màu tăng, giảm, tổng (`IncreaseColor`, `DecreaseColor`, `Color`), độ rộng cột (`WidthRatio`), đường nối (`ShowConnectors`) và nhãn (`ShowValues`).

## Treemap

Dùng một TreeMapSeries độc lập. Diện tích trước khi trừ khoảng cách giữa các ô tỷ lệ với giá trị dương. Màu, chú thích và tỷ trọng được tính theo cấp đang xem.

| Squarified (mặc định) | Horizontal | Vertical |
| --- | --- | --- |
| [![Ô gần vuông](docs/images/treemap.png)](docs/images/treemap.png) | [![Dải ngang](docs/images/treemap-horizontal.png)](docs/images/treemap-horizontal.png) | [![Dải dọc](docs/images/treemap-vertical.png)](docs/images/treemap-vertical.png) |

Các nhóm xếp theo tổng giảm dần. Trong mỗi nhóm, tất cả ô đang hiển thị xếp theo giá trị từ lớn đến nhỏ, kể cả khi thuộc các nhóm con khác nhau. Horizontal xếp các hàng ngang với tên nhóm bên trái. Vertical xếp các cột dọc. Vertical và Squarified đặt tên nhóm phía trên. Dùng `ShowGroupLabels = false` để ẩn dải tên nhóm.

Bấm tên nhóm hoặc ô để vào cấp tiếp theo. Ở cấp cuối, bấm để chọn ô. Dùng **Quay lại** hoặc Backspace để lên một cấp, Home để về tổng quan. Có thể dùng phím mũi tên để chọn ô rồi nhấn Enter để vào nhóm.

[Xem minh họa drilldown](docs/images/treemap-drilldown.png)

~~~csharp
var model = new ChartModel { Title = "Sales" };
model.Series.Add(new TreeMapSeries
{
    Layout = TreeMapLayout.Squarified,
    DrillDownEnabled = true,
    TileGap = 3,
    ShowPercentages = true,
    Items = new[]
    {
        ChartPoint.Tile("Electronics/Mobile", "Phones", 320),
        ChartPoint.Tile("Electronics/Mobile", "Tablets", 110),
        ChartPoint.Tile("Electronics/Computers", "Laptops", 215),
        ChartPoint.Tile("Audio", "Speakers", 85)
    }
});
chart.Model = model;
~~~

Với dữ liệu phẳng, dùng `new ChartPoint("Điện thoại", 320)`. Dùng dấu / để phân cấp nhóm. Tên phải duy nhất trong cùng một nhóm cha. Biểu đồ bỏ qua giá trị 0 và dữ liệu thiếu, không nhận giá trị âm. Có thể ghi đè `GroupColor`, `TileColor` và `DrawTile` để tùy chỉnh.

## Heatmap

[Xem ảnh và animation](#thư-viện-hình-ảnh)

Dùng một HeatMapSeries với `ChartPoint.Cell(cột, hàng, giá trị)`. Hàng và cột xếp theo thứ tự xuất hiện đầu tiên. Mỗi tọa độ chỉ nhận một giá trị. Ô thiếu dữ liệu hoặc null để trống, còn giá trị 0 vẫn được tô màu.

~~~csharp
var model = new ChartModel { Title = "Orders" };
model.Series.Add(new HeatMapSeries
{
    Minimum = 0,
    Maximum = 100,
    ShowValues = true,
    Items = new[]
    {
        ChartPoint.Cell("08h", "Mon", 0),
        ChartPoint.Cell("09h", "Mon", 65),
        ChartPoint.Cell("08h", "Tue", 90),
        ChartPoint.Cell("09h", "Tue", null)
    }
});
chart.Model = model;
~~~

Để trống Minimum và Maximum để tự tính thang màu. Nếu đặt giới hạn, giá trị vượt cận lấy màu ở cận tương ứng và tooltip vẫn hiển thị giá trị gốc. Dùng mục **Thang màu** trong Designer để chỉnh giới hạn và ba màu hoặc ghi đè `CellColor` và `DrawCell` để tùy chỉnh.

## Sankey

[Xem ảnh và animation](#thư-viện-hình-ảnh)

Dùng một SankeySeries độc lập. Mỗi điểm nhận tên nguồn, tên đích và giá trị không âm. Tên nút phân biệt chữ hoa, chữ thường. Các luồng trùng nguồn và đích được cộng lại. Biểu đồ bỏ qua giá trị 0 và không hỗ trợ vòng lặp. Chiều cao nút lấy theo tổng lớn hơn giữa luồng vào và luồng ra.

~~~csharp
var model = new ChartModel { Title = "Orders" };
model.Series.Add(new SankeySeries
{
    NodeWidth = 16,
    NodeGap = 24,
    LinkOpacity = 105,
    Items = new[]
    {
        new ChartPoint("Website", "Warehouse", 70),
        new ChartPoint("App", "Warehouse", 30),
        new ChartPoint("Warehouse", "Express", 40),
        new ChartPoint("Warehouse", "Standard", 60)
    }
});
chart.Model = model;
~~~

Rê chuột lên dải để xem giá trị hoặc lên nút để xem tổng vào và ra. Chọn **Thiết kế...** để chỉnh bảng màu, kích thước nút, độ đậm dải và nhãn. Có thể ghi đè `DrawLink`, `DrawNode` hoặc `NodeColor` để tùy chỉnh cách vẽ.

## Radar

Chọn **Radar · so sánh năng lực** ở cả hai demo. Mỗi trục là một tiêu chí, bắt đầu từ đỉnh trên cùng theo chiều kim đồng hồ. Rê chuột hoặc bấm một đỉnh để xem giá trị. Có thể dùng các phím mũi tên để chọn điểm.

~~~csharp
var model = new ChartModel { Title = "Team skills", RadarMaximum = 100 };
model.Series.Add(new RadarSeries
{
    Name = "Team A",
    StrokeWidth = 2,
    FillOpacity = 48,
    ShowMarkers = true,
    Items = new[]
    {
        new ChartPoint("Engineering", 94), new ChartPoint("Communication", 60),
        new ChartPoint("Creativity", 86), new ChartPoint("Teamwork", 65),
        new ChartPoint("Planning", 72), new ChartPoint("Analysis", 90)
    }
});
chartControl.Model = model;
~~~

Thêm một `RadarSeries` để so sánh nhiều nhóm. Biểu đồ cần ít nhất ba tiêu chí khác nhau. Tên tiêu chí xác định trục theo thứ tự xuất hiện đầu tiên và phải duy nhất trong mỗi chuỗi. Điểm thiếu hoặc null làm ngắt đường và bỏ tô vùng của chuỗi đó. Radar dùng chung thang đo từ 0, không nhận số âm, trục phụ hoặc ghép với loại biểu đồ khác. Để `RadarMaximum` bằng null để tự tính, hoặc đặt giới hạn dương bao phủ mọi giá trị. Dùng `FillOpacity = 0` để chỉ vẽ đường hoặc override `DrawRadar` để tùy biến. Radar giữ tâm cố định, không zoom hoặc kéo vùng nhìn.

## Pie và Doughnut

~~~csharp
var salesByChannel = new ChartModel { Title = "Doanh thu theo kênh (triệu đồng)" };
salesByChannel.Series.Add(new DoughnutSeries {
    Name = "Kênh",
    HoleRatio = 0.58,
    StartAngle = -90,
    Colors = new[] { 0x315DD4, 0x008573, 0xEB9843 },
    Items = new[] {
        new ChartPoint("Cửa hàng", 480),
        new ChartPoint("Trực tuyến", 320),
        new ChartPoint("Đại lý", 200)
    }
});
chartControl.SelectionChanged += (_, _) =>
{
    var slice = chartControl.SelectedSlice;
    System.Diagnostics.Debug.WriteLine(slice?.Tooltip ?? "Đã bỏ chọn");
};
chartControl.Model = salesByChannel;
~~~

Đổi DoughnutSeries thành PieSeries và bỏ HoleRatio để vẽ hình quạt đặc. Mỗi biểu đồ tròn dùng một chuỗi duy nhất. Không ghép với chuỗi Cartesian hay dùng trục phụ. Y âm hiển thị lỗi kèm tên chuỗi. Giá trị 0 và dữ liệu thiếu được bỏ qua. Khi tổng bằng 0, biểu đồ hiện trạng thái trống.

- StartAngle tính bằng độ theo chiều kim đồng hồ. 0° hướng sang phải, -90° hướng lên trên. HoleRatio là bán kính trong chia cho bán kính ngoài và phải lớn hơn 0, nhỏ hơn 1.
- ShowLabels điều khiển tỷ lệ ghi trên lát. Nhãn không đủ chỗ được ẩn trên hình. Bảng và tooltip vẫn cho biết tỷ lệ. Nếu thiếu chiều cao, bảng ghi số mục còn lại. Di chuột lên các lát để đọc thông tin.
- LabelFormatter và ValueFormatter của model định dạng tên và giá trị. PercentageFormatter của chuỗi nhận số từ 0 tới 100. Colors lặp theo chỉ số gốc. Có thể override GetSliceColor hoặc DrawSlice trong lớp con. Nếu tự viết backend, triển khai ICircularCanvas.FillSector.
- Mỗi control có SelectedSlice và sự kiện SelectionChanged riêng. SliceInfo.Index trỏ tới vị trí ban đầu trong Items, kể cả khi có phần tử bị bỏ qua. ClearSelection() bỏ chọn, SelectSliceAt(x, y) nhận tọa độ DIP cục bộ và bật hoặc tắt lựa chọn. Thay đổi dữ liệu hoặc model xóa lựa chọn. Resize giữ nguyên lựa chọn.
- Trong WPF có thể bind đến SelectedSlice, ví dụ nếu control tên Plot, dùng Text="{Binding ElementName=Plot, Path=SelectedSlice.Tooltip, Mode=OneWay}" trên TextBlock.

## Biểu đồ Cartesian

### Nhóm và xếp chồng

~~~csharp
var sales = new ChartModel { Title = "Doanh thu theo kênh" };
sales.Series.Add(new BarSeries {
    Name = "Cửa hàng", Stacking = StackMode.Stacked,
    Items = new[] { new ChartPoint("T01", 60), new ChartPoint("T02", 75) }
});
sales.Series.Add(new BarSeries {
    Name = "Online", Stacking = StackMode.Stacked,
    Items = new[] { new ChartPoint("T01", 40), new ChartPoint("T02", 55) }
});
chartControl.Model = sales;
~~~

Đổi BarSeries thành ColumnSeries để vẽ đứng. StackMode.None đặt các chuỗi cạnh nhau. StackMode.Stacked cộng dồn theo X và StackGroup trên cùng trục. Đặt StackGroup khác nhau để tách nhóm. StackMode.Percent chuẩn hóa riêng phía dương và âm về 100% và -100%. Đoạn bằng 0 hoặc thiếu không nhận chuột trong chồng. Mỗi chuỗi cột chỉ nhận một giá trị hữu hạn tại mỗi X.

### Hai trục Y

~~~csharp
var report = new ChartModel {
    Title = "Doanh thu và biên lợi nhuận",
    SecondaryValueFormatter = v => $"{v:0.#}%"
};
report.Series.Add(new ColumnSeries {
    Name = "Doanh thu (triệu đồng)",
    Items = new[] { new ChartPoint("T01", 100), new ChartPoint("T02", 125) }
});
report.Series.Add(new LineSeries {
    Name = "Biên lợi nhuận", Axis = ValueAxis.Secondary,
    Items = new[] { new ChartPoint("T01", 12), new ChartPoint("T02", 18) }
});
chartControl.Model = report;
~~~

ValueAxis.Primary dùng ValueFormatter và lưới ngang. ValueAxis.Secondary dùng SecondaryValueFormatter và vạch bên phải. Chuỗi 100% và chuỗi giá trị thường cần hai trục riêng. BarSeries dùng trục chính và không ghép với chuỗi đứng.

### Area, Scatter và Bubble

- AreaSeries kế thừa LineSeries và tô đến mốc 0. Dùng FillOpacity từ 0 đến 255. Sắp xếp theo X và đặt Y null để ngắt vùng.
- ScatterSeries vẽ các điểm độc lập, hỗ trợ trùng X. Radius là bán kính tính bằng DIP.
- BubbleSeries dùng new ChartPoint(x, y, size) với X dạng số và kích thước hữu hạn không âm. Kích thước 0 được bỏ qua. Bán kính đạt tối đa Radius ở giá trị lớn nhất toàn biểu đồ. Đặt Radius bằng nhau giữa các chuỗi để so sánh diện tích. SizeFormatter tùy biến phần kích thước trong tooltip.

~~~csharp
var orders = new ChartModel { Title = "Chi phí và doanh thu" };
orders.Series.Add(new BubbleSeries {
    Name = "Chi nhánh", Radius = 24, SizeFormatter = n => $"{n:0} đơn",
    Items = new[] { new ChartPoint(5, 60, 20), new ChartPoint(12, 90, 80) }
});
chartControl.Model = orders;
~~~

## Tùy biến

- Kế thừa ColumnSeries, override CreateBarGeometry để thay đổi góc bo. Xem RoundedColumnSeries trong samples/Vizora.Charts.Samples.Shared/Gallery.cs.
- Kế thừa LineSeries, override DrawMarker để đổi ký hiệu điểm.
- Kế thừa ScatterSeries, override DrawPoint để đổi hình điểm. Với ColumnSeries hoặc BarSeries, SeriesContext.Bars chứa các đoạn Start, End đã cộng dồn và điểm gốc. SeriesContext.X ánh xạ vị trí danh mục, SeriesContext.Y ánh xạ giá trị. Với thanh ngang, X trả tọa độ dọc và Y trả tọa độ ngang.
- Kế thừa SeriesBase, triển khai Draw(SeriesContext) và đăng ký vùng nhận chuột qua RegisterHit. Dùng DIP, màu 0xRRGGBB. Core tính miền theo Items. RequiresZero đưa mốc 0 vào miền Y và UsesColumnSlot yêu cầu vị trí trong nhóm cột.

### Ví dụ mở rộng trong Samples.Shared

RangeBandSeries và RoundedColumnSeries nằm trong assembly Vizora.Charts.Samples.Shared chỉ tham chiếu Core. Để dùng dải min–max, thêm tham chiếu Samples.Shared hoặc đưa RangeBandSeries.cs vào thư viện mở rộng của ứng dụng. Ví dụ với namespace Vizora.Charts.Samples

~~~csharp
var band = new RangeBandSeries {
    Name = "Dự báo",
    Color = 0x3976D5,
    FillOpacity = 56,
    Items = new[] {
        new ChartPoint("T01", 70), new ChartPoint("T01", 110),
        new ChartPoint("T02", 85), new ChartPoint("T02", 120),
        new ChartPoint("T03", 95), new ChartPoint("T03", 140)
    }
};
var forecast = new ChartModel();
forecast.Series.Add(band);
chartControl.Model = forecast;
~~~

- Nhóm các quan sát theo X và lấy min, max của các Y hữu hạn. Một Y duy nhất làm hai biên trùng nhau. Nếu muốn ngắt dải, thêm điểm có Y null tại X đó và không truyền giá trị hữu hạn cho X này. Bỏ hẳn X khỏi Items sẽ nối hai mẫu liền kề.
- Thêm LineSeries sau dải để vẽ điểm lên trên và ưu tiên tooltip của điểm. Vùng nhận chuột nội suy tuyến tính theo hai biên. Tooltip lấy giá trị mẫu gần nhất theo X, không ước tính giá trị mới.
- Mốc 2 bổ sung IPolygonCanvas cho hai backend và RegisterRegion cho SeriesContext. Canvas tùy chỉnh chỉ dùng Line hoặc Column vẫn có thể triển khai IChartCanvas. Để vẽ dải, triển khai IPolygonCanvas.FillPolygon với độ đục từ 0 tới 255.
- RegisterRegion nhận hàm (x, y) trả về nội dung tooltip hoặc null nếu ở ngoài hình. Các vùng được xét theo thứ tự ngược với lúc đăng ký. Chỉ giữ hình học và dữ liệu cần thiết trong hàm này, tránh giữ tài nguyên vẽ sau khi Draw kết thúc.

## Kiểm tra

~~~powershell
.\tests\Vizora.Charts.Tests\bin\Release\net48\Vizora.Charts.Tests.exe
~~~

Chạy sau khi build Release, trên Windows có môi trường desktop. Kiểm thử trả mã 1 khi lỗi, ghi lại WinForms.png, Wpf.png, RangeBand-*.png, Cartesian-*.png và Circular-*.png trong thư mục hiện hành. Ảnh dùng cùng kích thước logic, số pixel có thể khác theo DPI.

Dùng --motion-hosts để kiểm tra hai cửa sổ demo trong suốt trên desktop. Dùng --motion-preview để xuất khung hình PNG vào artifacts/motion. Mẫu tương tác ghi Interactive-*.png. Chạy thêm với --dpi để kiểm tra ảnh kết xuất 64 chế độ tại năm mức DPI và hai culture. Dùng --benchmark để đo Line. Mỗi lần chạy đo một lượt sau khi làm nóng, không phải thời gian cam kết. File artifacts/benchmark.csv do release.ps1 tạo dùng dấu chấm thập phân.

Với chuỗi Line dày hơn bốn điểm trên một DIP chiều rộng vùng vẽ, Core giữ điểm đầu, cuối, thấp nhất và cao nhất của từng nhóm cùng cột hiển thị theo thứ tự dữ liệu. Điểm null ngắt đường. Tooltip và bàn phím làm việc trên điểm gốc được giữ. Zoom để xem chi tiết hơn. Phần tô Area vẫn dùng đầy đủ đỉnh. Bản này hỗ trợ một vùng vẽ cho biểu đồ tròn hoặc Cartesian, một trục X và tối đa hai trục Y.

## Build và kiểm tra phát hành

Chạy .\release.ps1 bằng PowerShell trên Windows có .NET SDK và .NET Framework 4.8 Developer Pack. Script build Release, kiểm tra PublicAPI.txt, đóng gói vào artifacts/packages, khôi phục gói vào hai thư mục mới có bộ nhớ đệm riêng và chạy ứng dụng thử. Sau đó script kiểm tra DPI và ghi kết quả hiệu năng. Script không đẩy gói lên dịch vụ bên ngoài.

PublicAPI.txt liệt kê kiểu, chữ ký phương thức, accessor và trường public/protected của ba DLL. So sánh đầu ra --api với tệp này trước khi cập nhật danh sách. Kiểm tra chữ ký chưa bao quát thay đổi hành vi hoặc mọi thay đổi tương thích nhị phân. Xem CHANGELOG.md và PERFORMANCE.md để biết phạm vi đo.
