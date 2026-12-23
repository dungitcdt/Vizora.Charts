using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace Vizora.Charts;

internal sealed class BindingReader
{
    private readonly PropertyDescriptorCollection? schema;
    private readonly Dictionary<(Type, string), PropertyDescriptor> accessors = new();

    internal ChartLocalization Localization
    {
        get;
    }

    internal BindingReader(ITypedList? list, ChartLocalization localization)
    {
        Localization = localization;
        schema = list?.GetItemProperties(null);
    }

    internal ChartPoint Read(SeriesBase series, object row, int index)
    {
        if (row == null)
        {
            throw new FormatException(Localization[ChartTextKey.EmptyRow]);
        }
        if (series.PointSelector != null)
        {
            return series.PointSelector(row);
        }

        var x = series.XMember.Length == 0 ? index + 1 : Field(row, series.XMember);
        if (x == null)
        {
            throw new FormatException(Localization.Format(ChartTextKey.MissingValue, series.XMember));
        }
        var value = series.PivotMember.Length != 0 && series.PivotAggregation == PivotAggregation.Count
            ? (Field(row, series.YMember) == null ? (double?)null : 1d)
            : Number(row, series.YMember);
        var low = default(double?);
        if (series is IRangeSeries column && column.LowMember.Length > 0)
        {
            low = Number(row, column.LowMember);
            if (!low.HasValue)
            {
                value = null;
            }
        }
        if (x is DateTime date)
        {
            return low.HasValue && value.HasValue ? ChartPoint.Range(date, low.Value, value.Value)
                : new ChartPoint(date, value);
        }
        if (x is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal &&
            series is not (CircularSeries or RadarSeries or TreeMapSeries or FunnelSeries or WaterfallSeries))
        {
            var key = Convert.ToDouble(x, CultureInfo.CurrentCulture);
            return low.HasValue && value.HasValue ? ChartPoint.Range(key, low.Value, value.Value)
                : new ChartPoint(key, value);
        }
        var label = Convert.ToString(x, CultureInfo.CurrentCulture) ?? "";
        return low.HasValue && value.HasValue ? ChartPoint.Range(label, low.Value, value.Value)
            : new ChartPoint(label, value);
    }

    private double? Number(object row, string member)
    {
        var raw = Field(row, member);
        if (raw == null)
        {
            return null;
        }
        double value;
        try
        {
            value = Convert.ToDouble(raw, CultureInfo.CurrentCulture);
        }
        catch (Exception error) when (error is InvalidCastException or FormatException or OverflowException)
        {
            throw new FormatException(Localization.Format(ChartTextKey.NumericField, member));
        }
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new FormatException(Localization.Format(ChartTextKey.FiniteValue, member));
        }
        return value;
    }

    internal object? Field(object row, string member)
    {
        object? value;
        if (row is IDictionary dictionary && dictionary.Contains(member))
        {
            value = dictionary[member];
        }
        else if (row is IDictionary<string, object> fields && fields.TryGetValue(member, out var result))
        {
            value = result;
        }
        else
        {
            var key = (row.GetType(), member);
            if (!accessors.TryGetValue(key, out var property))
            {
                property = (schema ?? TypeDescriptor.GetProperties(row)).Find(member, true)
                    ?? throw new FormatException(Localization.Format(ChartTextKey.MissingField, member));
                if (schema != null || row is not ICustomTypeDescriptor)
                {
                    accessors.Add(key, property);
                }
            }
            value = property.GetValue(row);
        }
        return value == DBNull.Value ? null : value;
    }
}
