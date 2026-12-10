namespace Bookings;

// The domain: an apartment, a booking, and an in-memory store.

public sealed record Apartment(Guid Id, string Name, int MinimumNights);

public sealed record Booking(Guid Id, Guid ApartmentId, DateOnly Start, DateOnly End)
{
    public static Booking Create(Apartment apartment, DateOnly start, DateOnly end) =>
        new(Guid.NewGuid(), apartment.Id, start, end);
}

// An in-memory stand-in for the repositories.
// One apartment with a two-night minimum and one existing booking (Dec 10 - Dec 15).
public sealed class BookingStore
{
    public static readonly Guid SeaViewId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly Dictionary<Guid, Apartment> _apartments = new()
    {
        [SeaViewId] = new Apartment(SeaViewId, "Sea View", MinimumNights: 2)
    };

    private readonly List<Booking> _bookings =
    [
        new Booking(Guid.NewGuid(), SeaViewId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 15))
    ];

    public Task<Apartment?> GetApartmentAsync(Guid id) =>
        Task.FromResult(_apartments.GetValueOrDefault(id));

    public Task<bool> IsOverlappingAsync(Apartment apartment, DateOnly start, DateOnly end) =>
        Task.FromResult(_bookings.Any(booking =>
            booking.ApartmentId == apartment.Id && start < booking.End && booking.Start < end));

    public void Add(Booking booking) => _bookings.Add(booking);
}
