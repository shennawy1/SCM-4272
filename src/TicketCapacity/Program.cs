using TicketCapacity.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    // REST endpoint: HTTP/1.1
    options.ListenLocalhost(5057, listenOptions =>
    {
        listenOptions.Protocols =
            Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1;
    });

    // gRPC endpoint: HTTP/2
    options.ListenLocalhost(5058, listenOptions =>
    {
        listenOptions.Protocols =
            Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
    });
});

// Register ResourceStore as a Singleton.
builder.Services.AddSingleton<ResourceStore>();

builder.Services.AddGrpc();

// Configure OpenAPI.
builder.Services.AddOpenApi();

var app = builder.Build();
app.MapGrpcService<TicketCapacityGrpcService>();

// Enable OpenAPI in development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
// GET: Retrieve all resources.
app.MapGet("/api/resources", (ResourceStore store) =>
{
    var resources = store.GetAll();

    return Results.Ok(resources);
});

// GET: Retrieve a resource by ID.
app.MapGet("/api/resources/{id}", (string id, ResourceStore store) =>
{
    var resource = store.GetById(id);

    if (resource is null)
    {
        return Results.NotFound(new
        {
            message = "Resource not found."
        });
    }

    return Results.Ok(resource);
});

app.Run();