import { type Layout, point, text, line, ink } from './layout.js';
import { rgb, type RgbColor } from './display.js';

export interface PieOptions {
    /** Width in logical pixels. Defaults to 2. Zero hides the lines. */
    separatorWidth?: number;
    /** Defaults to the current chart background. */
    separatorColor?: RgbColor | null;
    startAngle?: number;
    sweepAngle?: number;
    explodeDistance?: number;
    holeRatio?: number;
    labelPosition?: 'inside' | 'outside';
    showLeaderLines?: boolean;
    showLabels?: boolean;
}

export function pie(ctx: Layout) {
    const { width, height, rows, series, shapes, color, hits } = ctx;
    const s = series[0];
    const points = rows.map((r, i) => point(r, i, s)).filter((p) => Number.isFinite(p.value) && p.value > 0);
    const total = points.reduce((n, p) => n + p.value, 0);
    if (!total || !Number.isFinite(total)) return;
    const outside = s.showLabels !== false && s.labelPosition === 'outside';
    const arcSize = Math.max(1, Math.min(360, s.sweepAngle ?? 360));
    const initial = (s.startAngle ?? -90) % 360;
    const half = arcSize === 180 && Math.abs(initial) === 180;
    const x = width / 2;
    const room = Math.min(x - (outside ? 53 : 6), half ? height - 26 : height / 2 - 6);
    const mode = s.hoverMode ?? 'pushOut';
    const distance = mode === 'pushOut' ? Math.min(room * 0.24, Math.max(0, s.pushOutDistance ?? 10)) : 0;
    const explode = points.length > 1 ? Math.min(room * 0.33, Math.max(0, s.explodeDistance ?? 0)) : 0;
    const separatorWidth = s.separatorWidth ?? 2;
    if (!Number.isFinite(separatorWidth) || separatorWidth < 0) {
        throw new RangeError('separatorWidth must be finite and nonnegative.');
    }
    const separatorColor = s.separatorColor == null ? ctx.background : rgb(s.separatorColor);
    const outer = room - distance - explode;
    const inner = s.type === 'pie' ? 0 : outer * Math.min(0.96, Math.max(0, s.holeRatio ?? 0.58));
    const y = half ? (height + room) / 2 : height / 2;
    let start = initial;
    shapes.push({ kind: 'series', type: s.type, effect: 'pie', baseline: start, sweep: arcSize });
    const separators: object[] = [];
    const labels: object[] = [];
    const external: { x: number; y: number; color: number; label: string; side: number }[] = [];
    let previousSweep = (points[points.length - 1].value / total) * arcSize;
    for (const p of points) {
        const index = p.index;
        const sweep = (p.value / total) * arcSize;
        const mid = ((start + sweep / 2) * Math.PI) / 180;
        const dx = Math.cos(mid),
            dy = Math.sin(mid);
        const cx = x + dx * explode,
            cy = y + dy * explode;
        const arc = {
            kind: 'arc',
            start,
            sweep,
            x: cx,
            y: cy,
            inner,
            outer,
            color: color(index),
            corner: s.cornerRadius ?? 0,
        };
        const begin = { kind: 'slice', index },
            end = { kind: 'end' };
        shapes.push(begin, arc, end);
        // Match ChartRenderer.DrawCircular, including partial rings and tiny slices.
        const limit = Math.min(previousSweep, sweep) * outer * Math.PI / 540;
        if (separatorWidth > 0 && points.length > 1 && limit >= 0.75 && explode === 0 &&
            (p !== points[0] || arcSize === 360)) {
            const angle = start * Math.PI / 180;
            const ux = Math.cos(angle);
            const uy = Math.sin(angle);
            separators.push(line(x + inner * ux, y + inner * uy, x + outer * ux, y + outer * uy,
                separatorColor, Math.min(separatorWidth, limit)));
        }
        previousSweep = sweep;
        const pct = Math.round((p.value / total) * 100) + '%';
        const r = inner ? (outer + inner) / 2 : outer * 0.66;
        if (outside) {
            external.push({
                x: cx + dx * outer,
                y: cy + dy * outer,
                color: arc.color,
                label: pct,
                side: dx >= 0 ? 1 : -1,
            });
        } else if (s.showLabels !== false && (r * sweep * Math.PI) / 180 > 42 && outer - inner > 26) {
            labels.push(begin, text(pct, cx + r * dx - pct.length * 3.5, cy + r * dy, 0xffffff, true), end);
        }
        const inside = (a: number, b: number) => {
            const radius = Math.hypot(a, b);
            const angle = ((Math.atan2(b, a) * 180) / Math.PI - arc.start + 1080) % 360;
            return radius >= inner && radius <= outer && angle < sweep;
        };
        hits.push({
            point: p,
            offset: distance ? { index, dx: dx * distance, dy: dy * distance } : undefined,
            contains: (a, b, active) =>
                inside(a - cx, b - cy) || (active && inside(a - cx - dx * distance, b - cy - dy * distance)),
            shapes: mode === 'outline' ? [{ ...arc, inner: outer, outer: outer + 5 }] : [],
        });
        start += sweep;
    }
    for (const side of [-1, 1]) {
        const group = external
            .filter((l) => l.side === side)
            .sort((a, b) => a.y - b.y)
            .slice(0, Math.floor(height / 17));
        let next = 9;
        group.forEach((l, i) => {
            const pos = Math.min(height - 9 - 17 * (group.length - i - 1), Math.max(next, l.y));
            next = pos + 17;
            const edge = x + side * (room + 10);
            if (s.showLeaderLines !== false) {
                labels.push(line(l.x, l.y, edge, pos, l.color), line(edge, pos, edge + side * 6, pos, l.color));
            }
            labels.push(text(l.label, edge + (side > 0 ? 9 : -9 - l.label.length * 7), pos, ink, true));
        });
    }
    shapes.push({ kind: 'endSeries' }, ...separators, ...labels);
    if (inner > 45) {
        const value = ctx.format(total, s.valueField);
        if (value.length * 7 < inner * 1.85)
            shapes.push(text(value, x - value.length * 3.5, y - (half ? 17 : 0), ink, true));
    }
}
