using System;

namespace Vizora.Charts;

// Per control. The model and the final hit map never contain intermediate values.
internal sealed class ChartMotion
{
    private MotionScene? scene;
    private ChartModel? model;
    private long revision, dataRevision;
    private ChartTheme? theme;
    private double width, height, started;
    private int duration;
    private bool dirty = true, replay;

    internal bool Running
    {
        get; private set;
    }

    internal void Invalidate() => dirty = true;

    internal void Replay()
    {
        replay = true;
        dirty = true;
    }

    internal void Clear()
    {
        scene = null;
        model = null;
        Running = replay = false;
        dirty = true;
    }

    internal void Render(ChartRenderer renderer, IHoverCanvas canvas, ChartModel? next, double w, double h,
        bool live, int initialMs, int updateMs, double? time = null)
    {
        if (next == null || !live || (initialMs == 0 && updateMs == 0) || w < 150 || h < 110)
        {
            Clear();
            renderer.Draw(canvas, next, w, h);
            return;
        }

        PixelSnapper.Configure(canvas, next);
        var now = time ?? ChartRenderer.Now;
        var resize = width != w || height != h;
        var dataChanged = next != model || next.DataRevision != dataRevision;
        if (dirty || resize || next != model || next.Revision != revision || next.Theme != theme)
        {
            var target = new MotionScene(renderer, canvas, next, w, h);
            var update = !replay && scene != null && scene.HasData && target.Matches(scene);
            duration = (dataChanged || replay) && target.HasData ? (update ? updateMs : initialMs) : 0;
            if (update && duration > 0 && !resize)
            {
                target.ContinueFrom(scene!);
            }

            model = next;
            revision = next.Revision;
            dataRevision = next.DataRevision;
            theme = next.Theme;
            width = w;
            height = h;
            scene = target;
            replay = dirty = false;
            started = now = time ?? ChartRenderer.Now;
        }

        var elapsed = now - started;
        var t = duration > 0 ? Math.Max(0, Math.Min(1, elapsed / duration)) : 1;
        Running = t < 1;
        scene!.Paint(canvas, t * t * (3 - 2 * t));
    }
}