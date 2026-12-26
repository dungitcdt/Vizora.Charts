# Lịch sử thay đổi Vizora.Charts

## 1.25.0

- Thêm Vizora.Charts.Web cho Blazor Interactive Server và module D3.js để vẽ SVG từ JSON.
- Core hỗ trợ net48 và net8.0. Giữ phần xuất file dùng GDI+ trên net48.
- Thêm bộ sưu tập 64 mẫu web và kiểm thử trình duyệt.

## 1.24.0

- Thêm NumberFormat, DateFormat, ScaledNumberFormat và ScaleColumns vào ChartModel, Designer và XML.
- Cho phép chia số theo tên cột gốc khi binding và Pivot, hoặc tên chuỗi khi nhập dữ liệu trực tiếp.
- Mặc định số thường dùng N1, ngày dùng d và số sau khi chia dùng N2. Mẫu theo giờ có thể đặt DateFormat thành HH:mm.

## 1.23.0

- Căn theo pixel trên WinForms và WPF với ba chế độ None, Auto và Always. Mặc định dùng Auto.
- Lưu cấu hình trong XML, hỗ trợ Designer và tab Hiệu ứng trên cả hai demo.
- Kiểm thử màu tại cạnh cột, ô chú thích và đường trục trên năm mức DPI.

## 1.22.0

- Bổ sung Range Area, Histogram, Pareto và Bullet trên các loại chuỗi hiện có.
- Xuất SVG và PDF vector, liên kết lựa chọn giữa biểu đồ và lọc khoảng theo chỉ số.
- Hai demo có 64 mẫu, tìm kiếm không dấu và cây danh mục theo loại biểu đồ hoặc tính năng.

## 1.21.0

- Nhãn dữ liệu cho Line, Area, Column, Bar và Scatter. Đổi màu điểm bằng ngưỡng hoặc PointColorProvider.
- Bật tắt chuỗi qua chú thích, tooltip chung theo X và đường dóng.
- Cấu hình trục X và tối đa bốn trục Y, đường chỉ tiêu, đường thống kê và dải màu.
- Bảng dữ liệu phân trang, drilldown và drill-through. Bổ sung bốn mẫu cho WinForms và WPF.

## 1.20.0

- Thêm LabelStyleProvider trên SeriesBase để đổi màu chữ và nền theo từng nhãn dữ liệu. Demo Waterfall minh họa màu theo khoản tăng và giảm.

- Thêm YAxisMinimumProvider để đặt Min độc lập cho từng trục Y. Có thể kết hợp với YAxisMaximumProvider.

## 1.19.0

- Thêm YAxisMaximumProvider để tùy chỉnh Max của từng trục Y trái và phải.

- Thêm XAxisLabelMaxLength để giới hạn ký tự nhãn trục X và giữ nguyên tên trong tooltip.

- Thêm NumericScaleUnit và SecondaryNumericScaleUnit trên ChartModel, hỗ trợ định dạng giá trị, Designer và XML trong WinForms và WPF.

## 1.18.0

- Thêm Aurora, Lagoon, Terra, Sorbet, Nordic và Neon cho Designer WinForms và WPF. Dùng ChartPalette.All để liệt kê và ApplyTo để áp dụng màu bằng C#.

## 1.17.0

- Pivot trên DataSource tạo chuỗi theo nhóm, hỗ trợ Sum, Average, Min, Max, Count và tùy chọn thay giá trị thiếu bằng 0. Bổ sung Designer, XML và demo chỉnh bảng trực tiếp trên WinForms và WPF.

## 1.16.0

- Liên kết nhiều chuỗi với một nguồn dữ liệu trên ChartModel hoặc control WinForms, WPF. Hỗ trợ thông báo thay đổi, ánh xạ trường qua Designer và XML, cùng mẫu chỉnh bảng doanh thu trực tiếp.

## 1.15.0 · 18/12/2026

- Thêm Range Bar và Range Column trên BarSeries và ColumnSeries với ChartPoint.Range, nhãn hai đầu hoặc độ chênh, animation, XML và hai mẫu WinForms, WPF.

## 1.14.0 · 18/12/2026

- Bổ sung viền và bo góc cột, cổ phễu và Pyramid, góc quét và tách lát Pie/Doughnut, thanh OHLC, lưới tròn và kiểu điểm Radar.
- Cập nhật Designer, XML, PropertyGrid và thêm tám mẫu WinForms, WPF.

## 1.13.0 · 18/12/2026

- Bổ sung đường cong, đường bậc thang, kiểu nét và điểm cho Line và Area. Area hỗ trợ xếp chồng theo giá trị và phần trăm.
- Thêm PropertyGrid chỉnh trực tiếp từng chuỗi hoặc nhiều chuỗi và năm mẫu mới cho WinForms, WPF.

## 1.12.0 · 18/12/2026

- Thêm Funnel với tỷ lệ chuyển đổi qua từng giai đoạn, tùy chỉnh màu và nhãn, hỗ trợ Designer, XML, animation và demo WinForms, WPF.

## 1.11.0 · 18/12/2026

- Thêm Waterfall với số dư đầu kỳ, biến động tăng giảm, tổng phụ và tổng cuối kỳ tự tính. Hỗ trợ tùy chỉnh trong Designer, lưu XML và demo dòng tiền cho WinForms và WPF.

## 1.10.1 · 18/12/2026

- Sửa cách xếp ô Treemap theo hàng ngang và cột dọc. Cả ba bố cục sắp xếp giảm dần trong từng nhóm, hỗ trợ dải tên nhóm và drilldown từ tiêu đề.

## 1.10.0 · 18/12/2026

- Treemap có ba bố cục Squarified, Horizontal và Vertical. Hỗ trợ đi sâu từng cấp bằng chuột và bàn phím trên cả ba kiểu. Designer và XML lưu bố cục và tùy chọn drilldown.

## 1.9.0 · 18/12/2026

- Thêm TreeMapSeries cho dữ liệu phẳng và phân cấp, tùy chỉnh ô và nhãn trong Designer, hỗ trợ XML và demo WinForms, WPF.

## 1.8.0 · 18/12/2026

- Thêm HeatMapSeries, nhãn giá trị, thang màu tự động hoặc cố định, chuyển màu khi cập nhật dữ liệu, Designer, XML và mẫu cho WinForms, WPF.

## 1.7.0 · 18/12/2026

- Thêm SankeySeries với các luồng nhiều tầng, chọn nút và dải, animation, Designer, XML và mẫu trên WinForms, WPF.

## 1.6.0 · 17/12/2026

- Thêm ShowDesigner() cho WinForms và WPF. Hai demo mở hộp thoại từ menu chuột phải, xem trước và giữ thiết kế khi đổi dữ liệu.
- Thêm ChartXml.Serialize, Deserialize và Apply để lưu thiết kế độc lập hoặc kèm dữ liệu.

## 1.5.0 · 17/12/2026

- Thêm CandlestickSeries với giá OHLC và GaugeSeries kế thừa PieSeries với các vòng đồng tâm.
- Cho phép đặt nhãn Pie và Doughnut bên ngoài, bật hoặc tắt đường nối. Cập nhật cả hai demo WinForms và WPF.

## 1.4.0 · 17/12/2026

- Thêm RadarSeries và ChartModel.RadarMaximum cho biểu đồ nhiều tiêu chí. Hỗ trợ tô vùng, marker, legend, animation và chọn điểm bằng chuột hoặc bàn phím.
- Thêm mẫu Radar so sánh năng lực của hai nhóm trên cả WinForms và WPF.

## 1.3.1 · 17/12/2026

- Legend và nhãn trục X, Y, Y phụ mặc định kế thừa font của chart trên WinForms và WPF. Thêm ChartLegend.ResetFont() để bỏ các tùy chỉnh font riêng.

## 1.3.0 · 17/12/2026

- Thêm ChartLegend dùng chung cho WinForms và WPF, hỗ trợ ẩn hiện, bốn vị trí, font, màu chữ và override DrawMarker hoặc DrawItem.
- Hai demo có thanh tùy chỉnh chú thích và ví dụ DemoLegend. Pie và Doughnut cho phép chọn lát từ cả bảng tự động lẫn chú thích gọn.

## 1.2.0 · 17/12/2026

- Đổi tên solution, project, assembly, namespace, gói NuGet và hai ứng dụng mẫu sang Vizora.Charts. Ứng dụng dùng tên cũ cần cập nhật tham chiếu và build lại.

- WinForms và WPF có hiệu ứng khi hiện dữ liệu lần đầu và khi cập nhật. Thêm AnimationEnabled, InitialAnimationDuration, UpdateAnimationDuration, IsAnimating và ReplayAnimation().
- Hai demo mở ở Column + Line, có nút Phát lại, ô Chuyển động và tùy chọn Rê chuột riêng.
- WinForms xử lý góc bo dưới một pixel để tránh lỗi GraphicsPath.AddArc ở các khung hình đầu tiên. Bổ sung kiểm thử GDI+ cho 25 chế độ.
- Các thành viên public và protected của 1.1.0 được giữ lại trong namespace mới.

## 1.1.0 · 17/12/2026

- Thêm hiệu ứng khi rê chuột vào điểm, thanh, cột, vùng dữ liệu và lát Pie hoặc Doughnut. Rê lên dòng trong bảng cũng làm nổi lát tương ứng.
- Hai control có HoverAnimationEnabled và HoverDuration. Hai thuộc tính này hỗ trợ binding trên WPF. Demo có ô Hiệu ứng để bật hoặc tắt ngay.
- WinForms giữ ảnh nền theo kích thước và DPI. WPF dùng DrawingGroup cho lớp hiệu ứng. Bộ đếm thời gian chỉ chạy khi chuyển trạng thái. Vùng nhận chuột, tỷ lệ và lựa chọn giữ nguyên.
- Ba gói NuGet cùng phiên bản 1.1.0. Không xóa chữ ký public hoặc protected của 1.0.0.

## 1.0.0 · 17/12/2026

Bản đóng gói đầu tiên cho net48. Core dùng chung cho hai control WinForms và WPF.

- Line, Column, Bar, Area, Scatter, Bubble, nhóm, xếp chồng, tỷ lệ 100%, trục Y phụ, Pie và Doughnut. Dải min–max và cột bo góc là ví dụ mở rộng trong Samples.Shared.
- Zoom, pan, reset cho Cartesian. Chọn điểm, cột, vùng, lát và duyệt bằng bàn phím. Trạng thái vùng nhìn và phần tử đã chọn thuộc từng control.
- Theme sáng và tối, bảng màu tùy chỉnh, 25 mẫu dùng cùng nguồn dữ liệu trên hai nền tảng.
- Giảm mẫu Line theo cột hiển thị. Vẽ lại theo vùng nhìn, dùng lại thông tin trục X khi model và chiều rộng không đổi. Rê chuột chỉ truy vấn vùng đã đăng ký.
- Thêm ba gói NuGet cục bộ và hai ứng dụng kiểm tra cài đặt. Danh sách chữ ký public/protected nằm trong PublicAPI.txt.

### Khi nâng cấp từ bản thử nghiệm mốc 4

Không thấy chữ ký bị xóa khi so sánh với các DLL mốc 4 trên máy phát triển. Control nhận tiêu điểm và xử lý phím điều hướng khi có tiêu điểm. Ứng dụng đang nghe SelectionChanged cần kiểm tra cả SelectedPoint và SelectedSlice. Nếu tự triển khai canvas, thêm IClipCanvas để hỗ trợ cắt vùng vẽ khi zoom. Khi thay đổi nội dung mảng Items tại chỗ, gọi ChartModel.Refresh() để xóa dữ liệu đã lưu cho lần vẽ trước.
