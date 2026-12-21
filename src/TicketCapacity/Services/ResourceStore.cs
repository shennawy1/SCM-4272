using TicketCapacity.Models;

namespace TicketCapacity.Services;

public class ResourceStore
{
    private readonly Dictionary<string, ResourceAvailability> _resources;
    private readonly Dictionary<string, (string ResourceId, int Seats)> _reservations;
    private readonly object _lock = new();

    public ResourceStore()
    {
        _resources = new Dictionary<string, ResourceAvailability>
        {
            ["4272-R1"] = new ResourceAvailability
            {
                Id = "4272-R1",
                TotalCapacity = 4292,
                AvailableSeats = 4292
            },

            ["4272-R2"] = new ResourceAvailability
            {
                Id = "4272-R2",
                TotalCapacity = 4297,
                AvailableSeats = 4297
            },

            ["4272-R3"] = new ResourceAvailability
            {
                Id = "4272-R3",
                TotalCapacity = 4302,
                AvailableSeats = 4302
            }
        };

        _reservations = new Dictionary<string, (string, int)>();
    }

    // Retrieve all resources.
    public List<ResourceAvailability> GetAll()
    {
        lock (_lock)
        {
            return _resources.Values
                .Select(resource => new ResourceAvailability
                {
                    Id = resource.Id,
                    TotalCapacity = resource.TotalCapacity,
                    AvailableSeats = resource.AvailableSeats
                })
                .ToList();
        }
    }

    // Retrieve a resource by ID.
    public ResourceAvailability? GetById(string resourceId)
    {
        lock (_lock)
        {
            if (!_resources.TryGetValue(resourceId, out var resource))
                return null;

            return new ResourceAvailability
            {
                Id = resource.Id,
                TotalCapacity = resource.TotalCapacity,
                AvailableSeats = resource.AvailableSeats
            };
        }
    }

    // Reserve seats for a booking.
    public bool TryReserve(
        string reservationId,
        string resourceId,
        int seats,
        out string error)
    {
        lock (_lock)
        {
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(reservationId))
            {
                error = "Reservation ID is required.";
                return false;
            }

            if (seats < 1 || seats > 3)
            {
                error = "A booking must contain between 1 and 3 seats.";
                return false;
            }

            if (_reservations.ContainsKey(reservationId))
            {
                error = "This reservation already exists.";
                return false;
            }

            if (!_resources.TryGetValue(resourceId, out var resource))
            {
                error = "Resource not found.";
                return false;
            }

            if (resource.AvailableSeats < seats)
            {
                error = "Insufficient available seats.";
                return false;
            }

            resource.AvailableSeats -= seats;

            _reservations.Add(
                reservationId,
                (resourceId, seats));

            return true;
        }
    }

    // Release a previous reservation.
    public bool TryRelease(
        string reservationId,
        out int availableSeats,
        out string error)
    {
        lock (_lock)
        {
            availableSeats = 0;
            error = string.Empty;

            if (!_reservations.TryGetValue(
                reservationId, out var reservation))
            {
                error = "Reservation not found or already released.";
                return false;
            }

            var resource = _resources[reservation.ResourceId];

            resource.AvailableSeats += reservation.Seats;

            availableSeats = resource.AvailableSeats;

            _reservations.Remove(reservationId);

            return true;
        }
    }
}