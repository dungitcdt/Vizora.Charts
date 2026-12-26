const fs = require("node:fs");
const path = require("node:path");
const dest = path.resolve(__dirname, "../../src/Vizora.Charts.Web/wwwroot/vendor");
fs.mkdirSync(dest, { recursive: true });
const result = require("esbuild").buildSync({
    absWorkingDir: __dirname,
    stdin: {
        contents: 'export { select, pointer, line, arc, curveLinearClosed, easeCubicOut } from "d3"; import "d3-transition";',
        resolveDir: __dirname
    },
    format: "esm",
    bundle: true,
    minify: true,
    metafile: true,
    outfile: path.join(dest, "d3.js")
});
const packages = new Set(Object.keys(result.metafile.inputs)
    .filter(file => file.startsWith("node_modules/")).map(file => file.split("/")[1]));
const notices = [...packages].sort().map(pkg =>
    pkg + "\n" + fs.readFileSync(path.join(__dirname, "node_modules", pkg, "LICENSE"), "utf8"));
fs.writeFileSync(path.join(dest, "NOTICE.txt"), notices.join("\n"));
