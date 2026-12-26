const { chromium } = require('playwright-core');
const assert = require('node:assert/strict');

async function check(page) {
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    await page.emulateMedia({ reducedMotion: 'no-preference' });
    await page.goto(process.argv[2] || 'http://127.0.0.1:4200/');
    const ready = () => page.waitForSelector('vizora-chart svg:not([data-animating])');
    const button = name => page.getByRole('button', { name, exact: true }).click();
    await ready();
    const separators = page.locator('vizora-chart svg path[stroke]');
    assert.equal(await separators.count(), 8);
    assert.equal(await separators.first().getAttribute('stroke-width'), '2');
    assert.equal(await separators.first().getAttribute('stroke'), '#ffffff');
    const label = page.locator('g[data-slice] text').first();
    const index = await label.evaluate(node => node.parentNode.getAttribute('data-slice'));
    const slice = page.locator('g[data-series] g[data-slice="' + index + '"]');
    await label.hover();
    await page.getByRole('tooltip').waitFor();
    await page.waitForTimeout(250);
    assert.ok(await slice.evaluate(el => {
        const m = el.transform.baseVal.consolidate().matrix;
        return Math.abs(Math.hypot(m.e, m.f) - 10) < .1;
    }));
    await label.click();
    await ready();
    assert.equal(await page.locator('g[data-series] path').count(), 2);
    await button('‹ Tất cả');
    await ready();
    await button('Đổi dữ liệu');
    await page.waitForSelector('svg[data-animating]');
    await ready();
    for (const type of ['Doughnut', 'Bar', 'Area', 'Line', 'Scatter', 'Column']) {
        await page.locator('nav button').filter({ hasText: type }).click();
        await ready();
        assert.ok(await page.locator('g[data-series] path, g[data-series] rect').count() >= 8);
    }
    const bars = page.locator('g[data-series] rect');
    await button('+');
    assert.equal(await bars.count(), 4);
    await button('Đặt lại');
    assert.equal(await bars.count(), 8);
    const download = page.waitForEvent('download');
    await button('Tải SVG');
    assert.match((await download).suggestedFilename(), /svg$/);
    const variants = {
        candlestick: ['ohlc'], radar: ['circle'], funnel: ['pyramid'],
        treemap: ['horizontal', 'vertical']
    };
    const types = ['bubble', 'candlestick', 'waterfall', 'radar', 'gauge', 'funnel', 'heatmap', 'treemap', 'sankey'];
    for (const type of types) {
        await page.locator('nav button').filter({ hasText: type }).click();
        const group = page.locator('g[data-series="' + type + '"]').first();
        await group.waitFor();
        await ready();
        assert.ok(await group.locator('path,rect').count() >= 3, type);
        const geometry = async () => {
            const svg = await group.evaluate(g => g.ownerSVGElement.innerHTML);
            assert.doesNotMatch(svg, /NaN|Infinity|undefined/, type);
            return svg;
        };
        const before = await geometry();
        if (type === 'treemap') {
            await group.locator('rect').nth(1).click({force:true});
            await ready();
            await button('‹ Tất cả');
            await page.waitForSelector('svg[data-animating]');
            await ready();
        }
        await button('Đổi dữ liệu');
        await page.waitForSelector('svg[data-animating]');
        await ready();
        assert.notEqual(await geometry(), before, type);
        for (const value of variants[type] ?? []) {
            const prior = await geometry();
            await page.locator('aside select').selectOption(value);
            await page.waitForSelector('svg[data-animating]');
            await ready();
            assert.notEqual(await geometry(), prior, type + ' ' + value);
        }
        console.log('PASS', type);
    }
    await page.setViewportSize({ width: 390, height: 844 });
    await page.waitForTimeout(200);
    assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    await page.setViewportSize({ width: 1320, height: 870 });
    await button('Cơ bản');
    const setInput = async (name, value) => page.getByLabel(name, { exact: true }).evaluate((el, value) => {
        el.value = value;
        el.dispatchEvent(new Event('change', { bubbles: true }));
    }, value);
    await setInput('Màu đường phân cách', '#123456');
    await page.waitForSelector('path[stroke="#123456"]', { state: 'attached' });
    await setInput('Độ rộng đường phân cách', '0.5');
    await page.waitForSelector('path[stroke-width="0.5"]', { state: 'attached' });
    await setInput('Độ rộng đường phân cách', '0');
    await page.waitForFunction(() => !document.querySelector('vizora-chart svg path[stroke]'));

    // Capture geometry and opacity in the same frames for every series, before labels fade in.
    async function simultaneous(action, count) {
        await ready();
        await page.evaluate(() => {
            window.samples = [];
            const sample = () => {
                const svg = document.querySelector('vizora-chart svg[data-animating]');
                if (svg) {
                    window.samples.push(Array.from(svg.querySelectorAll('g[data-series]'), group => {
                        const node = group.querySelector(':scope > rect, :scope > path');
                        return [Number(getComputedStyle(node).opacity), group.innerHTML, group.getAttribute('clip-path')];
                    }));
                }
                if (!svg && window.samples.length) return;
                requestAnimationFrame(sample);
            };
            requestAnimationFrame(sample);
        });
        await action();
        await page.waitForFunction(() => window.samples.length > 2);
        await ready();
        const samples = await page.evaluate(() => window.samples);
        assert.equal(samples[0].length, count);
        for (let i = 0; i < count; i++) {
            assert.ok(samples.every(frame => frame[i][0] === 1), 'series ' + i + ' is visible throughout');
            const geometry = new Set(samples.map(frame => frame[i][1]));
            assert.ok(geometry.size > 1 || samples[0][i][2], 'series ' + i + ' moves or reveals');
        }
    }
    await button('Biến thể');
    await page.getByRole('heading', {name:'Spline',exact:true}).waitFor();
    await simultaneous(() => button('Grouped Stacked'), 4);
    await simultaneous(() => button('Đổi dữ liệu'), 4);
    await simultaneous(() => button('Spline'), 2);
    await simultaneous(() => button('Đổi dữ liệu'), 2);
    await button('Phân tích');
    await page.getByRole('heading', {name:'Histogram',exact:true}).waitFor();
    await simultaneous(() => button('Combo'), 2);
    console.log('PASS separators and simultaneous column, line and combo animations');
    assert.deepEqual(errors, []);
    console.log('PASS Angular, 16 series, hover, drilldown, update, zoom, export, mobile');
}

(async () => {
    const browser = await chromium.launch({ channel: 'msedge' });
    try {
        const page = await browser.newPage();
        page.setDefaultTimeout(6000);
        await check(page);
    } finally {
        await browser.close();
    }
})().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
