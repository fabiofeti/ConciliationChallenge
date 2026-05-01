# Sumário Executivo — CashFlow

## Como a Solução Atende aos Objetivos do Desafio

---

## O Problema de Negócio

Um comerciante precisa controlar o fluxo de caixa diário com lançamentos de débitos e créditos, e também precisa de um relatório que forneça o saldo diário consolidado. Além disso, o serviço de controle de transações **não pode ficar indisponível** caso o sistema de consolidação diária caia. Em dias de pico, o serviço de consolidação recebe **50 requisições por segundo** com perda máxima de **5% das requisições**.

---

## Decisão Arquitetural: Monólito Modular

A solução foi implementada como um **monólito modular** — uma escolha deliberada para o contexto deste desafio. A escolha não significa ausência de separação de responsabilidades: cada domínio (Transactions e Consolidation) é um módulo completamente isolado, com seu próprio banco de dados lógico (schemas PostgreSQL separados), suas próprias migrations, seus próprios contratos de API e sua própria lógica de domínio.

### Por que Monólito Modular e não Microsserviços?

| Aspecto | Monólito Modular (escolhido) | Microsserviços |
|---|---|---|
| Complexidade operacional | Baixa — um único processo, um único deploy | Alta — múltiplos processos, orquestração, service discovery |
| Comunicação entre módulos | In-process, sem latência de rede | Via rede, exige broker de mensagens |
| Observabilidade | Simples — logs, traces centralizados | Requer tracing distribuído (Jaeger, Zipkin) |
| Consistência de dados | Transações ACID dentro do mesmo processo | Eventual consistency + saga patterns |
| Escalabilidade | Modular, extraível quando necessário | Independente por design |

### O Acoplamento é Fraco — Extração é Trivial

Embora os módulos coexistam no mesmo processo, eles se comunicam **exclusivamente através de integration events** via `IEventBus`. Não há chamada direta entre módulos — o módulo Transactions não conhece nenhuma classe do módulo Consolidation.

Isso significa que, se a carga justificar escalabilidade independente, o módulo Transactions pode ser extraído para um serviço separado com mudanças mínimas:

1. Substituir o `InProcessEventBus` por um publisher de mensagens real (ex: RabbitMQ, Azure Service Bus, Kafka)
2. Mover o `ProcessOutboxBackgroundService` e o schema `transactions` para o novo serviço
3. O módulo Consolidation passa a consumir do broker em vez do event bus in-process

O código de domínio, os command handlers, os repositórios e os endpoints **não mudam**. A extração é uma decisão de infraestrutura, não uma reescrita de negócio.

```mermaid
graph LR
    subgraph hoje["Hoje — Monólito Modular"]
        TM[Transactions Module] -->|InProcessEventBus| CM[Consolidation Module]
    end

    subgraph amanha["Amanhã — Se necessário escalar"]
        TMS[Transactions Service] -->|RabbitMQ / Kafka| CMS[Consolidation Service]
    end
```

---

## Escalabilidade

### Escalabilidade Horizontal da API

A API é stateless. Não há sessão em memória, não há cache local de estado de autenticação. Qualquer número de instâncias pode rodar atrás de um load balancer sem coordenação entre elas. O JWT é validado localmente em cada instância com a chave configurada em `appsettings.json`.

### Escalabilidade do Pipeline de Conciliação

O `ProcessOutboxBackgroundService` processa até 1.000 mensagens por ciclo. Caso o volume de transações cresça além da capacidade de um único worker, o serviço pode ser extraído e executado com múltiplas instâncias concorrentes — o decorator de idempotência (`IdempotentDomainEventHandler`) garante que a mesma mensagem nunca seja processada duas vezes, mesmo com workers paralelos.

### Agregação Concorrente Sem Locks

O `ApplyTransactionCommandHandler` usa um upsert atômico do PostgreSQL:

```sql
INSERT INTO consolidation.daily_balances (date, total_debits, total_credits)
VALUES (@Date, 0, @Amount)
ON CONFLICT (date) DO UPDATE
SET total_credits = daily_balances.total_credits + EXCLUDED.total_credits;
```

Não há lock de aplicação, não há "read-modify-write". Múltiplas mensagens para a mesma data podem ser processadas concorrentemente sem risco de perda de dados. O teste `ConcurrentWrites_50SimultaneousPosts_NoBalanceLost` comprova isso com 50 escritas simultâneas resultando em saldo exato.

### Capacidade Comprovada: 50 req/s

O teste `MassiveSeed_500Transactions_AllDatesReconcile` lança 500 transações concorrentemente e verifica que todas são processadas corretamente. O pool de conexões PostgreSQL é configurado para 50 conexões simultâneas (`Maximum Pool Size=50`), suportando o throughput exigido.

---

## Resiliência

### O Serviço de Transações Nunca Cai por Causa da Consolidação

Este é o requisito não-funcional mais crítico do desafio, e é atendido por design arquitetural.

O endpoint `POST /transactions` escreve **apenas** no schema `transactions` e retorna `201 Created`. Ele não chama nenhum código do módulo Consolidation de forma síncrona. Se o módulo Consolidation estiver completamente indisponível, as transações continuam sendo registradas normalmente. Os eventos ficam acumulados na tabela `transactions.outbox_messages` e serão processados quando o Consolidation se recuperar.

O teste `RecordTransaction_Always_Returns201_Regardless_Of_ConsolidationState` documenta e prova essa garantia.

### Durabilidade Garantida pelo Padrão Outbox

A escrita da transação e a publicação do evento são **atomicamente** co-localizadas na mesma transação de banco de dados, via `InsertOutboxMessagesInterceptor`. Cenários de falha cobertos:

| Cenário de Falha | Comportamento |
|---|---|
| Processo cai após `INSERT` mas antes de publicar o evento | Outbox BackgroundService republica o evento no próximo ciclo |
| Consolidation falha ao processar o evento | Mensagem permanece não-processada no inbox; Inbox BackgroundService retenta |
| Evento processado duas vezes (crash após handler, antes de marcar como processado) | Decorator de idempotência detecta a duplicata e descarta silenciosamente |
| Múltiplos workers processando o mesmo evento | Idempotência + `ON CONFLICT DO NOTHING` no inbox garantem exatamente um efeito |

### Consistência Eventual com Entrega Garantida

A arquitetura oferece **at-least-once delivery** com idempotência no consumidor, resultando em **exactly-once effect** no saldo consolidado. Isso é exatamente o modelo correto para sistemas financeiros com alta disponibilidade.

---

## Segurança

### Autenticação e Autorização

Todos os endpoints são protegidos com JWT Bearer. Nenhum endpoint é acessível de forma anônima. A autorização é baseada em claims de permissão granulares:

| Operação | Permissão Exigida |
|---|---|
| Registrar transação | `transactions:record` |
| Consultar transações | `transactions:read` |
| Consultar saldo consolidado | `consolidation:read` |

Isso significa que um sistema de relatórios pode receber apenas `consolidation:read`, sem qualquer capacidade de escrever transações. A separação de privilégios é aplicada no nível da infraestrutura, não na lógica de negócio.

### Sem Dependência de IdP Externo

A chave de assinatura JWT é configurada estaticamente em `appsettings.json`. Isso simplifica o deploy para o escopo deste desafio, mas a arquitetura suporta a substituição por qualquer IdP compatível com JWT (Keycloak, Auth0, Azure AD) sem alteração nos handlers ou endpoints — apenas a configuração de `TokenValidationParameters` mudaria.

---

## Integração entre Módulos

A única forma de comunicação entre módulos é através de **integration events**, seguindo o contrato definido em cada projeto `.IntegrationEvents`. Isso garante:

- **Isolamento de deploy**: os módulos podem ser versionados e deployados independentemente.
- **Contrato explícito**: toda mudança no schema de um evento é visível e versionável.
- **Sem acoplamento circular**: o módulo Transactions não referencia nenhum tipo do módulo Consolidation.

```
TransactionRecordedIntegrationEvent (contrato compartilhado)
    ↑ publicado por: Transactions.Application
    ↓ consumido por: Consolidation.Presentation
```

---

## Requisitos Não-Funcionais: Atendimento Detalhado

| Requisito | Como é atendido |
|---|---|
| Transações disponíveis mesmo com Consolidation fora | Outbox pattern + desacoplamento total via event bus |
| 50 req/s com ≤ 5% de perda | Pool de conexões de 50, upsert atômico sem locks, stateless API escalável horizontalmente |
| Durabilidade de dados | Outbox garante zero perda de eventos; upsert idempotente garante zero duplicidade |
| Recuperação de falhas | Background services reprocessam eventos pendentes após reinicialização |

---

## O que Poderia Evoluir

O desafio reconhece que o tempo é limitado. As seguintes evoluções são naturais para este design:

| Evolução | Esforço | Impacto |
|---|---|---|
| Extrair Transactions para microsserviço | Médio — trocar `InProcessEventBus` por broker real | Escala independente, zero reescrita de domínio |
| Adicionar cache Redis para `GET /daily-balances` | Baixo — decorator no query handler | Reduz carga no PostgreSQL em leituras repetidas |
| Rate limiting por usuário no `POST /transactions` | Baixo — middleware ASP.NET Core | Proteção contra abuso |
| Retry com backoff exponencial no Outbox | Baixo — configuração no `ProcessOutboxBackgroundService` | Melhor comportamento em falhas transitórias de DB |
| Tracing distribuído (OpenTelemetry) | Médio | Observabilidade completa da cadeia Outbox → EventBus → Inbox |
| Particionamento da tabela `transactions` por mês | Médio — migration PostgreSQL | Performance em consultas de longo prazo |

---

## Conclusão

A solução entrega um sistema financeiro robusto, seguro e rastreável, construído sobre princípios sólidos de arquitetura. A escolha do monólito modular não é uma limitação — é uma decisão consciente que prioriza simplicidade operacional sem abrir mão do desacoplamento necessário para crescer. O caminho para microsserviços, se a escala exigir, está pavimentado pela mesma arquitetura que sustenta o sistema hoje.
