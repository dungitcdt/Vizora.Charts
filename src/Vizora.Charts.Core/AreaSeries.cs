using System;
using System.ComponentModel;

namespace Vizora.Charts;

public class AreaSeries : LineSeries
{
    private byte opacity = 64;
    private StackMode stacking;

    [Category("Vùng"), Description("Độ đậm của vùng từ 0 đến 255.")]
    public byte FillOpacity
    {
        get => opacity;
        set => Set(ref opacity, value);
    }

    [Category("Vùng"), Description("Xếp chồng các vùng cùng trục. Chọn Percent cho tất cả các chuỗi trên trục phần trăm.")]
    public StackMode Stacking
    {
        get => stacking;
        set => Set(ref stacking, value);
    }

    public override bool RequiresZero => true;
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
