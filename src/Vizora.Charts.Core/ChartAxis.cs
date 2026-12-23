using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace Vizora.Charts;

public enum ChartDashStyle
{
    Solid, Dash, Dot
}
public enum LineStatistic
{
    Custom, Average, Minimum, Maximum, Median
}

public abstract class ChartAxis : ObservableObject
{
    private bool visible = true;
    public bool Visible
    {
        get => visible;
        set => Set(ref visible, value);
    }

    private string title = "";
    public string Title
    {
        get => title;
        set => Set(ref title, (value != null) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private bool reversed;
    public bool Reversed
    {
        get => reversed;
        set => Set(ref reversed, value);
    }

    private bool showGrid = true;
    public bool ShowGrid
    {
        get => showGrid;
        set => Set(ref showGrid, value);
    }

    private int? gridColor;
    public int? GridColor
    {
        get => gridColor;
        set => Set(ref gridColor, value);
    }

    private double gridWidth = 1;
    public double GridWidth
    {
        get => gridWidth;
        set => Set(ref gridWidth, (value > 0 && value <= 20) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private ChartDashStyle gridDashStyle;
    public ChartDashStyle GridDashStyle
    {
        get => gridDashStyle;
        set => Set(ref gridDashStyle, value);
    }
}

public sealed class CategoryAxis : ChartAxis
{
    private readonly ChartModel owner;

    internal CategoryAxis(ChartModel owner)
    {
        this.owner = owner;
    }

    public int LabelMaxLength
    {
        get => owner.XAxisLabelMaxLength;
        set => owner.XAxisLabelMaxLength = value;
    }

    private double labelAngle;
    public double LabelAngle
    {
        get => labelAngle;
        set => Set(ref labelAngle, (value >= -90 && value <= 90) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private int labelInterval = 1;
    public int LabelInterval
    {
        get => labelInterval;
        set => Set(ref labelInterval, (value > 0) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private bool autoRotate;
    public bool AutoRotate
    {
        get => autoRotate;
        set => Set(ref autoRotate, value);
    }

    private bool wrapLabels;
    public bool WrapLabels
    {
        get => wrapLabels;
        set => Set(ref wrapLabels, value);
    }
}

public sealed class NumericAxis : ChartAxis
{
    private readonly ChartModel owner;
    private readonly ValueAxis axis;

    internal NumericAxis(ChartModel owner, ValueAxis axis)
    {
        this.owner = owner;
        this.axis = axis;
    }

    private BravoNumericScaleUnitEnum? unit;
    public BravoNumericScaleUnitEnum? NumericScaleUnit
    {
        get => axis switch
        {
            ValueAxis.Primary => owner.NumericScaleUnit,
            ValueAxis.Secondary => owner.SecondaryNumericScaleUnit,
            _ => unit
        };
        set
        {
            _ = value?.GetDivisor();
            if (axis == ValueAxis.Primary)
            {
                owner.NumericScaleUnit = value ?? BravoNumericScaleUnitEnum.None;
            }
            else if (axis == ValueAxis.Secondary)
            {
                owner.SecondaryNumericScaleUnit = value;
            }
            else
            {
                Set(ref unit, value);
            }
        }
    }

    private double? minimum;
    public double? Minimum
    {
        get => minimum;
        set => Set(ref minimum, (value == null || !double.IsNaN(value.Value) && !double.IsInfinity(value.Value)) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double? maximum;
    public double? Maximum
    {
        get => maximum;
        set => Set(ref maximum, (value == null || !double.IsNaN(value.Value) && !double.IsInfinity(value.Value)) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double? interval;
    public double? Interval
    {
        get => interval;
        set => Set(ref interval, (value == null || value > 0 && !double.IsInfinity(value.Value)) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private bool logarithmic;
    public bool Logarithmic
    {
        get => logarithmic;
        set => Set(ref logarithmic, value);
    }
}

public abstract class AxisGuide : ObservableObject
{
    private ValueAxis axis;
    public ValueAxis Axis
    {
        get => axis;
        set => Set(ref axis, value);
    }

    private int color = 0xD97706;
    public int Color
    {
        get => color;
        set => Set(ref color, value);
    }

    private string text = "";
    public string Text
    {
        get => text;
        set => Set(ref text, (value != null) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }
}

public sealed class ConstantLine : AxisGuide
{
    private double value;
    public double Value
    {
        get => value;
        set => Set(ref this.value, (!double.IsNaN(value) && !double.IsInfinity(value)) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double width = 2;
    public double Width
    {
        get => width;
        set => Set(ref width, (value > 0 && value <= 20) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private ChartDashStyle dashStyle = ChartDashStyle.Dash;
    public ChartDashStyle DashStyle
    {
        get => dashStyle;
        set => Set(ref dashStyle, value);
    }

    private LineStatistic statistic;
    public LineStatistic Statistic
    {
        get => statistic;
        set => Set(ref statistic, value);
    }
}

public sealed class StripLine : AxisGuide
{
    private bool onXAxis;
    public bool OnXAxis
    {
        get => onXAxis;
        set => Set(ref onXAxis, value);
    }

    private double start;
    public double Start
    {
        get => start;
        set => Set(ref start, (!double.IsNaN(value) && !double.IsInfinity(value)) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double end;
    public double End
    {
        get => end;
        set => Set(ref end, (!double.IsNaN(value) && !double.IsInfinity(value)) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double opacity = .15;
    public double Opacity
    {
        get => opacity;
        set => Set(ref opacity, (value >= 0 && value <= 1) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }
}

public sealed partial class ChartModel
{
    public CategoryAxis AxisX
    {
        get;
    }
    public NumericAxis AxisY
    {
        get;
    }
    public NumericAxis AxisY2
    {
        get;
    }
    public NumericAxis AxisY3
    {
        get;
    }
    public NumericAxis AxisY4
    {
        get;
    }
    public ObservableCollection<ConstantLine> ConstantLines
    {
        get;
    } = new();
    public ObservableCollection<StripLine> StripLines
    {
        get;
    } = new();

    public NumericAxis GetAxis(ValueAxis axis)
    {
        return axis switch
        {
            ValueAxis.Primary => AxisY,
            ValueAxis.Secondary => AxisY2,
            ValueAxis.Third => AxisY3,
            ValueAxis.Fourth => AxisY4,
            _ => throw new ArgumentOutOfRangeException(nameof(axis))
        };
    }

    private void ObserveGuides<T>(ObservableCollection<T> collection) where T : AxisGuide
    {
        var observedGuides = new HashSet<T>();
        collection.CollectionChanged += (_, _) =>
        {
            foreach (var guide in observedGuides)
            {
                guide.PropertyChanged -= OnChanged;
            }
            observedGuides.Clear();
            foreach (var guide in collection)
            {
                if (observedGuides.Add(guide))
                {
                    guide.PropertyChanged += OnChanged;
                }
            }
            Notify(false);
        };
    }
}
