namespace Bookings.Common;

// Validates a command before the inner handler runs.
// One decorator works for every handler that returns an Outcome<T, TError>,
// because ValidationFailed converts to any Outcome<T, TError>.
public sealed class ValidationDecorator<TCommand, T, TError>(
    IHandler<TCommand, Outcome<T, TError>> inner,
    Func<TCommand, ValidationFailed?> validate) : IHandler<TCommand, Outcome<T, TError>>
{
    public async Task<Outcome<T, TError>> Handle(TCommand command)
    {
        ValidationFailed? failure = validate(command);

        if (failure is not null)
        {
            return failure;
        }

        return await inner.Handle(command);
    }
}
