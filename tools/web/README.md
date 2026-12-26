# Browser checks and offline D3 bundle

The library ships a prebuilt ES module. These steps are for developers changing the renderer.
Use Node.js 20+ and a local installation of Edge or Chrome.

1. Start the gallery from the repository root with `dotnet run --project samples/Vizora.Charts.Samples.Web -- --urls http://127.0.0.1:5247`.
2. In a second terminal, run `npm ci` in `tools/web`.
3. Run `npm test`. Set the `BROWSER` environment variable to `chrome` to use Chrome instead of Edge. Supply a different URL with `npm test -- http://127.0.0.1:5000/`.

Run `npm run bundle` after changing dependencies. It bundles the selected [D3 modules](https://d3js.org/getting-started) and writes the third-party notices to `src/Vizora.Charts.Web/wwwroot/vendor`. Commit both generated files with the updated lockfile.
