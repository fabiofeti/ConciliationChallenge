# 01 — System-Level View

```mermaid
graph TB
    Client["Client<br>(Browser / Mobile / API consumer)"]

    subgraph Process["Single Deployed Process — CashFlow.Api"]
        API["API Entry Point<br>Program.cs<br>─────────────────<br>• Registers all modules<br>• Configures middleware<br>• Maps all endpoints<br>• Applies migrations<br>• Serves Scalar UI"]

        subgraph Common["Common Layer (Shared Infrastructure)"]
            CommonDomain["Common.Domain<br>Entity · DomainEvent<br>Result · Error"]
            CommonApp["Common.Application<br>MediatR pipelines<br>ICommand · IQuery<br>IEventBus"]
            CommonInfra["Common.Infrastructure<br>JWT Bearer Auth<br>EF Core · Dapper<br>Outbox/Inbox · Serilog"]
            CommonPres["Common.Presentation<br>IEndpoint · ApiResults<br>ResultExtensions"]
        end

        subgraph Modules["Business Modules (Bounded Contexts)"]
            ModA["Transactions Module<br>─────────────────<br>Record debits & credits<br>POST /transactions<br>GET /transactions?date="]
            ModB["Consolidation Module<br>─────────────────<br>Compute daily balance<br>GET /daily-balances/{date}"]
        end
    end

    subgraph Infra["External Infrastructure"]
        PG[("PostgreSQL 16<br>transactions schema<br>consolidation schema")]
    end

    Client -->|"HTTPS"| API
    API --> Modules
    Modules --> Common
    CommonInfra -->|"one schema per module"| PG
```

## Notes

- Single deployed process — no inter-service network hops
- Single PostgreSQL instance, two isolated schemas (`transactions`, `consolidation`)
- No external message broker — Outbox/Inbox tables provide durability
- No external identity provider — JWT Bearer with static signing key
- `POST /transactions` is always available even if Consolidation's background service is paused
