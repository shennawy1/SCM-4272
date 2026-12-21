using Grpc.Net.Client;
using TicketCapacity;

// Connect to the TicketCapacity gRPC server.
using var channel = GrpcChannel.ForAddress("http://localhost:5058");

var client = new TicketCapacityService.TicketCapacityServiceClient(channel);

Console.WriteLine("=== TicketCapacity gRPC Tests ===");

// TEST 1: Get resource.
Console.WriteLine("\n1. Getting resource 4272-R1...");

var resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Console.WriteLine($"Found: {resource.Found}");
Console.WriteLine($"Available seats: {resource.AvailableSeats}");

// TEST 2: Reserve seats.
Console.WriteLine("\n2. Reserving 2 seats...");

var reservation = await client.ReserveSeatsAsync(
    new ReserveSeatsRequest
    {
        ReservationId = "TEST-001",
        ResourceId = "4272-R1",
        Seats = 2
    });

Console.WriteLine($"Success: {reservation.Success}");
Console.WriteLine($"Message: {reservation.Message}");
Console.WriteLine($"Available seats: {reservation.AvailableSeats}");

// TEST 3: Check updated availability.
Console.WriteLine("\n3. Checking availability after reservation...");

resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Console.WriteLine($"Available seats: {resource.AvailableSeats}");

// TEST 4: Release reservation.
Console.WriteLine("\n4. Releasing reservation...");

var release = await client.ReleaseSeatsAsync(
    new ReleaseSeatsRequest
    {
        ReservationId = "TEST-001"
    });

Console.WriteLine($"Success: {release.Success}");
Console.WriteLine($"Message: {release.Message}");
Console.WriteLine($"Available seats: {release.AvailableSeats}");

// TEST 5: Attempt duplicate release.
Console.WriteLine("\n5. Attempting to release the same reservation again...");

var duplicateRelease = await client.ReleaseSeatsAsync(
    new ReleaseSeatsRequest
    {
        ReservationId = "TEST-001"
    });

Console.WriteLine($"Success: {duplicateRelease.Success}");
Console.WriteLine($"Message: {duplicateRelease.Message}");

// TEST 6: Verify capacity remains unchanged.
Console.WriteLine("\n6. Checking availability after duplicate release...");

resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Console.WriteLine($"Available seats: {resource.AvailableSeats}");

Console.WriteLine("\n=== Tests Completed ===");