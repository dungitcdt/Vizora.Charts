import type { PointEvent, Series } from './index.js';
import { fit, ink, line, point, rect, text, type Layout } from './layout.js';

type Side = 'left' | 'right';

export interface CartesianSeries {
    curve?: 'linear' | 'step' | 'spline';
    stacking?: 'none' | 'normal' | 'percent';
    stackGroup?: string;
    lowField?: string;
    highField?: string;
    yAxis?: Side;
    showValues?: boolean;
    labelColor?: string;
    labelBackground?: string;
    cornerRadius?: number;
    gapRatio?: number;
}

interface Axis {
    min?: number;
    max?: number;
    title?: string;
    visible?: boolean;
    color?: string;
    maxLength?: number;
    formatter?: (value: number) => string;
}

interface Guide {
    axis?: Side;
    color?: string;
    label?: string;
}

export interface CartesianOptions {
    xAxis?: Axis;
    yAxis?: Axis;
    yAxisRight?: Axis;
    referenceLines?: readonly (Guide & { value: number })[];
    referenceBands?: readonly (Guide & { from: number; to: number })[];
    dataLabels?: {
        visible?: boolean;
        color?: string;
        background?: string;
        formatter?: (event: PointEvent) => string;
    };
}

interface Sample {
    event: PointEvent;
    from: number;
    to: number;
    x: number;
    ratio?: number;
}

function rgb(value: string | undefined, fallback: number) {
    return value && /^#[a-f0-9]{6}$/i.test(value) ? parseInt(value.slice(1), 16) : fallback;
}

function read(value: unknown) {
    return typeof value === 'number' || (typeof value === 'string' && value.trim()) ? Number(value) : NaN;
}

function prepare(ctx: Layout, horizontal: boolean) {
    const totals = new Map<string, number[]>();
    const offsets = new Map<string, number[]>();
    const slots = new Set<string>();
    const list = ctx.series.filter((s) =>
        horizontal ? s.type === 'bar' : ['column', 'line', 'scatter', 'area'].includes(s.type),
    );
    const numeric = !horizontal && list.some((s) => s.xField);
    const series = list.map((s, k) => {
        const side = s.yAxis ?? 'left';
        const isBar = horizontal || s.type === 'column';
        const stacked = !s.lowField && (isBar || s.type === 'area') && s.stacking && s.stacking !== 'none';
        const stack = stacked ? [side, s.type, s.stacking, s.stackGroup ?? ''].join(':') : '';
        const slot = stack || String(k);
        if (isBar) slots.add(slot);
        const data = ctx.rows.map((row, i): Sample | null => {
            const event = point(row, ctx.start + i, s);
            const x = numeric ? read(row[s.xField ?? s.categoryField]) : i;
            const from = s.lowField ? read(row[s.lowField]) : 0;
            const to = s.lowField && s.highField ? read(row[s.highField]) : event.value;
            if (![x, from, to].every(Number.isFinite)) return null;
            event.value = to;
            event.category = ctx.label(row[s.categoryField]);
            if (stack) {
                const key = stack + (to < 0 ? '-' : '+');
                if (!totals.has(key)) {
                    totals.set(key, new Array(ctx.rows.length).fill(0));
                    offsets.set(key, new Array(ctx.rows.length).fill(0));
                }
                totals.get(key)![i] += Math.abs(to);
            }
            return { event, x, from, to };
        });
        return { s, k, side, data, stack, slot, isBar };
    });

    // Positive and negative values accumulate independently within each axis and stack group.
    for (const { s, stack, data } of series) {
        if (!stack) continue;
        data.forEach((d, i) => {
            if (!d) return;
            const key = stack + (d.to < 0 ? '-' : '+');
            const offset = offsets.get(key)!;
            if (s.stacking === 'percent') {
                d.ratio = (d.to / (totals.get(key)![i] || 1)) * 100;
                d.to = d.ratio;
            }
            d.from = offset[i];
            d.to += d.from;
            offset[i] = d.to;
        });
    }
    return { series, slots: [...slots], numeric };
}

function scale(values: number[], axis: Axis, length: number, project: (t: number) => number) {
    let min = values.reduce((n, v) => Math.min(n, v), Infinity);
    let max = values.reduce((n, v) => Math.max(n, v), -Infinity);
    if (!Number.isFinite(min) || !Number.isFinite(max)) {
        min = 0;
        max = 1;
    }
    if (min === max) {
        const padding = Math.abs(min) * 0.1 || 1;
        min = min === 0 ? 0 : min - padding;
        max += padding;
    }
    const customMin = Number.isFinite(axis.min);
    const customMax = Number.isFinite(axis.max);
    if (customMin) min = axis.min!;
    if (customMax) max = axis.max!;
    if (max <= min) {
        if (customMin) max = min + 1;
        else min = max - 1;
    }
    const count = Math.max(1, Math.min(6, Math.floor(length / 45)));
    const rough = (max - min) / count;
    const power = Math.pow(10, Math.floor(Math.log10(rough))) || 1;
    const step = ([1, 2, 2.5, 5, 10].find((v) => v * power >= rough) ?? 10) * power;
    if (!customMin) min = Math.floor(min / step) * step;
    if (!customMax) max = Math.ceil(max / step) * step;
    const ticks: number[] = [min];
    for (let i = 1; i <= 7 && i * step < max - min - step * 0.3; i++) {
        ticks.push(Number((min + i * step).toPrecision(12)));
    }
    ticks.push(max);
    const position = (v: number) => project(Math.max(0, Math.min(1, (v - min) / (max - min))));
    return { min, max, ticks, position };
}

type XY = [number, number];

// Sample a slope-limited cubic to avoid overshooting local extrema or bridging missing rows.
function segment(points: (XY | null)[], index: number, mode: Series['curve']): XY[] {
    const a = points[index - 1]!;
    const b = points[index]!;
    if (mode === 'step') return [a, [b[0], a[1]], b];
    if (mode !== 'spline' || b[0] === a[0]) return [a, b];
    const dx = b[0] - a[0];
    const slope = (b[1] - a[1]) / dx;
    function tangent(p: XY, other: XY | null | undefined) {
        if (!other || other[0] === p[0]) return slope;
        const next = (other[1] - p[1]) / (other[0] - p[0]);
        return next * slope <= 0 ? 0 : (2 * slope * next) / (slope + next);
    }
    const left = tangent(a, points[index - 2]) * dx;
    const right = tangent(b, points[index + 1]) * dx;
    const steps = Math.max(1, Math.min(20, Math.ceil(Math.abs(dx) / 5)));
    return Array.from({ length: steps + 1 }, (_, i) => {
        const t = i / steps,
            u = 1 - t;
        return [a[0] + dx * t, a[1] + (b[1] - a[1]) * t * t * (3 - 2 * t) + (left * u - right * t) * u * t];
    });
}

export function cartesian(ctx: Layout) {
    const { options, rows, shapes, hits } = ctx;
    if (!rows.length || !ctx.series.length) return;
    const horizontal = ctx.series[0].type === 'bar';
    const { series, slots, numeric } = prepare(ctx, horizontal);
    if (!series.length) return;
    const hasRight = series.some((g) => g.side === 'right');
    const hasLeft = series.some((g) => g.side === 'left');
    const cat = options.xAxis ?? {};
    const axes = { left: options.yAxis ?? {}, right: options.yAxisRight ?? {} };
    const showLeft = hasLeft && axes.left.visible !== false;
    const showRight = hasRight && axes.right.visible !== false;
    const showX = cat.visible !== false;
    const pad = Math.min(70, ctx.width * 0.26);
    const x = horizontal ? (showX ? pad + 14 : 14) : showLeft ? pad : 14;
    const y = horizontal && showRight ? 34 : axes.left.title || axes.right.title ? 30 : 16;
    const width = Math.max(1, ctx.width - x - (horizontal ? 24 : showRight ? pad : 22));
    const height = Math.max(
        1,
        ctx.height - y - ((horizontal ? showLeft : showX) ? 36 : 14) - (cat.title ? 17 : 0),
    );
    const pitch = (horizontal ? height : width) / rows.length;
    const bounds = { x, y, width, height };
    const labels: object[] = [];
    const axisValues: Record<Side, number[]> = { left: [], right: [] };
    const xValues: number[] = [];
    const references = options.referenceLines ?? [];
    const bands = options.referenceBands ?? [];
    for (const { side, data, s } of series) {
        for (const d of data) {
            if (!d) continue;
            axisValues[side].push(d.to);
            if (s.type !== 'scatter' || s.lowField) axisValues[side].push(d.from);
            if (numeric) xValues.push(d.x);
        }
    }
    for (const guide of references) {
        if (Number.isFinite(guide.value)) axisValues[guide.axis ?? 'left'].push(guide.value);
    }
    for (const band of bands) {
        if (Number.isFinite(band.from) && Number.isFinite(band.to))
            axisValues[band.axis ?? 'left'].push(band.from, band.to);
    }
    const valueScale = (side: Side) => {
        const items = series.filter((g) => g.side === side);
        const percent = items.length > 0 && items.every((g) => g.s.stacking === 'percent');
        if (percent) {
            // Avoid an extra tick caused by accumulated rounding errors at 100%.
            axisValues[side] = axisValues[side].map((v) => Math.round(v * 1e9) / 1e9);
        }
        const axis = axes[side];
        const range = scale(axisValues[side], axis, horizontal ? width : height, (t) =>
            horizontal ? x + width * t : y + height * (1 - t),
        );
        const fmt = (v: number) =>
            axis.formatter?.(v) ?? (percent ? v + '%' : ctx.format(v, items[0]?.s.valueField));
        return { ...range, fmt };
    };
    const scales = { left: valueScale('left'), right: valueScale('right') };
    const categoryScale = scale(xValues, cat, width, (t) => x + width * t);
    const center = (i: number) => (horizontal ? y : x) + (i + 0.5) * pitch;
    function drawGuide(guide: Guide, from: number, to?: number) {
        const range = scales[guide.axis ?? 'left'];
        if (!Number.isFinite(from) || (to != null && !Number.isFinite(to))) return;
        if (Math.max(from, to ?? from) < range.min || Math.min(from, to ?? from) > range.max) return;
        const a = range.position(from),
            b = range.position(to ?? from);
        const pos = Math.min(a, b),
            size = Math.abs(b - a);
        const c = rgb(guide.color, to == null ? 0xd14360 : 0x48a299);
        if (to != null) {
            const box = horizontal ? rect(pos, y, size, height, c, 0) : rect(x, pos, width, size, c, 0);
            shapes.push({ ...box, opacity: 0.16 });
        } else {
            shapes.push(horizontal ? line(a, y, a, y + height, c, 2) : line(x, a, x + width, a, c, 2));
        }
        if (guide.label) {
            const label = fit(guide.label, width - 8);
            const lx = horizontal
                ? Math.max(x, Math.min(pos + 4, x + width - label.length * 7))
                : x + width - label.length * 7 - 5;
            labels.push(text(label, lx, horizontal ? y + 9 : Math.max(y + 6, pos - 9), c, true));
        }
    }
    for (const band of bands) drawGuide(band, band.from, band.to);
    for (const side of ['left', 'right'] as const) {
        const right = side === 'right';
        if (right ? !showRight : !showLeft) continue;
        const axis = axes[side],
            range = scales[side];
        const c = rgb(axis.color, ink);
        if (axis.title) {
            const title = fit(axis.title, width / 2);
            shapes.push(text(title, right ? x + width - title.length * 7 : x, 10, c, true));
        }
        for (const tick of range.ticks) {
            const v = range.position(tick);
            const label = fit(range.fmt(tick), horizontal ? 48 : pad - 7);
            if (!right || !showLeft) {
                shapes.push(
                    horizontal ? line(v, y, v, y + height, 0xe8ecf3) : line(x, v, x + width, v, 0xe8ecf3),
                );
            }
            shapes.push(
                horizontal
                    ? text(label, v - label.length * 3.3, right ? y - 14 : y + height + 16, c)
                    : text(label, right ? x + width + 6 : x - 7 - label.length * 7, v, c),
            );
        }
    }
    if (showX) {
        const c = rgb(cat.color, ink);
        if (cat.title) {
            const title = fit(cat.title, width);
            shapes.push(text(title, x + width / 2 - title.length * 3.3, ctx.height - 9, c, true));
        }
        if (numeric) {
            for (const tick of categoryScale.ticks) {
                const label = fit(cat.formatter?.(tick) ?? ctx.format(tick, series[0].s.xField), 44);
                shapes.push(text(label, categoryScale.position(tick) - label.length * 3.3, y + height + 17, c));
            }
        } else {
            const stride = Math.max(1, Math.ceil((horizontal ? 19 : 50) / pitch));
            rows.forEach((row, i) => {
                if (i % stride) return;
                const raw = row[series[0].s.categoryField];
                let value = typeof raw === 'number' && cat.formatter ? cat.formatter(raw) : ctx.label(raw);
                if (cat.maxLength && cat.maxLength > 0 && value.length > cat.maxLength) {
                    value = value.slice(0, cat.maxLength) + '…';
                }
                const label = fit(value, horizontal ? x - 10 : Math.min(pitch * stride - 3, pitch + 2 * x - 6));
                shapes.push(
                    horizontal
                        ? text(label, 4, center(i), c)
                        : text(label, center(i) - label.length * 3.3, y + height + 17, c),
                );
            });
        }
    }

    const marks: Layout['hits'] = [];
    const ordered = series.slice().sort((a, b) => Number(b.isBar) - Number(a.isBar));
    const gap = Math.min(0.95, Math.max(0, ordered.find((g) => g.isBar)?.s.gapRatio ?? 0.25));
    const bar = Math.min(gap === 0 ? pitch : 64, (pitch * (1 - gap)) / Math.max(1, slots.length));
    for (const { s, side, slot, k, data, isBar, stack } of ordered) {
        const range = scales[side];
        const color = ctx.color(k, s);
        const effect = isBar ? s.type : s.type === 'scatter' ? 'grow' : 'across';
        shapes.push({ kind: 'series', type: s.type, effect, ...bounds, baseline: range.position(0) });
        const valid = (d: Sample | null): d is Sample =>
            d !== null && (!numeric || (d.x >= categoryScale.min && d.x <= categoryScale.max));
        const pos = (d: Sample, i: number) => (numeric ? categoryScale.position(d.x) : center(i));
        if (s.type === 'area' || s.type === 'line') {
            const upper = data.map((d, i): XY | null => (valid(d) ? [pos(d, i), range.position(d.to)] : null));
            const lower = data.map((d, i): XY | null =>
                valid(d) ? [pos(d, i), range.position(d.from)] : null,
            );
            function stroke(path: XY[]) {
                for (let j = 1; j < path.length; j++) {
                    const [a, b] = path[j - 1],
                        [u, v] = path[j];
                    shapes.push(line(a, b, u, v, color, 2.5));
                }
            }
            for (let i = 1; i < data.length; i++) {
                if (!upper[i] || !upper[i - 1]) continue;
                const edge = segment(upper, i, s.curve);
                if (s.type === 'area') {
                    const base = segment(lower, i, s.curve);
                    shapes.push({
                        kind: 'polygon',
                        color,
                        opacity: stack ? 0.62 : 0.24,
                        points: [...edge, ...base.reverse()],
                    });
                    if (s.lowField) stroke(base);
                }
                stroke(edge);
            }
        }

        data.forEach((d, i) => {
            if (!valid(d)) return;
            const p = d.event;
            const position = pos(d, i);
            const a = range.position(d.from);
            const b = range.position(d.to);
            const origin = position + (slots.indexOf(slot) - slots.length / 2) * bar;
            const thickness = bar * (slots.length === 1 || !gap ? 1 : 0.92);
            const radius = Math.max(0, s.cornerRadius ?? (stack ? 0 : 3));
            const length = Math.max(0.8, Math.abs(b - a));
            const box = !isBar
                ? rect(position - 4, b - 4, 8, 8, color, 4)
                : horizontal
                  ? rect(Math.min(a, b), origin, length, thickness, color, radius)
                  : rect(origin, Math.min(a, b), thickness, length, color, radius);
            if (isBar) {
                if (Math.max(d.to, d.from) < range.min || Math.min(d.to, d.from) > range.max) return;
                shapes.push({ ...box, origin: a });
            } else {
                if (d.to < range.min || d.to > range.max) return;
                shapes.push(box);
            }
            const anchor = horizontal
                ? { x: b, y: box.y + box.height / 2 }
                : { x: box.x + box.width / 2, y: b };
            const field = s.highField ?? s.valueField;
            const baseLabel = ctx.format(d.to, field);
            const value = s.lowField
                ? ctx.format(d.from, s.lowField) + ' – ' + baseLabel
                : d.ratio != null
                  ? Number(d.ratio.toFixed(1)) + '%'
                  : side === 'right' && axes.right.formatter
                    ? axes.right.formatter(p.value)
                    : ctx.format(p.value, s.valueField);
            const tooltip =
                s.lowField || d.ratio != null || numeric || side === 'right'
                    ? p.category +
                      '\n' +
                      (numeric ? 'X ' + ctx.format(d.x, s.xField) + '   ' : '') +
                      (s.name ?? s.valueField) +
                      ' · ' +
                      value
                    : undefined;
            const pad = isBar ? 0 : 7;
            const highlight = {
                ...box,
                x: box.x - 4,
                y: box.y - 4,
                width: box.width + 8,
                height: box.height + 8,
                radius: box.radius + 4,
                opacity: 0.28,
            };
            const band = s.type === 'area' && s.lowField;
            marks.push({
                point: p,
                anchor,
                tooltip,
                contains: (u, v) =>
                    (u >= box.x - pad &&
                        u <= box.x + box.width + pad &&
                        v >= box.y - pad &&
                        v <= box.y + box.height + pad) ||
                    (!!band &&
                        Math.abs(u - position) <= pitch / 2 &&
                        v >= Math.min(a, b) &&
                        v <= Math.max(a, b)),
                shapes: s.hoverMode === 'none' ? [] : [highlight],
            });
            const style = options.dataLabels;
            if (!(s.showValues ?? style?.visible)) return;
            const label = fit(
                style?.formatter?.(p) ?? value,
                horizontal ? width : Math.min(width, Math.max(42, pitch - 4)),
            );
            if (!label) return;
            const w = label.length * 7 + 8;
            const inside = isBar && !!stack && length > (horizontal ? w : 20);
            const cx = inside
                ? box.x + box.width / 2
                : horizontal
                  ? b + (b >= a ? 1 : -1) * (w / 2 + 4)
                  : anchor.x;
            const cy = inside ? box.y + box.height / 2 : horizontal ? anchor.y : b + (b <= a ? -13 : 13);
            const left = Math.min(x + width - w, Math.max(x, cx - w / 2));
            const top = Math.min(y + height - 10, Math.max(10, cy));
            const bg = s.labelBackground ?? style?.background;
            if (bg) labels.push(rect(left, top - 9, w, 18, rgb(bg, 0xffffff)));
            labels.push(
                text(
                    label,
                    left + 4,
                    top,
                    rgb(s.labelColor ?? style?.color, inside && !bg ? 0xffffff : ink),
                    true,
                ),
            );
        });
        shapes.push({ kind: 'endSeries' });
    }
    for (const guide of references) drawGuide(guide, guide.value);
    for (const mark of marks.reverse()) hits.push(mark);
    for (const label of labels) shapes.push(label);
}
