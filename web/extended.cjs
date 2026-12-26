const { chromium } = require('playwright-core');
const assert = require('node:assert/strict');
async function extended(page) {
    const errors = [];
    page.on('pageerror', (e) => {
        errors.push(e.message);
        console.error(e.message);
    });
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await page.goto(process.argv[2] || 'http://127.0.0.1:4200/');
    await page.locator('vizora-chart svg').waitFor();
    let tested = 0;
    for (let section = 1; section <= 4; section++) {
        await page.locator('.sections button').nth(section).click();
        await page
            .locator('.sections button.selected')
            .filter({ hasText: ['', 'Biến thể', 'Phân tích', 'Dữ liệu & định dạng', 'Tương tác'][section] })
            .waitFor();
        const choices = page.locator('nav.samples button');
        await choices.first().waitFor();
        const names = await choices.allTextContents();
        for (const [i, name] of names.entries()) {
            await choices.nth(i).click();
            await page.getByRole('heading', { name: name.trim(), exact: true }).first().waitFor();
            const root = page.locator('vizora-chart').first();
            const svg = root.locator('svg');
            assert.doesNotMatch(await svg.innerHTML(), /NaN|Infinity|undefined|No data/, name);
            assert.ok((await svg.locator('g[data-series] path, g[data-series] rect').count()) > 0, name);
            if (['Combo', 'Pareto', 'Range Band'].includes(name))
                assert.equal(await svg.locator('g[data-series]').count(), 2);
            if (name === 'Pivot') {
                assert.equal(await svg.locator('g[data-series]').count(), 3);
                await page.locator('aside select').selectOption('count');
            }
            if (name === 'Legend') {
                for (const pos of ['left', 'right', 'top', 'bottom']) {
                    await page.locator('aside select').selectOption(pos);
                    await svg.locator('g[data-series] rect').first().hover();
                    await page.getByRole('tooltip').waitFor();
                }
            }
            if (name === 'Linked Charts') {
                const peer = page.locator('vizora-chart').last();
                const range = root.locator('input[data-range="start"]');
                await range.press('ArrowRight');
                await page.waitForFunction(
                    () =>
                        document.querySelectorAll('vizora-chart:last-of-type g[data-series] rect').length ===
                        35,
                );
                await svg.hover();
                await peer.locator('g.vizora-linked-hover').waitFor();
                await root.locator('.vizora-overlay path').first().waitFor({ state: 'attached' });
                assert.equal(await root.locator('.vizora-overlay path').count(), 2);
                const tip = await root.locator('[role="tooltip"]').innerText();
                assert.match(tip, /Bán lẻ/);
                assert.match(tip, /Đại lý/);
            }
            console.log('PASS', name);
            tested++;
        }
    }
    assert.equal(tested, 31);
    assert.deepEqual(errors, []);
}
(async () => {
    const browser = await chromium.launch({ channel: 'msedge' });
    try {
        const page = await browser.newPage({ viewport: { width: 1380, height: 950 } });
        page.setDefaultTimeout(4200);
        await extended(page);
    } finally {
        await browser.close();
    }
})().catch((e) => {
    console.error(e);
    process.exitCode = 1;
});
