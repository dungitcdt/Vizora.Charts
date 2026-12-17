# Vizora.Charts — Kế hoạch thiết kế và triển khai

Trạng thái đề xuất • 17/12/2026 • Phạm vi thư viện biểu đồ 2D cho WinForms và WPF

## 1. Mục tiêu và quyết định ban đầu

- Cùng một cấu hình dữ liệu, trục và series phải dùng được trên cả hai UI. Hai control chia sẻ thuật toán, mỗi control tích hợp theo cách tự nhiên của nền tảng.
- Người dùng có thể đổi style, format, cách vẽ một điểm hoặc bổ sung một loại biểu đồ trong assembly riêng. Không yêu cầu fork thư viện.
- Bản đầu dùng C# và .NET Framework 4.8 (net48). Xác nhận với ứng dụng tiêu thụ ở bước 0. Khi cần hỗ trợ .NET mới, multi-target Core và hai UI, thêm build và test cho từng target trước khi công bố hỗ trợ.
- Hai control dùng bộ vẽ có sẵn của nền tảng. Khi cần đồng bộ giao diện với ứng dụng chủ, viết adapter riêng.
- Chưa đưa 3D, animation, trình thiết kế biểu đồ, xuất PDF và xử lý dữ liệu thời gian thực quy mô lớn vào 1.0.

## 2. Cấu trúc solution dự kiến

| Project | Vai trò | Tham chiếu nội bộ |
|---|---|---|
| src/Vizora.Charts.Core | Model, dữ liệu, scale, layout, series, hình học, tương tác và hợp đồng vẽ | Không |
| src/Vizora.Charts.WinForms | ChartControl, GdiCanvas, đo chữ, chuyển đổi input và DPI | Core |
| src/Vizora.Charts.Wpf | ChartControl, WpfCanvas, binding, đo chữ, input | Core |
| samples/Vizora.Charts.Samples.Shared | Bộ dữ liệu, cấu hình mẫu, series mở rộng | Core |
| samples/Vizora.Charts.Samples.WinForms và .Wpf | Hai ứng dụng chạy cùng danh mục ví dụ | UI tương ứng và Samples.Shared |
| tests/Vizora.Charts.Core.Tests | Kiểm tra thuật toán và lệnh vẽ bằng canvas ghi lệnh | Core |
| tests/Vizora.Charts.Windows.Tests | Kiểm thử hai control trên Windows, luồng STA | Cả hai UI |

Trong Core tổ chức thư mục theo trách nhiệm Data, Axes, Layout, Series, Drawing, Interaction, Styling. Giữ các thuật toán nội bộ ở mức internal. Chỉ công khai các kiểu cần cho ứng dụng và extension. Tách package mới khi có nhu cầu triển khai độc lập.

## 3. Mô hình và luồng xử lý

**ChartModel** chứa title, axes, series, legend và theme. Một series biểu diễn một chuỗi dữ liệu. Loại series quyết định cách biểu diễn, ví dụ ColumnSeries và LineSeries có thể cùng nằm trên một vùng vẽ. Mỗi control giữ riêng kích thước, viewport, hover, selection và cache. Việc resize một control không làm thay đổi control khác dùng chung model.

1. Nhận dữ liệu qua danh sách điểm hoặc mapper kiểu mạnh từ IEnumerable<T>. Hỗ trợ category, số, DateTime và giá trị Y có thể thiếu. Đọc nguồn một lần mỗi lần cập nhật và dựng snapshot để các lượt tính toán dùng cùng dữ liệu.
2. Kiểm tra tương thích giữa series và hệ tọa độ. Gom nhóm cột, tính giá trị cộng dồn dương và âm riêng trước khi lấy miền trục. Dùng khóa trục để ghép series với đúng scale.
3. Tính domain, tick và định dạng nhãn. Đo chữ theo font, culture và DPI thực tế. Trừ vùng title, legend và axes để có plot rectangle. Giới hạn số lượt đo lại khi nhãn dài.
4. Chiếu dữ liệu sang tọa độ logic DIP. Mỗi series tạo hình học và thông tin truy ngược về điểm gốc. Dùng cùng hình học cho vẽ và hit-test để tooltip bám đúng điểm.
5. Vẽ theo lớp nền, lưới, series trong vùng clip, trục, nhãn, chú giải và lớp tương tác. Khi chỉ đổi hover, dùng lại layout và hình học.
6. Chuyển sự kiện chuột và bàn phím thành thao tác chung. Zoom và pan thay đổi viewport. Control chịu trách nhiệm focus, capture, tooltip và yêu cầu vẽ lại.

### Quy ước dữ liệu cần kiểm thử

- Dữ liệu rỗng hiển thị trạng thái trống. Miền có một giá trị được mở rộng để tránh chia cho 0. Giá trị thiếu hoặc không hữu hạn ngắt đường mặc định.
- Cột dùng mốc 0 khi tự tính miền. Stacked tính riêng hai phía mốc 0. Với 100% stacked, chuẩn hóa riêng từng phía, nhóm toàn 0 không tạo NaN.
- Pie và Doughnut dùng chung phép tính góc. Giá trị âm báo lỗi xác thực có tên series, tổng bằng 0 hiển thị trạng thái trống.
- Bản đầu có một vùng vẽ. Chặn ghép Pie với trục Cartesian và báo lý do rõ ràng. Radar dùng hệ tọa độ riêng khi triển khai.
- Cập nhật model trên UI thread. Với tải nền, chuẩn bị snapshot rồi gán trên UI thread. Gom thay đổi bằng BeginUpdate/EndUpdate. Hủy đăng ký nguồn cũ khi đổi model, dispose hoặc tháo control, đăng ký lại đúng một lần khi gắn lại.

## 4. Thiết kế để mở rộng và override

| Nhu cầu | Cách thực hiện dự kiến |
|---|---|
| Đổi màu, font, nét, marker | Ưu tiên cấu hình điểm, kế đến series, theme biểu đồ, mặc định thư viện |
| Đổi nhãn trục, tooltip, nhãn dữ liệu | Delegate formatter nhận giá trị, culture và ngữ cảnh điểm |
| Bo góc cột hoặc đánh dấu điểm vượt ngưỡng | Kế thừa ColumnSeries hoặc LineSeries và override CreateBarGeometry hoặc DrawMarker |
| Thay thuật toán chia vạch | Cung cấp ITickProvider cho từng axis |
| Thêm kiểu biểu đồ Cartesian | Kế thừa CartesianSeriesBase, khai báo miền dữ liệu, tạo hình học, vẽ và hit-test |
| Thêm cách vẽ hoặc hệ tọa độ mới | Triển khai IChartCanvas hoặc IPlotLayout và series tương thích |

ChartEngine điều phối thứ tự xử lý cố định. Series tự cung cấp hành vi qua đa hình, tránh switch toàn cục trên ChartType. Chỉ mở protected virtual tại các điểm tùy biến có hợp đồng rõ. Dùng composition cho formatter, theme và tick provider. Không truyền Graphics, Pen của GDI+, Brush của WPF hoặc control vào API Core.

Ví dụ API dự kiến, chưa phải mã đã biên dịch

~~~csharp
var model = new ChartModel { Title = "Doanh thu theo tháng" };
model.Series.Add(new ColumnSeries {
    Name = "Thực hiện",
    Items = ChartData.Map(rows, r => r.Month, r => r.Actual)
});
model.Series.Add(new LineSeries {
    Name = "Kế hoạch",
    Items = ChartData.Map(rows, r => r.Month, r => r.Target)
});
chartControl.Model = model;
~~~

Ví dụ override dùng chung cho hai nền tảng

~~~csharp
public sealed class RoundedColumnSeries : ColumnSeries
{
    protected override BarGeometry CreateBarGeometry(BarContext bar)
        => BarGeometry.RoundedRectangle(bar.Bounds, radius: 4);
}
~~~

BarGeometry cung cấp hình dạng dùng chung cho cả vẽ và hit-test. Kiểm tra góc bo với cột âm và cột rất nhỏ. Dùng một dự án mẫu ngoài Core để kiểm chứng quyền truy cập API trước khi chốt phiên bản.

## 5. Tích hợp UI

- **WinForms** dùng Control, OnPaint, double buffering, Invalidate và sự kiện .NET. Model là property công khai. Chuyển tọa độ pixel sang DIP đúng một lần, giải phóng tài nguyên GDI+ do control tạo.
- **WPF** dùng FrameworkElement, OnRender và DrawingContext. Model là DependencyProperty để binding từ ViewModel. Dùng InvalidateVisual khi model thay đổi. Không tạo một UIElement cho từng điểm.
- **Hợp đồng vẽ** gồm đường, polyline, path với cung tròn, rectangle, ellipse, text, clip và phép đo chữ. Mỗi backend dùng chung quy tắc đo và vẽ của chính nó. So sánh bố cục và hành vi giữa hai nền tảng, lưu ảnh chuẩn riêng vì raster hóa chữ có thể khác.
- **Hiệu năng** phân biệt thay đổi dữ liệu, layout, style và hover. Cache theo phiên bản dữ liệu, viewport, kích thước, font và DPI. Chỉ thêm giảm mẫu hoặc chỉ mục không gian sau khi đo. Giữ liên kết về điểm gốc cho tooltip.

## 6. Lộ trình và điều kiện nghiệm thu

| Mốc | Phạm vi | Điều kiện qua mốc |
|---|---|---|
| 0. Xác nhận môi trường | Chốt target, máy build, dữ liệu thực tế, tạo solution và hai host | Hai ứng dụng mẫu build và hiển thị cùng một đường có nhãn tiếng Việt |
| 1. Bản chạy đầu tiên | Linear, Category, DateTime, Line, Column, trục, grid, legend, tooltip | Cùng model chạy trên hai UI, resize, đổi DPI và cập nhật dữ liệu đúng |
| 2. Kiểm chứng mở rộng | RoundedColumnSeries và một RangeBandSeries vẽ dải min–max trong Samples.Shared | Thêm cả hai bằng API công khai, không chỉnh Core hay control, hit-test đúng |
| 3. Biểu đồ Cartesian | Bar ngang, grouped, stacked, 100% stacked, Area, Scatter, Bubble, Combo Line + Column, trục Y phụ | Có mẫu và test cho mỗi loại, gồm dữ liệu âm, thiếu, trục kép và nhãn dài |
| 4. Biểu đồ tròn | Pie, Doughnut, nhãn tỷ lệ, chọn lát cắt | Tooltip và hit-test đúng tại biên góc và lỗ giữa, xử lý tổng 0 |
| 5. Phát hành 1.0 | Zoom/pan Cartesian, reset, selection, theme, keyboard, tài liệu, đóng gói | Cài package vào hai app sạch, chạy bộ test và kiểm tra hiệu năng |
| Sau 1.0 | Spline, Step, Waterfall, Radar, Gauge, Candlestick, Heatmap, xuất ảnh | Ưu tiên theo nhu cầu ứng dụng thực tế |

### Kiểm thử trước phát hành

- Unit test phép chiếu và phép nghịch đảo, ticks, stack, group, góc, clip, hit-test và thứ tự ưu tiên style. Dùng dữ liệu cố định và culture vi-VN, en-US.
- Chạy cùng bộ mẫu ở 100%, 125%, 150% và 200% DPI trên cả hai host. Kiểm tra tên dài, font tiếng Việt, cửa sổ hẹp, đổi model và mở đóng nhiều lần.
- Đo Release với 1.000, 10.000 và 100.000 điểm Line, ghi thời gian layout, vẽ, hover, bộ nhớ và số GDI handles. Chốt ngưỡng trên máy chuẩn ở mốc 1. Theo dõi hồi quy qua từng bản.
- Đóng gói Vizora.Charts.Core, Vizora.Charts.WinForms, Vizora.Charts.Wpf đồng phiên bản. Mỗi gói UI khai báo phụ thuộc Core. Lưu danh sách API công khai, kiểm tra thay đổi phá vỡ tương thích, có changelog và hướng dẫn viết custom series.

**Ưu tiên triển khai** hoàn thành mốc 0–2 trước khi nhân rộng số loại biểu đồ. Nếu RangeBandSeries cần sửa engine, điều chỉnh hợp đồng mở rộng ngay khi API còn nhỏ.
