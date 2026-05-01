# 03 — Result Pattern (Domain Primitives)

The entire application uses `Result<T>` instead of exceptions for business failures. Exceptions are reserved for unexpected infrastructure errors.

```mermaid
classDiagram
    class Result {
        +bool IsSuccess
        +bool IsFailure
        +Error Error
        +Success() Result$
        +Failure(error) Result$
    }

    class ResultT["Result~T~"] {
        -T _value
        +T Value
        +Success(value) ResultT$
        +Failure(error) ResultT$
        +ValidationFailure(error) ResultT$
        +implicit operator ResultT(T value)
    }

    class Error {
        +string Code
        +string Description
        +ErrorType Type
        +Failure(code, desc) Error$
        +NotFound(code, desc) Error$
        +Problem(code, desc) Error$
        +Conflict(code, desc) Error$
        +Validation(code, desc) Error$
    }

    class ErrorType {
        <<enumeration>>
        Failure
        Validation
        Problem
        NotFound
        Conflict
    }

    class ValidationError {
        +Error[] Errors
        +FromResults(results) ValidationError$
    }

    Result <|-- ResultT
    Result --> Error
    Error --> ErrorType
    Error <|-- ValidationError
```

## Usage Pattern

```csharp
// Domain: return Result instead of throw
public static Result<Transaction> Create(decimal amount, TransactionType type, string description, DateOnly date)
{
    if (amount <= 0)
        return Result.Failure<Transaction>(TransactionErrors.AmountMustBePositive);

    var transaction = new Transaction { Id = Guid.NewGuid(), Amount = amount, ... };
    transaction.Raise(new TransactionRecordedDomainEvent(transaction.Id));
    return transaction;
}

// Endpoint: match without null checks
Result<Guid> result = await sender.Send(command);
return result.Match(
    id => Results.Created($"/transactions/{id}", id),
    ApiResults.Problem);  // converts Error → HTTP Problem Details
```

## Error → HTTP Status Mapping (ApiResults.Problem)

| ErrorType | HTTP Status |
|---|---|
| `Failure` | 400 Bad Request |
| `Validation` | 400 Bad Request |
| `NotFound` | 404 Not Found |
| `Conflict` | 409 Conflict |
| `Problem` | 500 Internal Server Error |
