# 02 — Database Schema Isolation

Each module owns its PostgreSQL schema. There are **no cross-schema foreign keys**.

```mermaid
erDiagram
    direction LR

    TRANSACTIONS_SCHEMA {
        table transactions "id, amount, type, description, occurred_on, created_at_utc"
        table outbox_messages "id, type, content, occurred_on_utc, processed_on_utc, error"
        table outbox_message_consumers "id, outbox_message_id, name"
        table inbox_messages "id, type, content, occurred_on_utc, processed_on_utc, error"
        table inbox_message_consumers "id, inbox_message_id, name"
    }

    CONSOLIDATION_SCHEMA {
        table daily_balances "id, date, total_debits, total_credits, net_balance"
        table outbox_messages "id, type, content, occurred_on_utc, processed_on_utc, error"
        table outbox_message_consumers "id, outbox_message_id, name"
        table inbox_messages "id, type, content, occurred_on_utc, processed_on_utc, error"
        table inbox_message_consumers "id, inbox_message_id, name"
    }
```

## Rules

- Each schema has its own business tables, outbox, inbox, and `__efmigrationshistory`
- Zero cross-schema SQL joins — ever
- Data flows exclusively via integration events (Transactions → Consolidation)
- EF Core migrations are tracked independently per schema

## Schema → Module Mapping

| Schema | Module | Owner |
|---|---|---|
| `transactions` | `CashFlow.Modules.Transactions.*` | Transactions DbContext |
| `consolidation` | `CashFlow.Modules.Consolidation.*` | Consolidation DbContext |

## Data Replication Strategy

`Consolidation.daily_balances` is a **read model** maintained by consuming `TransactionRecordedIntegrationEvent` from the Transactions module. It is never queried directly from the `transactions` schema.
