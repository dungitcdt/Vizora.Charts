import { scenarios, scenario, generate, type Settings } from './scenarios';
import { Component } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { VizoraChartComponent, ChartOptions, PointEvent, Row, Series } from '@vizora/charts-angular';

const int = (lo: number, hi: number) => Math.floor(lo + Math.random() * (hi - lo + 1));
const examples = {
    bubble: [
        'Chi phí và doanh thu',
        'Triệu đồng',
        'X là chi phí, Y là doanh thu. Kích thước thể hiện số đơn hàng.',
    ],
    candlestick: [
        'Giá giao dịch theo phiên',
        'Nghìn đồng',
        'Rê chuột vào nến để xem giá mở, cao, thấp và đóng cửa.',
    ],
    waterfall: ['Biến động lợi nhuận', 'Triệu đồng', 'Các khoản tăng, giảm được cộng dồn từ đầu kỳ.'],
    radar: ['Năng lực bán hàng', 'Điểm / 100', 'So sánh hai đội theo sáu tiêu chí.'],
    gauge: ['Tiến độ kế hoạch', '%', 'Mỗi vòng hiển thị mức hoàn thành của một kênh bán hàng.'],
    funnel: ['Hành trình mua hàng', 'Khách hàng', 'Chọn từng giai đoạn để xem số khách.'],
    heatmap: ['Lượt truy cập trong tuần', 'Lượt truy cập', 'Màu càng đậm, số lượt truy cập càng cao.'],
    treemap: ['Doanh thu theo ngành hàng', 'Triệu đồng', 'Chọn một mặt hàng để xem doanh thu từng khu vực.'],
    sankey: ['Phân bổ đơn hàng', 'Đơn hàng', 'Rê chuột lên các luồng để xem số đơn giữa hai nhóm.'],
};

const regions = ['Hà Nội', 'TP.HCM', 'Đà Nẵng', 'Hải Phòng', 'Cần Thơ', 'Huế', 'Đà Lạt', 'Nha Trang'];

@Component({
    selector: 'app-root',
    imports: [VizoraChartComponent],
    templateUrl: './app.html',
})
class Demo {
    readonly types = [
        'pie',
        'doughnut',
        'column',
        'bar',
        'line',
        'area',
        'scatter',
        'bubble',
        'candlestick',
        'waterfall',
        'radar',
        'gauge',
        'funnel',
        'heatmap',
        'treemap',
        'sankey',
    ] as const;
    type: Series['type'] = 'pie';
    hover: Series['hoverMode'] = 'pushOut';
    distance = 10;
    separatorWidth = 2;
    separatorColor: string | null = null;
    animation = true;
    detail = '';
    selection = '';
    style = '';
    readonly scenarios = scenarios;
    readonly sections = ['Cơ bản', 'Biến thể', 'Phân tích', 'Dữ liệu & định dạng', 'Tương tác'];
    section = 0;
    sample = '';
    options: ChartOptions = {};
    readonly peerOptions: ChartOptions = { linkGroup: 'sales', crosshair: true, legend: { visible: false } };
    readonly peerSeries: Series[] = [
        { type: 'column', categoryField: 'name', valueField: 'b', name: 'Đại lý', color: '#0a9987' },
    ];
    settings: Settings = {
        scale: 'million',
        position: 'top',
        aggregate: 'sum',
        connectors: true,
        labels: true,
        legend: true,
        explode: 12,
        bins: 10,
        shared: true,
        guides: true,
        decimals: 2,
    };

    choose(section: number, name = '') {
        this.section = section;
        this.sample = name;
        this.options = {};
        this.type = 'pie';
        this.style = '';
        this.settings.explode = name === 'Exploded Pie' ? 12 : name === 'Half Doughnut' ? 4 : 0;
        this.data = this.generate();
        this.change();
    }

    data = this.generate();
    series: Series[] = this.configure();

    get info() {
        if (this.sample)
            return [
                this.sample,
                this.sections[this.section],
                this.section === 4
                    ? 'Rê chuột trên biểu đồ hoặc thay đổi khoảng hiển thị để kiểm tra.'
                    : 'Rê chuột lên dữ liệu để xem chi tiết.',
            ];
        return (
            examples[this.type as keyof typeof examples] ?? [
                'Doanh thu theo khu vực',
                'Triệu đồng',
                'Chọn một khu vực để xem doanh thu theo kênh bán hàng.',
            ]
        );
    }

    get canZoom() {
        if (this.sample) return this.section === 4;
        return ['line', 'area', 'bar', 'column', 'scatter', 'candlestick', 'waterfall', 'bubble'].includes(
            this.type,
        );
    }

    generate(): Row[] {
        if (this.sample) return generate(this.sample);
        switch (this.type) {
            case 'candlestick': {
                let close = int(88, 98);
                return Array.from({ length: 20 }, (_, i) => {
                    const open = close + int(-2, 2);
                    close = open + (i % 3 === 0 ? -int(1, 5) : int(1, 4));
                    return {
                        name: 'T' + (i + 1),
                        open,
                        close,
                        low: Math.min(open, close) - int(1, 4),
                        high: Math.max(open, close) + int(1, 4),
                    };
                });
            }
            case 'waterfall':
                return [
                    { name: 'Đầu kỳ', value: int(300, 420), total: true },
                    { name: 'Bán lẻ', value: int(130, 180) },
                    { name: 'Online', value: int(90, 140) },
                    { name: 'Vật tư', value: -int(80, 120) },
                    { name: 'Nhân sự', value: -int(40, 75) },
                    { name: 'Khác', value: int(25, 60) },
                    { name: 'Cuối kỳ', total: true },
                ];
            case 'bubble':
                return regions.map((name, i) => ({
                    name,
                    x: 18 + 10 * i + int(1, 5),
                    value: int(150, 560) + 32 * i,
                    size: int(12, 140),
                }));
            case 'radar':
                return ['Tư vấn', 'Chốt đơn', 'Chăm sóc', 'Kế hoạch', 'Phản hồi', 'Phối hợp'].map((name) => ({
                    name,
                    value: int(52, 98),
                    target: int(45, 86),
                }));
            case 'gauge':
                return ['Bán lẻ', 'Online', 'Đại lý'].map((name, i) => ({ name, value: int(24, 46) + 24 * i }));
            case 'funnel':
                return ['Tiếp cận', 'Quan tâm', 'Tư vấn', 'Đặt hàng', 'Thanh toán'].map((name, i) => ({
                    name,
                    value: int(8900, 9900) - i * 1780,
                }));
            case 'heatmap':
                return ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'].flatMap((row, i) =>
                    Array.from({ length: 12 }, (_, j) => ({
                        row,
                        name: 8 + j + 'h',
                        value: int(5, 80) + (i < 5 && j > 3 && j < 9 ? 65 : 0),
                    })),
                );
            case 'sankey': {
                const links: Row[] = [];
                for (const target of ['Miền Bắc', 'Miền Trung', 'Miền Nam']) {
                    let sum = 0;
                    for (const name of ['Website', 'Ứng dụng', 'Đại lý']) {
                        const value = int(40, 210);
                        links.push({ name, target, value });
                        sum += value;
                    }
                    const delivered = Math.round((sum * int(70, 91)) / 100);
                    links.push(
                        { name: target, target: 'Đã giao', value: delivered },
                        { name: target, target: 'Đang giao', value: sum - delivered },
                    );
                }
                return links;
            }
            case 'treemap':
                return [
                    ['Điện tử', 'Điện thoại', 'Máy tính', 'Máy ảnh', 'Tai nghe'],
                    ['Gia dụng', 'Bếp', 'Quạt', 'Máy lọc'],
                    ['Nội thất', 'Bàn', 'Ghế', 'Tủ'],
                ].flatMap(([group, ...items]) =>
                    items.map((name) => {
                        const children = regions.slice(0, 4).map((name) => ({ name, value: int(30, 230) }));
                        return {
                            group,
                            name,
                            children,
                            value: children.reduce((sum, item) => sum + item.value, 0),
                        };
                    }),
                );
        }
        return regions.map((name) => {
            const retail = Math.round(120 + Math.random() * 520);
            const online = Math.round(60 + Math.random() * 290);
            return {
                name,
                revenue: retail + online,
                children: [
                    { name: 'Cửa hàng', revenue: retail },
                    { name: 'Trực tuyến', revenue: online },
                ],
            };
        });
    }

    get round() {
        return !this.sample && (this.type === 'pie' || this.type === 'doughnut');
    }

    configure(): Series[] {
        const series: Series = {
            type: this.type,
            categoryField: 'name',
            valueField: this.type in examples ? 'value' : 'revenue',
            name: this.info[1],
        };
        if (this.round) {
            series.hoverMode = this.hover;
            series.pushOutDistance = this.distance;
        }
        switch (this.type) {
            case 'radar':
                series.maximum = 100;
                series.radarGrid = this.style === 'circle' ? 'circle' : 'polygon';
                return [
                    { ...series, name: 'Đội A' },
                    { ...series, valueField: 'target', name: 'Đội B' },
                ];
            case 'candlestick':
                series.valueField = 'close';
                series.candleStyle = this.style === 'ohlc' ? 'ohlc' : 'candlestick';
                break;
            case 'treemap':
                series.treeMapLayout =
                    this.style === 'horizontal' || this.style === 'vertical' ? this.style : 'squarified';
                break;
            case 'funnel':
                series.pyramid = this.style === 'pyramid';
                break;
        }
        return [series];
    }

    change(type = this.type) {
        if (type !== this.type) {
            this.style = '';
            this.type = type;
            this.data = this.generate();
        }
        if (this.sample) {
            const sample = scenario(this.sample, this.settings);
            this.options = sample.options;
            this.series = sample.series;
            this.type = sample.series[0].type;
        } else {
            this.series = this.configure();
        }
        if (this.type === 'pie' || this.type === 'doughnut') {
            this.series[0].separatorWidth = this.separatorWidth;
            this.series[0].separatorColor = this.separatorColor;
        }
        this.detail = this.selection = '';
    }

    changeHover(value: string) {
        this.hover = value as Series['hoverMode'];
        this.change();
    }

    select(p: PointEvent) {
        if (this.sample) {
            this.selection = p.category + ' · ' + p.value.toLocaleString('vi-VN');
            return;
        }
        this.selection = p.category + ' · ' + p.value.toLocaleString('vi-VN') + ' ' + this.info[1];
        if (p.row['children']) this.detail = p.category;
    }
}

bootstrapApplication(Demo).catch(console.error);
