using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Bookings;
using Bookings.Pitfalls;
using Bookings.Reservations;

// Sends requests to the running API and prints what comes back, then shows the pitfalls.
public static class Runner
{
    private static readonly (string Name, ReserveBooking Command)[] Requests =
    [
        ("free dates", new(BookingStore.SeaViewId, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5))),
        ("unknown apartment", new(Guid.Parse("99999999-9999-9999-9999-999999999999"), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5))),
        ("dates already taken", new(BookingStore.SeaViewId, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 14))),
        ("one night, minimum is two", new(BookingStore.SeaViewId, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 21))),
        ("end before start", new(BookingStore.SeaViewId, new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 1)))
    ];

    public static async Task RunAsync(string address)
    {
        using var http = new HttpClient { BaseAddress = new Uri(address) };

        await PostAsync(http, "/bookings", Requests);
        await PostAsync(http, "/bookings/unmapped", Requests[1..]);

        Console.WriteLine("Callers the compiler does not check, given a StayTooShort");
        ReserveBookingError tooShort = new StayTooShort(2);
        Print("switch statement", UnionPitfalls.SwitchStatement(tooShort));
        Print("if chain", UnionPitfalls.IfChain(tooShort));
        Print("discard arm", UnionPitfalls.DiscardArm(tooShort));
        Console.WriteLine();

        Console.WriteLine("default(ReserveBookingError)");
        ReserveBookingError empty = default;
        Print("is a struct", typeof(ReserveBookingError).IsValueType.ToString());
        Print("Value is null", (empty.Value is null).ToString());
        try
        {
            Print("switch expression", UnionPitfalls.Exhaustive(empty));
        }
        catch (SwitchExpressionException exception)
        {
            Print("switch expression", $"throws {exception.GetType().Name}");
        }
        Print("switch with a null arm", UnionPitfalls.ExhaustiveWithNullArm(empty));
    }

    private static async Task PostAsync(HttpClient http, string path, (string Name, ReserveBooking Command)[] requests)
    {
        Console.WriteLine($"POST {path}");

        foreach (var (name, command) in requests)
        {
            using HttpResponseMessage response = await http.PostAsJsonAsync(path, command);

            // A new booking gets a random id, so the body of a 201 is left out.
            string body = response.StatusCode == System.Net.HttpStatusCode.Created
                ? string.Empty
                : await response.Content.ReadAsStringAsync();

            Print(name, $"{(int)response.StatusCode} {response.ReasonPhrase} {body}".TrimEnd());
        }

        Console.WriteLine();
    }

    private static void Print(string name, string outcome) =>
        Console.WriteLine($"  {name,-27}{outcome}");
}
