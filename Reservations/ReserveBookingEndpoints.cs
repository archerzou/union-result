using Bookings.Common;

namespace Bookings.Reservations;

public static class ReserveBookingEndpoints
{
    public static void MapReserveBookingEndpoints(this WebApplication app)
    {
        IHandler<ReserveBooking, Outcome<BookingReserved, ReserveBookingError>> handler =
            new ValidationDecorator<ReserveBooking, BookingReserved, ReserveBookingError>(
                new ReserveBookingHandler(new BookingStore()),
                ReserveBooking.Validate);

        app.MapPost("/bookings", async (ReserveBooking command) =>
        {
            Outcome<BookingReserved, ReserveBookingError> outcome = await handler.Handle(command);

            // No `_` arm anywhere: the compiler checks that every case is handled (CS8509).
            return outcome switch
            {
                BookingReserved reserved => Results.Created($"/bookings/{reserved.BookingId}", reserved.BookingId),
                ReserveBookingError error => ToHttpResult(error),
                ValidationFailed failed => Results.BadRequest(failed)
            };
        });

        // Do NOT do this: returning the union itself makes ASP.NET Core write
        // the case as JSON with status 200, even for a failure.
        app.MapPost("/bookings/unmapped", (ReserveBooking command) => handler.Handle(command));
    }

    private static IResult ToHttpResult(ReserveBookingError error) => error switch
    {
        ApartmentNotFound notFound => Results.NotFound(notFound),
        Overlap overlap => Results.Conflict(overlap),
        StayTooShort tooShort => Results.BadRequest(tooShort)
    };
}
