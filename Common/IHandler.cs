namespace Bookings.Common;

public interface IHandler<TCommand, TResponse>
{
    Task<TResponse> Handle(TCommand command);
}
