using Bookings.Common;

namespace Bookings.Reservations;

// The command: reserve an apartment from Start to End.
public sealed record ReserveBooking(Guid ApartmentId, DateOnly Start, DateOnly End)
{
    // Checked by the ValidationDecorator before the handler runs.
    public static ValidationFailed? Validate(ReserveBooking command) =>
        command.End <= command.Start
            ? new ValidationFailed("The end date must be after the start date")
            : null;
}

// Success.
public sealed record BookingReserved(Guid BookingId);

// One record per failure. Each carries the data that describes it, not a string code.
public sealed record ApartmentNotFound(Guid ApartmentId);

public sealed record Overlap(DateOnly Start, DateOnly End);

public sealed record StayTooShort(int MinimumNights);

// Every failure this use case can return. Add a case here and every
// exhaustive switch over ReserveBookingError stops compiling until it handles it.
public union ReserveBookingError(ApartmentNotFound, Overlap, StayTooShort);
