using Grpc.Net.Client;
using TicketCapacity;

using var channel = GrpcChannel.ForAddress("http://localhost:5058");

var client = new TicketCapacityService.TicketCapacityServiceClient(channel);

void Assert(bool condition, string message)
{
    if (!condition)
        throw new Exception("TEST FAILED: " + message);

    Console.WriteLine("PASSED: " + message);
}

Console.WriteLine("=== TicketCapacity gRPC Integration Tests ===");

// TEST 1: Check initial resource capacity.
var resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Assert(resource.Found, "Resource exists");
Assert(resource.AvailableSeats == 4292, "Initial capacity is 4292");

// TEST 2: Reserve 2 seats.
var reservation = await client.ReserveSeatsAsync(
    new ReserveSeatsRequest
    {
        ReservationId = "BASIC-TEST-001",
        ResourceId = "4272-R1",
        Seats = 2
    });

Assert(reservation.Success, "Reservation succeeds");

// TEST 3: Verify updated capacity.
resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Assert(resource.AvailableSeats == 4290, "Capacity decreases after reservation");

// TEST 4: Release reservation.
var release = await client.ReleaseSeatsAsync(
    new ReleaseSeatsRequest
    {
        ReservationId = "BASIC-TEST-001"
    });

Assert(release.Success, "Reservation released");

// TEST 5: Reject duplicate release.
var duplicateRelease = await client.ReleaseSeatsAsync(
    new ReleaseSeatsRequest
    {
        ReservationId = "BASIC-TEST-001"
    });

Assert(!duplicateRelease.Success, "Duplicate release rejected");

// TEST 6: Verify capacity remains unchanged.
resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Assert(resource.AvailableSeats == 4292, "Capacity unchanged after duplicate release");

// TEST 7: Reserve 4290 seats, leaving exactly 2.
Console.WriteLine("\nReserving 4290 seats...");

for (int i = 0; i < 1430; i++)
{
    var response = await client.ReserveSeatsAsync(
        new ReserveSeatsRequest
        {
            ReservationId = $"CAPACITY-TEST-{i}",
            ResourceId = "4272-R1",
            Seats = 3
        });

    if (!response.Success)
        throw new Exception($"Reservation {i + 1} failed: {response.Message}");
}

resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Assert(resource.AvailableSeats == 2, "Exactly 2 seats remain");

// TEST 8: Reject reservation exceeding available capacity.
var insufficient = await client.ReserveSeatsAsync(
    new ReserveSeatsRequest
    {
        ReservationId = "INSUFFICIENT-TEST",
        ResourceId = "4272-R1",
        Seats = 3
    });

Assert(!insufficient.Success, "Insufficient capacity reservation rejected");

Console.WriteLine("Service message: " + insufficient.Message);

// TEST 9: Verify failed reservation did not change capacity.
resource = await client.GetResourceAsync(
    new GetResourceRequest
    {
        ResourceId = "4272-R1"
    });

Assert(resource.AvailableSeats == 2, "Failed reservation did not change capacity");

Console.WriteLine("\n=== ALL GRPC TESTS PASSED ===");