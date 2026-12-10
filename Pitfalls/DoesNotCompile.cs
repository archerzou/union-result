using Bookings.Common;
using Bookings.Reservations;

namespace Bookings.Pitfalls;

// This file is left out of the normal build because it does not compile.
// Build it with: dotnet build -p:UnionErrors=true
public static class DoesNotCompile
{
    // CS0029: ApartmentNotFound converts to ReserveBookingError, and ReserveBookingError converts
    // to the Outcome, but the compiler does not chain the two conversions. A cast is required.
    public static Outcome<BookingReserved, ReserveBookingError> NoCast(Guid apartmentId) =>
        new ApartmentNotFound(apartmentId);

    // CS8121: an Outcome can't be matched against a case of the inner union.
    // Match ReserveBookingError first, then switch on it.
    public static int FlatSwitch(Outcome<BookingReserved, ReserveBookingError> outcome) => outcome switch
    {
        BookingReserved => 201,
        ApartmentNotFound => 404,
        Overlap => 409,
        StayTooShort => 400,
        ValidationFailed => 400
    };

    // CS0457: with T = ValidationFailed, two cases of the Outcome are ValidationFailed,
    // so the conversion is ambiguous.
    public static Outcome<ValidationFailed, ReserveBookingError> SameTypeTwice() =>
        new ValidationFailed("ambiguous");
}

// CS0029: a decorator over any TResponse can't return ValidationFailed,
// because there is no conversion from ValidationFailed to an unknown TResponse.
// This is why every handler returns the same generic shape, Outcome<T, TError>.
public sealed class AnyResponseValidationDecorator<TCommand, TResponse>(
    IHandler<TCommand, TResponse> inner,
    Func<TCommand, ValidationFailed?> validate) : IHandler<TCommand, TResponse>
{
    public async Task<TResponse> Handle(TCommand command)
    {
        ValidationFailed? failure = validate(command);

        if (failure is not null)
        {
            return failure;
        }

        return await inner.Handle(command);
    }
}
