using TicketCapacity.Services;

var builder = WebApplication.CreateBuilder(args);

// Register ResourceStore as a Singleton.
builder.Services.AddSingleton<ResourceStore>();

// Configure OpenAPI.
builder.Services.AddOpenApi();

var app = builder.Build();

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