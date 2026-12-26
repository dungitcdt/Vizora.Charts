# Vizora Charts for Angular

The Angular 21 standalone component wraps the same D3 SVG renderer as Blazor. The browser computes layouts and hit regions for local data. No .NET process or CDN is required.

## Run the gallery

Use Node 24 and run the following commands from the repository's web folder.

```sh
npm ci
npm start
```

Visit http://127.0.0.1:4200/ and run `npm test` in a second terminal with Microsoft Edge installed. Run `npm run build` for production output in `dist/demo/browser`. Rebuild the libraries with `npm run libs` after editing the TypeScript library or shared renderer.

## Install in another Angular 21 project

Run `npm run build` first. Then create the two local packages from this folder.

```sh
npm pack ./charts ./dist/angular --pack-destination ./dist
```

In the consuming app, install both archives together, adjusting paths as needed.

```sh
npm install ../Vizora.Charts/web/dist/vizora-charts-1.25.0.tgz ../Vizora.Charts/web/dist/vizora-charts-angular-1.25.0.tgz
```

```ts
import { Component } from '@angular/core';
import { VizoraChartComponent, Series, PointEvent } from '@vizora/charts-angular';

@Component({
    selector: 'app-sales',
    standalone: true,
    imports: [VizoraChartComponent],
    template: `
        <vizora-chart [dataSource]="rows" [series]="series" [animation]="true"
                      (pointClick)="select($event)" />
    `
})
export class SalesComponent {
    rows = [{ name: 'North', revenue: 58 }, { name: 'South', revenue: 42 }];
    series: Series[] = [{
        type: 'pie', categoryField: 'name', valueField: 'revenue',
        hoverMode: 'pushOut', pushOutDistance: 15
    }];

    select(event: PointEvent) {
        console.log(event.row);
    }
}
```

Replace arrays when changing data or settings. Call `refresh()` after in-place edits. Set the host height in CSS. The default is 400 px.

- Use one pie or doughnut series with positive values. Hover modes are `pushOut`, `outline` and `none`. Set `[palette]` to an array of six-digit hex colors.
- Combine column, line, area and scatter series on one category axis. Scatter uses category positions unless you specify a numeric `xField`. Horizontal bars use a separate orientation. Shift + wheel zooms and dragging pans the visible categories.
- Give each row a `children` array or set `childrenField`. Click to drill down and use Backspace or `drillUp()` to go back. Other methods include `zoom(factor)`, `reset()`, `replay()` and `download()`.
- Bind `[frame]` to a serialized .NET ChartFrame to display other chart layouts. This input takes priority over local rows. Frames support rendering, animation and SVG download only. Request a new frame to update data or layout.

## Local data for all 16 series

Use `categoryField: 'name'` and `valueField: 'value'` unless stated otherwise. The gallery generates all examples in the browser. The nine additional types use these mappings.

| Type | Fields and options |
| --- | --- |
| `bubble` | Numeric `x`, `value` (Y), positive `size`. Override with `xField`, `sizeField`, `bubbleRadius`. |
| `candlestick` | `open`, `high`, `low`, `close`. Set `valueField: 'close'`. Customize `openField`, `highField`, `lowField`, `closeField` and `candleStyle: 'ohlc'`. |
| `waterfall` | Signed deltas. A row with `total: true` sets an absolute balance or displays the running balance when the value is omitted. Options include `totalField`, `showValues` and `showConnectors`. |
| `radar` | Three or more axes. Specify a series per numeric field, a shared `maximum` and `radarGrid` of `polygon` or `circle`. |
| `gauge` | One concentric ring per nonnegative value. Default `maximum` is 100. |
| `funnel` | Ordered nonnegative values. Set `pyramid: true` to invert the layout or adjust `neckWidth` and `stageGap`. |
| `heatmap` | Category along X and `row` along Y. Set `rowField` to override. Color intensity represents value. |
| `treemap` | Positive weights, optional `group` and `children`. Set `groupField` and `treeMapLayout` (`squarified`, `horizontal`, `vertical`). |
| `sankey` | Source category, `target` and positive weight per link. Set `targetField` to override. Use an acyclic graph. |

For example, bind these rows and series to the Angular component.

```ts
rows = [
    { name: 'Store', target: 'Delivered', value: 62 },
    { name: 'Web', target: 'Delivered', value: 35 },
    { name: 'Web', target: 'Pending', value: 12 }
];
series: Series[] = [{ type: 'sankey', categoryField: 'name', valueField: 'value' }];
```

## Extended gallery

The four tabs after the 16 base examples contain 31 additional examples. The demo source in [scenarios.ts](demo/src/scenarios.ts) contains the input rows and settings for each one.

```html
<vizora-chart [dataSource]="rows" [series]="series" [options]="options" />
```

```ts
import type { ChartOptions, Series } from '@vizora/charts-angular';

const rows = [
    { month: 'Jan', amount: 2800000, rate: 48 },
    { month: 'Feb', amount: 3900000, rate: 53 },
    { month: 'Mar', amount: 3500000, rate: 62 }
];
const series: Series[] = [
    { type: 'column', name: 'Sales', categoryField: 'month', valueField: 'amount' },
    { type: 'line', name: 'Conversion', categoryField: 'month', valueField: 'rate',
      curve: 'spline', yAxis: 'right' }
];
const options: ChartOptions = {
    numericScaleUnit: 'million', scaleColumns: ['amount'], scaledNumberFormat: 'N2',
    yAxis: { title: 'Sales (millions)' },
    yAxisRight: { min: 0, max: 100, formatter: v => v + '%' },
    legend: { visible: true, position: 'top' },
    crosshair: true, sharedTooltip: true, rangeSelector: true
};
```

### Series configuration

| Setting | Usage |
| --- | --- |
| `curve` | Line and area accept `linear`, `step` and `spline`. Use `xField` for numeric positions. |
| `stacking` | Use `normal` or `percent` for bar, column and area. Assign different `stackGroup` names for adjacent stacks. |
| `lowField`, `highField` | Supply both bounds for a bar, column or area. Add a line over a range area for a forecast band. |
| `startAngle`, `sweepAngle` | Use 180 for both to draw the upper semicircle. Use `holeRatio` for a doughnut. |
| `separatorWidth`, `separatorColor` | Default width is 2 logical pixels. Set it to 0 to hide separators. The default color is null, which follows the chart background. Supply a hex color such as `'#334155'` or a 24-bit RGB integer. |
| `explodeDistance`, `cornerRadius` | Set permanent slice separation and corner rounding. Set `labelPosition: 'outside'` and `showLeaderLines: false` to hide connectors. |

### Analysis and binding

- Set `type: 'histogram'` on a numeric field and supply `binCount` or `binWidth`. Histogram and Pareto build derived rows, so point events refer to the generated output.
- Set `type: 'pareto'` to group categories and draw a cumulative percentage on the right axis.
- Set `type: 'bullet'` with `targetField`, `thresholds` and `maximum` for horizontal targets.
- Use `options.pivot = {seriesField: 'region', aggregate: 'sum'}` with a single source series. The category field groups rows and each distinct region becomes a series. Aggregations include `sum`, `count`, `average`, `min` and `max`.

### Display and interaction

- Numeric formatting accepts N, F or P and a decimal count, or Intl.NumberFormatOptions. Defaults are N1 and N2 for scaled fields. Use `scaleColumns: '*'` or an array of source field names. Set `hideZeroValues` to hide formatted zeros. Scaling leaves the data and axis bounds unchanged.
- Use `locale` and `dateFormat` ('d' or Intl.DateTimeFormatOptions) for Date values. Supply a date format explicitly to format ISO date strings.
- Set `xAxis`, `yAxis`, `yAxisRight`, `dataLabels` and `legend` on the options object. Axis and value-label settings apply to Cartesian layouts. Per-series overrides include `showValues`, `labelColor` and `labelBackground`.
- Use `referenceLines: [{value: 80, label: 'Target'}]` or `referenceBands: [{from: 40, to: 60}]`. Set `axis: 'right'` on a guide to use the second scale.
- Set `crosshair` or `sharedTooltip` on Cartesian charts. Give two charts the same `linkGroup` to match hover by category and synchronize the visible range by relative row position. Enable `rangeSelector` on either chart. Supply rows in matching order. These interactions require local data.

## TypeScript outside Angular

```ts
import { Chart } from '@vizora/charts';

const chart = new Chart(host, { dataSource: rows, series });
chart.update({ dataSource: newRows, series });
chart.destroy(); // when unmounting
```

The build copies the shared renderer and bundled D3 code from `src/Vizora.Charts.Web/wwwroot`, including the third-party notice. Keep the directory structure when building from source.
