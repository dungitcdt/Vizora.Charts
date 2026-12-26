import { Layout, point, rect, line, text, fit, ink } from './layout.js';

export interface FinanceOptions {
    openField?: string;
    highField?: string;
    lowField?: string;
    closeField?: string;
    candleStyle?: 'candlestick' | 'ohlc';
    risingColor?: string;
    fallingColor?: string;
    totalField?: string;
    showConnectors?: boolean;
    showValues?: boolean;
    xField?: string;
    sizeField?: string;
    bubbleRadius?: number;
}

type Datum = ReturnType<typeof point>;
const grid = 0xe8ecf3;

function numeric(value: unknown): number {
    if (typeof value === 'number' || (typeof value === 'string' && value.trim())) {
        return Number(value);
    }
    return NaN;
}

function tint(hex: string | undefined, fallback: number) {
    return hex && /^#[a-f\d]{6}$/i.test(hex) ? parseInt(hex.slice(1), 16) : fallback;
}

// Generate readable ticks for prices and numeric axes, including a constant data set.
function axis(values: number[], start: number, end: number, count: number) {
    let low = Infinity;
    let high = -Infinity;
    for (const v of values) {
        low = Math.min(low, v);
        high = Math.max(high, v);
    }
    if (low === high) {
        const pad = Math.abs(low) * 0.05 || 1;
        low -= pad;
        high += pad;
    }
    const target = (high - low) / Math.max(1, count);
    const base = 10 ** Math.floor(Math.log10(target));
    const step = ([1, 2, 2.5, 5, 10].find((n) => base * n >= target) ?? 10) * base;
    const first = Math.floor(low / step);
    const last = Math.ceil(high / step);
    const ticks = [];
    for (let i = 0; i <= Math.min(last - first, count + 2); i++) {
        ticks.push((first + i) * step);
    }
    const scale = (value: number) => start + ((end - start) * (value / step - first)) / (last - first);
    return { scale, ticks };
}

function plot(ctx: Layout, values: number[], pad = 0) {
    const x = 58;
    const y = 20;
    const width = ctx.width - x - 15;
    const height = ctx.height - y - 34;
    const pitch = width / ctx.rows.length;
    const count = Math.min(6, Math.max(1, Math.floor((height - 2 * pad) / 44)));
    const vertical = axis(values, y + height - pad, y + pad, count);
    for (const tick of vertical.ticks) {
        const pos = vertical.scale(tick);
        const label = ctx.format(tick, ctx.series[0].valueField);
        ctx.shapes.push(
            line(x, pos, width + x, pos, tick === 0 ? 0xb6c1d3 : grid),
            text(label, Math.max(1, x - 10 - label.length * 7), pos),
        );
    }
    const center = (p: Datum) => x + (p.index - ctx.start + 0.5) * pitch;
    if (!pad) {
        const stride = Math.max(1, Math.ceil(54 / pitch));
        ctx.rows.forEach((row, i) => {
            if (i % stride) return;
            const label = fit(ctx.label(row[ctx.series[0].categoryField]), stride * pitch - 6);
            const left = Math.min(ctx.width - 7 * label.length - 2, x + (i + 0.5) * pitch - label.length * 3.5);
            ctx.shapes.push(text(label, left, y + height + 18));
        });
    }
    return { x, y, width, height, pitch, center, scale: vertical.scale };
}

function register(
    ctx: Layout,
    p: Datum,
    cx: number,
    width: number,
    a: number,
    b: number,
    color: number,
    tooltip: string,
) {
    const top = Math.min(a, b);
    const bottom = Math.max(a, b);
    ctx.hits.push({
        point: p,
        contains: (x, y) => Math.abs(x - cx) <= Math.max(width, 5) / 2 && y >= top - 3 && y <= bottom + 3,
        shapes:
            p.series.hoverMode === 'none'
                ? []
                : [
                      {
                          ...rect(cx - width / 2 - 3, top - 3, width + 6, bottom - top + 6, color),
                          opacity: 0.22,
                      },
                  ],
        tooltip,
    });
}

function candles(ctx: Layout) {
    const s = ctx.series[0];
    const bars = ctx.rows.flatMap((row, i) => {
        const open = numeric(row[s.openField ?? 'open']);
        const high = numeric(row[s.highField ?? 'high']);
        const low = numeric(row[s.lowField ?? 'low']);
        const close = numeric(row[s.closeField ?? s.valueField]);
        if (
            ![open, high, low, close].every(Number.isFinite) ||
            low > Math.min(open, close) ||
            high < Math.max(open, close)
        )
            return [];
        const p = point(row, i + ctx.start, s);
        return [{ p: { ...p, value: close }, open, high, low, close }];
    });
    if (!bars.length) return;
    const area = plot(
        ctx,
        bars.flatMap((b) => [b.low, b.high]),
    );
    const { x, y, width, height, scale } = area;
    const w = Math.max(1, Math.min(38, area.pitch * 0.62));
    const up = tint(s.risingColor ?? s.color, 0x009681);
    const down = tint(s.fallingColor, 0xe04b54);
    ctx.shapes.push({ kind: 'series', type: s.type, effect: 'across', x, y, width, height });
    for (const { p, open, high, low, close } of bars) {
        const cx = area.center(p);
        const color = close >= open ? up : down;
        const top = scale(high);
        const bottom = scale(low);
        const a = scale(open);
        const b = scale(close);
        const thickness = Math.min(2, w);
        ctx.shapes.push(line(cx, top, cx, bottom, color, thickness));
        if (s.candleStyle === 'ohlc') {
            ctx.shapes.push(
                line(cx - w / 2, a, cx, a, color, thickness),
                line(cx, b, cx + w / 2, b, color, thickness),
            );
        } else {
            const h = Math.max(1.5, Math.abs(a - b));
            ctx.shapes.push(rect(cx - w / 2, (a + b - h) / 2, w, h, color, 1));
        }
        register(
            ctx,
            p,
            cx,
            w,
            top,
            bottom,
            color,
            p.category +
                '\nO ' +
                ctx.format(open, s.openField ?? 'open') +
                '   H ' +
                ctx.format(high, s.highField ?? 'high') +
                '\nL ' +
                ctx.format(low, s.lowField ?? 'low') +
                '   C ' +
                ctx.format(close, s.closeField ?? s.valueField),
        );
    }
    ctx.shapes.push({ kind: 'endSeries' });
}

function waterfall(ctx: Layout) {
    const s = ctx.series[0];
    let balance = 0;
    const steps: { p: Datum; from: number; to: number; total: boolean }[] = [];
    // Accumulate hidden steps as well so horizontal panning never changes the balance.
    const source = ctx.allRows ?? ctx.rows;
    const offset = ctx.allRows ? 0 : ctx.start;
    for (let i = 0; i < source.length && i + offset < ctx.start + ctx.rows.length; i++) {
        const row = source[i];
        const p = point(row, i + offset, s);
        const total = row[s.totalField ?? 'total'] === true;
        const from = total ? 0 : balance;
        const to = total && row[s.valueField] == null ? balance : from + p.value;
        if (!Number.isFinite(to)) continue;
        balance = to;
        if (p.index >= ctx.start) {
            steps.push({ p: { ...p, value: to - from }, from, to, total });
        }
    }
    if (!steps.length) return;
    const area = plot(ctx, [0, ...steps.flatMap((b) => [b.from, b.to])]);
    const { x, y, width, height, scale } = area;
    const bar = Math.min(80, area.pitch * 0.69);
    const up = tint(s.risingColor, 0x009681);
    const down = tint(s.fallingColor, 0xdc485c);
    const labels: object[] = [];
    let previous: { right: number; end: number } | undefined;
    ctx.shapes.push({ kind: 'series', type: s.type, effect: 'across', x, y, width, height });
    for (const { p, from, to, total } of steps) {
        const cx = area.center(p);
        const left = cx - bar / 2;
        const a = scale(from);
        const b = scale(to);
        const h = Math.max(1, Math.abs(a - b));
        const color = total || !p.value ? ctx.color(0, s) : p.value > 0 ? up : down;
        if (previous && s.showConnectors !== false) {
            ctx.shapes.push(line(previous.right, previous.end, left, total ? b : a, 0x96a3b5, 1.25));
        }
        previous = { right: left + bar, end: b };
        ctx.shapes.push(rect(left, (a + b - h) / 2, bar, h, color, 2));
        const label = (!total && p.value > 0 ? '+' : '') + ctx.format(p.value, s.valueField);
        if (s.showValues !== false && area.pitch > label.length * 7 + 6) {
            labels.push(text(label, cx - label.length * 3.5, b + (b <= a ? -10 : 10), ink, true));
        }
        register(
            ctx,
            p,
            cx,
            bar,
            a,
            b,
            color,
            p.category +
                '\n' +
                (total
                    ? ctx.format(to, s.valueField)
                    : ctx.format(p.value, s.valueField) +
                      ' · ' +
                      ctx.format(from, s.valueField) +
                      ' → ' +
                      ctx.format(to, s.valueField)),
        );
    }
    ctx.shapes.push({ kind: 'endSeries' }, ...labels);
}

function bubbles(ctx: Layout) {
    const series = ctx.series.filter((s) => s.type === 'bubble');
    const points = series.flatMap((s, group) =>
        ctx.rows.flatMap((row, i) => {
            const p = point(row, ctx.start + i, s);
            const x = numeric(row[s.xField ?? 'x']);
            const size = numeric(row[s.sizeField ?? 'size']);
            if (![x, p.value, size].every(Number.isFinite) || size <= 0) return [];
            return [{ p, x, size, group }];
        }),
    );
    if (!points.length) return;
    const radius = Math.min(
        (ctx.width - 73) / 4,
        (ctx.height - 54) / 4,
        Math.max(1, series[0].bubbleRadius ?? 28),
    );
    const pad = radius + 3;
    const area = plot(
        ctx,
        points.map((b) => b.p.value),
        pad,
    );
    const { x, y, width, height, scale } = area;
    const horizontal = axis(
        points.map((b) => b.x),
        x + pad,
        x + width - pad,
        Math.min(8, Math.floor((width - pad * 2) / 75)),
    );
    for (const tick of horizontal.ticks) {
        const pos = horizontal.scale(tick);
        const label = ctx.format(tick, series[0].xField ?? 'x');
        ctx.shapes.push(
            line(pos, y, pos, y + height, grid),
            text(label, pos - label.length * 3.5, y + height + 18),
        );
    }
    const largest = points.reduce((max, p) => Math.max(max, p.size), 0);
    ctx.shapes.push({ kind: 'series', type: 'bubble', effect: 'grow', x, y, width, height });
    for (const item of points.sort((a, b) => b.size - a.size)) {
        const { p, size, group } = item;
        const cx = horizontal.scale(item.x);
        const cy = scale(p.value);
        const r = Math.max(1, radius * Math.sqrt(size / largest));
        const color = ctx.color(series.length === 1 ? p.index : group, p.series);
        ctx.shapes.push({ ...rect(cx - r, cy - r, r * 2, r * 2, color, r), opacity: 0.8 });
        const halo = r + 4;
        ctx.hits.push({
            point: p,
            contains: (a, b) => Math.hypot(cx - a, cy - b) <= Math.max(r, 3),
            shapes:
                p.series.hoverMode === 'none'
                    ? []
                    : [
                          {
                              ...rect(cx - halo, cy - halo, halo * 2, halo * 2, color, halo),
                              opacity: 0.26,
                          },
                      ],
            tooltip:
                [p.category, p.series.name].filter(Boolean).join(' · ') +
                '\nX ' +
                ctx.format(item.x, p.series.xField ?? 'x') +
                '   Y ' +
                ctx.format(p.value, p.series.valueField) +
                '\n' +
                (p.series.sizeField ?? 'size') +
                ' · ' +
                ctx.format(size, p.series.sizeField ?? 'size'),
        });
    }
    // Small circles are drawn last and should win hit testing where circles overlap.
    ctx.hits.reverse();
    ctx.shapes.push({ kind: 'endSeries' });
}

export function finance(ctx: Layout): void {
    if (!ctx.rows.length) return;
    switch (ctx.series[0]?.type) {
        case 'candlestick':
            candles(ctx);
            break;
        case 'waterfall':
            waterfall(ctx);
            break;
        case 'bubble':
            bubbles(ctx);
            break;
    }
}
