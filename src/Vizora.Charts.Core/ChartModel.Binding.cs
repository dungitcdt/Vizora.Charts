using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Vizora.Charts;

public sealed partial class ChartModel
{
    private object? dataSource;
    private bool bindingPending;
    private bool previewBinding;
    private readonly HashSet<SeriesBase> boundSeries = new();
    private SourceObserver? observer;
    private object? observedList;

    [Browsable(false)]
    public object? DataSource
    {
        get => dataSource;
        set
        {
            if (ReferenceEquals(dataSource, value))
            {
                return;
            }
            if (value != null && (value is string || value is not (IListSource or IEnumerable)))
            {
                throw new ArgumentException("DataSource must implement IEnumerable or IListSource.", nameof(value));
            }

            observer?.Detach(observedList);
            observedList = null;
            observer = null;
            Set(ref dataSource, value);
        }
    }

    [Browsable(false)]
    public string? DataBindingError
    {
        get; private set;
    }

    internal void BindPreview(object source)
    {
        previewBinding = true;
        DataSource = source;
    }

    public void RefreshData() => RefreshData(true);

    private void RefreshData(bool updateSubscriptions)
    {
        if (depth != 0)
        {
            bindingPending = true;
            return;
        }

        bindingPending = false;
        BeginUpdate();
        try
        {
            var list = dataSource is IListSource source ? source.GetList() : (IEnumerable?)dataSource;
            if (!ReferenceEquals(observedList, list))
            {
                updateSubscriptions = true;
                observer?.Detach(observedList);
                observedList = list;
                observer = list == null || previewBinding ? null : new SourceObserver(this, list);
            }

            var mapped = Series.Where(s => list != null &&
                    (s.YMember.Length > 0 || s.PointSelector != null || s.PivotMember.Length > 0))
                .Distinct().ToArray();
            foreach (var previous in boundSeries.Except(mapped).ToArray())
            {
                if (Series.Contains(previous))
                {
                    previous.Items = Array.Empty<ChartPoint>();
                }
                boundSeries.Remove(previous);
            }

            var rows = mapped.Length == 0 ? Array.Empty<object>() : list!.Cast<object>().ToArray();
            if (updateSubscriptions)
            {
                observer?.ObserveRows(rows);
            }
            var reader = new BindingReader(rows.Length == 0 ? null : list as ITypedList, Localization);
            var results = new List<(SeriesBase Series, ChartPoint[] Points)>();
            DataBindingError = null;
            foreach (var series in mapped)
            {
                if (series.PivotMember.Length > 0)
                {
                    try
                    {
                        results.Add((series, PivotTable.Build(series, rows, reader)));
                    }
                    catch (FormatException error)
                    {
                        DataBindingError = $"{series.Name} · {error.Message}";
                        break;
                    }
                    continue;
                }

                var points = new ChartPoint[rows.Length];
                for (var i = 0; i < rows.Length; i++)
                {
                    try
                    {
                        points[i] = reader.Read(series, rows[i], i);
                    }
                    catch (Exception e) when (e is ArgumentException or InvalidCastException or FormatException
                        or OverflowException or KeyNotFoundException or System.Reflection.TargetInvocationException)
                    {
                        DataBindingError = Localization.Format(ChartTextKey.BindingError, i + 1, series.Name, e.GetBaseException().Message);
                        break;
                    }
                }
                results.Add((series, points));
                if (DataBindingError != null)
                {
                    break;
                }
            }

            if (DataBindingError == null)
            {
                foreach (var result in results)
                {
                    boundSeries.Add(result.Series);
                    if (!result.Series.Items.SequenceEqual(result.Points))
                    {
                        result.Series.Items = result.Points;
                    }
                }
            }
            Notify(true);
        }
        finally
        {
            EndUpdate();
        }
    }

    // Publishers can outlive a window. A source must not keep its chart alive.
    private sealed class SourceObserver : IEqualityComparer<INotifyPropertyChanged>
    {
        private readonly WeakReference<ChartModel> target;
        private readonly bool watchItems;
        private readonly HashSet<INotifyPropertyChanged> items;

        internal SourceObserver(ChartModel model, object list)
        {
            target = new WeakReference<ChartModel>(model);
            items = new HashSet<INotifyPropertyChanged>(this);
            if (list is IBindingList binding && binding.SupportsChangeNotification)
            {
                binding.ListChanged += ListChanged;
                watchItems = list is IRaiseItemChangedEvents { RaisesItemChangedEvents: false };
            }
            else
            {
                if (list is INotifyCollectionChanged collection)
                {
                    collection.CollectionChanged += CollectionChanged;
                }
                watchItems = true;
            }
        }

        public bool Equals(INotifyPropertyChanged? x, INotifyPropertyChanged? y) => ReferenceEquals(x, y);
        public int GetHashCode(INotifyPropertyChanged item) => RuntimeHelpers.GetHashCode(item);

        internal void ObserveRows(object[] rows)
        {
            if (!watchItems)
            {
                return;
            }
            foreach (var item in items)
            {
                item.PropertyChanged -= ItemChanged;
            }
            items.Clear();
            foreach (var row in rows)
            {
                if (row is INotifyPropertyChanged item && items.Add(item))
                {
                    item.PropertyChanged += ItemChanged;
                }
            }
        }

        internal void Detach(object? list)
        {
            if (list is IBindingList binding && binding.SupportsChangeNotification)
            {
                binding.ListChanged -= ListChanged;
            }
            else if (list is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged -= CollectionChanged;
            }
            ObserveRows(Array.Empty<object>());
        }

        private void ListChanged(object? sender, ListChangedEventArgs e) => Update(sender);
        private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Update(sender);
        private void ItemChanged(object? sender, PropertyChangedEventArgs e) => Update(sender, false);

        private void Update(object? sender, bool updateSubscriptions = true)
        {
            if (target.TryGetTarget(out var model))
            {
                model.RefreshData(updateSubscriptions);
            }
            else
            {
                Detach(sender);
            }
        }
    }
}
