# 04 — Entity & Domain Events

```mermaid
classDiagram
    class Entity {
        <<abstract>>
        -List~IDomainEvent~ _domainEvents
        +IReadOnlyCollection~IDomainEvent~ DomainEvents
        +ClearDomainEvents()
        #Raise(IDomainEvent)
    }

    class IDomainEvent {
        <<interface>>
        +Guid Id
        +DateTime OccurredOnUtc
    }

    class DomainEvent {
        <<abstract>>
        +Guid Id
        +DateTime OccurredOnUtc
    }

    class Transaction {
        +Guid Id
        +decimal Amount
        +TransactionType Type
        +string Description
        +DateOnly OccurredOn
        +DateTime CreatedAtUtc
        +static Result~Transaction~ Create(...)
    }

    class TransactionRecordedDomainEvent {
        +Guid TransactionId
        +decimal Amount
        +TransactionType Type
        +DateOnly OccurredOn
    }

    class DailyBalance {
        +Guid Id
        +DateOnly Date
        +decimal TotalDebits
        +decimal TotalCredits
        +decimal NetBalance
        +static DailyBalance CreateOrUpdate(...)
        +Result Apply(TransactionType, decimal)
    }

    IDomainEvent <|.. DomainEvent
    DomainEvent <|-- TransactionRecordedDomainEvent
    Entity <|-- Transaction
    Entity <|-- DailyBalance
    Transaction ..> TransactionRecordedDomainEvent : Raise()
    Entity --> IDomainEvent : holds
```

## Outbox Capture Flow

```mermaid
sequenceDiagram
    participant Handler as CommandHandler
    participant Aggregate as Transaction (Entity)
    participant EF as EF Core SaveChanges
    participant Interceptor as InsertOutboxMessagesInterceptor
    participant DB as PostgreSQL

    Handler->>Aggregate: Transaction.Create(...)
    Aggregate->>Aggregate: Raise(TransactionRecordedDomainEvent)
    Handler->>EF: unitOfWork.SaveChangesAsync()
    EF->>Interceptor: SavingChangesAsync()
    Interceptor->>Interceptor: Read entity.DomainEvents<br>Serialize → OutboxMessage
    Interceptor->>DB: INSERT transactions row<br>INSERT outbox_messages row<br>(atomic transaction)
    EF->>Aggregate: ClearDomainEvents()
```

Domain events are captured and persisted **in the same database transaction** as the aggregate — guaranteeing no event is lost if the process crashes after save.
