import type { ChartOptions } from './index.js';
import { fit, rect, text, ink, type Layout } from './layout.js';

const scales = {
    none: 1,
    thousand: 1e3,
    tenThousand: 1e4,
    hundredThousand: 1e5,
    million: 1e6,
    tenMillion: 1e7,
    hundredMillion: 1e8,
    billion: 1e9,
    tenBillion: 1e10,
    hundredBillion: 1e11,
    trillion: 1e12,
};

export type RgbColor = string | number;

export function rgb(value: RgbColor): number {
    if (typeof value === 'string' && /^#[0-9a-f]{6}$/i.test(value)) {
        return parseInt(value.slice(1), 16);
    }
    if (typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= 0xffffff) {
        return value;
    }
    throw new RangeError('Expected #RRGGBB or a 24-bit RGB integer.');
}

export interface DisplayOptions {
    background?: RgbColor;
    locale?: string;
    numericScaleUnit?: keyof typeof scales;
    scaleColumns?: '*' | readonly string[];
    numberFormat?: string | Intl.NumberFormatOptions;
    scaledNumberFormat?: string | Intl.NumberFormatOptions;
    dateFormat?: 'd' | Intl.DateTimeFormatOptions;
    hideZeroValues?: boolean;
    legend?: {
        visible?: boolean;
        position?: 'top' | 'bottom' | 'left' | 'right';
        fontSize?: number;
        fontFamily?: string;
        color?: string;
        bold?: boolean;
    };
}

export function formatting(options: DisplayOptions) {
    function numeric(spec: DisplayOptions['numberFormat']) {
        if (typeof spec !== 'string') return new Intl.NumberFormat(options.locale, spec);
        const parts = /^([NFP])(\d{0,2})$/i.exec(spec);
        if (!parts) throw new RangeError('Expected N, F or P followed by the number of decimals');
        const digits = Number(parts[2] || 2);
        return new Intl.NumberFormat(options.locale, {
            style: parts[1].toUpperCase() === 'P' ? 'percent' : 'decimal',
            useGrouping: parts[1].toUpperCase() !== 'F',
            minimumFractionDigits: digits,
            maximumFractionDigits: digits,
        });
    }
    const normal = numeric(options.numberFormat ?? 'N1');
    const scaled = numeric(options.scaledNumberFormat ?? 'N2');
    const date = new Intl.DateTimeFormat(
        options.locale,
        options.dateFormat === 'd' ? undefined : options.dateFormat,
    );
    const factor = scales[options.numericScaleUnit ?? 'none'];
    const fields = options.scaleColumns ?? '*';
    return {
        format(value: number, field?: string) {
            if (options.hideZeroValues && value === 0) return '';
            return factor > 1 && (fields === '*' || (field !== undefined && fields.includes(field)))
                ? scaled.format(value / factor)
                : normal.format(value);
        },
        label(value: unknown) {
            if (value instanceof Date && Number.isFinite(value.getTime())) return date.format(value);
            if (options.dateFormat && typeof value === 'string' && /^\d{4}-\d\d-\d\d(T|$)/.test(value)) {
                const parsed = new Date(value.length === 10 ? value + 'T00:00:00' : value);
                if (Number.isFinite(parsed.getTime())) return date.format(parsed);
            }
            return String(value ?? '');
        },
    };
}

export function withLegend(ctx: Layout, draw: (ctx: Layout) => void) {
    const { series, width, height, options, color, shapes, hits } = ctx;
    const config = options.legend;
    const first = series[0];
    const circular = ['pie', 'doughnut'].includes(first.type);
    const byRow = circular || first.type === 'funnel' || first.type === 'gauge';
    const position = config?.position ?? (circular ? 'right' : 'bottom');
    const enabled = config?.visible ?? (circular ? width >= 480 : series.length > 1);
    if (!enabled) return draw(ctx);
    const entries = byRow
        ? ctx.rows.flatMap((r, i) => {
              const value = Number(r[first.valueField]);
              if (!Number.isFinite(value) || value < 0 || (circular && !value)) return [];
              return [
                  {
                      name: ctx.label(r[first.categoryField]),
                      value: ctx.format(value, first.valueField),
                      color: color(i),
                      index: i,
                  },
              ];
          })
        : series.map((s, i) => ({ name: s.name ?? s.valueField, value: '', color: color(i, s), index: i }));
    if (!entries.length) return draw(ctx);
    const size = Math.max(9, Math.min(config?.fontSize ?? 12, 28));
    const row = size + 14;
    const vertical = position === 'left' || position === 'right';
    const cell = Math.min(width * 0.36, byRow ? size * 15 : size * 11);
    const columns = vertical ? 1 : Math.max(1, Math.floor(width / cell));
    const rows = Math.ceil(entries.length / columns);
    const w = vertical ? cell : 0,
        h = vertical ? 0 : row * rows;
    if (width - w < 150 || height - h < 110 || row * rows > height) return draw(ctx);
    const left = position === 'left' ? w : 0,
        top = position === 'top' ? h : 0;
    draw({ ...ctx, width: width - w, height: height - h });
    if (left || top) {
        // Move render commands and hit targets into the same coordinate system.
        function shift(shape: object) {
            const s: Record<string, any> = { ...shape };
            for (const key of ['x', 'x2']) if (typeof s[key] === 'number') s[key] += left;
            for (const key of ['y', 'y2']) if (typeof s[key] === 'number') s[key] += top;
            if (s.points) s.points = s.points.map(([x, y]: number[]) => [x + left, y + top]);
            if (s.effect === 'column') s.baseline += top;
            if (s.effect === 'bar') s.baseline += left;
            if (s.origin != null) s.origin += first.type === 'bar' ? left : top;
            return s;
        }
        // Hit predicates may close over the original boxes. Translate copies only.
        for (let i = 0; i < shapes.length; i++) shapes[i] = shift(shapes[i]);
        for (const hit of hits) {
            hit.shapes = hit.shapes.map(shift);
            const contains = hit.contains;
            hit.contains = (x, y, active) => contains(x - left, y - top, active);
            if (hit.anchor) hit.anchor = { x: hit.anchor.x + left, y: hit.anchor.y + top };
        }
    }
    const tint =
        config?.color && /^#[\da-f]{6}$/i.test(config.color) ? parseInt(config.color.slice(1), 16) : ink;
    entries.forEach((entry, i) => {
        const cw = vertical ? cell : width / columns;
        const x = (position === 'right' ? width - w : 0) + (i % columns) * cw + 4;
        const y =
            (vertical ? (height - rows * row) / 2 : position === 'bottom' ? height - h : 0) +
            (Math.floor(i / columns) + 0.5) * row;
        const valueSpace = entry.value ? Math.min(cw * 0.44, (entry.value.length + 1) * size * 0.58) : 0;
        const style = { font: config?.fontFamily ?? 'Segoe UI', size };
        shapes.push(rect(x, y - 5, 10, 10, entry.color), {
            ...text(fit(entry.name, ((cw - valueSpace - 26) * 12) / size), x + 16, y, tint, config?.bold),
            ...style,
        });
        if (entry.value)
            shapes.push({
                ...text(fit(entry.value, (valueSpace * 12) / size), x + cw - valueSpace - 6, y, tint, true),
                ...style,
            });
        if (byRow) {
            const hit = hits.find((h) => h.point.index === entry.index);
            if (hit) {
                const contains = hit.contains;
                hit.contains = (a, b, active) =>
                    contains(a, b, active) || (a >= x && a < x + cw && Math.abs(b - y) < row / 2);
            }
        }
    });
}
