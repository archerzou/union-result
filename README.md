# Union result sample

A booking use case that uses C# 15 union types instead of the classic `Result<T>` pattern.
Based on [Can C# 15 Union Types Replace the Result Pattern?](https://milanjovanovic.tech/blog/csharp-union-types-vs-result-pattern).

**For the concepts and the migration walkthrough, read [docs/union-result-guide.md](docs/union-result-guide.md).**

## What you need

- The .NET 11 SDK. There is no database and there are no NuGet packages.

## Run it

```sh
dotnet build
dotnet run
```

`dotnet run` starts the API on a free local port, sends the requests, prints each response, and stops.
The output should match `output/run.txt`.

## What is here

```
Bookings.cs                          domain + in-memory store
Common/
  IHandler.cs                        IHandler<TCommand, TResponse>
  Outcome.cs                         union Outcome<T, TError>(T, TError, ValidationFailed)
  ValidationDecorator.cs             one decorator for every Outcome handler
Reservations/
  ReserveBooking.cs                  command, validator, success/failure records, union ReserveBookingError
  ReserveBookingHandler.cs           the business logic
  ReserveBookingEndpoints.cs         POST /bookings (maps every case), POST /bookings/unmapped (the pitfall)
Pitfalls/
  UnionPitfalls.cs                   code the compiler does not check, and default(union)
  DoesNotCompile.cs                  mistakes the compiler rejects (excluded from the build)
Runner.cs                            sends the requests and prints the results
output/                              expected output
docs/                                guide + diagram
```

## Change something

1. In `Reservations/ReserveBookingEndpoints.cs`, delete the `StayTooShort` arm. `dotnet build` fails with error CS8509, and the message names `StayTooShort`.
2. Also delete the `<WarningsAsErrors>` line from `UnionResult.csproj`. The build passes with warning CS8509, and `dotnet run` returns a 500 (`SwitchExpressionException`) for the one-night booking. Steps 1 and 2 are both in `output/arm-deleted.txt`.
3. Run `dotnet build -p:UnionErrors=true`. The build fails with CS0029, CS8121, and CS0457 in `Pitfalls/DoesNotCompile.cs`. See `output/does-not-compile.txt`.
