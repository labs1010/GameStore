using System.Collections.Concurrent;
using Platform.ServiceDefaults;
namespace Reviews.WebApi;
public sealed class Lab07Faults
{
    private readonly ConcurrentDictionary<string,byte> seen=new();
    private string mode="off";
    public string Mode => Volatile.Read(ref mode);
    public void Set(string value) { seen.Clear(); Volatile.Write(ref mode,value); }
    public bool First(string id) => seen.TryAdd(id,0);
    public static void Map(WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("Lab07:EnableFaults")) return;
        var state=new Lab07Faults();
        app.Use(async (context,next)=>
        {
            if (context.Request.Path=="/api/reviews" && HttpMethods.IsGet(context.Request.Method))
            {
                var mode=state.Mode;
                if(mode=="delay") await Task.Delay(TimeSpan.FromSeconds(8),context.RequestAborted);
                if(mode=="fail" || (mode=="once" && state.First(context.Request.Headers[CorrelationIdMiddleware.HeaderName].ToString()))) {context.Response.StatusCode=503;return;}
            }
            await next(context);
        });
        app.MapPost("/lab07/fault/{mode}",(HttpContext context,string mode)=>
        {
            if(context.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip)) return Results.StatusCode(403);
            if(mode is not ("off" or "delay" or "fail" or "once")) return Results.BadRequest();
            state.Set(mode); return Results.Ok(new { mode });
        });
    }
}
