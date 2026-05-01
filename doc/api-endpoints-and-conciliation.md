# Endpoints da API & Processo de Conciliação

## Visão Geral

CashFlow é um monólito modular construído com Clean Architecture e DDD. Possui dois contextos delimitados:

- **Transactions** — registra movimentações financeiras (débitos e créditos).
- **Consolidation** — calcula e reporta o saldo consolidado diário do fluxo de caixa.

Todas as operações de leitura utilizam Dapper para consultas SQL otimizadas. Todas as operações de escrita passam por command handlers do MediatR, sustentados por EF Core e agregados de domínio. A comunicação entre módulos é totalmente assíncrona via padrão Outbox/Inbox com um event bus em processo — nenhum message broker externo é necessário.

---

## Auditoria de Identidade & Permissões

Todos os endpoints são protegidos. Requisições não autorizadas são rejeitadas antes de o handler ser executado.

| Endpoint | Método HTTP | Claim de Permissão | Constante no Código |
|---|---|---|---|
| `/transactions` | POST | `transactions:record` | `Permissions.RecordTransaction` |
| `/transactions` | GET | `transactions:read` | `Permissions.ReadTransactions` |
| `/daily-balances/{date}` | GET | `consolidation:read` | `Permissions.ReadDailyBalances` |

As permissões são declaradas como claims `permission` no JWT. A API utiliza autorização baseada em políticas do ASP.NET Core: cada endpoint chama `.RequireAuthorization("<permission-string>")`, que mapeia para uma política registrada dinamicamente, verificando se as claims do usuário autenticado incluem aquela string.

As constantes de permissão estão definidas em:
- [`src/Modules/Transactions/CashFlow.Modules.Transactions.Presentation/Permissions.cs`](../../src/Modules/Transactions/CashFlow.Modules.Transactions.Presentation/Permissions.cs)
- [`src/Modules/Consolidation/CashFlow.Modules.Consolidation.Presentation/Permissions.cs`](../../src/Modules/Consolidation/CashFlow.Modules.Consolidation.Presentation/Permissions.cs)

---

## Endpoint: POST /transactions

### Propósito de Negócio

Registra uma movimentação financeira — um **debit** (dinheiro saindo) ou um **credit** (dinheiro entrando) — para uma data de calendário específica. Esta é a operação de escrita principal do sistema. A transação registrada é a fonte de verdade; ela irá propagar-se eventualmente para atualizar o saldo consolidado diário correspondente.

### Requisição

```http
POST /transactions
Authorization: Bearer <token com a claim transactions:record>
Content-Type: application/json

{
  "amount": 250.00,
  "type": "Debit",
  "description": "Pagamento de fornecedor",
  "occurredOn": "2025-03-10"
}
```

| Campo | Tipo | Validação |
|---|---|---|
| `amount` | `decimal` | Deve ser maior que zero |
| `type` | `string` | `"Debit"` ou `"Credit"` |
| `description` | `string` | Obrigatório, não pode estar vazio |
| `occurredOn` | `DateOnly` (yyyy-MM-dd) | Obrigatório |

### Resposta

| Status | Corpo | Significado |
|---|---|---|
| `201 Created` | `"<guid>"` | Transação registrada; header `Location` aponta para `/transactions/{id}` |
| `400 Bad Request` | Problem Details | Validação falhou (valor inválido, descrição vazia, etc.) |
| `401 Unauthorized` | — | JWT ausente ou inválido |
| `403 Forbidden` | — | JWT presente, mas sem a claim `transactions:record` |

### Fluxo

```mermaid
sequenceDiagram
    actor Client
    participant API as POST /transactions
    participant MediatR
    participant Handler as RecordTransactionCommandHandler
    participant Domain as Transaction.Create()
    participant Repo as ITransactionRepository
    participant UoW as ITransactionUnitOfWork
    participant Interceptor as InsertOutboxInterceptor
    participant DB as PostgreSQL

    Client->>API: POST /transactions {amount, type, description, occurredOn}
    API->>MediatR: RecordTransactionCommand(amount, type, description, occurredOn)
    MediatR->>Handler: Handle()
    Handler->>Domain: Transaction.Create(amount, type, description, occurredOn)
    Domain-->>Handler: agregado transaction + TransactionRecordedDomainEvent enfileirado
    Handler->>Repo: AddAsync(transaction)
    Handler->>UoW: SaveChangesAsync()
    UoW->>Interceptor: SavingChangesAsync() [interceptor do EF dispara]
    Interceptor->>DB: INSERT INTO transactions.transactions (atômico)
    Interceptor->>DB: INSERT INTO transactions.outbox_messages (mesma transação)
    DB-->>API: confirmado
    API-->>Client: 201 Created {id}
```

O registro da transação e o evento de domínio são gravados **atomicamente** em uma única transação de banco de dados. Isso garante que o evento jamais seja perdido, mesmo que o processo caia após o envio da resposta HTTP.

---

## Endpoint: GET /transactions?date=

### Propósito de Negócio

Retorna todas as movimentações financeiras registradas para uma data específica. Esta é a visão de **trilha de auditoria** — permite que operadores e equipes financeiras verifiquem exatamente quais transações foram lançadas em qualquer dia, antes ou depois da consolidação.

### Requisição

```http
GET /transactions?date=2025-03-10
Authorization: Bearer <token com a claim transactions:read>
```

| Parâmetro | Tipo | Obrigatório |
|---|---|---|
| `date` | `DateOnly` query param (yyyy-MM-dd) | Sim |

### Resposta

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "amount": 250.00,
    "type": "Debit",
    "description": "Pagamento de fornecedor",
    "occurredOn": "2025-03-10"
  }
]
```

| Status | Corpo | Significado |
|---|---|---|
| `200 OK` | Array de transações (pode estar vazio) | Sucesso |
| `401 Unauthorized` | — | JWT ausente ou inválido |
| `403 Forbidden` | — | JWT sem a claim `transactions:read` |

### Fluxo

```mermaid
sequenceDiagram
    actor Client
    participant API as GET /transactions
    participant MediatR
    participant Handler as GetTransactionsQueryHandler
    participant DB as PostgreSQL

    Client->>API: GET /transactions?date=2025-03-10
    API->>MediatR: GetTransactionsQuery(date)
    MediatR->>Handler: Handle()
    Handler->>DB: SELECT id, amount, type, description, occurred_on<br/>FROM transactions.transactions<br/>WHERE occurred_on = @date (Dapper)
    DB-->>Handler: linhas retornadas
    Handler-->>API: IReadOnlyList<TransactionResponse>
    API-->>Client: 200 OK [{id, amount, type, description, occurredOn}]
```

Esta consulta bypassa o EF Core e utiliza **Dapper** diretamente para uma chamada SQL leve e otimizada para leitura.

---

## Endpoint: GET /daily-balances/{date}

### Propósito de Negócio

Retorna o **relatório consolidado diário do fluxo de caixa** para uma data: total de débitos, total de créditos e o saldo líquido (`créditos − débitos`). Este é o endpoint principal de relatórios — responde à pergunta "qual foi nossa posição financeira no dia X?"

O saldo é calculado de forma assíncrona: ele só é preenchido após o pipeline Outbox/Inbox processar as transações registradas para aquela data. Consultar uma data para a qual nenhuma transação foi ainda consolidada retorna `404`.

### Requisição

```http
GET /daily-balances/2025-03-10
Authorization: Bearer <token com a claim consolidation:read>
```

| Parâmetro | Tipo | Obrigatório |
|---|---|---|
| `date` | `DateOnly` segmento de rota (yyyy-MM-dd) | Sim |

### Resposta

```json
{
  "date": "2025-03-10",
  "totalDebits": 300.00,
  "totalCredits": 1000.00,
  "netBalance": 700.00
}
```

| Status | Corpo | Significado |
|---|---|---|
| `200 OK` | `DailyBalanceResponse` | Saldo encontrado |
| `404 Not Found` | Problem Details | Não existem dados consolidados para esta data |
| `401 Unauthorized` | — | JWT ausente ou inválido |
| `403 Forbidden` | — | JWT sem a claim `consolidation:read` |

### Fluxo

```mermaid
sequenceDiagram
    actor Client
    participant API as GET /daily-balances/{date}
    participant MediatR
    participant Handler as GetDailyBalanceQueryHandler
    participant DB as PostgreSQL

    Client->>API: GET /daily-balances/2025-03-10
    API->>MediatR: GetDailyBalanceQuery(date)
    MediatR->>Handler: Handle()
    Handler->>DB: SELECT date, total_debits, total_credits,<br/>(total_credits - total_debits) AS net_balance<br/>FROM consolidation.daily_balances<br/>WHERE date = @date (Dapper)
    DB-->>Handler: linha ou null

    alt Linha encontrada
        Handler-->>API: DailyBalanceResponse
        API-->>Client: 200 OK {date, totalDebits, totalCredits, netBalance}
    else Sem registro
        Handler-->>API: erro NotFound
        API-->>Client: 404 Not Found
    end
```

---

## O Processo de Conciliação (Fluxo Completo)

### O que é a Conciliação?

**Conciliação** (consolidação) é o processo de calcular o resumo financeiro diário a partir dos registros individuais de transações. Quando uma transação é lançada, o sistema não atualiza o saldo consolidado imediatamente. Em vez disso, persiste a transação e publica um evento de domínio. Um pipeline em background então captura esse evento e atualiza atomicamente o agregado de saldo diário no módulo Consolidation.

Este design desacoplado significa que:
- O endpoint `POST /transactions` responde instantaneamente, independentemente de quão ocupado esteja o pipeline de consolidação.
- O módulo Consolidation pode ser reiniciado, atualizado ou mesmo falhar transitoriamente sem perder nenhum dado — os eventos são duráveis na tabela outbox.
- Cada etapa é idempotente: repetições não corrompem os dados.

### Arquitetura

```mermaid
graph LR
    subgraph Transactions Module
        TX[Transaction Aggregate]
        OUTBOX[(tabela outbox_messages)]
        TX -->|evento de domínio gravado atomicamente| OUTBOX
    end

    subgraph Common Infrastructure
        BG1[Outbox BackgroundService]
        BUS[InProcessEventBus]
        OUTBOX -->|consulta a cada ~10s| BG1
        BG1 -->|PublishAsync| BUS
    end

    subgraph Consolidation Module
        INBOX[(tabela inbox_messages)]
        BG2[Inbox BackgroundService]
        BALANCE[(tabela daily_balances)]
        BUS -->|armazena para durabilidade| INBOX
        BUS -->|caminho imediato| BALANCE
        INBOX -->|consulta a cada ~10s, idempotente| BG2
        BG2 -->|upsert| BALANCE
    end
```

### Sequência Completa

```mermaid
sequenceDiagram
    actor Client
    participant API
    participant TxDB as schema transactions
    participant OutboxBg as Outbox BackgroundService
    participant Bus as InProcessEventBus
    participant ConDB as schema consolidation
    participant InboxBg as Inbox BackgroundService

    Client->>API: POST /transactions {amount, type, occurredOn}
    API->>TxDB: INSERT transactions.transactions<br/>INSERT transactions.outbox_messages<br/>[transação atômica única]
    API-->>Client: 201 Created

    Note over OutboxBg: Executa a cada ~10s
    OutboxBg->>TxDB: SELECT * FROM transactions.outbox_messages<br/>WHERE processed_on_utc IS NULL LIMIT 1000
    OutboxBg->>Bus: PublishAsync(TransactionRecordedIntegrationEvent)

    par Caminho imediato
        Bus->>ConDB: UPSERT consolidation.daily_balances<br/>(atômico ON CONFLICT DO UPDATE)
    and Caminho de durabilidade
        Bus->>ConDB: INSERT consolidation.inbox_messages<br/>ON CONFLICT DO NOTHING
    end

    OutboxBg->>TxDB: UPDATE outbox_messages SET processed_on_utc = now()
    OutboxBg->>TxDB: INSERT outbox_message_consumers (registro de idempotência)

    Note over InboxBg: Executa a cada ~10s (caminho de retry / idempotência)
    InboxBg->>ConDB: SELECT * FROM consolidation.inbox_messages<br/>WHERE processed_on_utc IS NULL LIMIT 1000
    InboxBg->>ConDB: UPSERT consolidation.daily_balances (idempotente)
    InboxBg->>ConDB: UPDATE inbox_messages SET processed_on_utc = now()
    InboxBg->>ConDB: INSERT inbox_message_consumers (registro de idempotência)

    Client->>API: GET /daily-balances/2025-03-10
    API->>ConDB: SELECT total_debits, total_credits FROM consolidation.daily_balances
    API-->>Client: 200 OK {totalDebits, totalCredits, netBalance}
```

### Decisões de Design

#### 1. Padrão Outbox — Durabilidade Atômica

O `InsertOutboxMessagesInterceptor` é um `SaveChangesInterceptor` do EF Core. Toda vez que `SaveChangesAsync` é chamado no `TransactionsDbContext`, o interceptor varre todas as instâncias de `Entity` rastreadas, extrai seus eventos de domínio pendentes, serializa-os para JSON e os insere na `transactions.outbox_messages` — **dentro da mesma transação de banco de dados** que a escrita do agregado. O evento jamais pode ser perdido.

#### 2. InProcessEventBus — Sem Broker Externo

O `InProcessEventBus` resolve todos os `IIntegrationEventHandler<T>` registrados no contêiner de injeção de dependência e os executa de forma síncrona. Não há Kafka, RabbitMQ ou Azure Service Bus. As tabelas outbox/inbox fornecem a durabilidade que um broker normalmente forneceria.

#### 3. Duplo Handler — Imediato + Durável

Quando o `TransactionRecordedIntegrationEvent` é publicado, **dois handlers** são executados:

| Handler | O que faz |
|---|---|
| `TransactionRecordedIntegrationEventHandler` | Despacha imediatamente o `ApplyTransactionCommand` → faz o upsert do saldo diário na hora |
| `IntegrationEventConsumer` | Armazena o evento em `consolidation.inbox_messages` para que o serviço em background processe como fallback |

Isso significa que o saldo consolidado é atualizado assim que o serviço de background do outbox executa (tipicamente em segundos), e o inbox fornece um caminho de retry em caso de falha.

#### 4. Upsert Atômico — Agregação Segura para Concorrência

O `ApplyTransactionCommandHandler` utiliza SQL puro via Dapper:

```sql
-- Para um Credit:
INSERT INTO consolidation.daily_balances (date, total_debits, total_credits)
VALUES (@Date, 0, @Amount)
ON CONFLICT (date) DO UPDATE
SET total_credits = daily_balances.total_credits + EXCLUDED.total_credits;
```

Essa única instrução é atômica no nível do PostgreSQL. Múltiplos eventos para a mesma data podem ser processados de forma concorrente sem locks no nível da aplicação, e nenhum crédito ou débito é jamais perdido.

#### 5. Idempotência — Retries Seguros

Os serviços de background do Outbox e do Inbox envolvem cada handler em um decorator de idempotência que registra `{message_id, handler_name}` em uma tabela de consumidores antes de marcar a mensagem como processada. Se uma mensagem for processada duas vezes (ex: após uma queda e reinicialização), a segunda execução é um no-op.
