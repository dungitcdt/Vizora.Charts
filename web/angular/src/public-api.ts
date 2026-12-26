import {
    AfterViewInit,
    Component,
    ElementRef,
    EventEmitter,
    Input,
    OnChanges,
    OnDestroy,
    Output,
    inject,
} from '@angular/core';
import { Chart, ChartFrame, ChartOptions, PointEvent, Row, Series } from '@vizora/charts';
export type { ChartFrame, ChartOptions, PointEvent, Row, Series } from '@vizora/charts';

@Component({
    selector: 'vizora-chart',
    standalone: true,
    template: '',
    host: { tabindex: '0', role: 'group' },
    styles: [':host { display: block; height: 400px; min-width: 0; }'],
})
export class VizoraChartComponent implements AfterViewInit, OnChanges, OnDestroy {
    @Input() options: Omit<ChartOptions, 'dataSource' | 'series' | 'animation' | 'frame' | 'pointClick'> = {};
    @Input() dataSource: readonly Row[] = [];
    @Input() series: readonly Series[] = [];
    @Input() palette?: readonly string[];
    @Input() animation = true;
    @Input() frame?: ChartFrame | null;
    @Output() pointClick = new EventEmitter<PointEvent>();

    private element = inject(ElementRef<HTMLElement>);
    private chart?: Chart;

    private settings() {
        return {
            ...this.options,
            dataSource: this.dataSource,
            series: this.series,
            palette: this.palette ?? this.options.palette,
            animation: this.animation,
            frame: this.frame,
            pointClick: (p: PointEvent) => this.pointClick.emit(p),
        };
    }

    ngAfterViewInit() {
        if (typeof window !== 'undefined') {
            this.chart = new Chart(this.element.nativeElement, this.settings());
        }
    }

    ngOnChanges() {
        this.refresh();
    }

    refresh() {
        this.chart?.update(this.settings());
    }

    zoom(factor: number) {
        this.chart?.zoom(factor);
    }

    reset() {
        this.chart?.reset();
    }

    drillUp() {
        this.chart?.drillUp();
    }

    replay() {
        this.chart?.replay();
    }

    download(name?: string) {
        this.chart?.download(name);
    }

    ngOnDestroy() {
        this.chart?.destroy();
    }
}
