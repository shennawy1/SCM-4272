namespace TicketCapacity.Models;

public class ResourceAvailability
{
    public string Id { get; set; } = string.Empty;

    public int TotalCapacity { get; set; }

    public int AvailableSeats { get; set; }
}