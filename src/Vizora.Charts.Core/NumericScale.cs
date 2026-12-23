using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace Vizora.Charts;

public enum BravoNumericScaleUnitEnum : byte
{
    None,
    Thousand,
    TenThousand,
    HundredThousand,
    Million,
    TenMillion,
    HundredMillion,
    Billion,
    TenBillion,
    HundredBillion,
    Trillion
}

public static class NumericScale
{
    // Keep persisted enum values independent of the display factors.
    public static double GetDivisor(this BravoNumericScaleUnitEnum unit)
    {
        return unit switch
        {
            BravoNumericScaleUnitEnum.None => 1,
            BravoNumericScaleUnitEnum.Thousand => 1_000,
            BravoNumericScaleUnitEnum.TenThousand => 10_000,
            BravoNumericScaleUnitEnum.HundredThousand => 100_000,
            BravoNumericScaleUnitEnum.Million => 1_000_000,
            BravoNumericScaleUnitEnum.TenMillion => 10_000_000,
            BravoNumericScaleUnitEnum.HundredMillion => 100_000_000,
            BravoNumericScaleUnitEnum.Billion => 1_000_000_000,
            BravoNumericScaleUnitEnum.TenBillion => 10_000_000_000,
            BravoNumericScaleUnitEnum.HundredBillion => 100_000_000_000,
            BravoNumericScaleUnitEnum.Trillion => 1_000_000_000_000,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
        };
    }
}

public sealed partial class ChartModel
{
    private BravoNumericScaleUnitEnum numericScaleUnit;
    private BravoNumericScaleUnitEnum? secondaryNumericScaleUnit;

    /// <summary>Divides displayed values before formatting. Source values stay unchanged.</summary>
    public BravoNumericScaleUnitEnum NumericScaleUnit
    {
        get => numericScaleUnit;
        set
        {
            _ = value.GetDivisor();
            Set(ref numericScaleUnit, value);
        }
    }

    /// <summary>Null inherits NumericScaleUnit. Use None for an unscaled secondary axis.</summary>
    public BravoNumericScaleUnitEnum? SecondaryNumericScaleUnit
    {
        get => secondaryNumericScaleUnit;
        set
        {
            _ = value?.GetDivisor();
            Set(ref secondaryNumericScaleUnit, value);
        }
    }

    private bool hideZeroValues;

    [Category("Formatting"), DefaultValue(false)]
    [Description("Hide zero values in labels, tooltips and data tables. Keep zero ticks on axes.")]
    public bool HideZeroValues
    {
        get => hideZeroValues;
        set => Set(ref hideZeroValues, value);
    }

    private string numberFormat = "N1";
    private string dateFormat = "d";
    private string scaledNumberFormat = "N2";
    private string scaleColumns = "*";
    private HashSet<string>? allowedColumns;

    [Category("Formatting"), DefaultValue("N1")]
    public string NumberFormat
    {
        get => numberFormat;
        set => Set(ref numberFormat, ValidateFormat(value, "N1", 1234.5));
    }

    [Category("Formatting"), DefaultValue("d")]
    public string DateFormat
    {
        get => dateFormat;
        set => Set(ref dateFormat, ValidateFormat(value, "d", DateTime.Today));
    }

    [Category("Formatting"), DefaultValue("N2")]
    public string ScaledNumberFormat
    {
        get => scaledNumberFormat;
        set => Set(ref scaledNumberFormat, ValidateFormat(value, "N2", 1234.5));
    }

    [Category("Formatting"), DefaultValue("*")]
    [Description("Separate Y column names with commas or semicolons. Use * for all columns or leave blank to disable scaling.")]
    public string ScaleColumns
    {
        get => scaleColumns;
        set
        {
            var text = value?.Trim() ?? "*";
            if (text == scaleColumns)
            {
                return;
            }
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var token in text.Split(',', ';'))
            {
                var key = token.Trim();
                if (key.Length != 0)
                {
                    names.Add(key);
                }
            }
            allowedColumns = names.Contains("*") ? null : names;
            Set(ref scaleColumns, text);
        }
    }

    private static string ValidateFormat(string? format, string fallback, IFormattable sample)
    {
        if (string.IsNullOrWhiteSpace(format))
        {
            return fallback;
        }
        // Reject malformed patterns before changing the model or entering a paint callback.
        _ = sample.ToString(format, CultureInfo.CurrentCulture);
        return format!;
    }

    private bool CanScale(SeriesBase series)
    {
        if (allowedColumns == null)
        {
            return true;
        }
        var source = series.PivotSource ?? series;
        var key = source.YMember.Length == 0 ? source.Name : source.YMember;
        return !string.IsNullOrWhiteSpace(key) && allowedColumns.Contains(key.Trim());
    }

    // A shared tick must describe every visible series on its axis.
    private bool CanScaleAxis(ValueAxis axis)
    {
        if (allowedColumns == null)
        {
            return true;
        }
        var found = false;
        foreach (var series in RenderSeries)
        {
            if (series.Axis != axis)
            {
                continue;
            }
            if (!CanScale(series))
            {
                return false;
            }
            found = true;
        }
        return found;
    }

    public string FormatValue(double value, ValueAxis axis = ValueAxis.Primary, string? format = null)
        => HideZeroValues && value == 0 ? string.Empty : FormatNumber(value, axis, CanScaleAxis(axis), format);

    internal string FormatAxisValue(double value, ValueAxis axis = ValueAxis.Primary)
        => FormatNumber(value, axis, CanScaleAxis(axis), null);

    internal static string JoinValues(string first, string separator, string second)
    {
        if (string.IsNullOrEmpty(first))
        {
            return second;
        }
        return string.IsNullOrEmpty(second) ? first : first + separator + second;
    }

    public string FormatSeriesValue(double value, SeriesBase series, string? format = null)
    {
        if (series == null)
        {
            throw new ArgumentNullException(nameof(series));
        }
        return HideZeroValues && value == 0 ? string.Empty : FormatNumber(value, series.Axis, CanScale(series), format);
    }

    internal string FormatDataLabel(double value, SeriesBase series, string format)
    {
        if (HideZeroValues && value == 0)
        {
            return string.Empty;
        }
        if (format.Length != 0)
        {
            try
            {
                return FormatNumber(value, series.Axis, CanScale(series), format, useFormatter: false);
            }
            catch (FormatException)
            {
                // Incomplete patterns can appear while editing the series in the property grid.
            }
        }
        return FormatSeriesValue(value, series);
    }

    private string FormatNumber(double value, ValueAxis axis, bool allowed, string? format, bool useFormatter = true)
    {
        var unit = allowed ? GetAxis(axis).NumericScaleUnit ?? NumericScaleUnit : BravoNumericScaleUnitEnum.None;
        var formatter = axis == ValueAxis.Secondary ? SecondaryValueFormatter : ValueFormatter;
        var displayed = value / unit.GetDivisor();
        var pattern = format ?? (unit == BravoNumericScaleUnitEnum.None ? NumberFormat : ScaledNumberFormat);
        return (useFormatter ? formatter?.Invoke(displayed) : null)
            ?? displayed.ToString(pattern, CultureInfo.CurrentCulture);
    }

    public string FormatLabel(ChartPoint point)
        => LabelFormatter?.Invoke(point) ?? point.Kind switch
        {
            AxisKind.Category => point.Category!,
            AxisKind.DateTime => point.Date.ToString(DateFormat, CultureInfo.CurrentCulture),
            _ => point.X.ToString(NumberFormat, CultureInfo.CurrentCulture)
        };
}
