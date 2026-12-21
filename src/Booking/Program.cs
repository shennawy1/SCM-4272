using Booking.Services;
using Booking.Soap;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using SoapCore;
using System.ServiceModel.Channels;
using TicketCapacity;

var builder = WebApplication.CreateBuilder(args);

// Configure HTTP/1.1 for REST, SOAP, and WebSocket endpoints.
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5055, listenOptions =>
    {
        listenOptions.Protocols =
            Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1;
    });
});

// Register Booking services.
builder.Services.AddSingleton<BookingStore>();
builder.Services.AddScoped<BookingService>();

// Register the SOAP service.
builder.Services.AddSoapCore();
builder.Services.AddSingleton<IBookingSoapService, BookingSoapService>();

// Register the TicketCapacity gRPC client.
builder.Services.AddGrpcClient<TicketCapacityService.TicketCapacityServiceClient>(
    options =>
    {
        options.Address = new Uri("http://localhost:5058");
    });

// Configure OpenAPI.
builder.Services.AddOpenApi();

var app = builder.Build();

// Enable OpenAPI in development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Register SOAP 1.1 endpoint.
((IApplicationBuilder)app).UseSoapEndpoint<IBookingSoapService>(
    "/BookingService.asmx",
    new SoapEncoderOptions
    {
        MessageVersion = MessageVersion.Soap11
    },
    SoapSerializer.XmlSerializer);

// GET: Retrieve all bookings.
app.MapGet("/api/bookings", (BookingService service) =>
{
    return Results.Ok(service.GetAll());
});

// GET: Retrieve a booking by ID.
app.MapGet("/api/bookings/{id}", (string id, BookingService service) =>
{
    var booking = service.GetById(id);

    if (booking is null)
    {
        return Results.NotFound(new
        {
            message = "Booking not found."
        });
    }

    return Results.Ok(booking);
});

// POST: Create a booking.
app.MapPost("/api/bookings", async (
    CreateBookingRequest request,
    BookingService service) =>
{
    var result = await service.CreateAsync(
        request.ResourceId,
        request.Seats);

    if (!result.Success)
    {
        return Results.BadRequest(new
        {
            message = result.Message,
            availableSeats = result.AvailableSeats
        });
    }

    return Results.Created(
        $"/api/bookings/{result.Booking!.Id}",
        result.Booking);
});

// PUT: Update an existing booking.
app.MapPut("/api/bookings/{id}", async (
    string id,
    UpdateBookingRequest request,
    BookingService service) =>
{
    var result = await service.UpdateAsync(
        id,
        request.ResourceId,
        request.Seats);

    if (!result.Success)
    {
        if (result.NotFound)
        {
            return Results.NotFound(new
            {
                message = result.Message
            });
        }

        return Results.BadRequest(new
        {
            message = result.Message,
            availableSeats = result.AvailableSeats
        });
    }

    return Results.Ok(result.Booking);
});

// DELETE: Cancel a booking.
app.MapDelete("/api/bookings/{id}", async (
    string id,
    BookingService service) =>
{
    var result = await service.CancelAsync(id);

    if (!result.Success)
    {
        if (result.NotFound)
        {
            return Results.NotFound(new
            {
                message = result.Message
            });
        }

        return Results.BadRequest(new
        {
            message = result.Message
        });
    }

    return Results.Ok(new
    {
        message = result.Message,
        availableSeats = result.AvailableSeats
    });
});

app.Run();

// Request models.
public record CreateBookingRequest(string ResourceId, int Seats);

public record UpdateBookingRequest(string ResourceId, int Seats);