import { cartesian, type CartesianOptions, type CartesianSeries } from './cartesian.js';
import { prepare, analysis, type AnalysisOptions, type AnalysisSeries } from './analysis.js';
import { Interactions, type InteractionOptions } from './interaction.js';
import { formatting, rgb, withLegend, type DisplayOptions } from './display.js';
import { pie, type PieOptions } from './pie.js';
import { finance, type FinanceOptions } from './finance.js';
import { radial, type RadialOptions } from './radial.js';
import { maps, type MapsOptions } from './maps.js';
import { type Hit, type Layout, text } from './layout.js';
import { connectClient, render, download, replay } from './vizora.js';

export type Row = Record<string, unknown>;
export interface Series
    extends CartesianSeries,
        AnalysisSeries,
        PieOptions,
        FinanceOptions,
        RadialOptions,
        MapsOptions {
    type:
        | 'column'
        | 'line'
        | 'area'
        | 'bar'
        | 'pie'
        | 'doughnut'
        | 'scatter'
        | 'candlestick'
        | 'waterfall'
        | 'bubble'
        | 'radar'
        | 'gauge'
        | 'funnel'
        | 'heatmap'
        | 'treemap'
        | 'sankey'
        | 'histogram'
        | 'pareto'
        | 'bullet';
    categoryField: string;
    valueField: string;
    name?: string;
    color?: string;
    hoverMode?: 'pushOut' | 'outline' | 'none';
    pushOutDistance?: number;
    childrenField?: string;
}

export interface PointEvent {
    row: Row;
    index: number;
    series: Series;
    category: string;
    value: number;
}

export interface ChartFrame {
    width: number;
    height: number;
    shapes: object[];
    background: number;
    title?: string;
}

export interface ChartOptions extends CartesianOptions, AnalysisOptions, InteractionOptions, DisplayOptions {
    dataSource?: readonly Row[];
    series?: readonly Series[];
    animation?: boolean;
    frame?: ChartFrame | null;
    pointClick?: (event: PointEvent) => void;
    palette?: readonly string[];
}

const colors = ['#5146cf', '#0a9987', '#f29f42', '#ea6985', '#4596d8', '#a372dd', '#cf6042', '#598234'];
const layouts: Partial<Record<Series['type'], (ctx: Layout) => void>> = {
    pie,
    doughnut: pie,
    bullet: analysis,
    candlestick: finance,
    bubble: finance,
    waterfall: finance,
    radar: radial,
    gauge: radial,
    funnel: radial,
    heatmap: maps,
    treemap: maps,
    sankey: maps,
};

export class Chart {
    private options: ChartOptions = {};
    private hits: Hit[] = [];
    private active?: Hit;
    private levels: (readonly Row[])[] = [];
    private start = 0;
    private count = 0;
    private version = 0;
    private disconnect: () => void;
    private width = 0;
    private height = 0;
    private disposed = false;
    private interactions: Interactions;
    private display = formatting({});

    constructor(
        private host: HTMLElement,
        options: ChartOptions,
    ) {
        this.disconnect = connectClient(host, (method, ...args) => {
            if (this.disposed) return;
            if (method === 'Resize') {
                if (this.width !== host.clientWidth || this.height !== this.interactions.height(this.options))
                    this.draw(false);
                return;
            }
            const [version, action, x, y, dx, dy] = args;
            if (version !== this.version || this.options.frame) return;
            if (method === 'Hover') return this.hover(action, x);
            if (method === 'Input') this.input(action, x, y, dx, dy);
        });
        this.interactions = new Interactions(host, (start, count) => {
            this.start = start;
            this.count = count;
            this.draw(false);
        });
        this.update(options);
    }

    update(options: ChartOptions) {
        options = prepare(options);
        this.display = formatting(options);
        const entering = this.options.series?.[0]?.type !== options.series?.[0]?.type;
        this.options = options;
        this.levels = [options.dataSource ?? []];
        this.start = this.count = 0;
        this.draw(options.animation !== false, entering);
    }

    private get rows() {
        return this.levels[this.levels.length - 1];
    }

    private find(x: number, y: number) {
        return this.hits.find((hit) => hit.contains(x, y, hit === this.active));
    }

    private hover(x: number, y: number) {
        const hit = (this.active = this.find(x, y));
        return this.interactions.hover(x, y, hit, this.display.format);
    }

    private input(action: string, x: number, y: number, dx: number, dy: number) {
        if (action === 'click' || action === 'DrillDown') {
            const hit = action === 'click' ? this.find(x, y) : this.active;
            if (!hit) return;
            const p = hit.point;
            const children = p.row[p.series.childrenField ?? 'children'];
            if (Array.isArray(children) && children.length) {
                this.levels.push(children);
                this.start = this.count = 0;
                this.draw(this.options.animation !== false, true);
            }
            this.options.pointClick?.(p);
        } else if (action === 'DrillUp') {
            this.drillUp();
        } else if (action === 'Reset' || action === 'Clear') {
            this.reset();
        } else if (action === 'zoom' || action.startsWith('Zoom')) {
            this.zoom(action === 'ZoomIn' || (action === 'zoom' && dy < 0) ? 1.5 : 1 / 1.5);
        } else if (this.count) {
            const delta =
                action === 'pan'
                    ? Math.round(
                          -this.count *
                              (this.options.series?.[0]?.type === 'bar' ? dy / this.height : dx / this.width),
                      )
                    : action === 'Next'
                      ? 1
                      : -1;
            this.start = Math.max(0, Math.min(this.rows.length - this.count, this.start + delta));
            this.draw(false);
        }
    }

    zoom(factor: number) {
        const type = this.options.series?.[0]?.type;
        if (
            !type ||
            !['column', 'bar', 'area', 'line', 'scatter', 'bubble', 'candlestick', 'waterfall'].includes(
                type,
            ) ||
            this.rows.length < 2 ||
            !(factor > 0)
        ) {
            return;
        }
        const old = this.count || this.rows.length;
        const count = Math.min(this.rows.length, Math.max(1, Math.round(old / factor)));
        this.start = Math.min(
            this.rows.length - count,
            Math.max(0, this.start + Math.floor((old - count) / 2)),
        );
        this.count = count === this.rows.length ? 0 : count;
        this.draw(false);
    }

    reset() {
        this.start = this.count = 0;
        this.levels.length = 1;
        this.draw(false);
    }

    drillUp() {
        if (this.levels.length < 2) return;
        this.levels.pop();
        this.start = this.count = 0;
        this.draw(this.options.animation !== false, true);
    }

    replay() {
        replay(this.host);
    }

    download(name = 'chart.svg') {
        download(this.host, name);
    }

    destroy() {
        this.disposed = true;
        this.interactions.destroy();
        this.disconnect();
    }

    private color(index: number, series?: Series) {
        const palette = this.options.palette?.length ? this.options.palette : colors;
        const value = series?.color ?? palette[index % palette.length];
        return parseInt((/^#[0-9a-f]{6}$/i.test(value) ? value : colors[0]).slice(1), 16);
    }

    private draw(animate: boolean, entering = false) {
        const width = (this.width = this.host.clientWidth);
        const height = (this.height = this.interactions.height(this.options));
        this.hits = [];
        this.active = undefined;
        if (this.disposed || !width || !height) return;
        const shapes: object[] = [];
        const background = this.options.frame?.background ?? rgb(this.options.background ?? 0xffffff);
        const series = this.options.series ?? [];
        if (!this.options.frame && series.length && width >= 150 && height >= 110) {
            const draw = layouts[series[0].type] ?? cartesian;
            withLegend(
                {
                    width,
                    height,
                    series,
                    shapes,
                    background,
                    options: this.options,
                    ...this.display,
                    hits: this.hits,
                    start: this.start,
                    rows: this.rows.slice(this.start, this.count ? this.start + this.count : undefined),
                    allRows: this.rows,
                    color: (index, item) => this.color(index, item),
                },
                draw,
            );
        }
        if (!this.hits.length) shapes.push(text('No data', width / 2 - 22, height / 2));
        render(
            this.host,
            this.options.frame ?? { width, height, background, shapes },
            animate,
            ++this.version,
            entering,
        );
        this.interactions.sync(this.options, this.rows, this.start, this.count, this.hits, shapes);
    }
}
