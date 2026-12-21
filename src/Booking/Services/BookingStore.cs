using Booking.Models;

namespace Booking.Services;

public class BookingStore
{
    private readonly Dictionary<string, BookingTransaction> _bookings = new();

    private readonly object _lock = new();

    // Retrieve all bookings.
    public List<BookingTransaction> GetAll()
    {
        lock (_lock)
        {
            return _bookings.Values
                .Select(Clone)
                .ToList();
        }
    }

    // Retrieve a booking by ID.
    public BookingTransaction? GetById(string id)
    {
        lock (_lock)
        {
            if (!_bookings.TryGetValue(id, out var booking))
                return null;

            return Clone(booking);
        }
    }

    // Add a new booking.
    public bool Add(BookingTransaction booking)
    {
        lock (_lock)
        {
            if (_bookings.ContainsKey(booking.Id))
                return false;

            _bookings.Add(booking.Id, Clone(booking));

            return true;
        }
    }

    // Update an existing booking.
    public bool Update(BookingTransaction booking)
    {
        lock (_lock)
        {
            if (!_bookings.ContainsKey(booking.Id))
                return false;

            booking.UpdatedAt = DateTime.UtcNow;

            _bookings[booking.Id] = Clone(booking);

            return true;
        }
    }

    // Delete a booking.
    public bool Delete(string id)
    {
        lock (_lock)
        {
            return _bookings.Remove(id);
        }
    }

    // Create a copy to protect stored data.
    private static BookingTransaction Clone(BookingTransaction booking)
    {
        return new BookingTransaction
        {
            Id = booking.Id,
            CapacityReservationId = booking.CapacityReservationId,
            ResourceId = booking.ResourceId,
            Seats = booking.Seats,
            CreatedAt = booking.CreatedAt,
            UpdatedAt = booking.UpdatedAt,
            Status = booking.Status
        };
    }
}