namespace Bookings.Common;

// A failure that every use case can return, raised before the handler runs.
public sealed record ValidationFailed(string Message);

// The shared return type of every handler:
//   T          - the success value of the use case
//   TError     - a union of the failures that only this use case can return
//   ValidationFailed - the failure that every use case shares
//
// Because the shape is the same for every use case, one decorator can work with all of them.
public union Outcome<T, TError>(T, TError, ValidationFailed);
