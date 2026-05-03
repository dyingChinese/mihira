using Mihira.Interop.GrpcGateway.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

app.MapGet("/healthz", () => Results.Ok(new { ok = true }));
app.MapGet("/api/version", () => Results.Ok(new { version = "0.1.0-dev" }));

app.MapGrpcService<MihiraGrpcService>();

app.Run();

