using RailwayForge;
using RailwayForge.AspNetCore;
using RailwayForge.WebDemo;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<OrderFulfillmentEngine>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/inventory", (OrderFulfillmentEngine engine) => Results.Ok(engine.GetInventory()));

app.MapPost("/api/inventory/restock", (OrderFulfillmentEngine engine) =>
{
    engine.RestockAll();
    return Results.Ok(engine.GetInventory());
});

app.MapGet("/api/history", (OrderFulfillmentEngine engine) =>
{
    var all = engine.GetHistory();
    var byCode = all.Where(h => h.ErrorCode is not null)
        .GroupBy(h => h.ErrorCode!)
        .ToDictionary(g => g.Key, g => g.Count());
    return Results.Ok(new
    {
        total = all.Count,
        succeeded = all.Count(h => h.Succeeded),
        failed = all.Count(h => !h.Succeeded),
        byErrorCode = byCode,
        entries = all.Reverse().ToList(),
    });
});

app.MapPost("/api/orders", async (OrderFulfillmentEngine engine, OrderRequest? req, CancellationToken ct) =>
{
    if (req is null)
        return new ForgeError.Validation("request", "Request body is required.").ToProblemDetails();

    var (res, history) = await engine.ProcessOrderAsync(req, ct);
    return res.ToHttpResult(receipt => Results.Created($"/api/orders/{receipt.OrderId}", new { receipt, history }));
});

app.Run();

public partial class Program;
