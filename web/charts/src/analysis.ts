import type { ChartOptions, Row, Series } from './index.js';
import { fit, ink, line, point, rect, text, type Layout } from './layout.js';

export interface AnalysisSeries {
    binCount?: number;
    binWidth?: number;
    bulletTarget?: number;
    thresholds?: readonly number[];
    cumulativeName?: string;
    cumulativeColor?: string;
}

export interface AnalysisOptions {
    pivot?: {
        seriesField: string;
        aggregate?: 'sum' | 'count' | 'average' | 'min' | 'max';
    };
}

export function prepare(options: ChartOptions): ChartOptions {
    const s = options.series?.[0];
    if (!s || options.frame) return options;
    if (s.type === 'histogram') return histogram(options, s);
    if (s.type === 'pareto') return pareto(options, s);
    if (options.pivot) return pivot(options, s, options.pivot);
    return options;
}

interface Cell {
    total: number;
    count: number;
    min: number;
    max: number;
}

function pivot(options: ChartOptions, s: Series, spec: NonNullable<AnalysisOptions['pivot']>): ChartOptions {
    const groups = new Map<string, { category: unknown; cells: Map<string, Cell> }>();
    const fields = new Map<string, string>();
    const { aggregate = 'sum' } = spec;
    for (const row of options.dataSource ?? []) {
        const category = row[s.categoryField];
        const name = row[spec.seriesField];
        if (category == null || name == null) continue;
        const value = aggregate === 'count' ? 1 : point(row, 0, s).value;
        if (!Number.isFinite(value)) continue;
        const key = category instanceof Date ? category.getTime().toString() : String(category);
        const label = String(name);
        if (!fields.has(label)) {
            const field = '__pivot' + fields.size;
            fields.set(label, field === s.categoryField ? '_' + field : field);
        }
        if (!groups.has(key)) groups.set(key, { category, cells: new Map() });
        const cells = groups.get(key)!.cells;
        const cell = cells.get(label) ?? { total: 0, count: 0, min: value, max: value };
        cell.count++;
        cell.total += value;
        cell.min = Math.min(cell.min, value);
        cell.max = Math.max(cell.max, value);
        cells.set(label, cell);
    }

    const series = Array.from(fields, ([name, valueField]) => ({ ...s, name, valueField }));
    const dataSource = Array.from(groups.values(), ({ category, cells }) => {
        const row: Row = { [s.categoryField]: category };
        for (const [label, cell] of cells) {
            row[fields.get(label)!] =
                aggregate === 'average'
                    ? cell.total / cell.count
                    : aggregate === 'min'
                      ? cell.min
                      : aggregate === 'max'
                        ? cell.max
                        : cell.total;
        }
        return row;
    });
    const scaleColumns =
        options.scaleColumns && options.scaleColumns !== '*' && options.scaleColumns.includes(s.valueField)
            ? [...options.scaleColumns, ...fields.values()]
            : options.scaleColumns;
    return { ...options, pivot: undefined, dataSource, series, scaleColumns };
}

// Each bin includes its left edge. Only the final bin includes its right edge.
function histogram(options: ChartOptions, s: Series): ChartOptions {
    const data: number[] = [];
    let min = Infinity;
    let max = -Infinity;
    for (const row of options.dataSource ?? []) {
        const value = point(row, 0, s).value;
        if (!Number.isFinite(value)) continue;
        min = Math.min(min, value);
        max = Math.max(max, value);
        data.push(value);
    }
    const categoryField = s.categoryField === s.valueField ? '__bin' + s.valueField : s.categoryField;
    const series: Series[] = [
        {
            ...s,
            type: 'column',
            gapRatio: 0,
            cornerRadius: 0,
            categoryField,
            name: s.name ?? 'Frequency',
        },
    ];
    if (!data.length) return { ...options, series, dataSource: [] };
    const width = s.binWidth;
    if (width !== undefined && (!Number.isFinite(width) || width <= 0)) {
        throw new RangeError('binWidth must be finite and positive.');
    }
    // Remove decimal arithmetic noise before rounding the number of fixed-width bins.
    const ratio = width ? Number(((max - min) / width).toPrecision(15)) : 0;
    const count =
        min === max
            ? 1
            : width
              ? Math.ceil(ratio)
              : s.binCount === undefined || s.binCount === 0
                ? 1 + Math.ceil(Math.log2(data.length))
                : s.binCount;
    if (!Number.isInteger(count) || count < 1 || count > 10000) {
        throw new RangeError('Histogram requires 1 to 10000 bins.');
    }

    const edges = Array.from({ length: count + 1 }, (_, i) => {
        if (i === count) return max;
        if (i === 0) return min;
        if (width) return Number((min + i * width).toPrecision(15));
        const t = i / count;
        return Number.isFinite(max - min) ? min + (max - min) * t : min * (1 - t) + max * t;
    });
    if (count > 1 && edges.some((v, i) => i > 0 && v <= edges[i - 1])) {
        throw new RangeError('Bin edges overlap at this precision. Reduce the bin count.');
    }
    const counts = Array<number>(count).fill(0);
    for (const value of data) {
        let lo = 0,
            hi = count;
        while (lo + 1 < hi) {
            const mid = (lo + hi) >>> 1;
            if (value < edges[mid]) hi = mid;
            else lo = mid;
        }
        counts[lo]++;
    }
    const labels = edges.map((value) => String(Number(value.toPrecision(6))));
    const names = new Set(labels).size === edges.length ? labels : edges.map(String);
    const dataSource = counts.map((frequency, i) => ({
        [categoryField]:
            min === max ? names[0] : '[' + names[i] + ', ' + names[i + 1] + (i + 1 === count ? ']' : ')'),
        [s.valueField]: frequency,
    }));
    return { ...options, series, dataSource };
}

function pareto(options: ChartOptions, s: Series): ChartOptions {
    const sums = new Map<string, number>();
    for (const row of options.dataSource ?? []) {
        const { category, value } = point(row, 0, s);
        if (!category.trim() || !Number.isFinite(value) || value < 0) continue;
        sums.set(category, (sums.get(category) ?? 0) + value);
    }
    const sorted = Array.from(sums).sort((a, b) => b[1] - a[1]);
    const total = sorted.reduce((sum, [, value]) => sum + value, 0);
    const cumulativeField = ['__cumulative', '__percent', '__share'].find(
        (key) => key !== s.categoryField && key !== s.valueField,
    )!;
    let sum = 0;
    const dataSource =
        total > 0 && Number.isFinite(total)
            ? sorted.map(([name, value]) => {
                  sum += value;
                  return {
                      [s.categoryField]: name,
                      [s.valueField]: value,
                      [cumulativeField]: (sum / total) * 100,
                  };
              })
            : [];
    return {
        ...options,
        dataSource,
        yAxisRight: {
            min: 0,
            max: 100,
            formatter: (value) => value + '%',
            ...options.yAxisRight,
        },
        series: [
            { ...s, type: 'column', yAxis: 'left', name: s.name ?? 'Count' },
            {
                type: 'line',
                name: s.cumulativeName ?? 'Cumulative (%)',
                categoryField: s.categoryField,
                valueField: cumulativeField,
                color: s.cumulativeColor,
                yAxis: 'right',
            },
        ],
    };
}

// Bullets share a horizontal scale. Background bands and target marks stay fixed
// while only the actual value bars animate from the baseline.
export function analysis(ctx: Layout) {
    const { rows, shapes, hits, width, height, format, label } = ctx;
    const s = ctx.series[0];
    const data = rows
        .map((row, i) => point(row, ctx.start + i, s))
        .filter((p) => Number.isFinite(p.value) && p.value >= 0);
    if (!data.length) return;
    const targetKey = s.targetField ?? 'target';
    const target = (row: Row) => {
        const raw = row[targetKey] ?? s.bulletTarget;
        return raw == null || raw === '' ? NaN : Number(raw);
    };
    const limit = data.reduce((high, p) => {
        const mark = target(p.row);
        return Math.max(high, p.value, Number.isFinite(mark) ? mark : 0);
    }, 0);
    const max = Number.isFinite(s.maximum) && s.maximum! > 0 ? s.maximum! : Math.max(1, limit * 1.1);
    const left = Math.min(114, width * 0.25);
    const right = Math.min(74, width * 0.2);
    const span = width - left - right;
    const position = (value: number) => left + span * Math.min(1, Math.max(0, value / max));
    const step = (height - 36) / data.length;
    const track = Math.min(52, step * 0.72);
    const actual = track * 0.45;
    const bands = [...new Set(s.thresholds ?? [max * 0.5, max * 0.8])]
        .filter((v) => Number.isFinite(v) && v > 0 && v < max)
        .sort((a, b) => a - b);
    bands.push(max);
    const color = ctx.color(0, s);
    const bars = [];
    const marks = [];
    for (let i = 0; i < data.length; i++) {
        const p = data[i];
        const y = 6 + (i + 0.5) * step;
        const x = position(p.value);
        const name = label(p.row[s.categoryField]);
        const value = format(p.value, s.valueField);
        const mark = target(p.row);
        let start = left;
        for (let j = 0; j < bands.length; j++) {
            const end = position(bands[j]);
            shapes.push({
                ...rect(start, y - track / 2, end - start, track, 0x577599, 0),
                opacity: 0.31 - 0.22 * (j / Math.max(1, bands.length - 1)),
            });
            start = end;
        }
        bars.push(rect(left, y - actual / 2, x - left, actual, color, 1));
        let tooltip = name + '\n' + (s.name ?? s.valueField) + ' · ' + value;
        if (Number.isFinite(mark) && mark >= 0) {
            const tx = position(mark);
            marks.push(line(tx, y - track * 0.44, tx, y + track * 0.44, 0x172442, 3));
            tooltip += '\n' + targetKey + ' · ' + format(mark, s.valueField);
        }
        if (step >= 16) {
            marks.push(text(fit(name, left - 8), 1, y, ink, true));
            if (s.showValues !== false) {
                marks.push(text(fit(value, right - 8), left + span + 7, y, ink, true));
            }
        }
        hits.push({
            point: p,
            tooltip,
            anchor: { x, y },
            contains: (u, v) => u >= left && u <= left + span && Math.abs(v - y) <= track / 2,
            shapes:
                s.hoverMode === 'none'
                    ? []
                    : [{ ...rect(left, y - track / 2, span, track, color), opacity: 0.12 }],
        });
    }
    shapes.push({ kind: 'series', type: s.type, effect: 'bar', baseline: left });
    for (const b of bars) shapes.push(b);
    shapes.push({ kind: 'endSeries' });
    for (const mark of marks) shapes.push(mark);
    const count = Math.max(1, Math.min(5, Math.floor(span / 74)));
    for (let i = 0; i <= count; i++) {
        const value = max * (i / count);
        const caption = fit(format(value, s.valueField), Math.min(span / count, right * 2));
        const x = position(value);
        shapes.push(
            line(x, height - 28, x, height - 23, ink),
            text(caption, x - caption.length * 3.4, height - 12),
        );
    }
}
