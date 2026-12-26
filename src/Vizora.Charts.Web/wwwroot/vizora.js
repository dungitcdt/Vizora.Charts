import { select, pointer, arc, line, curveLinearClosed, easeCubicOut } from "./vendor/d3.js";

const views = new WeakMap();
const rgb = color => "#" + (color & 0xffffff).toString(16).padStart(6, "0");
const polygon = line().curve(curveLinearClosed);
const segment = line();
const sector = arc();
let clipId = 0;

function rect(node, shape) {
    return node.attr("x", shape.x).attr("y", shape.y)
        .attr("width", shape.width).attr("height", shape.height);
}

function drawGeometry(node, s) {
    switch (s.kind) {
        case "rect":
            rect(node, s).attr("rx", s.radius);
            break;
        case "line":
            node.attr("stroke-width", s.width).attr("d", segment([[s.x, s.y], [s.x2, s.y2]]));
            break;
        case "polygon":
            node.attr("d", polygon(s.points));
            break;
        case "arc":
            // Vizora starts at the positive x axis. D3 starts at twelve o'clock.
            node.attr("transform", "translate(" + s.x + "," + s.y + ")")
                .attr("d", sector.cornerRadius(s.corner || 0)({
                    innerRadius: s.inner,
                    outerRadius: s.outer,
                    startAngle: (s.start + 90) * Math.PI / 180,
                    endAngle: (s.start + s.sweep + 90) * Math.PI / 180
                }));
            break;
    }
}

function initialShape(s, track) {
    const { effect, baseline } = track;
    if (effect === "radar") {
        const x = track.x + track.width / 2;
        const y = track.y + track.height / 2;
        if (s.kind === "polygon") return { ...s, points: s.points.map(() => [x, y]) };
        if (s.kind === "line") return { ...s, x, y, x2: x, y2: y };
        return { ...s, x, y, width: 0, height: 0, radius: 0 };
    }
    if (s.kind === "arc") return { ...s, sweep: 0 };
    if (s.kind !== "rect") return s;
    switch (effect) {
        case "bar":
            return { ...s, x: s.origin ?? baseline, width: 0 };
        case "column":
            return { ...s, y: s.origin ?? baseline, height: 0 };
        case "grow":
            return { ...s, x: s.x + s.width / 2, y: s.y + s.height / 2, width: 0, height: 0, radius: 0 };
        default:
            return s;
    }
}

// Keep the geometry actually on screen, even if the next update interrupts a transition.
function animateShape(node, target, track, previous, ticks) {
    const next = { ...target };
    track.items.push(next);
    if (!ticks) return;

    const source = previous?.items[track.items.length - 1];
    const from = source?.kind === target.kind && source.points?.length === target.points?.length
        ? source : initialShape(target, track);
    if (from === target) return;

    const keys = Object.keys(target).filter(key => typeof target[key] === "number"
        && key !== "color" && key !== "origin" && typeof from[key] === "number" && from[key] !== target[key]);
    if (from.color !== target.color) {
        node.attr(target.kind === "line" ? "stroke" : "fill", rgb(from.color))
            .transition().duration(650).attr(target.kind === "line" ? "stroke" : "fill", rgb(target.color));
    }
    if (!keys.length && !target.points) return;

    const sweep = !previous && target.kind === "arc" && track.effect === "pie";
    ticks.push(t => {
        for (const key of keys) {
            next[key] = from[key] + (target[key] - from[key]) * t;
        }
        if (sweep) {
            const angle = track.baseline + track.sweep * t;
            next.sweep = Math.max(0, Math.min(target.sweep, angle - target.start));
        }
        if (target.points) {
            next.points = target.points.map(([x, y], i) => [
                from.points[i][0] + (x - from.points[i][0]) * t,
                from.points[i][1] + (y - from.points[i][1]) * t
            ]);
        }
        drawGeometry(node, t === 1 ? target : next);
    });
}

// Lines, areas and flows reveal from the left. Funnels reveal from the top.
function reveal(group, track, previous, ticks) {
    if (!ticks || !["down", "across"].includes(track.effect)) return;
    const start = previous?.fraction ?? 0;
    if (start === 1) return;

    const id = "vizora-reveal-" + ++clipId;
    const mask = group.append("clipPath").attr("id", id).append("rect")
        .attr("x", track.x - 12).attr("y", track.y - 12)
        .attr("width", track.width + 24).attr("height", track.height + 24);
    group.attr("clip-path", "url(#" + id + ")");
    const dimension = track.effect === "down" ? "height" : "width";
    ticks.push(t => {
        track.fraction = start + (1 - start) * t;
        mask.attr(dimension, (track[dimension] + 24) * track.fraction);
        if (t === 1) {
            group.attr("clip-path", null);
            mask.node().parentNode.remove();
        }
    });
}

function paint(layer, shapes, tracks = [], old = [], ticks = null) {
    let group = layer;
    let parent, track, previous;
    let labels = false;
    for (const s of shapes) {
        let node;
        switch (s.kind) {
            case "series": {
                // Each series starts a geometry pass, even after another series' labels.
                labels = false;
                parent = parent || group;
                group = parent.append("g").attr("data-series", s.type);
                const prior = old[tracks.length];
                previous = prior?.type === s.type && prior.effect === s.effect ? prior : null;
                track = { ...s, items: [], fraction: 1 };
                tracks.push(track);
                reveal(group, track, previous, ticks);
                continue;
            }
            case "endSeries":
                group = parent || group;
                parent = track = previous = null;
                labels = true;
                continue;
            case "slice":
                group = group.append("g").attr("data-slice", s.index);
                continue;
            case "clip": {
                const id = "vizora-clip-" + ++clipId;
                rect(group.append("clipPath").attr("id", id).append("rect"), s);
                group = group.append("g").attr("clip-path", "url(#" + id + ")");
                continue;
            }
            case "end":
                group = select(group.node().parentNode);
                continue;
            case "rect":
                node = group.append("rect");
                break;
            case "line":
                node = group.append("path").attr("fill", "none").attr("stroke", rgb(s.color));
                break;
            case "polygon":
                node = group.append("path").attr("fill-rule", "evenodd");
                break;
            case "arc":
                node = group.append("path");
                break;
            case "text":
                node = group.append("text").attr("x", s.x).attr("y", s.y)
                    .attr("font-family", s.font + ", sans-serif")
                    .attr("font-size", s.size).attr("font-weight", s.bold ? 700 : 400)
                    .attr("font-style", s.italic ? "italic" : "normal")
                    .attr("dominant-baseline", "central").attr("xml:space", "preserve")
                    .text(s.text);
                if (s.angle) {
                    node.attr("transform", "rotate(" + s.angle + " " + s.x + " " + s.y + ")");
                }
                break;
            default:
                continue;
        }
        if (s.kind !== "line") node.attr("fill", rgb(s.color));
        if (s.opacity < 1) node.attr("opacity", s.opacity);
        if (s.kind !== "text") {
            drawGeometry(node, s);
            if (track) animateShape(node, s, track, previous, ticks);
        }
        if (ticks && (labels || (track && s.kind === "text"))) {
            ticks.push(t => node.attr("opacity", (s.opacity ?? 1) * Math.max(0, (t - .65) / .35)));
        }
    }
}

function view(host) {
    if (!views.has(host)) {
        const svg = select(host).append("svg").attr("xmlns", "http://www.w3.org/2000/svg")
            .attr("role", "img").style("display", "block").style("width", "100%").style("height", "100%");
        views.set(host, { svg, version: 0 });
    }
    return views.get(host);
}

// Public entry point for plain HTML and Blazor. The host must be dedicated to this chart.
export function render(host, frame, animate = true, version = 0, entering = false, manual = false) {
    const state = view(host);
    state.version = version;
    state.clear?.();
    const svg = state.svg.attr("viewBox", [0, 0, frame.width, frame.height].join(" "))
        .attr("width", frame.width).attr("height", frame.height);
    svg.selectAll("*").interrupt().remove();
    svg.append("title").text(frame.title || host.getAttribute("aria-label") || "Chart");
    svg.append("rect").attr("width", frame.width).attr("height", frame.height)
        .attr("fill", rgb(frame.background));
    const layer = svg.append("g");
    const old = entering ? [] : state.tracks || [];
    const ticks = animate && (manual || !matchMedia("(prefers-reduced-motion: reduce)").matches) ? [] : null;
    state.tracks = [];
    state.frame = frame;
    paint(layer, frame.shapes, state.tracks, old, ticks);
    state.overlay = svg.append("g").attr("class", "vizora-overlay").attr("pointer-events", "none");
    svg.attr("data-animating", ticks?.length ? "true" : null);
    if (ticks?.length) {
        const draw = t => {
            for (const tick of ticks) tick(t);
        };
        draw(0);
        layer.transition().duration(old.length ? 720 : 1000).ease(easeCubicOut)
            .tween("vizora", () => draw)
            .on("end", () => svg.attr("data-animating", null));
    }
}

export function replay(host) {
    const { frame, version } = view(host);
    if (frame) render(host, frame, true, version, true, true);
}

export function download(host, name = "chart.svg") {
    const { svg: live, frame } = view(host);
    if (!frame) return;

    // Export the final layout, independently of the current frame or hover state.
    const svg = live.node().cloneNode(false);
    const root = select(svg);
    root.append("title").text(frame.title || "Chart");
    root.append("rect").attr("width", frame.width).attr("height", frame.height).attr("fill", rgb(frame.background));
    paint(root.append("g"), frame.shapes);
    svg.removeAttribute("style");
    svg.removeAttribute("data-animating");
    const data = new XMLSerializer().serializeToString(svg);
    const url = URL.createObjectURL(new Blob([data], { type: "image/svg+xml" }));
    const a = document.createElement("a");
    a.href = url;
    a.download = name;
    a.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}

// Move the slice and inside label together without touching the arc's entry/update transform.
function pushSlice(state, offset) {
    const previous = state.pushed;
    if (previous?.index === offset?.index) return;
    const animate = !matchMedia("(prefers-reduced-motion: reduce)").matches;
    function move(index, x, y) {
        const nodes = state.svg.selectAll('g[data-slice="' + index + '"]').interrupt();
        const target = animate ? nodes.transition().duration(160).ease(easeCubicOut) : nodes;
        target.attr("transform", "translate(" + x + "," + y + ")");
    }
    if (previous) move(previous.index, 0, 0);
    if (offset) move(offset.index, offset.dx, offset.dy);
    state.pushed = offset;
}

export function connect(host, dotnet) {
    connectClient(host, (method, ...args) => dotnet.invokeMethodAsync(method, ...args));
}

export function connectClient(host, invoke) {
    const state = view(host);
    const svg = state.svg.style("touch-action", "pan-y").style("user-select", "none");
    const tip = select(host).append("div").attr("role", "tooltip");
    tip.node().style.cssText = "position:fixed;pointer-events:none;z-index:1000;display:none;" +
        "background:#17213b;color:white;padding:8px 12px;border-radius:6px;white-space:pre-line;" +
        "max-width:min(340px,85vw);font:13px/1.55 'Segoe UI',sans-serif;overflow-wrap:anywhere";
    let pending, press, busy = false, sequence = 0, timer;
    const send = (method, ...args) => Promise.resolve().then(() => invoke(method, ...args)).catch(error => {
        if (host.isConnected) console.error(error);
    });

    state.clear = () => {
        sequence++;
        pending = null;
        pushSlice(state, null);
        state.overlay?.selectAll("*").remove();
        tip.style("display", "none");
    };

    // Keep at most one server request in flight while moving the pointer.
    async function hover() {
        if (busy || !pending || !host.isConnected) return;
        const { point, left, top } = pending;
        pending = null;
        busy = true;
        const ticket = sequence;
        const result = await send("Hover", state.version, ...point);
        busy = false;
        if (result && ticket === sequence && state.overlay) {
            state.overlay.selectAll("*").remove();
            pushSlice(state, result.offset);
            paint(state.overlay, result.shapes);
            if (result.text) {
                tip.text(result.text).style("display", "block");
                const box = tip.node().getBoundingClientRect();
                tip.style("left", Math.max(4, Math.min(innerWidth - box.width - 8, left + 14)) + "px")
                    .style("top", Math.max(4, top > box.height + 18 ? top - box.height - 10 : top + 15) + "px");
            } else {
                tip.style("display", "none");
            }
        }
        if (pending) requestAnimationFrame(hover);
    }

    function input(action, [x, y] = [0, 0], dx = 0, dy = 0) {
        state.clear();
        send("Input", state.version, action, x, y, dx, dy);
    }

    svg.on("pointermove", event => {
        if (press) return;
        pending = { point: pointer(event, svg.node()), left: event.clientX, top: event.clientY };
        requestAnimationFrame(hover);
    }).on("pointerleave", state.clear).on("pointerdown", event => {
        if (event.button !== 0) return;
        press = pointer(event, svg.node());
        svg.node().setPointerCapture(event.pointerId);
        state.clear();
    }).on("pointercancel", () => {
        press = null;
        state.clear();
    }).on("pointerup", event => {
        if (!press) return;
        const point = pointer(event, svg.node());
        const dx = point[0] - press[0], dy = point[1] - press[1];
        press = null;
        if (Math.hypot(dx, dy) > 5) input("pan", point, dx, dy);
        else input("click", point);
    }).on("wheel", event => {
          if (!event.shiftKey) return;
          event.preventDefault();
          input("zoom", pointer(event, svg.node()), 0, event.deltaY || event.deltaX);
      }, { passive: false });

    const keys = { ArrowLeft: "Previous", ArrowRight: "Next", "+": "ZoomIn", "-": "ZoomOut",
        Home: "Reset", Enter: "DrillDown", Backspace: "DrillUp", Escape: "Clear" };
    select(host).on("keydown.vizora", event => {
        if (Object.hasOwn(keys, event.key)) {
            event.preventDefault();
            input(keys[event.key]);
        }
    });

    const resize = new ResizeObserver(([entry]) => {
        const { width, height } = entry.contentRect;
        clearTimeout(timer);
        timer = setTimeout(() => send("Resize", Math.round(width), Math.round(height)), 60);
    });
    resize.observe(host);
    function dispose() {
        if (views.get(host) !== state) return;
        cleanup.disconnect();
        resize.disconnect();
        clearTimeout(timer);
        state.clear();
        select(host).on("keydown.vizora", null);
        svg.selectAll("*").interrupt();
        svg.remove();
        tip.remove();
        views.delete(host);
    }
    const cleanup = new MutationObserver(() => {
        if (!host.isConnected) dispose();
    });
    cleanup.observe(document.body, { childList: true, subtree: true });
    return dispose;
}
