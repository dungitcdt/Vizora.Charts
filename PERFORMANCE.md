# Đo hiệu năng Line · Vizora.Charts 1.0.0

Môi trường Windows, .NET Framework 4.8, build Release, kích thước logic 920 × 440 DIP. Dữ liệu là một đường sin có xu hướng tăng, tắt marker. Mỗi lượt làm nóng 200 điểm trước khi thử 1.000, 10.000 và 100.000 điểm. Số liệu dưới đây là một lượt trên máy phát triển trước và sau thay đổi. Xem artifacts/benchmark.csv để biết lượt gần nhất ở thư mục phát hành.

| Số điểm | WinForms trước (ms) | WinForms sau (ms) | WPF trước (ms) | WPF sau (ms) |
|---:|---:|---:|---:|---:|
| 1.000 | 33,41 | 18,04 | 93,01 | 25,48 |
| 10.000 | 247,57 | 26,94 | 820,46 | 44,64 |
| 100.000 | 2.000,32 | 64,13 | 9.658,28 | 81,21 |

Core xử lý 100.000 điểm trong 34,62 ms ở lượt sau. Truy vấn hover trung bình 54,71 µs so với 2.430,62 µs trước đó. Chênh lệch bộ nhớ managed của lượt 100.000 điểm là 17,83 MiB so với 107,13 MiB. Số đối tượng GDI tăng 2 trong cả hai lượt. Một lượt đo không chứng minh ứng dụng không rò rỉ tài nguyên.

## Cách đọc

- core_ms đo ChartRenderer.Draw với canvas ghi lệnh, bao gồm tính trục, bố trí, hình học và đăng ký vùng chuột. Không cộng số này vào hai cột thời gian UI.
- winforms_ms và wpf_ms gồm bố trí và kết xuất ảnh bằng DrawToBitmap và RenderTargetBitmap. WinForms dùng DPI của môi trường, WPF dùng ảnh đích 96 DPI. Không suy ra tốc độ khung hình trên màn hình thật từ phép đo này.
- hover_us là trung bình 1.000 lần gọi HitTest. managed_delta_mb là chênh lệch GC.GetTotalMemory(true) tính theo MiB trong tiến trình thử, không phải bộ nhớ đỉnh. gdi_delta là chênh lệch số đối tượng GDI từ GetGuiResources.
- Dùng cùng máy, cùng DPI, đóng ứng dụng nặng trước khi so sánh. Nếu thời gian tăng đáng kể, chạy lại ít nhất 5 lượt và so trung vị. Chưa có ngưỡng nghiệm thu cố định từ mốc 1.
- Bộ thử --dpi dùng bitmap WinForms có DPI đích và WPF SetRootDpi. Đây là kiểm tra kết xuất ngoài màn hình. Di chuyển cửa sổ vật lý giữa hai màn hình là bài kiểm tra riêng.
