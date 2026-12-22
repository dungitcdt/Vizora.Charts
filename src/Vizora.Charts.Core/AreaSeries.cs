using System;
using System.ComponentModel;
using System.Linq;

namespace Vizora.Charts;

public class AreaSeries : LineSeries, IRangeSeries
{
    private string lowMember = "";

    [System.ComponentModel.Category("Nguồn dữ liệu")]
    [System.ComponentModel.Description("Trường cận dưới của Range. YMember là cận trên.")]
    public string LowMember
    {
        get => lowMember;
        set => Set(ref lowMember, value?.Trim() ?? "");
    }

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
