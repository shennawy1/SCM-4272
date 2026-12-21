using Booking.Models;
using Grpc.Core;
using TicketCapacity;

namespace Booking.Services;

public class BookingService
{
    private readonly BookingStore _store;

    private readonly TicketCapacityService.TicketCapacityServiceClient _capacityClient;

    public BookingService(
        BookingStore store,
        TicketCapacityService.TicketCapacityServiceClient capacityClient)
    {
        _store = store;
        _capacityClient = capacityClient;
    }

    // Create a booking.
    public async Task<BookingOperationResult> CreateAsync(
        string resourceId,
        int seats)
    {
        if (string.IsNullOrWhiteSpace(resourceId))
            return new(false, "Resource ID is required.");

        if (seats < 1 || seats > 3)
            return new(false, "A booking must contain between 1 and 3 seats.");

        var bookingId = Guid.NewGuid().ToString();
        var reservationId = Guid.NewGuid().ToString();

        try
        {
            var response = await _capacityClient.ReserveSeatsAsync(
                new ReserveSeatsRequest
                {
                    ReservationId = reservationId,
                    ResourceId = resourceId,
                    Seats = seats
                });

            if (!response.Success)
                return new(false, response.Message, AvailableSeats: response.AvailableSeats);

            var booking = new BookingTransaction
            {
                Id = bookingId,
                CapacityReservationId = reservationId,
                ResourceId = resourceId,
                Seats = seats
            };

            if (!_store.Add(booking))
            {
                await TryReleaseCapacityAsync(reservationId);
                return new(false, "Could not save the booking.");
            }

            return new(
                true,
                "Booking created successfully.",
                booking,
                response.AvailableSeats);
        }
        catch (RpcException)
        {
            return new(false, "TicketCapacity service is unavailable.");
        }
    }

    // Update an existing booking.
    public async Task<BookingOperationResult> UpdateAsync(
        string bookingId,
        string resourceId,
        int seats)
    {
        var booking = _store.GetById(bookingId);

        if (booking is null)
            return new(false, "Booking not found.", NotFound: true);

        if (string.IsNullOrWhiteSpace(resourceId))
            return new(false, "Resource ID is required.");

        if (seats < 1 || seats > 3)
            return new(false, "A booking must contain between 1 and 3 seats.");

        var newReservationId = Guid.NewGuid().ToString();

        try
        {
            // Reserve the new capacity first.
            var reserveResponse = await _capacityClient.ReserveSeatsAsync(
                new ReserveSeatsRequest
                {
                    ReservationId = newReservationId,
                    ResourceId = resourceId,
                    Seats = seats
                });

            if (!reserveResponse.Success)
            {
                return new(
                    false,
                    reserveResponse.Message,
                    AvailableSeats: reserveResponse.AvailableSeats);
            }

            // Release the previous reservation.
            var releaseResponse = await _capacityClient.ReleaseSeatsAsync(
                new ReleaseSeatsRequest
                {
                    ReservationId = booking.CapacityReservationId
                });

            if (!releaseResponse.Success)
            {
                await TryReleaseCapacityAsync(newReservationId);

                return new(false, "Could not release the previous reservation. Update cancelled.");
            }

            // Update the stored booking only after capacity operations succeed.
            booking.ResourceId = resourceId;
            booking.Seats = seats;
            booking.CapacityReservationId = newReservationId;

            if (!_store.Update(booking))
            {
                return new(false, "Could not update the booking record.");
            }

            return new(
                true,
                "Booking updated successfully.",
                booking,
                reserveResponse.AvailableSeats);
        }
        catch (RpcException)
        {
            return new(false, "TicketCapacity service is unavailable.");
        }
    }

    // Cancel an existing booking.
    public async Task<BookingOperationResult> CancelAsync(string bookingId)
    {
        var booking = _store.GetById(bookingId);

        if (booking is null)
            return new(false, "Booking not found.", NotFound: true);

        try
        {
            var response = await _capacityClient.ReleaseSeatsAsync(
                new ReleaseSeatsRequest
                {
                    ReservationId = booking.CapacityReservationId
                });

            if (!response.Success)
                return new(false, response.Message);

            _store.Delete(bookingId);

            return new(
                true,
                "Booking cancelled successfully.",
                AvailableSeats: response.AvailableSeats);
        }
        catch (RpcException)
        {
            return new(false, "TicketCapacity service is unavailable.");
        }
    }

    // Retrieve all bookings.
    public List<BookingTransaction> GetAll()
    {
        return _store.GetAll();
    }

    // Retrieve a booking by ID.
    public BookingTransaction? GetById(string bookingId)
    {
        return _store.GetById(bookingId);
    }

    // Best-effort cleanup if a new reservation cannot be saved.
    private async Task TryReleaseCapacityAsync(string reservationId)
    {
        try
        {
            await _capacityClient.ReleaseSeatsAsync(
                new ReleaseSeatsRequest
                {
                    ReservationId = reservationId
                });
        }
        catch (RpcException)
        {
            // Cleanup failure is handled separately.
        }
    }
}

// Standard result returned by booking operations.
public record BookingOperationResult(
    bool Success,
    string Message,
    BookingTransaction? Booking = null,
    int? AvailableSeats = null,
    bool NotFound = false);