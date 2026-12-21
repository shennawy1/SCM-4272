using Booking.Services;
using Grpc.Core;
using System.ServiceModel;
using TicketCapacity;

namespace Booking.Soap;

public class BookingSoapService : IBookingSoapService
{
    private readonly TicketCapacityService.TicketCapacityServiceClient _capacityClient;

    public BookingSoapService(
        TicketCapacityService.TicketCapacityServiceClient capacityClient)
    {
        _capacityClient = capacityClient;
    }

    public async Task<SoapResourceResponse> GetResourceAvailabilityAsync(
        string resourceId)
    {
        if (string.IsNullOrWhiteSpace(resourceId))
        {
            throw new FaultException("Resource ID is required.");
        }

        try
        {
            var response = await _capacityClient.GetResourceAsync(
                new GetResourceRequest
                {
                    ResourceId = resourceId
                });

            if (!response.Found)
            {
                throw new FaultException("Invalid resource ID.");
            }

            return new SoapResourceResponse
            {
                ResourceId = response.ResourceId,
                TotalCapacity = response.TotalCapacity,
                AvailableSeats = response.AvailableSeats,
                Found = response.Found
            };
        }
        catch (RpcException)
        {
            throw new FaultException(
                "TicketCapacity service is unavailable.");
        }
    }
}