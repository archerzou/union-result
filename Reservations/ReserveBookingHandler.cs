using Bookings.Common;

namespace Bookings.Reservations;

public sealed class ReserveBookingHandler(BookingStore store)
    : IHandler<ReserveBooking, Outcome<BookingReserved, ReserveBookingError>>
{
    public async Task<Outcome<BookingReserved, ReserveBookingError>> Handle(ReserveBooking command)
    {
        Apartment? apartment = await store.GetApartmentAsync(command.ApartmentId);

        // A failure record converts to ReserveBookingError, and ReserveBookingError converts to
        // the Outcome, but C# does not chain two conversions. So each failure needs one cast.
        if (apartment is null)
        {
            return (ReserveBookingError)new ApartmentNotFound(command.ApartmentId);
        }

        if (command.End.DayNumber - command.Start.DayNumber < apartment.MinimumNights)
        {
            return (ReserveBookingError)new StayTooShort(apartment.MinimumNights);
        }

        if (await store.IsOverlappingAsync(apartment, command.Start, command.End))
        {
            return (ReserveBookingError)new Overlap(command.Start, command.End);
        }

        var booking = Booking.Create(apartment, command.Start, command.End);

        store.Add(booking);

        // BookingReserved is a direct case of the Outcome, so no cast is needed.
        return new BookingReserved(booking.Id);
    }
}
