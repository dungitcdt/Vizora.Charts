using Vizora.Charts.Samples;
using Vizora.Charts.Samples.Web;
using Vizora.Charts.Web;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseStaticWebAssets();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapGet("/api/charts/{id:int}", (int id, int? width, int? height) =>
{
    if ((uint)id >= Gallery.Modes.Length || width is < 150 or > 4096 || height is < 110 or > 4096)
    {
        return Results.BadRequest();
    }

    var chart = new Vizora.Charts.ChartModel();
    Gallery.Update(chart, id, 0);
    return Results.Ok(ChartFrame.Create(chart, width ?? 960, height ?? 480));
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
