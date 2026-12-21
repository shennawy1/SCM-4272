using Booking.Services;
using Booking.Soap;
using Grpc.Core;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.IdentityModel.Tokens;
using SoapCore;
using System.Net.WebSockets;
using System.ServiceModel.Channels;
using System.Text;
using TicketCapacity;

var builder = WebApplication.CreateBuilder(args);

// Configure HTTP/1.1 for REST, SOAP, and WebSocket endpoints.
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5055, listenOptions =>
    {
        listenOptions.Protocols =
            Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1;
    });
});

// Configure JWT Authentication.
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key is not configured.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SCM-4272";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "SCM-4272-Booking-Clients";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        // Support JWT via query string for WebSocket handshakes.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/ws/bookings"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

// Register Booking services.
builder.Services.AddSingleton<BookingStore>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddSingleton<BookingNotificationService>();
builder.Services.AddSingleton<JwtTokenService>();

// Register the SOAP service.
builder.Services.AddSoapCore();
builder.Services.AddSingleton<IBookingSoapService, BookingSoapService>();

// Register the TicketCapacity gRPC client.
var grpcUrl = builder.Configuration["TicketCapacity:GrpcUrl"] ?? "http://localhost:5058";
builder.Services.AddGrpcClient<TicketCapacityService.TicketCapacityServiceClient>(
    options =>
    {
        options.Address = new Uri(grpcUrl);
    });

// Configure OpenAPI.
builder.Services.AddOpenApi();

var app = builder.Build();

// Enable WebSockets.
app.UseWebSockets();

// Enable Authentication & Authorization middleware.
app.UseAuthentication();
app.UseAuthorization();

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

// POST: Generate a JWT token for testing (User or Admin role).
app.MapPost("/api/auth/token", (
    TokenRequest request,
    JwtTokenService tokenService) =>
{
    if (string.IsNullOrWhiteSpace(request.Username))
    {
        return Results.BadRequest(new { error = "Username is required." });
    }

    var role = request.Role?.Trim();
    if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(role, "User", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { error = "Role must be either 'User' or 'Admin'." });
    }

    // Normalize role casing.
    var normalizedRole = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
        ? "Admin"
        : "User";

    var (token, expiresAtUtc) = tokenService.GenerateToken(request.Username.Trim(), normalizedRole);

    return Results.Ok(new
    {
        accessToken = token,
        tokenType = "Bearer",
        role = normalizedRole,
        expiresAtUtc
    });
});

// WebSocket: Subscribe to resource booking updates (JWT required).
app.Map("/ws/bookings", async (
    HttpContext context,
    BookingNotificationService notifications,
    TicketCapacityService.TicketCapacityServiceClient capacityClient) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "A WebSocket connection is required."
        });
        return;
    }

    var resourceId = context.Request.Query["resourceId"].ToString();
    if (string.IsNullOrWhiteSpace(resourceId))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "Resource ID is required."
        });
        return;
    }

    try
    {
        var resource = await capacityClient.GetResourceAsync(
            new GetResourceRequest
            {
                ResourceId = resourceId
            });

        if (!resource.Found)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Invalid resource ID."
            });
            return;
        }
    }
    catch (RpcException)
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "TicketCapacity service is unavailable."
        });
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    await notifications.SubscribeAsync(resourceId, socket);
}).RequireAuthorization();

// GET: Retrieve all bookings (JWT required).
app.MapGet("/api/bookings", (BookingService service) =>
{
    return Results.Ok(service.GetAll());
}).RequireAuthorization();

// GET: Retrieve a booking by ID (JWT required).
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
}).RequireAuthorization();

// POST: Create a booking (JWT required).
app.MapPost("/api/bookings", async (
    CreateBookingRequest request,
    BookingService service,
    BookingNotificationService notifications) =>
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

    await notifications.NotifyAsync(
        result.Booking!.ResourceId,
        result.Booking.Id,
        "created",
        result.AvailableSeats ?? 0);

    return Results.Created(
        $"/api/bookings/{result.Booking.Id}",
        result.Booking);
}).RequireAuthorization();

// PUT: Update an existing booking (Admin only).
app.MapPut("/api/bookings/{id}", async (
    string id,
    UpdateBookingRequest request,
    BookingService service,
    BookingNotificationService notifications) =>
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

    await notifications.NotifyAsync(
        result.Booking!.ResourceId,
        result.Booking.Id,
        "updated",
        result.AvailableSeats ?? 0);

    return Results.Ok(result.Booking);
}).RequireAuthorization("AdminOnly");

// DELETE: Cancel a booking (Admin only).
app.MapDelete("/api/bookings/{id}", async (
    string id,
    BookingService service,
    BookingNotificationService notifications) =>
{
    var booking = service.GetById(id);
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

    if (booking is not null)
    {
        await notifications.NotifyAsync(
            booking.ResourceId,
            booking.Id,
            "cancelled",
            result.AvailableSeats ?? 0);
    }

    return Results.Ok(new
    {
        message = result.Message,
        availableSeats = result.AvailableSeats
    });
}).RequireAuthorization("AdminOnly");

app.Run();

// Request models.
public record TokenRequest(string Username, string Role);
public record CreateBookingRequest(string ResourceId, int Seats);
public record UpdateBookingRequest(string ResourceId, int Seats);