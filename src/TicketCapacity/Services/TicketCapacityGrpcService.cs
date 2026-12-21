using Grpc.Core;
using TicketCapacity.Services;

namespace TicketCapacity.Services;

public class TicketCapacityGrpcService : TicketCapacityService.TicketCapacityServiceBase
{
    private readonly ResourceStore _store;

    public TicketCapacityGrpcService(ResourceStore store)
    {
        _store = store;
    }

    // Retrieve resource availability.
    public override Task<ResourceResponse> GetResource(
        GetResourceRequest request,
        ServerCallContext context)
    {
        var resource = _store.GetById(request.ResourceId);

        if (resource is null)
        {
            return Task.FromResult(new ResourceResponse
            {
                Found = false
            });
        }

        return Task.FromResult(new ResourceResponse
        {
            ResourceId = resource.Id,
            TotalCapacity = resource.TotalCapacity,
            AvailableSeats = resource.AvailableSeats,
            Found = true
        });
    }

    // Reserve seats.
    public override Task<ReservationResponse> ReserveSeats(
        ReserveSeatsRequest request,
        ServerCallContext context)
    {
        var success = _store.TryReserve(
            request.ReservationId,
            request.ResourceId,
            request.Seats,
            out var error);

        var resource = _store.GetById(request.ResourceId);

        return Task.FromResult(new ReservationResponse
        {
            Success = success,
            Message = success ? "Seats reserved successfully." : error,
            AvailableSeats = resource?.AvailableSeats ?? 0
        });
    }

    // Release a reservation.
    public override Task<ReservationResponse> ReleaseSeats(
        ReleaseSeatsRequest request,
        ServerCallContext context)
    {
        var success = _store.TryRelease(
            request.ReservationId,
            out var availableSeats,
            out var error);

        return Task.FromResult(new ReservationResponse
        {
            Success = success,
            Message = success ? "Reservation released successfully." : error,
            AvailableSeats = availableSeats
        });
    }
}