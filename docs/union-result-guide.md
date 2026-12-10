# From the Result pattern to C# 15 union types

This guide covers three things:

1. Why the classic `Result<T>` pattern can't catch a newly added failure, and why a union type can.
2. What a C# 15 union is and how to use one.
3. How this project changed from `Result<T>` to unions, step by step, with before and after code.

Sources:

- Microsoft Learn: [What's new in C# 15: Union types](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15#union-types), and the [union type language reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union)
- Milan Jovanović: [Can C# 15 Union Types Replace the Result Pattern?](https://milanjovanovic.tech/blog/csharp-union-types-vs-result-pattern)

---

## 1. The problem in one picture

The use case reserves an apartment. It started with three failures (apartment not found, overlapping dates, validation).
Then we added a fourth one: **the stay is shorter than the apartment's minimum**, called `StayTooShort`.
The handler returns the new failure, but nobody updates the endpoint. What happens?

![A new failure: the build vs. runtime](new_failure_build_vs_runtime.png)

| Version | `dotnet build` | A one-night booking at runtime |
|---|---|---|
| `Result<T>` with string error codes | **0 warnings**: nothing tells you | Falls into the `_` arm and returns **500** |
| Union, CS8509 left as a warning | **warning CS8509**, which names `StayTooShort` | Throws `SwitchExpressionException` and returns **500** |
| Union, CS8509 set as an error | **error CS8509**: the build fails | Nothing to run. You can't ship the bug. |

**The core idea:** with `Result<T>`, every failure has the same type, `Error`. Failures differ only by a
string `Code`, so the compiler can't know that a code is missing.
With a union, **each failure is its own type**, and the compiler can list them and check that you handled every one.

---

## 2. C# 15 union types in five minutes

### 2.1 Declare

```csharp
public union Pet(Cat, Dog, Bird);
```

A union says that a value is **exactly one of** the listed types, called the *case types*.
Requirements: the .NET 11 SDK and a `net11.0` target. C# 15 is the default language version there, so you don't need a preview flag.

### 2.2 Create: implicit conversions

The compiler generates an implicit conversion from each case type to the union, so you just return the case:

```csharp
Pet pet = new Dog("Rex");      // no factory method, no wrapper
```

### 2.3 Consume: pattern matching

A type pattern looks **inside** the union, at the case it holds:

```csharp
string name = pet switch
{
    Dog d  => d.Name,
    Cat c  => c.Name,
    Bird b => b.Name,
};                              // no `_` arm needed: every case is handled
```

### 2.4 Exhaustiveness and CS8509

If a `switch` **expression** misses a case, the compiler reports **CS8509** and names the missing case.
By default, CS8509 is only a *warning*. This project makes it an error in `UnionResult.csproj`:

```xml
<WarningsAsErrors>CS8509</WarningsAsErrors>
```

### 2.5 What the compiler does NOT check

| Code | Checked for missing cases? |
|---|---|
| `switch` expression with no `_` or `var` arm | ✅ yes |
| `switch` expression with a `_` arm | ❌ the discard swallows new cases |
| `switch` statement | ❌ |
| `if (x is A) ... else if (x is B)` chain | ❌ |

Rule of thumb: **to consume a union, use a `switch` expression with no `_` arm.**

### 2.6 Under the hood

- A `union` declaration compiles to a **struct** with a `Value` property of type `object?`.
- Value-type cases, such as `Guid` or `int`, are **boxed**.
- `default(MyUnion)` holds no case, so `Value` is `null`. A switch with an arm for every case still throws
  `SwitchExpressionException` for it. If a default value can reach the switch, add a `null => ...` arm.
  Prefer `null` over `_`, because a `null` arm keeps the exhaustiveness check.
- A union adds no equality, `with`, or deconstruction. Unlike a `record`, it's only a "one of" wrapper.

---

## 3. The design in this project

### 3.1 Three layers of types

```
Outcome<T, TError>                     generic, shared by every use case       (Common/Outcome.cs)
 ├── T       = BookingReserved         success                                 (Reservations/ReserveBooking.cs)
 ├── TError  = ReserveBookingError     a union of this use case's failures     (Reservations/ReserveBooking.cs)
 │              ├── ApartmentNotFound(Guid ApartmentId)
 │              ├── Overlap(DateOnly Start, DateOnly End)
 │              └── StayTooShort(int MinimumNights)
 └── ValidationFailed(string Message)  shared failure, for every use case      (Common/Outcome.cs)
```

```csharp
public union Outcome<T, TError>(T, TError, ValidationFailed);
public union ReserveBookingError(ApartmentNotFound, Overlap, StayTooShort);
```

Why two unions instead of one flat `union ReserveBookingResult(BookingReserved, ApartmentNotFound, Overlap, StayTooShort)`?

- A **flat, per-use-case union** gives exhaustiveness. But a generic decorator over "any `TResponse`" can't return
  `ValidationFailed`, because there is no conversion to an unknown type (CS0029). Each use case would need its own decorator.
- A **generic `Outcome<T, TError>`** has the same shape for every use case, so **one** `ValidationDecorator` works everywhere.
  The use-case-specific `TError` union keeps the exhaustiveness check.

You get both benefits. The cost is a cast in the handler and a nested switch in the endpoint, as shown below.

### 3.2 Request workflow

```
POST /bookings  { apartmentId, start, end }
        │
        ▼
ReserveBookingEndpoints  ──►  ValidationDecorator ──── invalid? ──► returns ValidationFailed
                                      │ valid
                                      ▼
                              ReserveBookingHandler
                                      │ returns one of:
                                      │   BookingReserved
                                      │   (ReserveBookingError) ApartmentNotFound / Overlap / StayTooShort
                                      ▼
                      Outcome<BookingReserved, ReserveBookingError>
                                      │
                                      ▼
                   outcome switch  (checked by the compiler, no `_`)
                     BookingReserved      ──► 201 Created
                     ReserveBookingError  ──► error switch (also checked)
                                                 ApartmentNotFound ──► 404
                                                 Overlap           ──► 409
                                                 StayTooShort      ──► 400
                     ValidationFailed     ──► 400
```

### 3.3 Folder map

| Path | What's in it |
|---|---|
| `Bookings.cs` | The domain (`Apartment`, `Booking`) and an in-memory `BookingStore` |
| `Common/IHandler.cs` | `IHandler<TCommand, TResponse>` |
| `Common/Outcome.cs` | `ValidationFailed` and `union Outcome<T, TError>` |
| `Common/ValidationDecorator.cs` | One decorator for every `Outcome` handler |
| `Reservations/ReserveBooking.cs` | The command, its validator, the success and failure records, and `union ReserveBookingError` |
| `Reservations/ReserveBookingHandler.cs` | The business logic |
| `Reservations/ReserveBookingEndpoints.cs` | Maps each case to an HTTP result |
| `Pitfalls/UnionPitfalls.cs` | Code the compiler does not check, and the `default` value |
| `Pitfalls/DoesNotCompile.cs` | Mistakes the compiler rejects. Left out of the build unless you pass `-p:UnionErrors=true` |

---

## 4. Converting from `Result<T>` to unions, step by step

### Concept map

| Result pattern (before) | Union (now) |
|---|---|
| `Error(string Code, string Description)` | One `record` per failure, carrying typed data |
| `ErrorCodes.StayTooShort = "Bookings.StayTooShort"` | The type `StayTooShort` *is* the code |
| `ApartmentErrors`, `BookingErrors` static classes | Not needed |
| `class Result<T>` with `IsSuccess`, `Value`, `Error` | `union Outcome<T, TError>(T, TError, ValidationFailed)` |
| `Result.Failure<Guid>(error)` | `return (ReserveBookingError)new StayTooShort(...)` |
| `return booking.Id;` (implicit `Guid` → `Result<Guid>`) | `return new BookingReserved(booking.Id);` |
| `if (result.IsSuccess) ...` then `switch (result.Error.Code)` with `_` | One `switch` expression on types, no `_` |
| A missing code shows up at runtime (500) | A missing case shows up at build time (CS8509) |

### Step 1. Turn each error code into a record

**Before:** a single `Error` type, told apart by strings.

```csharp
public sealed record Error(string Code, string Description);

public static class ErrorCodes
{
    public const string ApartmentNotFound = "Apartments.NotFound";
    public const string Overlap = "Bookings.Overlap";
    public const string StayTooShort = "Bookings.StayTooShort";
}

public static class BookingErrors
{
    public static Error StayTooShort(int minimumNights) => new(
        ErrorCodes.StayTooShort, $"The stay is shorter than the minimum of {minimumNights} nights");
}
```

**After:** one type per failure. Each carries real data instead of a formatted string.

```csharp
public sealed record ApartmentNotFound(Guid ApartmentId);
public sealed record Overlap(DateOnly Start, DateOnly End);
public sealed record StayTooShort(int MinimumNights);
```

### Step 2. Group the use case's failures into a union

```csharp
public union ReserveBookingError(ApartmentNotFound, Overlap, StayTooShort);
```

This line is the **list of everything that can go wrong** in this use case. The compiler reads it too.

### Step 3. Replace `Result<T>` with the generic `Outcome<T, TError>`

**Before:** about 40 lines of hand-written class (`IsSuccess`, `IsFailure`, `Value` that throws, `Error.None`, guard checks).

**After:** one line.

```csharp
public sealed record ValidationFailed(string Message);
public union Outcome<T, TError>(T, TError, ValidationFailed);
```

There are no invalid states to guard against: the union holds exactly one case.

### Step 4. Update the handler

**Before:**

```csharp
public async Task<Result<Guid>> Handle(ReserveBooking command)
{
    ...
    if (apartment is null)
        return Result.Failure<Guid>(ApartmentErrors.NotFound);
    ...
    return booking.Id;
}
```

**After:**

```csharp
public async Task<Outcome<BookingReserved, ReserveBookingError>> Handle(ReserveBooking command)
{
    ...
    if (apartment is null)
        return (ReserveBookingError)new ApartmentNotFound(command.ApartmentId);
    ...
    return new BookingReserved(booking.Id);
}
```

> **Why the cast?** `ApartmentNotFound` converts to `ReserveBookingError`, and `ReserveBookingError` converts to `Outcome`,
> but C# **never chains two implicit conversions** (error CS0029 without the cast). `BookingReserved` is a direct case
> of `Outcome`, so it needs no cast.

### Step 5. Update the endpoint: `IsSuccess` and a code switch become a type switch

**Before:** the `_` arm silently absorbs any new code.

```csharp
if (result.IsSuccess)
    return Results.Created($"/bookings/{result.Value}", result.Value);

return result.Error.Code switch
{
    ErrorCodes.ApartmentNotFound => Results.NotFound(result.Error),
    ErrorCodes.Overlap           => Results.Conflict(result.Error),
    ErrorCodes.StayTooShort      => Results.BadRequest(result.Error),
    _                            => Results.Problem(result.Error.Description)   // the bug hides here
};
```

**After:** no `_` arm at any level. A new case breaks the build.

```csharp
return outcome switch
{
    BookingReserved reserved  => Results.Created($"/bookings/{reserved.BookingId}", reserved.BookingId),
    ReserveBookingError error => ToHttpResult(error),
    ValidationFailed failed   => Results.BadRequest(failed)
};

static IResult ToHttpResult(ReserveBookingError error) => error switch
{
    ApartmentNotFound notFound => Results.NotFound(notFound),
    Overlap overlap            => Results.Conflict(overlap),
    StayTooShort tooShort      => Results.BadRequest(tooShort)
};
```

> **Why two switches?** An `Outcome` can't be matched directly against `ApartmentNotFound` (error CS8121),
> because that is a case of the *inner* union. Match `ReserveBookingError` first, then switch on it.

### Step 6. Keep one generic validation decorator

**Before:** `Result.Failure<TValue>(error)`.
**After:** return the `ValidationFailed`. It converts to any `Outcome<T, TError>`.

```csharp
public sealed class ValidationDecorator<TCommand, T, TError>(
    IHandler<TCommand, Outcome<T, TError>> inner,
    Func<TCommand, ValidationFailed?> validate) : IHandler<TCommand, Outcome<T, TError>>
{
    public async Task<Outcome<T, TError>> Handle(TCommand command)
    {
        ValidationFailed? failure = validate(command);
        if (failure is not null)
            return failure;

        return await inner.Handle(command);
    }
}
```

### Step 7. Make CS8509 an error

```xml
<WarningsAsErrors>CS8509</WarningsAsErrors>
```

Without this line, a missing case is only a warning, which is easy to ignore, and it turns into a runtime 500.

---

## 5. Workflow: adding a new failure

Say you add a rule: "the apartment is closed for maintenance".

1. Add the record: `public sealed record UnderMaintenance(DateOnly Until);`
2. Add it to the union: `union ReserveBookingError(ApartmentNotFound, Overlap, StayTooShort, UnderMaintenance);`
3. Return it from the handler: `return (ReserveBookingError)new UnderMaintenance(...);`
4. Run `dotnet build`. It **fails** with CS8509 at every `switch` that doesn't handle `UnderMaintenance`.
5. Add the missing arms. Once the build passes, every caller handles the new failure.

With the old `Result<T>`, step 4 printed "0 warnings", and you found out from a 500 in production.

---

## 6. Pitfalls, with proof in this repo

| Pitfall | Where | What happens |
|---|---|---|
| `switch` statement, `if is` chain, or a `_` arm | `Pitfalls/UnionPitfalls.cs` | Not checked. `StayTooShort` returns `"not handled"` with 0 warnings |
| `default(ReserveBookingError)` | `Pitfalls/UnionPitfalls.cs` | `Value` is null, and a switch with every case throws `SwitchExpressionException`. Add a `null =>` arm if this can happen |
| Returning the union straight from an endpoint | `/bookings/unmapped` | ASP.NET Core writes the case as JSON with **200 OK**, even for failures. Always map with a `switch` |
| Returning a failure record without the cast | `Pitfalls/DoesNotCompile.cs` | CS0029: conversions are not chained |
| Matching an inner case against the `Outcome` | `Pitfalls/DoesNotCompile.cs` | CS8121: use a nested switch |
| `Outcome<ValidationFailed, ...>` | `Pitfalls/DoesNotCompile.cs` | CS0457: two cases have the same type, so the conversion is ambiguous |
| A decorator over any `TResponse` | `Pitfalls/DoesNotCompile.cs` | CS0029: that's why every handler returns `Outcome<T, TError>` |
| Value-type cases such as `Guid` | none | Boxed, because a union stores `object?` |

---

## 7. Try it

```sh
dotnet run                            # matches output/run.txt
dotnet build -p:UnionErrors=true      # matches output/does-not-compile.txt
```

To see the safety net, delete the `StayTooShort tooShort => ...` arm in `Reservations/ReserveBookingEndpoints.cs` and run `dotnet build`.
For the expected result, see `output/arm-deleted.txt`.
