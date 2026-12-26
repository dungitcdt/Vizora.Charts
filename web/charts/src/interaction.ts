import type { ChartOptions, Row } from './index.js';
import { type Hit, line } from './layout.js';

export interface InteractionOptions {
    crosshair?: boolean;
    sharedTooltip?: boolean;
    linkGroup?: string;
    rangeSelector?: boolean;
}

type Plot = { x: number; y: number; width: number; height: number };
type RangeChange = (start: number, count: number) => void;
const rangeHeight = 54;
const zoomable = new Set(['column', 'bar', 'line', 'area', 'scatter', 'bubble', 'candlestick', 'waterfall']);
const groups = new Map<string, Set<Interactions>>();

function supportsRange(options: ChartOptions) {
    return !options.frame && zoomable.has(options.series?.[0]?.type ?? '');
}

function anchor(hit: Hit) {
    if (hit.anchor) return hit.anchor;
    const box = hit.shapes[0] as (Plot & { kind: string }) | undefined;
    if (box?.kind === 'rect') return { x: box.x + box.width / 2, y: box.y + box.height / 2 };
    return undefined;
}

// These controls persist across redraws to preserve thumb dragging and keyboard focus.
class RangeSelector {
    private readonly panel = document.createElement('div');
    private readonly first: HTMLInputElement;
    private readonly last: HTMLInputElement;

    constructor(host: HTMLElement, change: RangeChange) {
        this.panel.className = 'vizora-range';
        this.panel.style.cssText =
            'display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:14px;' +
            'padding:4px 12px;box-sizing:border-box;height:' +
            rangeHeight +
            'px;font:12px/20px system-ui;' +
            'color:#43516b;background:#f7f9fc;border-radius:6px';
        this.panel.addEventListener('keydown', (event) => event.stopPropagation());
        const slider = (key: string, name: string) => {
            const label = document.createElement('label');
            const caption = document.createElement('div');
            caption.style.cssText = 'overflow:hidden;text-overflow:ellipsis;white-space:nowrap';
            const input = document.createElement('input');
            input.type = 'range';
            input.min = '0';
            input.step = '1';
            input.dataset.range = key;
            input.setAttribute('aria-label', name);
            input.style.cssText = 'width:100%;margin:0;accent-color:#5146cf;cursor:pointer;height:22px';
            label.style.cssText = 'display:block;min-width:0';
            label.append(caption, input);
            this.panel.append(label);
            return input;
        };
        this.first = slider('start', 'Start');
        this.last = slider('end', 'End');
        this.panel.addEventListener('input', (event) => {
            const a = this.first.valueAsNumber;
            const b = this.last.valueAsNumber;
            const start = event.target === this.first ? Math.min(a, b) : a;
            const end = event.target === this.last ? Math.max(a, b) : b;
            change(start, start === 0 && end === Number(this.last.max) ? 0 : end - start + 1);
        });
        host.append(this.panel);
    }

    update(rows: readonly Row[], field: string, start: number, end: number) {
        const set = (input: HTMLInputElement, index: number) => {
            const value = String(rows[index]?.[field] ?? (rows.length ? index + 1 : '—'));
            input.max = String(Math.max(0, rows.length - 1));
            input.disabled = rows.length < 2;
            input.value = String(index);
            input.setAttribute('aria-valuetext', value);
            input.previousElementSibling!.textContent = input.getAttribute('aria-label') + ' · ' + value;
        };
        set(this.first, start);
        set(this.last, end);
    }

    destroy() {
        this.panel.remove();
    }
}

export class Interactions {
    private selector?: RangeSelector;
    private options: ChartOptions = {};
    private plot?: Plot;
    private hits: readonly Hit[] = [];
    private group?: string;
    private start = 0;
    private count = 0;
    private length = 0;
    private receiving = false;
    private svg: SVGSVGElement;
    private marker?: SVGGElement;

    constructor(
        private host: HTMLElement,
        private change: RangeChange,
    ) {
        this.svg = host.querySelector('svg')!;
        this.svg.addEventListener('pointerleave', this.clear);
        this.svg.addEventListener('pointerdown', this.clear);
        this.svg.addEventListener('pointercancel', this.clear);
    }

    height(options: ChartOptions) {
        const h = this.host.clientHeight;
        return options.rangeSelector && supportsRange(options) && h >= 110 + rangeHeight ? h - rangeHeight : h;
    }

    sync(
        options: ChartOptions,
        rows: readonly Row[],
        start: number,
        count: number,
        hits: Hit[],
        shapes: object[],
    ) {
        const enabled = supportsRange(options);
        this.options = options;
        this.hits = enabled ? hits : [];
        this.plot = enabled
            ? (shapes.find((shape) => 'kind' in shape && shape.kind === 'series') as Plot | undefined)
            : undefined;
        this.svg.style.height = '100%';
        if (this.height(options) < this.host.clientHeight) {
            this.svg.style.height = 'calc(100% - ' + rangeHeight + 'px)';
            this.selector ??= new RangeSelector(this.host, this.change);
            this.selector.update(
                rows,
                options.series![0].categoryField,
                start,
                Math.max(0, start + (count || rows.length) - 1),
            );
        } else {
            this.selector?.destroy();
            this.selector = undefined;
        }

        const changed = this.start !== start || this.count !== count;
        this.start = start;
        this.count = count;
        this.length = rows.length;
        this.clear();
        const group = enabled ? options.linkGroup : undefined;
        if (this.group !== group) {
            this.leaveGroup();
            if (group) {
                this.group = group;
                const peers = groups.get(group) ?? new Set<Interactions>();
                const first = peers.values().next().value;
                peers.add(this);
                groups.set(group, peers);
                if (first) this.receiveRange(first);
            }
        } else if (changed && !this.receiving) {
            this.eachPeer((peer) => peer.receiveRange(this));
        }
    }

    private leaveGroup() {
        if (!this.group) return;
        const group = groups.get(this.group);
        group?.delete(this);
        if (!group?.size) groups.delete(this.group);
        this.group = undefined;
    }

    private eachPeer(visit: (peer: Interactions) => void) {
        if (!this.group) return;
        groups.get(this.group)?.forEach((peer) => {
            if (peer !== this) visit(peer);
        });
    }

    // Align ranges by row position. A zero count means all rows.
    private receiveRange(sender: Interactions) {
        if (!this.length || !sender.length) return;
        const start = Math.floor((sender.start * this.length) / sender.length);
        const end = Math.ceil(((sender.start + sender.count) * this.length) / sender.length);
        const count = sender.count && end - start < this.length ? end - start : 0;
        if (start === this.start && count === this.count) return;
        this.receiving = true;
        try {
            this.change(start, count);
        } finally {
            this.receiving = false;
        }
    }

    private get horizontal() {
        return this.options.series?.[0]?.type === 'bar';
    }

    private nearest(x: number, y: number) {
        let best: Hit | undefined;
        let distance = Infinity;
        for (const hit of this.hits) {
            const pos = anchor(hit);
            if (!pos) continue;
            const delta = Math.abs(this.horizontal ? pos.y - y : pos.x - x);
            if (delta < distance) {
                best = hit;
                distance = delta;
            }
        }
        return best;
    }

    hover(x: number, y: number, hit: Hit | undefined, format: (v: number, field?: string) => string) {
        const { crosshair, sharedTooltip } = this.options;
        const plot = this.plot;
        const inside =
            plot && x >= plot.x && x <= plot.x + plot.width && y >= plot.y && y <= plot.y + plot.height;
        const snap = inside && (sharedTooltip || this.group) ? (hit ?? this.nearest(x, y)) : hit;
        this.eachPeer((peer) => peer.highlight(snap));
        const shapes: object[] = [];
        if (crosshair && inside) {
            const guide = sharedTooltip && snap && anchor(snap);
            const a = guide && !this.horizontal ? guide.x : x;
            const b = guide && this.horizontal ? guide.y : y;
            shapes.push(
                line(a, plot.y, a, plot.y + plot.height, 0x8291ac),
                line(plot.x, b, plot.x + plot.width, b, 0x8291ac),
            );
        }
        const selected = sharedTooltip ? snap : hit;
        if (!selected) return { shapes };
        const p = selected.point;
        const summary = (h: Hit) => {
            const { category, series, value } = h.point;
            if (h.tooltip) {
                const header = category + '\n';
                return h.tooltip.startsWith(header) ? h.tooltip.slice(header.length) : h.tooltip;
            }
            return (series.name ?? series.valueField) + ' · ' + format(value, series.valueField);
        };
        if (sharedTooltip && this.hits.length) {
            const row = this.hits.filter((h) => h.point.index === p.index);
            if (row.length > 1) {
                const series = this.options.series ?? [];
                row.sort((a, b) => series.indexOf(a.point.series) - series.indexOf(b.point.series));
                for (const h of row) shapes.push(...h.shapes);
                return {
                    text: [p.category, ...row.map(summary)].join('\n'),
                    shapes,
                };
            }
        }
        shapes.push(...selected.shapes);
        return {
            text: selected.tooltip ?? p.category + '\n' + summary(selected),
            shapes,
            offset: selected.offset,
        };
    }

    private highlight(source?: Hit) {
        this.marker?.remove();
        this.marker = undefined;
        const plot = this.plot;
        if (!source || !plot) return;
        const matches = this.hits.filter((h) => h.point.category === source.point.category);
        const first = matches.find((h) => h.point.index === source.point.index) ?? matches[0];
        if (!first) return;
        const center = anchor(first);
        if (!center) return;
        const ns = 'http://www.w3.org/2000/svg';
        const group = document.createElementNS(ns, 'g');
        group.setAttribute('pointer-events', 'none');
        group.setAttribute('class', 'vizora-linked-hover');
        const guide = document.createElementNS(ns, 'line');
        guide.setAttribute('x1', String(this.horizontal ? plot.x : center.x));
        guide.setAttribute('x2', String(this.horizontal ? plot.x + plot.width : center.x));
        guide.setAttribute('y1', String(this.horizontal ? center.y : plot.y));
        guide.setAttribute('y2', String(this.horizontal ? center.y : plot.y + plot.height));
        guide.setAttribute('stroke', '#657695');
        guide.setAttribute('stroke-dasharray', '4 3');
        group.append(guide);
        for (const hit of matches) {
            if (hit.point.index !== first.point.index) continue;
            const pos = anchor(hit);
            if (!pos) continue;
            const dot = document.createElementNS(ns, 'circle');
            dot.setAttribute('cx', String(pos.x));
            dot.setAttribute('cy', String(pos.y));
            dot.setAttribute('r', '5');
            dot.setAttribute('fill', '#17213b');
            dot.setAttribute('stroke', '#fff');
            dot.setAttribute('stroke-width', '2');
            group.append(dot);
        }
        this.svg.append(group);
        this.marker = group;
    }

    private clear = () => {
        this.highlight();
        this.eachPeer((peer) => peer.highlight());
    };

    destroy() {
        this.clear();
        this.leaveGroup();
        this.selector?.destroy();
        this.svg.removeEventListener('pointerleave', this.clear);
        this.svg.removeEventListener('pointercancel', this.clear);
        this.svg.removeEventListener('pointerdown', this.clear);
    }
}
