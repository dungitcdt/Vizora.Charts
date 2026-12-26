# Vizora.Charts

**English** · [Tiếng Việt](README.vi.md) · [WinForms](#winforms) · [WPF](#wpf) · [Chart gallery](#chart-gallery) · [Animation](#animation) · [MIT license](LICENSE)

Build charts for **WinForms and WPF on .NET Framework 4.8** and **the web on .NET 8 with D3.js**. Share models, data binding, formatting and custom series across all three platforms.

![Monthly sales in blue columns with a green target line, rendered by the WinForms control](docs/images/winforms-sales.png)

The chart above compares six months of sales against a target. [Create the model](#create-the-model) once, then display it in either framework.

| What you want to show | Series to use |
| --- | --- |
| Trends, targets, and gaps | `LineSeries`, `AreaSeries` |
| Comparisons and composition | `ColumnSeries`, `BarSeries` with grouped, stacked, or 100% stacked values |
| Relationships between values | `ScatterSeries`, `BubbleSeries` |
| Profiles across a common scale | `RadarSeries` |
| Daily price ranges | `CandlestickSeries` |
| Multiple values on a shared scale | `GaugeSeries` |
| Weighted flows between stages | `SankeySeries` |
| Values across a grid of categories | `HeatMapSeries` |
| Relative sizes in a hierarchy | `TreeMapSeries` |
| Shares of a total | `PieSeries`, `DoughnutSeries` |

## Web with D3.js

Run the [web gallery](samples/Vizora.Charts.Samples.Web) with the .NET 8 SDK and runtime. Open [localhost:5247](http://127.0.0.1:5247/) to explore 64 samples. The D3 module is bundled locally. Running the demo requires no Node.js or CDN.

```powershell
dotnet run --project samples/Vizora.Charts.Samples.Web -- --urls http://127.0.0.1:5247
```

### Angular 21

Run the [Angular 21 demo and TypeScript library](web/README.md) with `cd web`, `npm ci` and `npm start`. The browser gallery includes 16 base charts and 31 examples of variants, analysis, data binding and interactions.

### Blazor Interactive Server

Reference [Vizora.Charts.Web](src/Vizora.Charts.Web) from an ASP.NET Core application with static files and interactive server components enabled. See [Program.cs](samples/Vizora.Charts.Samples.Web/Program.cs) for registration. Create the model inside the interactive component. Use one instance per user.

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

The component observes model changes and container resizing. Click to select or drill down, drag to pan, hold Shift while scrolling to zoom, and press Home to reset. The control also supports `PointSelected`, `Execute(ChartCommand)`, and `DownloadSvgAsync()`. The server computes layout and hit tests. D3 animates each series on entry (1 second) and interpolates compatible geometry on updates (720 ms). Set `Animate="false"` to disable motion. Automatic playback respects the browser's reduced-motion setting. Use `ReplayAsync()` or the standalone module's `replay(host)` for an explicit replay. SVG downloads always capture the final state. Text measurement is approximate, so wrapping can differ from desktop. The desktop designer and `ChartExport.Pdf` remain specific to .NET Framework 4.8.

### Plain HTML or MVC

Return `Results.Ok(ChartFrame.Create(model, width, height))` from a Minimal API endpoint using ASP.NET Core's default camel-case JSON. The demo provides the following working endpoint. This standalone mode renders a snapshot. Fetch and render again on data changes. Use Blazor for interactive hit testing.

```html
<div id="sales" style="height:400px"></div>
<script type="module">
    import { render, download } from "./_content/Vizora.Charts.Web/vizora.js";
    const response = await fetch("/api/charts/2?width=960&height=400");
    if (!response.ok) throw new Error("Chart request failed");
    render(document.querySelector("#sales"), await response.json());
</script>
```

See [browser tests and D3 build instructions](tools/web/README.md).

## Try the demos

On Windows, install the .NET Framework 4.8 Developer Pack and the .NET 8 SDK or newer with the .NET 8 runtime. In Visual Studio, select the **.NET desktop development** workload. Open [Vizora.Charts.sln](Vizora.Charts.sln) and choose either sample as the startup project, or run these commands from PowerShell.

```powershell
git clone https://github.com/dungitcdt/Vizora.Charts.git
cd Vizora.Charts
dotnet build Vizora.Charts.sln -c Release

# Choose either demo
.\samples\Vizora.Charts.Samples.WinForms\bin\Release\net48\Vizora.Charts.Samples.WinForms.exe
.\samples\Vizora.Charts.Samples.Wpf\bin\Release\net48\Vizora.Charts.Samples.Wpf.exe
```

Both demos open with **Column + Line**. Browse 64 samples in the sidebar. **Biểu đồ** groups 53 examples by chart type. **Tính năng** groups 11 examples by feature, including data binding and interactions. Press **Ctrl+F** to search both tabs, even without Vietnamese accents. Press **Enter** to open the first match or **Esc** to clear the search.

Use **Xem trước** for the full preview, **Thuộc tính** to edit series properties, **Chú thích** for the legend, and **Hiệu ứng** for animation. The demo controls and some built-in chart labels are in Vietnamese.

| Demo control | Action |
| --- | --- |
| **Phát lại** | Replay the entrance animation |
| **Đổi dữ liệu** | Generate new values and animate the change |
| **Chuyển động** | Toggle entrance and data animations |
| **Rê chuột** | Toggle hover highlights |
| **Tối** | Switch between light and dark themes |

![Columns growing, a target line drawing from left to right, and doughnut slices sweeping into view](Motion.gif)

## Pixel snapping (1.23)

In either demo, open **Hiệu ứng → Pixel Snapping**. Try grouped columns at 125% scaling and compare the straight edges of bars and legend swatches. The runtime designer and XML store the setting on the model. Controls sharing that model also share the setting.

```csharp
chart.PixelSnapping = PixelSnappingMode.Auto;
```

- **Auto** (default) aligns stationary edges and axis-aligned strokes to physical pixels. Moving edges snap when animation ends.
- **None** keeps the original rendering.
- **Always** snaps eligible edges on every frame. Slow movement may advance in single-pixel steps.

Text, curves, hit testing and vector export retain their original coordinates. Run the test executable with `--pixels` to check both raster backends at 100%, 125%, 150%, 175% and 200%.

## Analysis and export (1.22)

[See all seven new examples in motion](#vizora-122)

Find **Range Area** under Area, **Histogram** under Column, **Pareto** under Kết hợp, and **Bullet** under Bar. Use separate charts for each example. Range Area accepts `ChartPoint.Range` or bound `LowMember` and `YMember` fields without stacking. Histogram uses equal-width bins and includes the maximum in the last bin. Pareto groups repeated categories before sorting. Bullet uses one target per unstacked bar series. Add `StripLines` for performance bands.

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

In **Tính năng → Tương tác**, choose **Biểu đồ liên kết** and select a quarter, or **Chọn khoảng thời gian** and move both sliders. Keep a `ChartLink` alive for the lifetime of its source control and dispose it on close. Its callback receives the detail model and the selected point, or null when cleared. `ChartRangeSelector.Select(start, end)` applies an inclusive zero-based window to aligned, unbound Items. Use `Reset()` to restore the snapshot and recreate the selector after replacing data.

Right-click the main chart to export its current model at 1200 × 720 DIP by default. Both formats outline text to preserve glyph shapes. Text is not searchable. Zoom, hover and adjacent controls are excluded. Run the test executable with `--vector-preview` to generate all 64 pairs under `artifacts/vector`.

## Chart language and custom text

WinForms and WPF use English by default. Set the UI language on each model before opening its designer. Vietnamese language tags such as `vi` and `vi-VN` select Vietnamese. Other tags fall back to English.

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

`Back` overrides both navigation buttons unless you set `TreeMapBack` separately. Overrides survive language changes until you call `Reset(key)`. Choose a built-in key from [ChartTextKey](src/Vizora.Charts.Core/ChartTextKey.cs). Application-defined keys are independent. `GetCustomText` returns the key when no value is set. Pass `null` to `SetCustomText` to remove a value.

These settings belong to the host application. Applying XML preserves them, while deserializing a new model starts in English. User titles, series names, data, number formats and dates remain independent. Pass `model.Localization` to the histogram or Pareto overload when generating localized series names.

## Runtime chart designer

Right-click the chart in either demo and choose **Thiết kế...**. Edit the title, theme, legend and series in the live preview. **XML...** opens the editable XML. Use **Sao chép** to copy it or paste a saved design and choose **Xem trước**. **Áp dụng** applies the XML to the chart. **Hủy** discards the draft.

~~~csharp
// Both WinForms and WPF expose this method on ChartControl.
string? xml = chart.ShowDesigner();
if (xml != null)
{
    System.IO.File.WriteAllText("design.xml", xml);
}
~~~

By default the designer leaves data out. Apply a design to an existing model with the same series types in the same order. The current data, custom renderers and formatters stay in place.

~~~csharp
string design = ChartXml.Serialize(model, includeData: false);
ChartXml.Apply(model, design);

// Include data to recreate a standalone chart with built-in series.
string snapshot = ChartXml.Serialize(model, includeData: true);
ChartModel restored = ChartXml.Deserialize(snapshot);
~~~

Check **Kèm dữ liệu** before opening the XML editor to include points. Applying that XML replaces the points. XML stores model settings and optional data. Custom drawing code, delegates and control properties such as the host font are supplied by the application. For custom series such as the demo's RoundedColumnSeries, use `Apply` with existing instances.

## Reporting and exploration

Open **Tính năng** in either demo. Choose **Nhãn · tô màu theo số** for signed labels, **Tooltip · đường dóng** to compare channels, **Trục Y · chỉ tiêu** for targets, or **Drilldown · doanh thu** for an annual report.

```csharp
var model = new ChartModel { SharedTooltip = true, Crosshair = true, ShowDataTable = true };
model.Legend.Interactive = true;
var sales = new ColumnSeries
{
    Name = "Net sales",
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
model.AxisY.Title = "Net sales (thousands)";
model.ConstantLines.Add(new ConstantLine { Value = 75, Text = "Target {value}" });
model.StripLines.Add(new StripLine { Start = 75, End = 100, Color = 0x079B83 });
```

- Use `DataLabel` for ordinary columns, bars, lines, areas, scatter and bubbles. Position, angle, padding, corner radius, number format, text and background colors are editable. Labels that collide are skipped unless `AllowOverlap` is enabled. Range bars retain their separate `RangeLabels` option. Conditional colors apply to individual shapes and markers. A non-null provider result takes precedence over the threshold.
- Click a legend entry to toggle a series. One stays visible. Click the page counter in the table to cycle through overflow rows and columns. The shared tooltip uses the nearest rendered X group.
- Use `AxisX` for label rotation, wrapping, spacing and direction. Vertical charts support `AxisY` through `AxisY4` via `ValueAxis.Primary`, `Secondary`, `Third` and `Fourth`. Explicit bounds take precedence over provider results. Use positive data for logarithmic axes. The statistical lines support average, median, min and max of raw Y values on visible series. Set `StripLine.OnXAxis` to shade an X range using zero-based category positions or numeric X values.
- In the Designer, use the overview to add lines or bands, then edit or remove them on their own pages. Design settings persist in XML. Assign callback functions and events again when creating a new model from XML.

Double-click a point or select it and press Enter. Return a child level to drill down. Returning null at a leaf raises `DrillThrough`. Use the back button or Backspace to return. The root series and their data source remain intact.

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
        Name = "Channels",
        Items = new[] { new ChartPoint("Store", amount * .6), new ChartPoint("Web", amount * .4) }
    });
};
model.DrillThrough += info => System.Diagnostics.Debug.WriteLine(info.Tooltip);
```

## Series label colors

Style negative labels on a Waterfall series with `ShowValues = true`.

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

Use `label.Series`, `label.Point` and `label.Text` to inspect the series, raw data point and formatted label. Colors use 0xRRGGBB. Omit either color to keep its default or return `null` to keep both. The provider styles existing data labels only. Axis labels, legends and tooltips stay unchanged. Assign the callback again after XML deserialization.

## Grouped columns on one axis

Select **Column · 4 chuỗi, Y trái** in either demo to compare four branches over six months. All 24 columns use the left Y axis with `Stacking = StackMode.None`. Hover over any column to see its branch, month and revenue.

## Y-axis limits

Set the left range to 20–150 million and leave the right axis automatic.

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

Each callback receives the axis side (`YAxisSide.Left` or `YAxisSide.Right`) and its automatic bound before display scaling. Set either callback independently. Returning `null` or a non-finite value keeps that bound automatic. On a percentage axis, 100 means 100%. If Min ≥ Max, both bounds on that axis revert to automatic. Drawing is clipped to the range. Assign callbacks in code after XML deserialization.

## X-axis label length

Set `model.XAxisLabelMaxLength = 9;` to show “Nông thủy sản Đồng Tháp” as “Nông thủy...”. The limit applies after label formatting and excludes the three dots. Tooltips keep the full label. The default of 0 only fits labels to available space.

## Numeric display units

### Number and date formats (1.24)

Set the following properties on `ChartModel` or edit them in the designer under **Tổng quan → Định dạng và đơn vị**. XML stores all four settings. Formats follow the current .NET culture.

```csharp
model.NumberFormat = "N1";
model.DateFormat = "d";
model.ScaledNumberFormat = "N2";
model.ScaleColumns = "*";
model.HideZeroValues = false;
```

Set `model.HideZeroValues = true` to hide exact zero data values before scaling or rounding. Axis ticks and source data stay unchanged.

For example, set `model.NumericScaleUnit = BravoNumericScaleUnitEnum.Million` and `model.ScaleColumns = "Revenue,Profit"` to divide just those two measures by one million for display. Match the original `YMember` even after pivoting. Series without a Y field use `Name`. Names are case-insensitive and separated by commas or semicolons. An empty list disables scaling.

Mixed axes display raw ticks. Labels, tooltips and table cells use the scale of their series. Use `model.FormatSeriesValue(value, series)` in custom series. Delegate formatters and explicit data label formats take priority. Set `DateFormat` to `HH:mm` for intraday labels.

### Scale units

Set the unit on the shared chart model in WinForms or WPF. For example, display 2,500,000 as 2.5 million while keeping the secondary axis in its original units.

```csharp
model.NumericScaleUnit = BravoNumericScaleUnitEnum.Million;
model.SecondaryNumericScaleUnit = BravoNumericScaleUnitEnum.None;
model.ValueFormatter = value => value.ToString("0.##") + " M";
```

The default is `None`. A null secondary unit inherits the chart unit. Axis ticks, value labels and tooltips use the scaled number before calling the formatter. Remove any manual division from existing formatters. Data, X coordinates, bubble sizes and calculated percentages keep their original values. Use `model.FormatValue(rawValue)` in custom drawing. Designer and XML preserve the units. Set formatter delegates in code.

## Color palettes

Open **Thiết kế... → Tổng quan → Bảng màu chuỗi** in either demo. The six new palettes below join Classic, Ocean and Sunset. Try Neon on a dark background.

![Aurora, Lagoon, Terra, Sorbet, Nordic and Neon with RGB hex codes](docs/images/palettes.png)

Apply a palette after adding series to the model. Use `ChartPalette.All` to list all nine presets.

```csharp
ChartPalette.Aurora.ApplyTo(model);
```

## Chart gallery

All 31 examples below are available in both desktop demos. Select an image to view it at full size.

### Vizora 1.22

The seven new examples pair a WinForms still with a WPF animation. In **Linked Charts**, selecting a quarter on the left updates sales by channel on the right. In **Range Selector**, two sliders set the first and last visible months.

| Example | WinForms still | WPF animation |
| --- | --- | --- |
| **Range Area** | [![Daily lows and highs over two weeks](docs/images/range-area.png)](docs/images/range-area.png) | [![A temperature band changes with each forecast](docs/images/range-area.gif)](docs/images/range-area.gif) |
| **Histogram** | [![Processing times for 500 orders in eight bins](docs/images/histogram.png)](docs/images/histogram.png) | [![Order counts change across five-minute intervals](docs/images/histogram.gif)](docs/images/histogram.gif) |
| **Pareto** | [![Defect counts and cumulative percentage](docs/images/pareto.png)](docs/images/pareto.png) | [![Sorted bars and the cumulative line update together](docs/images/pareto.gif)](docs/images/pareto.gif) |
| **Bullet Chart** | [![Four branches compared with a 100% target](docs/images/bullet.png)](docs/images/bullet.png) | [![Actual results move against fixed target markers](docs/images/bullet.gif)](docs/images/bullet.gif) |
| **SVG / PDF** | [![Monthly revenue chart used for both vector files](docs/images/vector-export.png)](docs/images/vector-export.png) | [![Revenue changes in the chart used for export](docs/images/vector-export.gif)](docs/images/vector-export.gif) |
| **Linked Charts** | [![Sales by channel for the second quarter](docs/images/linked-charts.png)](docs/images/linked-charts.png) | [![Selecting each quarter updates the channel breakdown](docs/images/linked-charts.gif)](docs/images/linked-charts.gif) |
| **Range Selector** | [![Monthly sales from January to December 2025](docs/images/range-selector.png)](docs/images/range-selector.png) | [![Two sliders narrow the three-year series to six months](docs/images/range-selector.gif)](docs/images/range-selector.gif) |

Open the monthly revenue chart as [SVG](docs/images/vector-export.svg) or [PDF](docs/images/vector-export.pdf). The GIF shows the chart animating in the app. Both exported files are static.

### More chart examples

| Chart | Still image | Entrance and data update |
| --- | --- | --- |
| **Radar** | [![Two teams compared across six skills](docs/images/radar.png)](docs/images/radar.png) | [![Animation of Radar](docs/images/radar.gif)](docs/images/radar.gif) |
| **Candlestick** | [![Daily opening, high, low and closing prices](docs/images/candlestick.png)](docs/images/candlestick.png) | [![Animation of Candlestick](docs/images/candlestick.gif)](docs/images/candlestick.gif) |
| **Multiple values gauge** | [![Three concentric rings at 30, 50 and 70 out of 100](docs/images/multiple-values-gauge.png)](docs/images/multiple-values-gauge.png) | [![Animation of Multiple values gauge](docs/images/multiple-values-gauge.gif)](docs/images/multiple-values-gauge.gif) |
| **Pie with outside labels** | [![Regional order shares with leader lines to small slices](docs/images/pie-outside.png)](docs/images/pie-outside.png) | [![Animation of Pie with outside labels](docs/images/pie-outside.gif)](docs/images/pie-outside.gif) |
| **Sankey** | [![Orders flowing through two warehouses](docs/images/sankey.png)](docs/images/sankey.png) | [![Flow widths change as orders update](docs/images/sankey.gif)](docs/images/sankey.gif) |
| **Heatmap** | [![Hourly orders by day](docs/images/heatmap.png)](docs/images/heatmap.png) | [![Cell colors change as orders update](docs/images/heatmap.gif)](docs/images/heatmap.gif) |
| **Funnel** | [![Sales funnel](docs/images/funnel.png)](docs/images/funnel.png) | [![Sales funnel · animation](docs/images/funnel.gif)](docs/images/funnel.gif) |
| **Waterfall** | [![Cash flow](docs/images/waterfall.png)](docs/images/waterfall.png) | [![Cash flow · animation](docs/images/waterfall.gif)](docs/images/waterfall.gif) |
| **Treemap** | [![Sales by product category](docs/images/treemap.png)](docs/images/treemap.png) | [![Tiles grow and adjust to updated sales](docs/images/treemap.gif)](docs/images/treemap.gif) |

In the Pie demo, enable **Nhãn ngoài** (outside labels) and **Đường nối** (leader lines). Clear **Đường nối** to keep the labels outside without connectors.

### Line and area styles in the demos

| Chart | Still image | Entrance and data update |
| --- | --- | --- |
| **Spline line** | [![Monthly orders by store and website](docs/images/line-spline.png)](docs/images/line-spline.png) | [![Entrance and update for Spline line](docs/images/line-spline.gif)](docs/images/line-spline.gif) |
| **Step line** | [![End-of-day inventory at two sales channels](docs/images/line-step.png)](docs/images/line-step.png) | [![Entrance and update for Step line](docs/images/line-step.gif)](docs/images/line-step.gif) |
| **Spline area** | [![Monthly store orders under a smooth curve](docs/images/area-spline.png)](docs/images/area-spline.png) | [![Entrance and update for Spline area](docs/images/area-spline.gif)](docs/images/area-spline.gif) |
| **Stacked area** | [![Order counts stacked by channel](docs/images/area-stacked.png)](docs/images/area-stacked.png) | [![Entrance and update for Stacked area](docs/images/area-stacked.gif)](docs/images/area-stacked.gif) |
| **100% stacked area** | [![Monthly share of orders by channel](docs/images/area-percent.png)](docs/images/area-percent.png) | [![Entrance and update for 100% stacked area](docs/images/area-percent.gif)](docs/images/area-percent.gif) |

### Columns, bars and funnels

| Chart | Still image | Entrance and data update |
| --- | --- | --- |
| **Rounded columns** | [![Regional revenue in rounded columns](docs/images/column-rounded.png)](docs/images/column-rounded.png) | [![Entrance and update for Rounded columns](docs/images/column-rounded.gif)](docs/images/column-rounded.gif) |
| **Outlined bars** | [![Regional revenue in horizontal bars with borders](docs/images/bar-border.png)](docs/images/bar-border.png) | [![Entrance and update for Outlined bars](docs/images/bar-border.gif)](docs/images/bar-border.gif) |
| **Range Bar** | [![Salary ranges by role](docs/images/range-bar.png)](docs/images/range-bar.png) | [![Data update · Salary ranges by role](docs/images/range-bar.gif)](docs/images/range-bar.gif) |
| **Range Column** | [![Daily low and high temperatures](docs/images/range-column.png)](docs/images/range-column.png) | [![Data update · Daily low and high temperatures](docs/images/range-column.gif)](docs/images/range-column.gif) |
| **Funnel with neck** | [![Sales stages with a narrow funnel neck](docs/images/funnel-neck.png)](docs/images/funnel-neck.png) | [![Entrance and update for Funnel with neck](docs/images/funnel-neck.gif)](docs/images/funnel-neck.gif) |
| **Pyramid** | [![Customer counts by membership tier](docs/images/pyramid.png)](docs/images/pyramid.png) | [![Entrance and update for Pyramid](docs/images/pyramid.gif)](docs/images/pyramid.gif) |

### Pie, doughnut, OHLC and radar

| Chart | Still image | Entrance and data update |
| --- | --- | --- |
| **Exploded pie** | [![Expense categories separated by gaps](docs/images/pie-exploded.png)](docs/images/pie-exploded.png) | [![Entrance and update for Exploded pie](docs/images/pie-exploded.gif)](docs/images/pie-exploded.gif) |
| **Half doughnut** | [![Revenue by channel in a semicircle](docs/images/doughnut-half.png)](docs/images/doughnut-half.png) | [![Entrance and update for Half doughnut](docs/images/doughnut-half.gif)](docs/images/doughnut-half.gif) |
| **OHLC bars** | [![Daily price range with opening and closing ticks](docs/images/ohlc.png)](docs/images/ohlc.png) | [![Entrance and update for OHLC bars](docs/images/ohlc.gif)](docs/images/ohlc.gif) |
| **Circular radar grid** | [![Two team profiles on a circular grid](docs/images/radar-circle.png)](docs/images/radar-circle.png) | [![Entrance and update for Circular radar grid](docs/images/radar-circle.gif)](docs/images/radar-circle.gif) |

## Add Vizora.Charts to your app

**From source**, reference [Core](src/Vizora.Charts.Core) and either [WinForms](src/Vizora.Charts.WinForms) or [WPF](src/Vizora.Charts.Wpf). The Core assembly exposes the `Vizora.Charts` namespace.

**From local NuGet packages**, run `.\release.ps1` in the repository root. The script builds and tests the solution and creates four packages in `artifacts\packages`. All three UI packages depend on Core. Run the matching command for your application, adjusting the project path.

```powershell
$feed = (Resolve-Path .\artifacts\packages).Path

# WinForms
dotnet add ..\SalesForms\SalesForms.csproj package Vizora.Charts.WinForms --version 1.25.0 --source $feed

# WPF
dotnet add ..\SalesDesktop\SalesDesktop.csproj package Vizora.Charts.Wpf --version 1.25.0 --source $feed
```

## Create the model

Add `SalesChart.cs` to your application. The first series draws the columns. The second draws a line over them.

```csharp
using Vizora.Charts;

public static class SalesChart
{
    public static ChartModel Create()
    {
        var model = new ChartModel { Title = "Monthly sales ($ thousands)" };
        model.Series.Add(new ColumnSeries
        {
            Name = "Sales",
            Items = Points(82, 108, 96, 132, 158, 147)
        });
        model.Series.Add(new LineSeries
        {
            Name = "Target",
            Items = Points(95, 105, 115, 125, 135, 145)
        });
        return model;
    }

    public static ChartPoint[] Points(params double[] values)
    {
        string[] months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun" };
        if (values.Length != months.Length)
            throw new System.ArgumentException("Provide six monthly values.");
        var points = new ChartPoint[months.Length];
        for (int i = 0; i < months.Length; i++)
            points[i] = new ChartPoint(months[i], values[i]);
        return points;
    }
}
```

A point accepts a category, number, or `DateTime` for X. Use the same X type across a chart. Supply points in the order you want them connected and use a null Y value to leave a gap.

## WinForms

In a new WinForms project, replace the contents of `Program.cs` with the code below. If you already have a startup form, keep its entry point and add the control after `InitializeComponent()` instead.

```csharp
using System;
using System.Windows.Forms;
using Vizora.Charts.WinForms;

public sealed class SalesForm : Form
{
    private readonly ChartControl plot = new ChartControl();

    public SalesForm()
    {
        Text = "Sales";
        ClientSize = new System.Drawing.Size(760, 392);
        plot.Dock = DockStyle.Fill;
        plot.Model = SalesChart.Create();
        Controls.Add(plot);
    }

    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new SalesForm());
    }
}
```

For a complete example with a toolbar and event handlers, see [the WinForms demo](samples/Vizora.Charts.Samples.WinForms/Program.cs).

## WPF

In `MainWindow.xaml`, declare the control namespace and bind `Model` to a public property. Keep the same namespace in `x:Class` and the code-behind.

```xml
<Window x:Class="SalesDemo.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:vc="clr-namespace:Vizora.Charts.Wpf;assembly=Vizora.Charts.Wpf"
        Title="Sales" Width="800" Height="460">
    <vc:ChartControl x:Name="plot" Model="{Binding Sales}"
                     InitialAnimationDuration="650"
                     UpdateAnimationDuration="380" />
</Window>
```

In `MainWindow.xaml.cs`, expose the shared model. If your app already uses a view model, put `Sales` there and keep your existing data context.

```csharp
using System.Windows;
using Vizora.Charts;

namespace SalesDemo
{
    public partial class MainWindow : Window
    {
        public ChartModel Sales { get; } = SalesChart.Create();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
        }
    }
}
```

See the full [WPF layout](samples/Vizora.Charts.Samples.Wpf/MainWindow.xaml) and [code-behind](samples/Vizora.Charts.Samples.Wpf/MainWindow.xaml.cs).

### Stacked columns in dark mode

![WPF dark theme showing retail and online sales stacked by quarter](docs/images/wpf-channels.png)

To reproduce this WPF example, add a `CreateChannels()` method to `SalesChart` that returns the model below, then initialize `Sales` with `SalesChart.CreateChannels()`.

```csharp
public static ChartModel CreateChannels()
{
    var channels = new ChartModel
    {
        Title = "Quarterly sales by channel ($ thousands)",
        Theme = ChartTheme.Dark
    };
    channels.Series.Add(new ColumnSeries
    {
        Name = "Retail", Stacking = StackMode.Stacked,
        Items = new[] {
            new ChartPoint("Q1", 92), new ChartPoint("Q2", 108),
            new ChartPoint("Q3", 123), new ChartPoint("Q4", 134)
        }
    });
    channels.Series.Add(new ColumnSeries
    {
        Name = "Online", Stacking = StackMode.Stacked,
        Items = new[] {
            new ChartPoint("Q1", 46), new ChartPoint("Q2", 65),
            new ChartPoint("Q3", 57), new ChartPoint("Q4", 89)
        }
    });
    return channels;
}
```

## Data binding

In either demo, select **DataSource · bảng dữ liệu**, enable **Thuộc tính** and click **Sửa dữ liệu...**. Leave a row to commit an edit, enter a new month in the last row or select a row header and press Delete. Use unique month names.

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

You can also set `chart.DataSource` in WinForms or bind the WPF control as shown below. Set the source in one place. Expose the configured model as `RevenueChart` and the collection as `Rows` on your view model.

```xml
<vc:ChartControl Model="{Binding RevenueChart}" DataSource="{Binding Rows}" />
```

- `DataTable`, `DataView`, `BindingSource`, `BindingList<T>` and `ObservableCollection<T>` update through source notifications. Implement `INotifyPropertyChanged` on editable items. Call `model.RefreshData()` after changing a plain `List<T>`. Edit the source on the UI thread. Batch changes with `BeginUpdate()` and `EndUpdate()`.
- Omit `XMember` for one-based row numbers. Null and `DBNull` Y values produce gaps. Use `LowMember` and `YMember` for range bounds. Set `PointSelector` to construct a custom `ChartPoint` for OHLC, bubbles or other multi-field data. Series with neither `YMember` nor `PointSelector` still use their own `Items`.
- Inspect `model.DataBindingError` for missing fields and invalid values. XML stores field names and optional point snapshots. Reassign the runtime source and any selector after deserialization. When applying XML to an already bound chart, the current source supplies the values.

## Pivot a data source

Select **Pivot · doanh thu vùng** and click **Sửa dữ liệu...**. The two T1 rows for Miền Bắc (58 and 32) give 90 with `Sum` or 45 with `Average`. Enter a new region and leave the row to add a series and legend entry.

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

- Set `PivotMember` to the grouping field or clear it to disable pivoting. Edit templates in `Series` and read the expanded chart via `DisplaySeries`. Groups and categories retain first-seen order. Numbers and dates sort in ascending order.
- `Sum`, `Average`, `Min` and `Max` ignore nulls. `Count` counts non-null values. Missing cells default to gaps. Enable `PivotMissingAsZero` for zeros.
- Use a single value field with Column, Bar, Line, Area, Scatter, Bubble or Radar. Omit `LowMember` and `PointSelector`. Each template supports up to one million cells (groups × X values). XML snapshots can store aggregated results. Reattach the source to recalculate after mapping changes.

## Update the data

For the original monthly chart, put this code in a button click handler on the UI thread. Both examples name the control `plot`. The batch sends one change notification for both series.

```csharp
var model = plot.Model;
model.BeginUpdate();
try
{
    model.Series[0].Items = SalesChart.Points(101, 93, 130, 152, 140, 169);
    model.Series[1].Items = SalesChart.Points(100, 110, 120, 130, 140, 150);
}
finally
{
    model.EndUpdate();
}
```

When you edit an array in place, call `model.Refresh()`. If another update arrives during an animation, compatible shapes continue moving from their current positions. Changing the series type or number of shapes can restart the entrance effect.

## Candlesticks, gauges and pie labels

Assign either model to the WinForms or WPF control's Model property. Each candle takes a category, date or numeric X followed by open, high, low and close. GaugeSeries extends PieSeries. Each point draws one ring from the inside out, measured independently against Maximum.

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

For PieSeries and DoughnutSeries, set `LabelPosition = PieLabelPosition.Outside` to move percentages outside. Set `ShowLeaderLines = false` to hide connectors while keeping labels visible. Labels default to Inside and connectors default to enabled for outside labels.

Pie and doughnut slices move outward on hover by default. Set `HoverMode = PieHoverMode.PushOut` and `PushOutDistance = 10` to adjust the offset in device-independent pixels. The chart limits the distance to fit the available space. Use `PieHoverMode.Outline` for the original highlight or `PieHoverMode.None` to keep only the tooltip. `ExplodeDistance` controls permanent separation independently.

Pie and doughnut separators default to `SeparatorWidth = 2` and `SeparatorColor = null` (chart background). Set width to 0 to disable them. For a custom color, use `SeparatorColor = 0x334155` in .NET or `separatorColor: '#334155'` in TypeScript. Separators narrow for small slices and are omitted when slices are exploded.

## Line and area styles

In either demo, open **Line · Spline**, **Line · Step**, **Area · Spline**, **Area · xếp chồng** or **Area · 100%**. Toggle **Thuộc tính** to show the live PropertyGrid. Select an individual series or **Tất cả chuỗi** to edit all series. Mixed values appear blank.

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

`LineType` supports `Straight` (default), `Spline`, `Step` (midpoint), `StepBefore` (start) and `StepAfter` (end). `Tension` ranges from 0 to 1 and adjusts spline tangents. `AreaSeries` inherits these options and adds `FillOpacity` (0–255) and `Stacking` (`None`, `Stacked`, `Percent`). Align the X values of stacked areas in the same order. Use `Percent` for all series sharing a percentage axis.

## More series styles

Try the style examples in either demo. Use **Thuộc tính** for live edits and **Thiết kế...** to save XML.

| Example | Settings |
|---|---|
| Column and Bar | Set `WidthRatio` in (0, 1], `CornerRadius`, `BorderWidth` and `BorderColor`. Borders are inset. Zero width hides the border. |
| Funnel and Pyramid | Set `Shape` to Funnel or Pyramid. With both neck ratios at zero, funnel widths encode values. With a neck or pyramid, stage heights encode values. `NeckWidth` ranges from 0 to 1 and `NeckHeight` from 0 to less than 1. Setting only the height derives width from the last stage. |
| Pie and Doughnut | Set both `StartAngle` and `SweepAngle` to 180 degrees for an upper semicircle. Set `ExplodeDistance` for separation, `CornerRadius` for rounding and `HoleRatio` for the inner radius of a doughnut. |
| OHLC | `DisplayMode = CandleDisplayMode.OHLC` draws opening and closing ticks on the left and right. Switch to `Candlestick` with the same data. |
| Radar | The first series sets the shared `GridShape` to Polygon or Circle. Set `MarkerType` and `FillOpacity` per series. |

## Range Bar and Range Column

Use `ChartPoint.Range` with a category, number or date. `BarSeries` draws horizontal intervals and `ColumnSeries` draws vertical intervals. Both endpoints must be finite and `low <= high`. Keep `Stacking = StackMode.None`.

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

In the last two demos, set `RangeLabels` to `None`, `Bounds` or `Span` to hide labels, show both endpoints or show their difference. Hover for all three values when space is limited.

## Funnel

Select **Funnel · phễu bán hàng** in either demo. Use one standalone series with unique stage names, nonnegative values and at least one positive value. Stages follow `Items` from top to bottom. Each top edge scales with the stage count.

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

The example displays 100%, 60% and 25%. Conversion uses the preceding stage as the denominator. A dash indicates a zero denominator. Customize `Colors`, `StageGap`, `ShowLabels`, `ShowValues` and `ShowPercentages` in the designer. Override `StageColor` or `DrawStage` for custom rendering.

## Waterfall

Choose **Waterfall · dòng tiền** in either demo. Use unique category names in transaction order. The opening balance is optional. Each signed change updates the balance. Subtotals and totals display the current balance without changing it.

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

The subtotal is 150 and the closing balance is 106. Set `IncreaseColor`, `DecreaseColor` and `Color` for gains, losses and totals. Adjust `WidthRatio`, `ShowConnectors` and `ShowValues` in code or in the designer.

## Treemap

Use one TreeMapSeries. Tile areas reflect positive values before spacing. The current level determines colors, legend entries and the total used for percentages.

| Squarified (default) | Horizontal | Vertical |
| --- | --- | --- |
| [![Compact tiles](docs/images/treemap.png)](docs/images/treemap.png) | [![Horizontal bands](docs/images/treemap-horizontal.png)](docs/images/treemap-horizontal.png) | [![Vertical bands](docs/images/treemap-vertical.png)](docs/images/treemap-vertical.png) |

Groups are sorted by descending total. All visible tiles within a group are sorted by descending value, even across subgroups. Horizontal uses stacked rows with group names on the left. Vertical uses side-by-side columns. Vertical and Squarified place group names above the tiles. Set `ShowGroupLabels = false` to hide the headers.

Click a group header or tile to drill down one level. Click a leaf to select it. Use **Quay lại** or Backspace to go up one level and Home to return to the root. Arrow keys select a tile and Enter opens its group.

[View the drilldown example](docs/images/treemap-drilldown.png)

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

Use `new ChartPoint("Phones", 320)` for a flat list. Separate nested groups with a slash. Names must be unique within each parent. Zero and missing values are skipped. Negative values are unsupported. Override `GroupColor`, `TileColor` or `DrawTile` to customize rendering.

## Heatmap

[View the still image and animation](#chart-gallery)

Use one HeatMapSeries with `ChartPoint.Cell(column, row, value)`. Categories follow first appearance. Use each coordinate once. A null or missing cell stays blank, while zero receives a color.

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

Leave Minimum and Maximum unset for automatic scaling. With fixed limits, values beyond the limits use the nearest endpoint color. The tooltip still shows the original value. Use **Thang màu** in the designer to change the limits and colors, or override `CellColor` and `DrawCell`.

## Sankey

[View the still image and animation](#chart-gallery)

Use one SankeySeries. Each point takes a source name, a target name and a nonnegative weight. Node names are case-sensitive. Repeated links add up, zero flows are skipped and cycles are unsupported. The larger of the incoming and outgoing totals determines node height.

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

Hover over a ribbon for its value or a node for its totals. Use the designer to set the palette, spacing, opacity and labels. Override `DrawLink`, `DrawNode` or `NodeColor` to customize rendering.

## Radar

Select **Radar · so sánh năng lực** in either demo. Each spoke represents a category. The scale starts at zero and increases outwards. Hover over a vertex for its value or use the arrow keys to select a point.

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
plot.Model = model;
~~~

Add another `RadarSeries` to compare profiles. Axes follow the first appearance of each category, clockwise from the top. Use at least three distinct categories in total and at most one point per category in each series. Missing or null values break the outline and suppress the fill for that series. Negative values, secondary axes and mixed chart types are unsupported. Omit `RadarMaximum` for automatic scaling or set a positive maximum covering all values. Set `FillOpacity = 0` for an outline. Override `DrawRadar` for custom drawing. Radar uses a fixed view without Cartesian zoom or pan.

## Legend

By default, the legend and X/Y tick labels use the control font, including the secondary Y axis. Set `plot.Font` in WinForms or `FontFamily`, `FontSize`, `FontWeight` and `FontStyle` in WPF. The controls also inherit font settings from their parent. Only the legend properties you set explicitly override the chart font. Call `model.Legend.ResetFont()` to restore inheritance, or set `FontFamily = ""` or `FontSize = 0` to reset just that setting.

Configure `ChartModel.Legend` in either desktop app. Changes redraw the chart without replacing its data. Font sizes are in device-independent pixels.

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

Set `model.Legend.Visible = false` to reclaim the space. Choose `Top`, `Bottom`, `Left`, or `Right` for a compact legend. The default `Auto` places Cartesian legends above the plot. Pie and doughnut charts use a table with values and percentages when space permits. Click a legend entry to select its slice. The chart shortens long labels and summarizes overflow as a count.

Set `TextColor` to an RGB integer (for example `0x176F80`) or leave it null to follow the theme. A custom canvas can implement `IChartFontCanvas` to support font family and italics.

In both demos, use **Chú thích** to toggle the legend and **Mẫu riêng** to try a custom marker. Derive from `ChartLegend` and override `DrawMarker` for the symbol or `DrawItem` for the complete entry. Assign your subclass to `model.Legend`. See [DemoLegend.cs](samples/Vizora.Charts.Samples.Shared/DemoLegend.cs).

## Animation

Both controls expose the same settings. Durations are in milliseconds. The following values are the defaults.

| Property | Default | Effect |
| --- | --- | --- |
| `AnimationEnabled` | `true` | Enables entrance and data transitions |
| `InitialAnimationDuration` | `650` | Controls the first appearance and `plot.ReplayAnimation()` |
| `UpdateAnimationDuration` | `380` | Controls changes to existing data |
| `HoverAnimationEnabled` | `true` | Highlights the item under the pointer |
| `HoverDuration` | `160` | Controls the hover transition |

Set either chart duration to `0` to skip that transition. Read `plot.IsAnimating` to check whether a chart transition is running. Hover resumes after the transition. Set `HoverDuration` to `0` for immediate highlighting, or turn off `HoverAnimationEnabled` to keep only tooltips.

![Hover highlights moving between chart items](Hover.gif)

## Explore the data

Click the chart to give it keyboard focus. Zoom and pan apply to Cartesian charts.

| Action | Mouse or keyboard |
| --- | --- |
| Zoom at the pointer | Mouse wheel |
| Zoom at the center | `+` or `-` |
| Pan after zooming | Drag or use Shift + arrow keys |
| Select a point or slice | Click an item or use the arrow keys |
| Restore the full view | Home or 0 |
| Clear the selection | Esc or click the selected item again |

Use `plot.SelectionChanged` to read `plot.SelectedPoint` or `plot.SelectedSlice`. In WPF, a nearby text block can display the selected point with `Text="{Binding ElementName=plot, Path=SelectedPoint.Tooltip, Mode=OneWay}"`.

## Extend and test

- [Rounded columns](samples/Vizora.Charts.Samples.Shared/Gallery.cs) override `CreateBarGeometry` on `ColumnSeries`.
- [RangeBandSeries](samples/Vizora.Charts.Samples.Shared/RangeBandSeries.cs) shows how to draw a custom series and register interactive regions.
- [Cartesian examples](samples/Vizora.Charts.Samples.Shared/CartesianGallery.cs) and [circular examples](samples/Vizora.Charts.Samples.Shared/CircularGallery.cs) contain the data and settings used in the demos.

After a Release build, run these commands from the repository root on a Windows desktop.

```powershell
$tests = ".\tests\Vizora.Charts.Tests\bin\Release\net48\Vizora.Charts.Tests.exe"
& $tests
& $tests --dpi
& $tests --motion-hosts
```

The first command runs the main suite. The second checks both renderers at five DPI scales with English and Vietnamese cultures. The last opens transparent demo windows to check animation timing and shutdown.

[Release history](CHANGELOG.md) · [Performance notes](PERFORMANCE.md) · [MIT license](LICENSE)
