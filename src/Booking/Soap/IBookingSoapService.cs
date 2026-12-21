using System.ServiceModel;

namespace Booking.Soap;

[ServiceContract]
public interface IBookingSoapService
{
    [OperationContract]
    Task<SoapResourceResponse> GetResourceAvailabilityAsync(
        string resourceId);
}

public class SoapResourceResponse
{
    public string ResourceId { get; set; } = string.Empty;

    public int TotalCapacity { get; set; }

    public int AvailableSeats { get; set; }

    public bool Found { get; set; }
}