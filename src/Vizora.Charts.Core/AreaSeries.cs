using System;
using System.ComponentModel;
using System.Linq;

namespace Vizora.Charts;

public class AreaSeries : LineSeries, IRangeSeries
{
    private string lowMember = "";

    [System.ComponentModel.Category("Data source")]
    [System.ComponentModel.Description("Lower bound field for ranges. YMember supplies the upper bound.")]
    public string LowMember
    {
        get => lowMember;
        set => Set(ref lowMember, value?.Trim() ?? "");
    }

    private byte opacity = 64;
    private StackMode stacking;

    [Category("Area"), Description("Area opacity from 0 to 255.")]
    public byte FillOpacity
    {
        get => opacity;
        set => Set(ref opacity, value);
    }

    [Category("Area"), Description("Stack areas on the same axis. Set all series on a percentage axis to Percent.")]
    public StackMode Stacking
    {
        get => stacking;
        set => Set(ref stacking, value);
    }

    public override bool RequiresZero => Items.Count == 0 || Items.Any(p => p.Y.HasValue && !p.IsRange);
    public override int DrawOrder => -1;

    public override void Draw(SeriesContext context)
    {
        if (context.Canvas is not IPolygonCanvas)
        {
            throw new NotSupportedException("AreaSeries requires IPolygonCanvas.");
        }
        DrawPath(context, this);
    }
}
