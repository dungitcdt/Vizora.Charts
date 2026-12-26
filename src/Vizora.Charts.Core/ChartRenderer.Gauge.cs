using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private void DrawGauge(ICircularCanvas canvas, ChartModel model, GaugeSeries series,
        BarGeometry area, Action<string> empty)
    {
        var entries = new List<SliceInfo>();

        for (var i = 0; i < series.Items.Count; i++)
        {
            var point = series.Items[i];

            if (point.Y is not double value)
            {
                continue;
            }

            if (value < 0 || value > series.Maximum)
            {
                empty(model.Localization.Format(ChartTextKey.GaugeRange, model.FormatSeriesValue(series.Maximum, series)));
                return;
            }

            var percent = value / series.Maximum * 100;
            var label = model.FormatLabel(point);
            var info = new SliceInfo(i, point, label, percent, series.GetPointColor(point, series.GetSliceColor(i, point)),
                model.FormatSeriesValue(value, series),
                model.HideZeroValues && value == 0 ? "" : series.PercentageFormatter?.Invoke(percent) ?? $"{percent:0.#}%");
            entries.Add(info);

            if (SelectedSlice?.Index == i)
            {
                SelectedSlice = info;
            }
        }

        if (entries.Count == 0)
        {
            empty(model.Localization[ChartTextKey.NoData]);
            return;
        }

        var defaults = canvas as IChartTextDefaults;
        var size = defaults?.FontSize ?? 12;
        var bold = defaults?.Bold ?? false;
        var legend = model.Legend;
        var inline = series.ShowLabels && series.SweepAngle <= 280 &&
            Math.Abs(series.StartAngle % 360 - 45) < .001;
        var layout = legend.Position == LegendPosition.Auto && inline
            ? new ChartLegend.Layout(area)
            : legend.Arrange(canvas, theme, area, entries.Select(info =>
                new LegendItem(ChartModel.JoinValues(info.ValueText, " ", info.Label), info.Color, info.Index, info == SelectedSlice)).ToArray());

        var bounds = layout.Remaining;
        var radius = Math.Min(bounds.Width, bounds.Height) / 2 - 4;
        var hole = radius * series.InnerRadiusRatio;
        var pitch = (radius - hole) / entries.Count;

        if (pitch < 2)
        {
            empty(model.Localization[ChartTextKey.GaugeSpace]);
            return;
        }

        var cx = bounds.X + bounds.Width / 2;
        var cy = bounds.Y + bounds.Height / 2;
        var start = series.StartAngle % 360;
        var track = new SliceGeometry(cx, cy, hole, radius, start, series.SweepAngle);
        var background = series.TrackColor ?? (theme.Background == 0xffffff ? 0xf6f6f6 : theme.Grid);
        canvas.FillSector(track, background);

        (canvas as ISeriesMotionCanvas)?.Begin(series, default, start);

        for (var i = 0; i < entries.Count; i++)
        {
            var info = entries[i];
            var padding = info == SelectedSlice ? .035 : .10;
            var inner = hole + (i + padding) * pitch;
            var outer = hole + (i + 1 - padding) * pitch;
            var shape = new SliceGeometry(cx, cy, inner, outer, start, series.SweepAngle * info.Percentage / 100);
            BarGeometry? row = i < layout.Rows.Count ? layout.Rows[i] : null;
            slices.Add((shape, info, row));
            series.DrawSlice(canvas, shape, info, info == SelectedSlice);
        }

        (canvas as ISeriesMotionCanvas)?.End();

        if (inline && pitch > size * 1.4)
        {
            foreach (var item in slices)
            {
                var info = item.Info;
                var distance = (item.Shape.InnerRadius + item.Shape.OuterRadius) / 2;
                var anchor = track.At(start, distance);
                var gap = size * .8;
                var strong = bold || info == SelectedSlice;
                var space = Math.Min(bounds.Width / Math.Sqrt(2) - distance,
                    bounds.Height / Math.Sqrt(2) + distance) - gap * 2;
                var text = ChartModel.JoinValues(info.ValueText, " ", info.Label);

                if (canvas is IRotatedTextCanvas)
                {
                    text = Fit(canvas, text, Math.Max(size, space), size, strong);
                    series.DrawLabel(canvas, info.Point, text, anchor.X + gap, anchor.Y - gap,
                        size, Ink, strong, angle: -45);
                }
                else
                {
                    series.DrawLabel(canvas, info.Point, Fit(canvas, text, space, size, strong),
                        anchor.X + gap, anchor.Y - size, size, Ink, strong);
                }
            }
        }

        layout.Paint();
    }
}
