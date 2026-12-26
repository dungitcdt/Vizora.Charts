using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace Vizora.Charts;

public enum AxisKind
{
    Category, Linear, DateTime
}
public enum ValueAxis
{
    Primary, Secondary, Third, Fourth
}

public enum YAxisSide
{
    Left,
    Right
}
public enum StackMode
{
    None, Stacked, Percent
}

public enum WaterfallPointKind
{
    Change,
    Start,
    Subtotal,
    Total
}

public readonly struct ChartPoint
{
    public string? PivotKey
    {
        get;
    }

    internal ChartPoint(ChartPoint point, string pivotKey)
    {
        this = point;
        PivotKey = pivotKey;
    }

    public WaterfallPointKind WaterfallKind
    {
        get;
    }

    private ChartPoint(string label, double amount, WaterfallPointKind kind) : this(label, amount)
    {
        WaterfallKind = kind;
    }

    public static ChartPoint WaterfallStart(string label, double value)
        => new ChartPoint(label, value, WaterfallPointKind.Start);

    public static ChartPoint WaterfallSubtotal(string label)
        => new ChartPoint(label, 0, WaterfallPointKind.Subtotal);

    public static ChartPoint WaterfallTotal(string label)
        => new ChartPoint(label, 0, WaterfallPointKind.Total);

    public string? Category
    {
        get;
    }
    public string? Source => Target == null ? null : Category;
    public string? Target
    {
        get;
    }
    public string? Row
    {
        get;
    }
    public string? GroupPath
    {
        get;
    }

    public static ChartPoint Tile(string groupPath, string label, double value)
        => new ChartPoint(value, groupPath, label);

    private ChartPoint(double value, string groupPath, string label) : this(label, value)
    {
        if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(groupPath) ||
            groupPath.Split('/').Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Treemap groups and labels must have names.");
        }

        if (value < 0 || !Finite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        GroupPath = groupPath;
    }
    public string? Column => Row == null ? null : Category;

    public static ChartPoint Cell(string column, string row, double? value)
        => new ChartPoint(column, value, row);

    private ChartPoint(string column, double? value, string row) : this(column, value)
    {
        if (string.IsNullOrWhiteSpace(column) || string.IsNullOrWhiteSpace(row))
        {
            throw new ArgumentException("Heatmap cells need a column and a row.");
        }

        Row = row;
    }

    public ChartPoint(string source, string target, double value) : this(source, value)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(target))
        {
            throw new ArgumentException("Sankey endpoints must have names.");
        }

        if (!Finite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        Target = target;
    }
    public double X
    {
        get;
    }
    public DateTime Date
    {
        get;
    }
    public double? Y
    {
        get;
    }
    public double Size
    {
        get;
    }
    public double? Open
    {
        get;
    }
    public double? High
    {
        get;
    }
    public double? Low
    {
        get;
    }
    public bool IsRange => Low.HasValue && !Open.HasValue;

    public static ChartPoint Range(string category, double low, double high)
        => new ChartPoint(new ChartPoint(category, high), low, high);

    public static ChartPoint Range(double x, double low, double high)
        => new ChartPoint(new ChartPoint(x, high), low, high);

    public static ChartPoint Range(DateTime date, double low, double high)
        => new ChartPoint(new ChartPoint(date, high), low, high);

    private ChartPoint(ChartPoint point, double low, double high)
    {
        if (!Finite(low) || !Finite(high) || low > high)
        {
            throw new ArgumentException("Range endpoints must be finite and low must not exceed high.");
        }

        this = point;
        Low = low;
        High = high;
    }

    public double? Close => Y;

    public ChartPoint(DateTime date, double open, double high, double low, double close)
        : this(date.Ticks / (double)TimeSpan.TicksPerDay, open, high, low, close)
    {
        Date = date;
        Kind = AxisKind.DateTime;
    }

    public ChartPoint(string category, double open, double high, double low, double close)
        : this(0, open, high, low, close)
    {
        Category = category ?? throw new ArgumentNullException(nameof(category));
        Kind = AxisKind.Category;
    }

    public ChartPoint(double x, double open, double high, double low, double close) : this(x, close)
    {
        if (!Finite(open) || !Finite(high) || !Finite(low) || !Finite(close) ||
            high < Math.Max(open, close) || low > Math.Min(open, close))
        {
            throw new ArgumentException("OHLC values must be finite and low <= open, close <= high.");
        }

        Open = open;
        High = high;
        Low = low;
    }
    public AxisKind Kind
    {
        get;
    }

    public ChartPoint(string category, double? y) : this(0, y)
    {
        Category = category ?? throw new ArgumentNullException(nameof(category));
        Kind = AxisKind.Category;
    }

    public ChartPoint(DateTime date, double? y) : this(date.Ticks / (double)TimeSpan.TicksPerDay, y)
    {
        Kind = AxisKind.DateTime;
        Date = date;
    }

    public ChartPoint(double x, double? y) : this(x, y, 1)
    {
    }

    public ChartPoint(double x, double? y, double size)
    {
        if (!Finite(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x));
        }

        if (!Finite(size) || size < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        Open = High = Low = null;
        Size = size;
        X = x;
        Y = y.HasValue && Finite(y.Value) ? y : null;
        Kind = AxisKind.Linear;
        Category = null;
        Target = null;
        Row = null;
        GroupPath = null;
        WaterfallKind = WaterfallPointKind.Change;
        PivotKey = null;
        Date = default;
    }

    private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}

public static class ChartData
{
    public static ChartPoint[] Map<T>(IEnumerable<T> rows, Func<T, string> x, Func<T, double?> y)
        => rows.Select(r => new ChartPoint(x(r), y(r))).ToArray();

    public static ChartPoint[] Map<T>(IEnumerable<T> rows, Func<T, double> x, Func<T, double?> y)
        => rows.Select(r => new ChartPoint(x(r), y(r))).ToArray();

    public static ChartPoint[] Map<T>(IEnumerable<T> rows, Func<T, DateTime> x, Func<T, double?> y)
        => rows.Select(r => new ChartPoint(x(r), y(r))).ToArray();
}

public abstract class ObservableObject : INotifyPropertyChanged
{
    protected void RaiseChanged(string name)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    internal virtual ObservableObject CopyForDesign()
    {
        var copy = (ObservableObject)MemberwiseClone();
        copy.PropertyChanged = null;
        return copy;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public sealed partial class ChartModel : ObservableObject
{
    private double? radarMaximum;
    public double? RadarMaximum
    {
        get => radarMaximum;
        set => Set(ref radarMaximum, value == null || (value > 0 && !double.IsInfinity(value.Value))
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private ChartLegend legend = new();
    public ChartLegend Legend
    {
        get => legend;
        set
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (ReferenceEquals(legend, value))
            {
                return;
            }

            legend.PropertyChanged -= OnChanged;
            value.PropertyChanged += OnChanged;
            Set(ref legend, value);
        }
    }

    private ChartTheme theme = ChartTheme.Light;

    public ChartTheme Theme
    {
        get => theme;
        set => Set(ref theme, value ?? throw new ArgumentNullException(nameof(value)));
    }

    internal long Revision
    {
        get; private set;
    }
    internal long DataRevision
    {
        get; private set;
    }
    private string title = "";
    private Func<double, string>? format;
    private Func<double, string>? secondaryFormat;
    private Func<ChartPoint, string>? label;
    private readonly HashSet<SeriesBase> observed = new();
    private int depth;
    private bool dirty;

    public string Title
    {
        get => title;
        set => Set(ref title, value);
    }

    private Func<YAxisSide, double, double?>? yAxisMinimumProvider;

    /// <summary>
    /// Receives the visible Y-axis side and automatic minimum before display scaling.
    /// Return a finite minimum below the effective maximum, or null for automatic.
    /// </summary>
    public Func<YAxisSide, double, double?>? YAxisMinimumProvider
    {
        get => yAxisMinimumProvider;
        set => Set(ref yAxisMinimumProvider, value);
    }

    private Func<YAxisSide, double, double?>? yAxisMaximumProvider;

    /// <summary>
    /// Receives the visible Y-axis side and automatic maximum before display scaling.
    /// Return a finite maximum above the effective minimum, or null for automatic.
    /// </summary>
    public Func<YAxisSide, double, double?>? YAxisMaximumProvider
    {
        get => yAxisMaximumProvider;
        set => Set(ref yAxisMaximumProvider, value);
    }

    public Func<double, string>? ValueFormatter
    {
        get => format;
        set => Set(ref format, value);
    }

    public Func<double, string>? SecondaryValueFormatter
    {
        get => secondaryFormat;
        set => Set(ref secondaryFormat, value);
    }

    private int xAxisLabelMaxLength;

    /// <summary>Maximum text elements before "...". Zero disables the character limit.</summary>
    public int XAxisLabelMaxLength
    {
        get => xAxisLabelMaxLength;
        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            Set(ref xAxisLabelMaxLength, value);
        }
    }

    internal string LimitXAxisLabel(string text)
    {
        if (XAxisLabelMaxLength == 0 || text.Length <= XAxisLabelMaxLength)
        {
            return text;
        }

        // Count text elements so Vietnamese combining marks stay with their letters.
        var elements = System.Globalization.StringInfo.GetTextElementEnumerator(text);
        var count = 0;
        while (elements.MoveNext())
        {
            if (count == XAxisLabelMaxLength)
            {
                return text.Substring(0, elements.ElementIndex) + "...";
            }

            count++;
        }

        return text;
    }

    public Func<ChartPoint, string>? LabelFormatter
    {
        get => label;
        set => Set(ref label, value);
    }

    public ObservableCollection<SeriesBase> Series
    {
        get;
    } = new();
    public event EventHandler? Changed;

    /// <summary>Gets the language and text overrides for this chart and its designer.</summary>
    [Browsable(false)]
    public ChartLocalization Localization
    {
        get;
    } = new();

    public ChartModel()
    {
        Localization.PropertyChanged += (_, _) => RaiseChanged(nameof(Localization));
        AxisX = new CategoryAxis(this);
        AxisY = new NumericAxis(this, ValueAxis.Primary);
        AxisY2 = new NumericAxis(this, ValueAxis.Secondary);
        AxisY3 = new NumericAxis(this, ValueAxis.Third);
        AxisY4 = new NumericAxis(this, ValueAxis.Fourth);
        foreach (var axis in new ChartAxis[] { AxisX, AxisY, AxisY2, AxisY3, AxisY4 })
        {
            axis.PropertyChanged += OnChanged;
        }
        ObserveGuides(ConstantLines);
        ObserveGuides(StripLines);
        legend.PropertyChanged += OnChanged;
        PropertyChanged += OnChanged;
        Series.CollectionChanged += (_, _) =>
        {
            hiddenSeries.Clear();
            levels.Clear();
            foreach (var s in observed)
            {
                s.PropertyChanged -= OnChanged;
            }

            observed.Clear();
            foreach (var s in Series)
            {
                if (observed.Add(s))
                {
                    s.PropertyChanged += OnChanged;
                }
            }

            Refresh();
        };
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if ((sender == this && e.PropertyName == nameof(DataSource)) ||
            (sender == this && e.PropertyName == nameof(Localization) && DataBindingError != null) ||
            (sender is SeriesBase && DataSource != null && e.PropertyName is
                nameof(SeriesBase.XMember) or nameof(SeriesBase.YMember) or nameof(SeriesBase.PointSelector)
                or nameof(ColumnSeries.LowMember) or nameof(SeriesBase.PivotMember)
                or nameof(SeriesBase.PivotAggregation) or nameof(SeriesBase.PivotMissingAsZero)))
        {
            RefreshData();
            return;
        }

        if (depth == 0 && (sender == legend || sender == this &&
            e.PropertyName is nameof(Theme) or nameof(Legend) or nameof(PixelSnapping) or nameof(Localization)))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Notify(sender is SeriesBase && e.PropertyName == nameof(SeriesBase.Items));
        }
    }

    public void BeginUpdate() => depth++;

    public void EndUpdate()
    {
        if (depth == 0)
        {
            throw new InvalidOperationException("Call BeginUpdate first.");
        }

        if (--depth != 0)
        {
            return;
        }
        if (bindingPending)
        {
            RefreshData();
        }
        else if (dirty)
        {
            Notify(false);
        }
    }

    public void Refresh()
    {
        if (DataSource != null || boundSeries.Count != 0)
        {
            RefreshData();
        }
        else
        {
            Notify(true);
        }
    }

    private void Notify(bool data)
    {
        visibleSeries = null;
        displaySeries = null;
        if (data)
        {
            DataRevision++;
        }

        dirty = depth > 0;
        if (!dirty)
        {
            Revision++;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
