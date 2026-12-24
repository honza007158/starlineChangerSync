using starlineChangerBackend.Models;
using starlineChangerBackend.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<RoomStore>();
builder.Services.AddHostedService<RoomCleanupService>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok("ok"));

app.MapGet("/sync", (string? room, long? since, RoomStore store) =>
    Results.Ok(store.GetSince(room, since ?? 0)));

app.MapPost("/sync", (SyncPushRequest request, RoomStore store) =>
    Results.Ok(new SyncPushResponse { Version = store.Upsert(request) }));

app.Run();
