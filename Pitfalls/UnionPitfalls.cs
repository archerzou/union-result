using Bookings.Reservations;

namespace Bookings.Pitfalls;

// Ways to read a union that the compiler does NOT check.
// Only a switch expression without a `_` arm is checked for missing cases.
public static class UnionPitfalls
{
    // 1. A switch statement: no exhaustiveness check. StayTooShort is missing, 0 warnings.
    public static string SwitchStatement(ReserveBookingError error)
    {
        switch (error)
        {
            case ApartmentNotFound:
                return "apartment not found";
            case Overlap:
                return "dates already taken";
        }

        return "not handled";
    }

    // 2. An `if ... is` chain: no exhaustiveness check either.
    public static string IfChain(ReserveBookingError error)
    {
        if (error is ApartmentNotFound)
        {
            return "apartment not found";
        }

        if (error is Overlap)
        {
            return "dates already taken";
        }

        return "not handled";
    }

    // 3. A switch expression with a `_` arm: the discard swallows every missing case.
    public static string DiscardArm(ReserveBookingError error) => error switch
    {
        ApartmentNotFound => "apartment not found",
        Overlap => "dates already taken",
        _ => "not handled"
    };

    // 4. default(ReserveBookingError) holds no case (Value is null).
    //    An exhaustive switch throws SwitchExpressionException for it...
    public static string Exhaustive(ReserveBookingError error) => error switch
    {
        ApartmentNotFound => "apartment not found",
        Overlap => "dates already taken",
        StayTooShort => "stay too short"
    };

    //    ...unless it has a `null` arm. Prefer `null` over `_`: it still lets the compiler check the cases.
    public static string ExhaustiveWithNullArm(ReserveBookingError error) => error switch
    {
        ApartmentNotFound => "apartment not found",
        Overlap => "dates already taken",
        StayTooShort => "stay too short",
        null => "no case"
    };
}
