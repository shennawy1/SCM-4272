# SCM-4272 — Events Booking System

Microservices solution built with **.NET 11** for the Events domain (`Booking` and `TicketCapacity`).

## Assignment Configuration
- **Namespace:** `scm-4272`
- **Service A:** `Booking` (REST, SOAP 1.1, WebSocket, JWT)
- **Service B:** `TicketCapacity` (REST, gRPC)
- **Business Rule:** Maximum **3 seats** per booking
- **Resources:**
  - `4272-R1` — capacity `4292`
  - `4272-R2` — capacity `4297`
  - `4272-R3` — capacity `4302`

## Architecture & Endpoints

### Booking (`http://localhost:5055`)
- **REST API**
  - `GET /api/bookings` — list all bookings
  - `GET /api/bookings/{id}` — get booking by ID
  - `POST /api/bookings` — create a booking (reserves seats via gRPC, broadcasts WebSocket event)
  - `PUT /api/bookings/{id}` — update a booking (**Admin** JWT required)
  - `DELETE /api/bookings/{id}` — cancel a booking (**Admin** JWT required)
- **Auth**
  - `POST /api/auth/token` — generate a signed JWT (`{"username":"...","role":"User"|"Admin"}`)
- **SOAP 1.1**
  - `/BookingService.asmx` — SOAP endpoint with WSDL support
- **WebSocket**
  - `ws://localhost:5055/ws/bookings?resourceId=4272-R1&access_token=<jwt>` — live booking updates (`created`, `updated`, `cancelled`)

### TicketCapacity (`http://localhost:5057` HTTP/1.1, `http://localhost:5058` gRPC HTTP/2)
- `GET /api/resources` — list all resources
- `GET /api/resources/{id}` — get resource by ID
- gRPC (`Protos/ticket_capacity.proto`) — `GetResource`, `ReserveSeats`, `ReleaseSeats` (idempotent duplicate-release protection)

## Running Locally

1. Configure JWT secrets for `Booking`:
   ```powershell
   dotnet user-secrets init --project src/Booking/Booking.csproj
   dotnet user-secrets set "Jwt:Key" "<your-base64-64-byte-key>" --project src/Booking/Booking.csproj
   dotnet user-secrets set "Jwt:Issuer" "SCM-4272" --project src/Booking/Booking.csproj
   dotnet user-secrets set "Jwt:Audience" "SCM-4272-Booking-Clients" --project src/Booking/Booking.csproj
   dotnet user-secrets set "Jwt:ExpiryMinutes" "60" --project src/Booking/Booking.csproj