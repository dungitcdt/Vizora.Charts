import type { ChartOptions, Row, Series } from '@vizora/charts-angular';

export const scenarios = [
    [
        'Spline',
        'Step Line',
        'Spline Area',
        'Stacked Area',
        '100% Area',
        'Stacked Column',
        '100% Column',
        'Grouped Stacked',
        'Stacked Bar',
        '100% Bar',
        'Range Column',
        'Range Bar',
        'Range Area',
        'Range Band',
        'Scatter XY',
        'Exploded Pie',
        'Outside Pie',
        'Half Doughnut',
    ],
    ['Histogram', 'Pareto', 'Bullet', 'Combo'],
    ['Pivot', 'Numeric Scale', 'Date Axis', 'Data Labels', 'Legend'],
    ['Crosshair', 'Reference Lines', 'Linked Charts', 'Range Selector'],
] as const;

export interface Settings {
    scale: NonNullable<ChartOptions['numericScaleUnit']>;
    position: NonNullable<ChartOptions['legend']>['position'];
    aggregate: NonNullable<ChartOptions['pivot']>['aggregate'];
    connectors: boolean;
    labels: boolean;
    legend: boolean;
    explode: number;
    bins: number;
    shared: boolean;
    guides: boolean;
    decimals: number;
}

export function generate(name: string): Row[] {
    const int = (a: number, b: number) => Math.round(a + Math.random() * (b - a));
    if (name === 'Histogram')
        return Array.from({ length: 250 }, () => ({ value: int(10, 55) + int(10, 55) + int(10, 55) }));
    if (name === 'Pareto')
        return ['Giao trễ', 'Sai mẫu', 'Thiếu hàng', 'Bị lỗi', 'Đổi ý', 'Khác'].map((name, i) => ({
            name,
            value: int(20, 50) + Math.round(205 / (1 + i)),
        }));
    if (name === 'Bullet')
        return ['Hà Nội', 'Huế', 'Đà Nẵng', 'TP.HCM'].map((name) => ({
            name,
            value: int(35, 99),
            target: int(65, 92),
        }));
    if (name === 'Pivot')
        return Array.from({ length: 6 }, (_, i) =>
            ['Bắc', 'Trung', 'Nam'].flatMap((region) =>
                [1, 2].map(() => ({ name: 'T' + (i + 1), region, value: int(45, 150) })),
            ),
        ).flat();
    const length = ['Linked Charts', 'Range Selector'].includes(name)
        ? 36
        : name.includes('Bar') || name.includes('Pie') || name.includes('Doughnut')
          ? 6
          : 10;
    return Array.from({ length }, (_, i) => {
        const low = int(20, 80);
        const value = low + int(20, 70);
        return {
            name: name === 'Date Axis' ? new Date(2026, i, 1) : 'T' + (i + 1),
            x: i * i + int(1, 5),
            low,
            high: value + int(18, 60),
            value: name === 'Numeric Scale' ? value * 1000000 : value,
            b: int(25, 115),
            c: int(20, 100),
            d: int(12, 65),
            ratio: int(20, 92),
        };
    });
}

export function scenario(name: string, settings: Settings) {
    const series: Series[] = [];
    const options: ChartOptions = { locale: 'vi-VN', numberFormat: 'N0' };
    const add = (type: Series['type'], field = 'value', title = 'Bán lẻ', extra: Partial<Series> = {}) => {
        series.push({ type, categoryField: 'name', valueField: field, name: title, ...extra });
    };
    const pair = (type: Series['type'], style: Partial<Series> = {}) => {
        add(type, 'value', 'Bán lẻ', style);
        add(type, 'b', 'Đại lý', style);
    };
    const kind = name.toLowerCase();
    if (kind.includes('stacked') || kind.includes('100%')) {
        const type = kind.includes('bar') ? 'bar' : kind.includes('area') ? 'area' : 'column';
        const stacking = kind.includes('100%') ? 'percent' : 'normal';
        pair(type, { stacking });
        if (name === 'Grouped Stacked') {
            add(type, 'c', 'Bán lẻ · KH', { stacking, stackGroup: 'plan' });
            add(type, 'd', 'Đại lý · KH', { stacking, stackGroup: 'plan' });
        }
    } else if (name.startsWith('Range ') && name !== 'Range Selector') {
        add(
            name === 'Range Bar' ? 'bar' : name === 'Range Column' ? 'column' : 'area',
            'high',
            'Khoảng dự báo',
            { lowField: 'low', highField: 'high' },
        );
        if (name === 'Range Band') add('line', 'value', 'Thực tế');
    } else if (kind.includes('pie') || kind.includes('doughnut')) {
        const half = name === 'Half Doughnut';
        add(half ? 'doughnut' : 'pie', 'value', 'Doanh thu', {
            startAngle: half ? 180 : -90,
            sweepAngle: half ? 180 : 360,
            explodeDistance: settings.explode,
            labelPosition: name === 'Outside Pie' ? 'outside' : 'inside',
            showLeaderLines: settings.connectors,
            cornerRadius: name === 'Outside Pie' ? 0 : 8,
            holeRatio: 0.62,
        });
    } else
        switch (name) {
            case 'Spline':
            case 'Spline Area':
            case 'Step Line':
                pair(name === 'Spline Area' ? 'area' : 'line', {
                    curve: name === 'Step Line' ? 'step' : 'spline',
                });
                break;
            case 'Scatter XY':
                add('scatter', 'value', 'Doanh thu', { xField: 'x' });
                break;
            case 'Histogram':
                add('histogram', 'value', 'Tần suất', { binCount: settings.bins });
                break;
            case 'Pareto':
                add('pareto', 'value', 'Phản hồi', { cumulativeName: 'Lũy kế' });
                break;
            case 'Bullet':
                add('bullet', 'value', 'Tiến độ', {
                    maximum: 100,
                    thresholds: [45, 75],
                    targetField: 'target',
                });
                break;
            case 'Combo':
                add('column');
                add('line', 'ratio', 'Tỷ lệ (%)', { yAxis: 'right', curve: 'spline' });
                options.yAxis = { title: 'Doanh thu' };
                options.yAxisRight = { title: 'Tỷ lệ', min: 0, max: 100, formatter: (v) => v + '%' };
                break;
            case 'Pivot':
                add('column');
                options.pivot = { seriesField: 'region', aggregate: settings.aggregate };
                break;
            case 'Numeric Scale':
                add('column', 'value', 'Doanh thu', { showValues: true });
                options.numericScaleUnit = settings.scale;
                options.scaleColumns = ['value'];
                options.scaledNumberFormat = 'N' + settings.decimals;
                break;
            case 'Date Axis':
                add('line', 'value', 'Theo tháng', { curve: 'spline' });
                options.dateFormat = { month: '2-digit', year: '2-digit' };
                options.xAxis = { title: 'Tháng', color: '#5146cf' };
                break;
            case 'Data Labels':
                add('column');
                options.dataLabels = { visible: settings.labels, color: '#ffffff', background: '#5146cf' };
                break;
            case 'Legend':
                pair('column');
                options.legend = {
                    visible: settings.legend,
                    position: settings.position,
                    bold: true,
                    fontSize: 13,
                };
                break;
            case 'Reference Lines':
                add('line', 'value', 'Doanh thu', { curve: 'spline' });
                if (settings.guides) {
                    options.referenceLines = [{ value: 110, label: 'Chỉ tiêu', color: '#c34936' }];
                    options.referenceBands = [{ from: 60, to: 95, label: 'Vùng kế hoạch', color: '#0a9987' }];
                }
                break;
            default:
                pair('line');
                options.crosshair = true;
                options.sharedTooltip = settings.shared;
                options.rangeSelector = name !== 'Crosshair';
                if (name === 'Linked Charts') options.linkGroup = 'sales';
        }
    return { series, options };
}
