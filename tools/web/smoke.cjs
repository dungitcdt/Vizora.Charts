const assert = require("node:assert/strict");
const { chromium } = require("playwright-core");

async function check(page) {
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    await page.emulateMedia({ reducedMotion: "no-preference" });
    await page.addInitScript(() => {
        window.heights = [];
        function sample() {
            const bar = document.querySelector('.plot g[data-series$="ColumnSeries"] rect');
            if (bar) window.heights.push(bar.height.baseVal.value);
            requestAnimationFrame(sample);
        }
        requestAnimationFrame(sample);
    });
    await page.goto(process.argv[2] || "http://127.0.0.1:5247/");
    const plot = page.locator(".plot");
    await plot.locator("svg text").first().waitFor();

    // Require visible intermediate geometry, not just a change in SVG opacity.
    const heights = async () => {
        await page.waitForFunction(() => new Set(window.heights).size >= 4);
        await page.waitForSelector(".plot svg:not([data-animating])");
        return page.evaluate(() => window.heights.splice(0));
    };
    const entry = await heights();
    assert.ok(entry[0] < entry.at(-1), "column grows on entry");
    await page.getByText("Đổi dữ liệu").click();
    const changed = await heights();
    const first = entry.at(-1);
    const last = changed.at(-1);
    assert.ok(changed.some(y => y > Math.min(first, last) && y < Math.max(first, last)),
        "column moves between data values");
    await page.getByText("Phát lại").click();
    const replay = await heights();
    assert.ok(Math.min(...replay) < last / 2 && replay.at(-1) === last, "replay keeps the data");

    // Exercise the standalone API and D3 module independently of Blazor.
    await page.evaluate(async () => {
        const { render } = await import("./_content/Vizora.Charts.Web/vizora.js");
        const host = document.createElement("div");
        for (let id = 0; id < 64; id++) {
            const response = await fetch("/api/charts/" + id);
            if (!response.ok) throw Error("HTTP " + response.status + " for " + id);
            const frame = await response.json();
            render(host, frame, false);
            if (!host.querySelector("text") || /NaN|Infinity/.test(host.innerHTML)) {
                throw Error("Invalid SVG for " + id);
            }
        }
        const text = "<img src=x onerror=alert(1)>";
        render(host, { width: 300, height: 150, shapes: [{kind: "text", text, x: 0, y: 20, size: 12}] }, false);
        if (host.querySelector("img") || host.querySelector("text").textContent !== text) {
            throw Error("Labels must stay plain text");
        }
    });

    const firstBar = plot.locator("rect[fill='#635bdf']").nth(1);
    await firstBar.hover();
    await plot.locator("[role=tooltip]").waitFor({ state: "visible" });
    assert.match(await plot.locator("[role=tooltip]").innerText(), /T01/);
    const before = await firstBar.getAttribute("width");
    await page.getByTitle("Phóng to").click();
    await page.waitForFunction(w => document.querySelectorAll(".plot rect[fill='#635bdf']")[1].getAttribute("width") !== w, before);
    await page.getByTitle("Đặt lại khung nhìn").click();
    await page.getByText("Đổi dữ liệu").click();
    const download = page.waitForEvent("download");
    await page.getByText("Tải SVG").click();
    assert.match((await download).suggestedFilename(), /\.svg$/);

    const choose = async query => {
        await page.locator("input[type=search]").fill(query);
        await page.locator(".sample").filter({ hasText: query }).first().click();
        await page.locator("h1").filter({ hasText: query }).waitFor();
    };
    await choose("Pie · cơ cấu");
    await page.waitForSelector(".plot svg:not([data-animating])");
    const slice = plot.locator('g[data-series] g[data-slice="0"]');
    const label = plot.locator('g[data-slice="0"] text');
    const distance = node => {
        const matrix = node.transform.baseVal.consolidate()?.matrix;
        return matrix ? Math.hypot(matrix.e, matrix.f) : 0;
    };
    await label.hover();
    await page.waitForFunction(() => {
        const moved = document.querySelector('.plot g[data-series] g[data-slice="0"]');
        const m = moved?.transform.baseVal.consolidate()?.matrix;
        return m && Math.hypot(m.e, m.f) > 9.99;
    });
    assert.ok(Math.abs(await slice.evaluate(distance) - 10) < .01);
    // Sample both transforms in the same frame, even during the last animation tick.
    assert.ok(await label.evaluate(n => {
        const a = n.parentNode.transform.baseVal.consolidate().matrix;
        const b = document.querySelector('.plot g[data-series] g[data-slice="0"]').transform.baseVal.consolidate().matrix;
        return Math.hypot(a.e - b.e, a.f - b.f) < .01;
    }));
    assert.equal(await plot.locator(".vizora-overlay path").count(), 0);
    await page.mouse.move(1, 1);
    await page.waitForFunction(() => {
        const moved = document.querySelector('.plot g[data-series] g[data-slice="0"]');
        const m = moved?.transform.baseVal.consolidate()?.matrix;
        return !m || Math.hypot(m.e, m.f) < .01;
    });
    await page.getByText("Nhãn ngoài").click();
    await page.getByText("Đường nối").waitFor();
    await plot.locator("path[transform]").first().waitFor();
    const clickColumn = async () => {
        await page.waitForFunction(() => Array.from(document.querySelectorAll(".plot rect")).some(
            rect => rect.getAttribute("fill") === "#635bdf" && rect.width.baseVal.value > 35));
        await page.waitForSelector(".plot svg:not([data-animating])");
        const column = await page.evaluate(() => {
            const bar = Array.from(document.querySelectorAll(".plot rect")).find(
                rect => rect.getAttribute("fill") === "#635bdf" && rect.width.baseVal.value > 35);
            const bounds = bar.getBoundingClientRect();
            return [bounds.x + bounds.width / 2, bounds.y + bounds.height / 2];
        });
        await page.mouse.click(...column);
    };
    await choose("Drilldown");
    await clickColumn();
    await plot.getByText("‹ Trở lại").waitFor();
    await plot.getByText("‹ Trở lại").click();
    await plot.getByText("‹ Trở lại").waitFor({ state: "hidden" });
    await choose("liên kết");
    await clickColumn();
    await page.getByText("Kênh bán · Q1", { exact: true }).last().waitFor();
    await choose("thời gian");
    await page.locator("input[type=range]").press("ArrowRight");
    await page.getByText("Tháng 2 – 13").waitFor();
    await page.setViewportSize({ width: 390, height: 820 });
    await page.waitForFunction(() => document.querySelector(".plot svg").viewBox.baseVal.width <= 390);
    assert.deepEqual(errors, []);
    console.log("PASS entry, update, replay, 64 SVG samples, tooltip, zoom, download, pie push-out and labels, drilldown, linked charts, range and resize");
}

(async () => {
    const browser = await chromium.launch({ channel: process.env.BROWSER || "msedge", headless: true });
    try {
        const page = await browser.newPage();
        page.setDefaultTimeout(10000);
        await check(page);
    } finally {
        await browser.close();
    }
})().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
