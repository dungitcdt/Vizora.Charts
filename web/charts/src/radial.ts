import { Layout, point, rect, text, line, fit, ink } from './layout.js';

export interface RadialOptions {
    maximum?: number;
    pyramid?: boolean;
    radarGrid?: 'circle' | 'polygon';
    neckWidth?: number;
    stageGap?: number;
}

const tau = 2 * Math.PI;
const grid = 0xdce3f1;
const polygon = (points: number[][], color: number, opacity = 1) => ({
    kind: 'polygon',
    points,
    color,
    opacity,
});

export function radial(ctx: Layout) {
    const { series, rows, shapes, hits, width, height, color } = ctx;
    const s = series[0];
    const points = rows.map((r, i) => point(r, i, s)).filter((p) => Number.isFinite(p.value) && p.value >= 0);
    if (!points.length) return;
    if (s.type === 'radar') {
        radar(ctx);
        return;
    }
    const gauge = s.type === 'gauge';
    const max = s.maximum ?? (gauge ? 100 : Math.max(...points.map((p) => p.value)));
    if (!(max > 0) || (!gauge && points.every((p) => p.value === 0))) return;
    shapes.push({ kind: 'series', type: s.type, effect: gauge ? 'gauge' : 'down', x: 0, y: 0, width, height });
    const x = width / 2,
        y = height / 2;
    const radius = Math.min(x, y) - 9;
    const pitch = (radius * 0.87) / points.length;
    const step = (height - 12) / points.length;
    const half = width * 0.46;
    const neck = Math.max(0.03, Math.min(1, s.neckWidth ?? 0.16));
    const total = points.reduce((n, p) => n + p.value, 0);
    let cumulative = 0;
    points.forEach((p, i) => {
        const c = color(i);
        if (gauge) {
            const outer = radius - pitch * (points.length - 1 - i);
            const inner = outer - pitch * 0.81;
            const sweep = 270 * Math.min(1, p.value / max);
            const arc = { kind: 'arc', x, y, inner, outer, start: 45, sweep, color: c, corner: pitch * 0.1 };
            shapes.push({ ...arc, sweep: 270, color: 0xeff2f8 }, arc);
            const r = (outer + inner) / 2;
            if (pitch > 16) {
                shapes.push({
                    ...text(
                        fit(
                            ctx.format(p.value, s.valueField) + ' ' + p.category,
                            Math.min(x - r * 0.707, r * 1.3) * 1.35,
                        ),
                        x + r * 0.707 + 5,
                        y + r * 0.707 - 5,
                        ink,
                        true,
                    ),
                    angle: -45,
                });
            }
            hits.push({
                point: p,
                contains: (a, b) => {
                    const d = Math.hypot(a - x, b - y);
                    const angle = ((Math.atan2(b - y, a - x) * 360) / tau + 315) % 360;
                    return d >= inner && d <= outer && angle <= 270;
                },
                shapes: [{ ...arc, outer: outer + 3, inner: inner - 2, opacity: 0.32 }],
            });
        } else {
            // The area of a similar triangle grows with the square of its height.
            const size = height - 12;
            const top = s.pyramid ? size * Math.sqrt(cumulative / total) : i * step;
            cumulative += p.value;
            const end = s.pyramid ? size * Math.sqrt(cumulative / total) : top + step;
            if (end <= top) return;
            const bottom = end - Math.min((end - top) / 2, Math.max(0, s.stageGap ?? 3));
            const next = points[i + 1]?.value ?? 0;
            const a = s.pyramid ? (half * top) / size : half * Math.min(1, Math.max(neck, p.value / max));
            const b = s.pyramid ? (half * bottom) / size : half * Math.min(1, Math.max(neck, next / max));
            const shape = polygon(
                [
                    [x - a, top + 6],
                    [x + a, top + 6],
                    [x + b, bottom + 6],
                    [x - b, bottom + 6],
                ],
                c,
            );
            shapes.push(shape);
            const label = fit(p.category + ' · ' + ctx.format(p.value, s.valueField), a + b - 6);
            if (bottom - top > 15) {
                const small = a + b < 110;
                const value = small ? ctx.format(p.value, s.valueField) : label;
                shapes.push(text(value, x - value.length * 3.2, 6 + (top + bottom) / 2, 0xffffff, true));
                if (small && x - Math.max(a, b) > 65) {
                    shapes.push(
                        text(
                            fit(p.category, x - Math.max(a, b) - 10),
                            x + Math.max(a, b) + 6,
                            (top + bottom) / 2 + 6,
                        ),
                    );
                }
            }
            hits.push({
                point: p,
                contains: (u, v) =>
                    v >= top + 6 &&
                    v <= bottom + 6 &&
                    Math.abs(u - x) <= a + ((b - a) * (v - top - 6)) / (bottom - top),
                shapes: [{ ...shape, color: 0xffffff, opacity: 0.26 }],
            });
        }
    });
    shapes.push({ kind: 'endSeries' });
}

function radar({ series, rows, width, height, shapes, hits, color }: Layout) {
    if (rows.length < 3) return;
    const groups = series.filter((s) => s.type === 'radar').map((s) => rows.map((r, i) => point(r, i, s)));
    const max =
        series[0].maximum ?? Math.max(...groups.flat().map((p) => (Number.isFinite(p.value) ? p.value : 0)));
    if (!(max > 0)) return;
    const x = width / 2,
        y = height / 2;
    const margin = Math.min(75, x * 0.37);
    const radius = Math.min(x - margin, y - 25);
    const at = (i: number, r: number) => [
        x + r * Math.sin((i * tau) / rows.length),
        y - r * Math.cos((i * tau) / rows.length),
    ];
    for (let ring = 1; ring <= 5; ring++) {
        const r = (radius * ring) / 5;
        if (series[0].radarGrid === 'circle') {
            shapes.push({ kind: 'arc', x, y, inner: r - 1, outer: r, start: 0, sweep: 360, color: grid });
        } else {
            rows.forEach((_, i) => {
                const [a, b] = at(i, r),
                    [c, d] = at(i + 1, r);
                shapes.push(line(a, b, c, d, grid));
            });
        }
    }
    groups[0].forEach((p, i) => {
        const [a, b] = at(i, radius);
        const [u, v] = at(i, radius + 16);
        const label = fit(p.category, Math.max(25, 2 * Math.min(u, width - u)));
        shapes.push(line(x, y, a, b, grid), text(label, u - label.length * 3.2, v));
    });
    groups.forEach((group, k) => {
        const c = color(k, group[0].series);
        const vertices = group.map((p, i) => at(i, radius * Math.max(0, Math.min(1, p.value / max || 0))));
        shapes.push(
            { kind: 'series', type: 'radar', effect: 'radar', x: 0, y: 0, width, height: height },
            polygon(vertices, c, 0.15),
        );
        group.forEach((p, i) => {
            const [a, b] = vertices[i],
                [u, v] = vertices[(i + 1) % vertices.length];
            shapes.push(line(a, b, u, v, c, 2));
            if (!Number.isFinite(p.value)) return;
            shapes.push(rect(a - 4, b - 4, 8, 8, c, 4));
            hits.push({
                point: p,
                contains: (h, j) => Math.hypot(h - a, j - b) < 10,
                shapes: [{ ...rect(a - 10, b - 10, 20, 20, c, 10), opacity: 0.25 }],
            });
        });
        shapes.push({ kind: 'endSeries' });
    });
}
