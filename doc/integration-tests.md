# Testes de Integração

## Visão Geral

A suíte de testes de integração verifica o processo de negócio completo de ponta a ponta: desde a requisição HTTP até o banco de dados e de volta. Cada teste é executado contra uma instância real de PostgreSQL (iniciada no Docker via Testcontainers), portanto não há mocks do banco de dados nem do pipeline de mensagens. O objetivo é provar que o sistema se comporta corretamente como um todo, não apenas em isolamento.

**13 testes distribuídos em 5 classes de teste.**

### Stack Tecnológica

| Responsabilidade | Biblioteca |
|---|---|
| Framework de testes | xUnit |
| Banco de dados | Testcontainers `postgres:16` (Docker, ciclo de vida gerenciado automaticamente) |
| Cliente HTTP | `WebApplicationFactory<Program>` |
| Asserções | FluentAssertions |
| CQRS | MediatR `ISender` (para despacho direto de commands/queries quando necessário) |
| Autenticação | `TestAuthHandler` customizado (ignora validação JWT) |

---

## Infraestrutura de Teste

### IntegrationTestWebAppFactory

[`test/CashFlow.IntegrationTests/Abstractions/IntegrationTestWebAppFactory.cs`](../../test/CashFlow.IntegrationTests/Abstractions/IntegrationTestWebAppFactory.cs)

Inicializa a aplicação ASP.NET Core completa com as seguintes substituições aplicadas na inicialização dos testes:

- **Container PostgreSQL**: `postgres:16`, banco de dados `cashflow_test`, iniciado via `IAsyncLifetime.InitializeAsync()` e encerrado via `DisposeAsync()`.
- **Polling acelerado**: define `Transactions:Outbox:IntervalSeconds=1` e `Consolidation:Inbox:IntervalSeconds=1` para que os serviços de background do Outbox/Inbox consultem a cada segundo em vez de a cada 10 segundos — tornando os testes mais rápidos sem sacrificar a correção.
- **Conexões**: substitui `NpgsqlDataSource`, `TransactionsDbContext` e `ConsolidationDbContext` para apontar para o container. As migrations do EF Core são executadas na inicialização, criando todos os schemas e tabelas automaticamente.
- **Autenticação**: substitui o esquema JWT padrão pelo `TestAuthHandler`.

Todas as classes de teste compartilham uma única instância de factory via `ICollectionFixture` do xUnit, ou seja, o container é criado uma vez por execução de testes (não uma vez por teste).

### BaseIntegrationTest

[`test/CashFlow.IntegrationTests/Abstractions/BaseIntegrationTest.cs`](../../test/CashFlow.IntegrationTests/Abstractions/BaseIntegrationTest.cs)

Classe base abstrata para todos os testes. Disponibiliza:

| Membro | Tipo | Finalidade |
|---|---|---|
| `HttpClient` | `HttpClient` | Realiza chamadas HTTP contra a API em execução |
| `Sender` | `ISender` | Despacha commands/queries do MediatR diretamente |
| `TransactionsDbContext` | contexto EF Core | Inspeção direta do banco de dados quando necessário |
| `ConsolidationDbContext` | contexto EF Core | Inspeção direta do banco de dados quando necessário |

Após cada teste, `DisposeAsync()` chama `CleanDatabaseAsync()`, que trunca:

```sql
DELETE FROM transactions.outbox_messages;
DELETE FROM transactions.transactions;
DELETE FROM consolidation.inbox_messages;
DELETE FROM consolidation.daily_balances;
```

Isso garante que cada teste comece com o banco de dados vazio, independentemente da ordem de execução.

`WaitForMessagesProcessedAsync(int delayMs = 3000)` é um simples `Task.Delay` que dá tempo aos serviços de background do Outbox e do Inbox para processar as mensagens enfileiradas antes que o teste realize as asserções sobre o estado consolidado.

### TestAuthHandler

[`test/CashFlow.IntegrationTests/Abstractions/TestAuthHandler.cs`](../../test/CashFlow.IntegrationTests/Abstractions/TestAuthHandler.cs)

Substitui a autenticação JWT Bearer para todas as requisições de teste. Nenhum token é necessário. O handler gera automaticamente um `ClaimsPrincipal` com:

- `sub`: GUID aleatório (simula um usuário autenticado único por requisição)
- `permission: transactions:record`
- `permission: transactions:read`
- `permission: consolidation:read`

Todos os testes executam efetivamente como um usuário totalmente autorizado. Isso permite que os testes se concentrem na lógica de negócio em vez da mecânica de autenticação. As claims de permissão correspondem exatamente às constantes declaradas no `Permissions.cs` de cada módulo, portanto a aplicação das permissões ainda é exercida — uma requisição que chegar a um endpoint com uma string de permissão incorreta ainda será rejeitada.

---

## Grupos de Teste

### Grupo 1 — Record Transaction (5 testes)

**Arquivo:** [`test/CashFlow.IntegrationTests/Transactions/RecordTransactionTests.cs`](../../test/CashFlow.IntegrationTests/Transactions/RecordTransactionTests.cs)

Testa o caminho de escrita do `POST /transactions` e sua fronteira de validação de entrada.

```mermaid
flowchart TD
    req[POST /transactions] --> auth{Tem transactions:record?}
    auth -->|Não| f401[401 / 403]
    auth -->|Sim| validate{FluentValidation}
    validate -->|amount ≤ 0| bad[400 Bad Request]
    validate -->|description vazia| bad
    validate -->|type inválido| bad
    validate -->|tudo válido| handler[RecordTransactionCommandHandler]
    handler --> db[(transactions.transactions)]
    handler --> ok[201 Created com header Location]
```

| Teste | Cenário | Esperado |
|---|---|---|
| `RecordTransaction_WithValidDebit_Returns201` | Amount=250, Type=Debit, Description="Supplier payment" | 201 Created |
| `RecordTransaction_WithValidCredit_Returns201` | Amount=100, Type=Credit, Description="Sale" | 201 Created |
| `RecordTransaction_WithNegativeAmount_Returns400` | Amount=−50 | 400 Bad Request |
| `RecordTransaction_WithZeroAmount_Returns400` | Amount=0 | 400 Bad Request |
| `RecordTransaction_WithEmptyDescription_Returns400` | Description="" | 400 Bad Request |

Os testes de validação confirmam que a regra de negócio "uma transação deve ter um valor positivo e uma descrição não vazia" é aplicada antes de qualquer escrita no banco de dados.

---

### Grupo 2 — Get Transactions (2 testes)

**Arquivo:** [`test/CashFlow.IntegrationTests/Transactions/GetTransactionsTests.cs`](../../test/CashFlow.IntegrationTests/Transactions/GetTransactionsTests.cs)

Testa o caminho de leitura do `GET /transactions?date=`.

| Teste | Cenário | Esperado |
|---|---|---|
| `GetTransactions_WhenNoneExist_ReturnsEmptyList` | Consulta uma data sem registros | 200 OK, array vazio `[]` |
| `GetTransactions_AfterRecording_ReturnsTransactions` | POST de uma transação e depois GET na mesma data | 200 OK, lista contém ≥1 registro |

O segundo teste verifica também a consistência escrita-leitura: uma transação lançada via HTTP é imediatamente visível em leituras subsequentes (sem necessidade de delay assíncrono, pois `GET /transactions` lê a mesma tabela `transactions.transactions` que acabou de ser escrita).

---

### Grupo 3 — Daily Balance Consolidation (3 testes)

**Arquivo:** [`test/CashFlow.IntegrationTests/Consolidation/DailyBalanceConsolidationTests.cs`](../../test/CashFlow.IntegrationTests/Consolidation/DailyBalanceConsolidationTests.cs)

Testa o pipeline assíncrono entre módulos: `POST /transactions` → Outbox → EventBus → `consolidation.daily_balances` → `GET /daily-balances/{date}`.

```mermaid
sequenceDiagram
    participant Test
    participant API
    participant Pipeline as Pipeline Outbox→Inbox
    participant DB as consolidation.daily_balances

    Test->>API: POST /transactions (Credit 500, data 2025-03-10)
    API-->>Test: 201 Created
    Test->>Test: WaitForMessagesProcessedAsync(3 000 ms)
    Note over Pipeline: BackgroundServices consultam e<br/>fazem upsert em daily_balances
    Test->>API: GET /daily-balances/2025-03-10
    API->>DB: SELECT total_debits, total_credits
    API-->>Test: 200 OK {totalCredits: 500, totalDebits: 0, netBalance: 500}
    Test->>Test: Assertiva sobre todos os campos
```

| Teste | Cenário | Esperado |
|---|---|---|
| `GetDailyBalance_WhenNoTransactions_Returns404` | Consulta uma data sem transações lançadas | 404 Not Found |
| `GetDailyBalance_AfterCreditTransaction_ReflectsNetBalance` | POST Credit=500 → aguarda 3s → GET saldo | totalCredits=500, totalDebits=0, netBalance=500 |
| `GetDailyBalance_AfterMixedTransactions_ReflectsCorrectBalance` | POST Credit=1000 + Debit=300 → aguarda 3s → GET saldo | totalCredits=1000, totalDebits=300, netBalance=700 |

Estes são os testes mais importantes da suíte. Eles provam que todo o pipeline de conciliação funciona: evento de domínio levantado, serializado no outbox, capturado pelo serviço de background, publicado como integration event, consumido pelo módulo Consolidation, inserido atomicamente via upsert em `daily_balances`.

---

### Grupo 4 — Availability (1 teste)

**Arquivo:** [`test/CashFlow.IntegrationTests/Consolidation/AvailabilityTests.cs`](../../test/CashFlow.IntegrationTests/Consolidation/AvailabilityTests.cs)

Testa um requisito não-funcional: o módulo Transactions deve permanecer disponível independentemente do estado do módulo Consolidation.

| Teste | Cenário | Esperado |
|---|---|---|
| `RecordTransaction_Always_Returns201_Regardless_Of_ConsolidationState` | 10 POSTs concorrentes, sem aguardar consolidação | Todas as 10 respostas são 201 Created |

```mermaid
flowchart LR
    subgraph Concorrente
        P1[POST tx 1] --> ok1[201]
        P2[POST tx 2] --> ok2[201]
        P3[POST tx ...] --> ok3[201]
        P10[POST tx 10] --> ok10[201]
    end
    note1[Pipeline de Consolidation\nnão é aguardado]
```

Como `POST /transactions` apenas escreve no schema `transactions` e retorna antes que o pipeline do Outbox execute, ele é completamente desacoplado do Consolidation. Este teste documenta essa garantia arquitetural.

---

### Grupo 5 — Data Seed & Load (2 testes)

**Arquivo:** [`test/CashFlow.IntegrationTests/Consolidation/DataSeedTests.cs`](../../test/CashFlow.IntegrationTests/Consolidation/DataSeedTests.cs)

Testa a correção do pipeline sob volume e pressão de escritas concorrentes.

#### MassiveSeed_500Transactions_AllDatesReconcile

Lança 500 transações: 5 datas × 100 transações por data (50 créditos + 50 débitos por data, com valores determinísticos de `i × 10`). Todos os 500 POSTs são disparados de forma concorrente. Após aguardar 5 segundos, consulta todas as 5 datas e verifica que créditos, débitos e saldo líquido correspondem aos valores esperados pré-calculados.

```
5 datas × (50 créditos + 50 débitos) = 500 transações
Por data: créditos = Σ(i par × 10), débitos = Σ(i ímpar × 10) para i em [1..100]
```

Este teste valida:
- Nenhuma transação é perdida mesmo sob escritas concorrentes de alto volume
- A agregação particionada por data funciona corretamente (cada data acumula de forma independente)
- O pipeline lida com grandes lotes sem corrupção de dados

#### ConcurrentWrites_50SimultaneousPosts_NoBalanceLost

Lança 50 créditos simultâneos de 100 cada para a mesma data. Após aguardar 5 segundos, verifica que `totalCredits = 5000`.

```mermaid
sequenceDiagram
    participant Test
    participant API
    participant DB as consolidation.daily_balances

    par 50 requisições simultâneas
        Test->>API: POST Credit 100 (data 2025-06-15)
        Test->>API: POST Credit 100 (data 2025-06-15)
        Test->>API: POST Credit 100 (data 2025-06-15)
    end
    API-->>Test: todas 201 Created

    Test->>Test: WaitForMessagesProcessedAsync(5 000 ms)

    Test->>API: GET /daily-balances/2025-06-15
    API->>DB: SELECT total_credits WHERE date = 2025-06-15
    API-->>Test: {totalCredits: 5000}
    Test->>Test: Assertiva: totalCredits == 50 × 100 == 5000
```

Este teste verifica que o upsert `INSERT ... ON CONFLICT DO UPDATE SET total_credits += ...` do PostgreSQL é genuinamente atômico sob carga concorrente. Nenhuma anomalia de "lost update" é possível porque o incremento ocorre dentro de uma única instrução SQL avaliada pelo motor do banco de dados.

---

## Mapa de Cobertura

| Endpoint | Grupos que o exercitam |
|---|---|
| `POST /transactions` | Grupo 1 (validação), Grupo 2 (escrita+leitura), Grupo 3 (gatilho do pipeline), Grupo 4 (disponibilidade), Grupo 5 (carga) |
| `GET /transactions` | Grupo 2 |
| `GET /daily-balances/{date}` | Grupo 3 (núcleo), Grupo 5 (carga) |
| Pipeline Outbox/Inbox | Grupos 3 e 5 |
| Segurança do upsert concorrente | Grupo 5 |

---

## O que NÃO é Testado

Os seguintes cenários estão fora do escopo atual dos testes:

| Lacuna | Observações |
|---|---|
| **Rejeição de autenticação** | O `TestAuthHandler` sempre autentica. Um 401/403 por JWT real só pode ser testado com um token real. |
| **JWT expirado ou malformado** | Idem ao item anterior. |
| **Payload grande / descrição muito longa** | Não há teste para limites de tamanho de descrição ou valores decimais muito grandes. |
| **Retry do Outbox em falha transiente de DB** | Os testes não simulam o banco de dados ficando offline durante o processamento. |
| **Idempotência do Inbox sob duplicatas** | O caminho `ON CONFLICT DO NOTHING` não é explicitamente exercitado injetando uma mensagem duplicada no inbox. |
| **Módulo Consolidation lento** | Nenhum teste injeta latência artificial no pipeline do inbox. |
| **Rollback de transação** | Nenhum teste verifica que um `SaveChangesAsync` com falha faz rollback tanto do registro de transação quanto da mensagem no outbox. |
