# README.md

Este arquivo fornece orientação ao Claude Code ao trabalhar com o repositório CashFlow.

## Pré-requisitos

Para executar a aplicação localmente, você precisa ter instalado:

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop) ou Docker Engine (para o PostgreSQL)
- (Opcional) [dotnet-ef CLI tool](https://learn.microsoft.com/ef/core/cli/dotnet) para gerenciar migrations manualmente:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

## Documentação

- **[Sumário Executivo](doc/executive-summary.md)** — Visão geral da solução, decisões arquiteturais e como os requisitos são atendidos
- **[Endpoints da API & Processo de Conciliação](doc/api-endpoints-and-conciliation.md)** — Documentação detalhada dos endpoints e fluxo completo de conciliação
- **[Testes de Integração](doc/integration-tests.md)** — Descrição da suíte de testes e cobertura

## Comandos

### Início Rápido

```bash
# 1. Clone o repositório
git clone <url-do-repo>
cd CarrefourChallenge

# 2. Inicie o PostgreSQL via Docker
docker-compose up -d cashflow.database

# 3. Execute a aplicação
dotnet run --project src/API/CashFlow.Api/CashFlow.Api.csproj

# 4. Acesse a documentação da API
open http://localhost:5000/scalar
```

As migrations do Entity Framework Core são aplicadas automaticamente na inicialização da aplicação. Não é necessário executá-las manualmente.

**Nota:** A aplicação utiliza as seguintes portas:
- `5000` — API HTTP
- `5432` — PostgreSQL

Certifique-se de que estas portas estão disponíveis antes de iniciar os serviços.

### Comandos Completos

```bash
# Build
dotnet build CashFlow.sln

# Executar todos os testes
dotnet test CashFlow.sln

# Iniciar ambiente de desenvolvimento local (apenas PostgreSQL)
docker-compose up -d

# Executar a API (após o docker-compose estar ativo)
dotnet run --project src/API/CashFlow.Api/CashFlow.Api.csproj

# Aplicar migrações do EF Core manualmente
dotnet ef migrations add InitialCreate \
  --project src/Modules/Transactions/CashFlow.Modules.Transactions.Infrastructure \
  --startup-project src/API/CashFlow.Api \
  --context TransactionsDbContext \
  --output-dir Database/Migrations

# Documentação da API (Interface Scalar)
open http://localhost:5000/scalar
```

## Como Rodar os Testes

### Testes de Integração

Os testes de integração utilizam Testcontainers para iniciar automaticamente um container PostgreSQL. Certifique-se de que o Docker está rodando antes de executar os testes.

```bash
# Executar todos os testes (unitários + integração)
dotnet test CashFlow.sln

# Executar apenas os testes de integração
dotnet test test/CashFlow.IntegrationTests/CashFlow.IntegrationTests.csproj

# Executar com logs detalhados
dotnet test CashFlow.sln --logger "console;verbosity=detailed"

# Executar um teste específico
dotnet test --filter "FullyQualifiedName~RecordTransaction_WithValidDebit_Returns201"
```

**Nota:** Os testes de integração podem levar alguns segundos na primeira execução devido ao download da imagem Docker do PostgreSQL (postgres:16).

Para mais detalhes sobre a estrutura e cobertura dos testes, consulte a [documentação de testes de integração](doc/integration-tests.md).

## Arquitetura

**CashFlow** é um monolito modular usando Clean Architecture e DDD. Cada contexto delimitado é um módulo auto-contido. Modelado a partir do projeto de referência evently.

### Documentação Arquitetural

A arquitetura está documentada em detalhes nos seguintes documentos:

1. **[Visão Geral do Sistema](doc/architecture/01-system-level-view.md)** — Estrutura de alto nível, módulos e responsabilidades
2. **[Isolamento de Schema de Banco de Dados](doc/architecture/02-database-schema-isolation.md)** — Como os módulos mantêm schemas separados no PostgreSQL
3. **[Padrão Result](doc/architecture/03-result-pattern.md)** — Tratamento de erros e resultado de operações
4. **[Entidades e Eventos de Domínio](doc/architecture/04-entity-domain-events.md)** — Agregados e como eventos de domínio são levantados
5. **[Outbox e BackgroundService](doc/architecture/05-outbox-backgroundservice.md)** — Pipeline de mensageria confiável sem broker externo
6. **[Modelo de Autenticação](doc/architecture/06-auth-model.md)** — JWT Bearer e autorização baseada em permissões

### Estrutura do Projeto

```
src/
  API/CashFlow.Api/                       # Ponto de entrada — registra todos os módulos, configura middleware
  Common/
    CashFlow.Common.Domain/               # Primitivos compartilhados: Result, Entity, DomainEvent, Error
    CashFlow.Common.Application/          # Pipelines MediatR, ICommand/IQuery, IEventBus
    CashFlow.Common.Infrastructure/       # JWT Auth, DB, Outbox/Inbox, BackgroundService
    CashFlow.Common.Presentation/         # Interface IEndpoint + descoberta de endpoints
  Modules/
    Transactions/                         # Registra débitos e créditos (lado de escrita)
    Consolidation/                        # Calcula e reporta o saldo consolidado diário
test/
  CashFlow.ArchitectureTests/             # Regras de camadas NetArchTest
  CashFlow.IntegrationTests/             # Testes completos contra banco de dados real (Testcontainers)
```

### Anatomia do Módulo

Cada módulo segue o mesmo padrão de cinco projetos:

| Sufixo do Projeto | Responsabilidade |
|---|---|
| `.Domain` | Agregados, objetos de valor, eventos de domínio |
| `.Application` | Commands/queries (MediatR), validadores (FluentValidation) |
| `.Infrastructure` | DbContext, repositórios, BackgroundService (Outbox/Inbox) |
| `.Presentation` | Endpoints da API Mínima implementando `IEndpoint` |
| `.IntegrationEvents` | DTOs compartilhados para mensagens entre módulos |

### Fluxo de Requisição

```
Requisição HTTP
  → IEndpoint (Presentation)
  → MediatR Command/Query (Application)
  → Pipeline Behaviors: ExceptionHandling → Logging → Validation
  → Handler → Domain Aggregate / Repository
  → EF Core DbContext → PostgreSQL
  → Domain Events → Tabela Outbox → BackgroundService → Integration Events → Tabela Inbox → Consumer
```

### Padrões Principais

- **CQRS:** Commands usam EF Core + agregados de domínio; queries usam Dapper para SQL otimizado para leitura.
- **Outbox/Inbox:** Mensageria confiável sem broker. Eventos de domínio são serializados para uma tabela outbox transacionalmente; um `BackgroundService` faz polling e os despacha. O inbox garante consumo idempotente.
- **EventBus em processo:** `IEventBus` é implementado como uma chamada em processo — não é necessário message broker externo. As tabelas outbox/inbox fornecem durabilidade.
- **Integration Events:** O único canal de comunicação entre módulos. O projeto `.IntegrationEvents` de cada módulo é o limite do contrato.
- **Permissões:** Autorização baseada em atributos customizados via `[HasPermission]` com registro dinâmico de políticas na inicialização. Claims JWT carregam strings de permissão diretamente — não é necessário IdP externo.
- **Registro de endpoints:** `EndpointExtensions.MapEndpoints<TAssembly>()` escaneia automaticamente todas as implementações de `IEndpoint`.

### Autenticação

Tokens JWT Bearer com uma chave de assinatura estática (sem Keycloak, sem IdP externo).

Configure no `appsettings.json`:
```json
"Authentication": {
  "Audience": "cashflow-api",
  "TokenValidationParameters": {
    "ValidIssuers": ["cashflow-api"],
    "IssuerSigningKey": "your-secret-key-32-chars-minimum"
  }
}
```

O payload JWT deve incluir claims de `permission` correspondendo às constantes do `Permissions.cs` do módulo.

**Para desenvolvimento e testes locais**, a chave JWT já está configurada em `appsettings.json`. Você pode usar ferramentas como [jwt.io](https://jwt.io) para gerar tokens de teste com as permissões necessárias:

- `transactions:record` — Permite registrar transações
- `transactions:read` — Permite consultar transações
- `consolidation:read` — Permite consultar saldos consolidados

Exemplo de payload JWT para desenvolvimento:
```json
{
  "sub": "test-user-id",
  "permission": ["transactions:record", "transactions:read", "consolidation:read"],
  "iat": 1516239022
}
```

### Stack de Infraestrutura

| Preocupação | Tecnologia |
|---|---|
| Banco de dados | PostgreSQL 16 (EF Core 9 + Dapper para leituras) |
| Mensageria | `IEventBus` em processo + padrão Outbox/Inbox |
| Processamento em background | `BackgroundService` (substitui Quartz) |
| Identidade | ASP.NET Core JWT Bearer (chave estática, sem IdP externo) |
| Documentação da API | ASP.NET OpenAPI nativo + Interface Scalar |
| Logging | Serilog |

### Padrão de Registro de Módulo

Cada módulo expõe um método de extensão estático `Add{Module}Module`. Estes são chamados no `Program.cs`. Para adicionar um novo módulo, siga o padrão do comando `/new-module`.

### Restrições de Build

- `TreatWarningsAsErrors` está habilitado globalmente.
- `EnforceCodeStyleInBuild` está habilitado.
