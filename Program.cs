using Bookings.Reservations;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");

var app = builder.Build();

// An unhandled exception becomes a 500 that names the exception type.
app.UseExceptionHandler(handler => handler.Run(context =>
{
    Exception exception = context.Features.Get<IExceptionHandlerFeature>()!.Error;

    return Results.Problem(exception.GetType().Name).ExecuteAsync(context);
}));

app.MapReserveBookingEndpoints();

await app.StartAsync();
await Runner.RunAsync(app.Urls.First());
await app.StopAsync();
