import type { ChartOptions, PointEvent, Row, Series } from './index.js';

export interface Layout {
    background: number;
    options: ChartOptions;
    format: (value: number, field?: string) => string;
    label: (value: unknown) => string;
    width: number;
    height: number;
    series: readonly Series[];
    rows: readonly Row[];
    allRows?: readonly Row[];
    start: number;
    shapes: object[];
    hits: Hit[];
    color: (index: number, series?: Series) => number;
}

export const ink = 0x516079;

export const short = new Intl.NumberFormat(undefined, { notation: 'compact', maximumFractionDigits: 1 });

export const text = (text: string, x: number, y: number, color = ink, bold = false) => ({
    kind: 'text',
    text,
    x,
    y,
    size: 12,
    font: 'Segoe UI',
    color,
    bold,
});
export const line = (x: number, y: number, x2: number, y2: number, color: number, width = 1) => ({
    kind: 'line',
    x,
    y,
    x2,
    y2,
    color,
    width,
});
export const rect = (x: number, y: number, width: number, height: number, color: number, radius = 3) => ({
    kind: 'rect',
    x,
    y,
    width,
    height,
    radius,
    color,
});
export const fit = (label: string, width: number) => {
    const n = Math.max(1, Math.floor(width / 7));
    return label.length <= n ? label : label.slice(0, n - 1) + '…';
};

export interface Hit {
    anchor?: { x: number; y: number };
    tooltip?: string;
    point: PointEvent;
    contains: (x: number, y: number, active: boolean) => boolean;
    shapes: object[];
    offset?: { index: number; dx: number; dy: number };
}

export function point(row: Row, index: number, series: Series): PointEvent {
    const raw = row[series.valueField];
    const value = typeof raw === 'number' || (typeof raw === 'string' && raw.trim()) ? Number(raw) : NaN;
    return { row, index, series, category: String(row[series.categoryField] ?? ''), value };
}
