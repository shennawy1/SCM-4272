namespace Booking.Models;

public class BookingTransaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string CapacityReservationId { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public string Status { get; set; } = "Confirmed";
}