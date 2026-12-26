import { hierarchy, treemap, treemapDice, treemapSlice, treemapSquarify } from 'd3-hierarchy';
import { sankey } from 'd3-sankey';
import { Layout, point, rect, text, fit, ink } from './layout.js';
import type { PointEvent } from './index.js';

export interface MapsOptions {
    rowField?: string;
    groupField?: string;
    targetField?: string;
    treeMapLayout?: 'squarified' | 'horizontal' | 'vertical';
}

function cell(ctx: Layout, p: PointEvent, box: ReturnType<typeof rect>, tooltip: string) {
    const { x, y, width, height } = box;
    if (width <= 0 || height <= 0) return;
    ctx.shapes.push(box);
    ctx.hits.push({
        point: p,
        tooltip,
        contains: (a, b) => a >= x && a <= x + width && b >= y && b <= y + height,
        shapes: [{ ...box, color: 0xffffff, opacity: 0.32 }],
    });
}

export function maps(ctx: Layout) {
    const { rows, series, width, height, shapes } = ctx;
    const s = series[0];
    const points = rows
        .map((r, i) => point(r, i, s))
        .filter((p) => Number.isFinite(p.value) && (s.type === 'heatmap' || p.value > 0));
    if (!points.length) return;
    shapes.push({
        kind: 'series',
        type: s.type,
        effect: s.type === 'sankey' ? 'across' : 'grow',
        x: 0,
        y: 0,
        width,
        height,
    });
    if (s.type === 'sankey') flow(ctx, points);
    else if (s.type === 'heatmap') heat(ctx, points);
    else tree(ctx, points);
    shapes.push({ kind: 'endSeries' });
}

function heat(ctx: Layout, points: PointEvent[]) {
    const { width, height, shapes, color } = ctx;
    const row = (p: PointEvent) => String(p.row[p.series.rowField ?? 'row'] ?? '');
    const xs = [...new Set(points.map((p) => p.category))];
    const ys = [...new Set(points.map(row))];
    const cols = new Map(xs.map((v, i) => [v, i]));
    const lines = new Map(ys.map((v, i) => [v, i]));
    const w = (width - 52) / xs.length,
        h = (height - 32) / ys.length;
    const low = points.reduce((n, p) => Math.min(n, p.value), Infinity);
    const high = points.reduce((n, p) => Math.max(n, p.value), -Infinity);
    const base = color(0, points[0].series);
    points.forEach((p) => {
        const x = 50 + cols.get(p.category)! * w,
            y = 2 + lines.get(row(p))! * h;
        const t = high === low ? 0.65 : 0.1 + (0.9 * (p.value - low)) / (high - low);
        const shade = [16, 8, 0].reduce(
            (v, b) => v | (Math.round(255 * (1 - t) + t * ((base >> b) & 255)) << b),
            0,
        );
        cell(
            ctx,
            p,
            rect(x, y, w * 0.96, h * 0.95, shade, 4),
            row(p) + ' · ' + p.category + ' — ' + ctx.format(p.value, p.series.valueField),
        );
        const label = ctx.format(p.value, p.series.valueField);
        if (w > label.length * 7 + 5 && h > 20)
            shapes.push(
                text(label, x + w * 0.48 - label.length * 3.4, y + h * 0.48, t > 0.68 ? 0xffffff : ink),
            );
    });
    xs.forEach((v, i) => {
        if (i % Math.ceil(32 / w) === 0)
            shapes.push(text(fit(v, Math.max(32, w)), 50 + (i + 0.48) * w - v.length * 3, height - 14));
    });
    ys.forEach((v, i) => {
        if (i % Math.ceil(16 / h) === 0) shapes.push(text(fit(v, 46), 3, 2 + (i + 0.48) * h));
    });
}

interface Branch {
    name: string;
    item?: PointEvent;
    children?: Branch[];
}

function tree(ctx: Layout, points: PointEvent[]) {
    const { shapes, width, height, color } = ctx;
    const s = points[0].series;
    const mode = s.treeMapLayout;
    const horizontal = mode === 'horizontal';
    const groups = new Map<string, Branch[]>();
    for (const p of points) {
        const key = String(p.row[s.groupField ?? 'group'] ?? '');
        if (!groups.has(key)) groups.set(key, []);
        groups.get(key)!.push({ name: p.category, item: p });
    }
    const grouped = groups.size > 1 || !groups.has('');
    const children = grouped ? Array.from(groups, ([name, children]) => ({ name, children })) : groups.get('')!;
    const root = hierarchy<Branch>({ name: '', children })
        .sum((d) => d.item?.value ?? 0)
        .sort((a, b) => b.value! - a.value!);
    const header = (d: { depth: number }) => grouped && d.depth === 1;
    const run = treemap<Branch>()
        .size([width, height])
        .paddingInner(3)
        .tile(horizontal ? treemapSlice : mode === 'vertical' ? treemapDice : treemapSquarify)
        .paddingLeft((d) => (horizontal && header(d) ? 26 : 0))
        .paddingTop((d) => (!horizontal && header(d) ? 26 : 0));
    const layout = run(root);
    layout.children?.forEach((group, i) => {
        const c = color(i);
        const w = group.x1 - group.x0,
            h = group.y1 - group.y0;
        if (group.children) {
            const label = fit(group.data.name, (horizontal ? h : w) - 4);
            shapes.push(
                rect(group.x0, group.y0, horizontal ? Math.min(w, 24) : w, horizontal ? h : Math.min(h, 24), c),
            );
            if (w > 20 && h > 20) {
                shapes.push(
                    horizontal
                        ? {
                              ...text(
                                  label,
                                  group.x0 + 12,
                                  group.y0 + h / 2 + label.length * 3,
                                  0xffffff,
                                  true,
                              ),
                              angle: -90,
                          }
                        : text(label, group.x0 + w / 2 - label.length * 3, group.y0 + 12, 0xffffff, true),
                );
            }
        }
        for (const leaf of group.leaves()) {
            const p = leaf.data.item!;
            const w = leaf.x1 - leaf.x0,
                h = leaf.y1 - leaf.y0;
            const shade = ((c & 0xfefefe) >> 1) + 0x7f7f7f;
            cell(
                ctx,
                p,
                rect(leaf.x0, leaf.y0, w, h, shade),
                p.category + ' · ' + ctx.format(p.value, p.series.valueField),
            );
            if (w < 18 || h < 14) continue;
            const label = fit(p.category, w - 4);
            const x = leaf.x0 + w / 2,
                y = leaf.y0 + h / 2;
            shapes.push(text(label, x - label.length * 3.2, y - (h > 44 ? 9 : 0), 0x162141, true));
            const value = ctx.format(p.value, p.series.valueField);
            if (h > 44 && w > value.length * 7)
                shapes.push(text(value, x - value.length * 3.3, y + 10, 0x162141));
        }
    });
}

function flow(ctx: Layout, points: PointEvent[]) {
    const { width, height, shapes, hits, color } = ctx;
    const target = (p: PointEvent) => String(p.row[p.series.targetField ?? 'target'] ?? '');
    const links = points
        .filter((p) => target(p) && p.category)
        .map((p) => ({ source: p.category, target: target(p), value: p.value, item: p }));
    if (!links.length) return;
    const nodes = [...new Set(links.flatMap((l) => [l.source, l.target]))].map((name) => ({ name }));
    const compute = sankey<{ name: string }, { item: PointEvent }>()
        .nodeId((n) => n.name)
        .nodeWidth(14)
        .nodePadding(Math.min(18, height / nodes.length / 2))
        .extent([
            [5, 10],
            [width - 5, height - 10],
        ]);
    let graph;
    try {
        graph = compute({ nodes, links });
    } catch (error) {
        if (!(error instanceof Error && error.message === 'circular link')) throw error;
        shapes.push(text('Sankey requires acyclic links', 8, 25));
        return;
    }
    for (const link of graph.links) {
        if (typeof link.source !== 'object' || typeof link.target !== 'object') continue;
        const x = link.source.x1!,
            dx = link.target.x0! - x;
        const y = link.y0!,
            dy = link.y1! - y,
            r = link.width! / 2;
        const mid = (t: number) => y + dy * t * t * (3 - 2 * t);
        const side = (sign: number) =>
            Array.from({ length: 33 }, (_, i) => [x + (dx * i) / 32, mid(i / 32) + sign * r]);
        const ribbon = {
            kind: 'polygon',
            points: [...side(-1), ...side(1).reverse()],
            color: color(link.source.index!),
            opacity: 0.34,
        };
        shapes.push(ribbon);
        hits.push({
            point: link.item,
            tooltip:
                link.source.name +
                ' → ' +
                link.target.name +
                ' · ' +
                ctx.format(link.value, link.item.series.valueField),
            contains: (a, b) => a >= x && a <= x + dx && Math.abs(b - mid((a - x) / dx)) <= r,
            shapes: [{ ...ribbon, opacity: 0.55 }],
        });
    }
    for (const n of graph.nodes) {
        const x = n.x0!,
            y = n.y0!,
            h = n.y1! - y;
        const left = x > width / 2;
        const label = fit(n.name, Math.min(115, width / 3));
        const p = point(
            { [points[0].series.categoryField]: n.name, [points[0].series.valueField]: n.value },
            n.index!,
            points[0].series,
        );
        hits.unshift({
            point: p,
            tooltip: n.name + ' · ' + ctx.format(n.value!, p.series.valueField),
            contains: (a, b) => a >= x && a <= x + 14 && b >= y && b <= y + h,
            shapes: [{ ...rect(x - 2, y, 18, h, color(n.index!)), opacity: 0.35 }],
        });
        shapes.push(
            rect(x, y, 14, h, color(n.index!)),
            text(label, left ? x - 8 - label.length * 7 : x + 20, y + h / 2, 0x182443, true),
        );
    }
}
