# 05 — Outbox/Inbox with BackgroundService

The full cross-module messaging pipeline. Everything is eventually consistent; each step is durable.

```mermaid
sequenceDiagram
    participant Client
    participant Endpoint as POST /transactions<br/>(Transactions Presentation)
    participant Handler as RecordTransactionCommandHandler
    participant Aggregate as Transaction Aggregate
    participant TxDB as transactions schema<br/>(PostgreSQL)
    participant OutboxBG as ProcessOutboxBackgroundService<br/>(Transactions Infrastructure)
    participant DomEvtHandler as TransactionRecordedDomainEventHandler<br/>(Transactions Application)
    participant EventBus as InProcessEventBus<br/>(Common Infrastructure)
    participant ConDB as consolidation schema<br/>(PostgreSQL)
    participant InboxBG as ProcessInboxBackgroundService<br/>(Consolidation Infrastructure)
    participant IntEvtHandler as TransactionRecordedIntegrationEventHandler<br/>(Consolidation Presentation)
    participant CmdHandler as ApplyTransactionCommandHandler<br/>(Consolidation Application)

    Client->>Endpoint: POST /transactions
    Endpoint->>Handler: sender.Send(RecordTransactionCommand)
    Handler->>Aggregate: Transaction.Create(...)
    Aggregate->>Aggregate: Raise(TransactionRecordedDomainEvent)
    Handler->>TxDB: SaveChangesAsync()<br>→ INSERT transaction + outbox_messages<br>(single DB transaction ✓)
    Handler-->>Client: 201 Created

    Note over OutboxBG: polls every N seconds
    OutboxBG->>TxDB: SELECT outbox_messages<br>WHERE processed_on_utc IS NULL<br>FOR UPDATE SKIP LOCKED (batch)
    OutboxBG->>DomEvtHandler: Handle(TransactionRecordedDomainEvent)
    DomEvtHandler->>EventBus: PublishAsync(TransactionRecordedIntegrationEvent)
    EventBus->>ConDB: INSERT consolidation.inbox_messages<br>ON CONFLICT DO NOTHING (idempotent ✓)
    OutboxBG->>TxDB: UPDATE outbox_messages SET processed_on_utc

    Note over InboxBG: polls every N seconds
    InboxBG->>ConDB: SELECT inbox_messages<br>WHERE processed_on_utc IS NULL<br>FOR UPDATE SKIP LOCKED (batch)
    InboxBG->>IntEvtHandler: Handle(TransactionRecordedIntegrationEvent)
    IntEvtHandler->>CmdHandler: sender.Send(ApplyTransactionCommand)
    CmdHandler->>ConDB: UPSERT daily_balances (apply amount to totals)
    InboxBG->>ConDB: UPDATE inbox_messages SET processed_on_utc
```

## BackgroundService vs Quartz

This project uses `BackgroundService` instead of Quartz.NET for simplicity:

```csharp
// ProcessOutboxBackgroundService : BackgroundService
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    while (!stoppingToken.IsCancellationRequested)
    {
        await ProcessOutboxMessagesAsync();
        await Task.Delay(TimeSpan.FromSeconds(_options.IntervalInSeconds), stoppingToken);
    }
}
```

The SQL inside is identical to Quartz — `SELECT FOR UPDATE SKIP LOCKED` with batch processing.

## Availability Guarantee

`POST /transactions` returns **201 immediately** after writing the transaction + outbox row. If `ProcessInboxBackgroundService` (Consolidation) is stopped:
- The inbox row persists in `consolidation.inbox_messages`
- The transaction is safely recorded
- Once Consolidation's BackgroundService restarts, it catches up from the inbox

The Transaction service has **zero runtime coupling** to the Consolidation service.

## Performance (50 req/s with ≤5% loss)

- `GET /daily-balances/{date}` — pure Dapper SELECT, no write pressure
- Inbox uses `FOR UPDATE SKIP LOCKED` — safe for parallel workers
- `ON CONFLICT DO NOTHING` ensures idempotent re-delivery
- `BatchSize` (configurable) allows processing 100+ events per tick
