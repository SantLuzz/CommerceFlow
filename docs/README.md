# Guia do projeto CommerceFlow

Este documento é o ponto de entrada para trabalhar no repositório. Ele separa o
que já existe do que está planejado. A visão arquitetural detalhada está em
[Estrutura do projeto](CommerceFlow-Project-Structure.md), e as decisões já
aceitas estão no [ADR-0001](<ADR001 - Arquitetura inicial.md>).

No fluxo de colaboração deste repositório, cada nova tarefa é atribuída a um
agente de execução adequado à sua complexidade. O agente principal revisa e
valida o resultado antes da entrega. As instruções operacionais ficam em
[`AGENTS.md`](../AGENTS.md).

## Propósito

O CommerceFlow é um projeto de estudo e portfólio que simula uma compra online
com microsserviços em .NET 10. O fluxo previsto passa por pedido, reserva de
estoque, pagamento simulado, expedição e notificação. A interação será por APIs,
mensagens e testes; não há front-end no escopo inicial.

## Decisões arquiteturais vigentes

Convenção de código: nomes de enums começam com `E` (por exemplo,
`EOrderStatus`).

| Tema | Direção definida |
| --- | --- |
| Serviços | Order, Inventory, Payment, Shipping e Notification; YARP será adicionado depois. |
| Organização interna | API, Application, Domain e Infrastructure por serviço, com dependências voltadas ao domínio. |
| Dados | Cada serviço é proprietário de seu PostgreSQL; não há acesso direto às tabelas de outro serviço. |
| Comunicação | HTTP para consultas ou respostas imediatas; RabbitMQ para colaboração assíncrona. |
| Mensageria | Uso inicial de `RabbitMQ.Client` para aprender os mecanismos do broker diretamente. |
| Consistência | Eventual entre serviços; consumidores deverão tolerar mensagens duplicadas. |
| Evolução | Outbox, Inbox, Saga, gateway e observabilidade entram em fases posteriores. |

O [ADR-0001](<ADR001 - Arquitetura inicial.md>) é a referência para o motivo
dessas escolhas. A árvore no documento de estrutura é **alvo futuro**, não um
inventário do repositório atual. Para o ambiente local, a decisão do ADR e o
Compose atual usam instâncias PostgreSQL separadas por serviço.

## Estado do repositório em 28/12/2026

| Área | O que existe agora | O que falta para o fluxo de negócio |
| --- | --- | --- |
| Solução | `CommerceFlow.slnx` com quatro projetos `Order.*`, todos em `net10.0`; Application referencia Domain. | Ligação da API e da Infrastructure às camadas internas. |
| Biblioteca comum | `CommerceFlow.Common` em `src/BuildingBlocks/Common`, referenciada pela Application e API; contém `IDto<TId>`, `ValidationErrorMapper` e `ErrorOrHttpMapper`. | Outros serviços podem referenciá-la quando precisarem desses contratos ou do mapeamento HTTP. |
| Order API | `POST /orders`, `GET /orders/{id}`, OpenAPI e Swagger UI em Development; cria o banco Order ausente e aplica migrations ao iniciar. | Testes HTTP e evolução dos contratos. |
| Order Domain | `Order`, `OrderItem` e `EOrderStatus` com validações e transições de estado; `Class1.cs` foi removido. | Persistência e integração com os casos de uso. |
| Order Application | Casos de uso para criar e consultar pedido, DTOs, validators com FluentValidation, resultados `ErrorOr<T>` e `IOrderRepository`. | Ligação à API e implementação da interface na Infrastructure. |
| Order Infrastructure | EF Core/Npgsql, `IOrderRepository`, modelo de persistência e migration FluentMigrator no schema `public` do banco exclusivo do Order. | Testes de integração e evolução do modelo. |
| Infraestrutura local | `deploy/docker-compose.yml` com RabbitMQ, `order-db` e `inventory-db`; `deploy/.env.example`. | Integração dos serviços com esses componentes e bancos dos demais serviços quando necessários. |
| Testes | Projeto `Order.UnitTests` com 15 testes de domínio e Application. | Testes de persistência e integração. |
| Demais serviços e gateway | Ainda não existem no repositório. | Serão criados nas respectivas fases. |

Nenhum evento de integração, contrato de mensagem, reserva de estoque, pagamento
ou fluxo ponta a ponta está implementado neste momento. O README da raiz ensina
a subir a infraestrutura, mas isso ainda não inicia uma aplicação funcional de
e-commerce.

### Regras atuais do domínio de pedidos

- Um pedido exige ID não vazio e pelo menos um item; ele começa em `Pending`.
- Cada item exige ID de produto não vazio, quantidade maior que zero e preço
  unitário não negativo. A lista do pedido é uma cópia somente leitura dos
  itens recebidos, e as propriedades de cada item são imutáveis.
- `Pending` pode passar para `Confirmed` por `Confirm()` ou para `Cancelled`
  por `Cancel()`. `Confirmed` e `Cancelled` são estados finais: qualquer nova
  tentativa de transição lança `InvalidOperationException` e mantém o estado.
- A confirmação após reserva de estoque e aprovação do pagamento é uma regra
  do fluxo futuro; o domínio ainda não recebe esses resultados nem publica
  eventos. A camada Application deverá decidir quando chamar `Confirm()` ou
  `Cancel()`.

### Casos de uso atuais

Na Application, `Orders/CreateOrder` e `Orders/GetOrderById` agrupam cada caso
de uso com sua request e seus validators. `Orders/DTOs` guarda os DTOs de saída
compartilhados, e `Common/Validation` contém o mapeamento compartilhado de
erros do FluentValidation para `ErrorOr`.

- `CreateOrderUseCase` recebe `CreateOrderRequest`, valida a lista e os dados dos
  itens com `CreateOrderRequestValidator`, cria um pedido `Pending` com novo ID,
  solicita sua persistência por `IOrderRepository.AddAsync` e retorna
  `ErrorOr<OrderDto>`.
- `GetOrderByIdUseCase` recebe `GetOrderByIdRequest`, valida ID não vazio com
  `GetOrderByIdRequestValidator`, consulta `IOrderRepository` e retorna
  `ErrorOr<OrderDto>`. A ausência do pedido produz erro `NotFound` com código
  `Order.NotFound`.
- Os validators são injetados nos casos de uso. Erros esperados de entrada,
  inclusive requisição nula, retornam erros `Validation`; o código de cada
  erro de campo contém seu caminho, como `Items[0].Quantity`. Os dois casos
  de uso propagam `CancellationToken` ao validator e ao repositório.
- O mapper de falhas do FluentValidation para ErrorOr fica na biblioteca comum.
  `IDto<TId>` representa DTOs com identificador, como `OrderDto : IDto<Guid>`.
  O mapper recebe `ValidationResult` e não depende de um DTO específico.
- A Infrastructure implementa o repositório com EF Core/PostgreSQL. A API
  traduz erros de validação para HTTP 400 e pedido ausente para HTTP 404;
  falhas inesperadas geram ProblemDetails com HTTP 500.

## Mapa do fluxo planejado

```mermaid
flowchart LR
    Cliente -->|criar pedido| Order
    Order -->|OrderCreated| Inventory
    Inventory -->|StockReserved| Payment
    Payment -->|PaymentApproved| Shipping
    Shipping -->|ShipmentCreated ou ShipmentDelivered| Notification
    Inventory -->|StockRejected| Order
    Payment -->|PaymentApproved ou PaymentRejected| Order
    Payment -->|PaymentRejected| Inventory
    Payment -->|resultado do pagamento| Notification
```

As setas entre serviços mostram interações lógicas planejadas via RabbitMQ,
não uma topologia de filas já definida.
A passagem de `StockReserved` para o processamento do pagamento e as ações de
compensação ainda precisam de contratos e coordenação explícitos. Eventos devem
representar fatos ocorridos; uma solicitação de ação deve ser modelada como
comando, conforme a documentação de arquitetura.

## Como começar localmente

Pré-requisitos: .NET 10 SDK e Docker com Compose. A partir da raiz do projeto,
no PowerShell:

```powershell
Copy-Item deploy/.env.example deploy/.env
# Substitua as senhas de exemplo em deploy/.env antes de subir os containers.
docker compose --env-file deploy/.env -f deploy/docker-compose.yml up -d
docker compose --env-file deploy/.env -f deploy/docker-compose.yml ps
dotnet build CommerceFlow.slnx
```

O Compose expõe RabbitMQ em `5672` e sua interface de gerenciamento em `15672`,
Order PostgreSQL em `5433` e Inventory PostgreSQL em `5434`. O arquivo
`deploy/.env` é ignorado pelo Git. Para encerrar os containers sem remover os
volumes: `docker compose --env-file deploy/.env -f deploy/docker-compose.yml down`.

A API de Order pode ser executada separadamente com
`dotnet run --project src/Services/Order/Order.API --launch-profile http`.
O perfil HTTP usa `http://localhost:5093`. Em Development, a interface Swagger
fica em `/swagger` e o documento OpenAPI em `/openapi/v1.json`. Os endpoints
de pedido são `POST /orders` e `GET /orders/{id}`.

## Próxima etapa de implementação

A fundação de infraestrutura e o esqueleto do Order Service já começaram. O
próximo incremento útil é concluir um caminho vertical de **criação e consulta
de pedido no Order Service**, antes de conectar Inventory e RabbitMQ:

1. Validar persistência, migrations e respostas HTTP em testes de integração.
2. Definir os contratos de eventos antes de conectar Order e Inventory.

Antes da fase de mensageria, definir o catálogo de eventos e comandos, incluindo
payload, versão, identificadores de correlação, publicador, consumidor e política
para falhas. Os nomes dos primeiros eventos em
[Estrutura do projeto](CommerceFlow-Project-Structure.md#7-estratégia-de-mensageria)
são propostas e ainda não constituem contratos.

## Referências e escopo

- [Estrutura e plano de fases](CommerceFlow-Project-Structure.md)
- [ADR-0001: arquitetura inicial](<ADR001 - Arquitetura inicial.md>)
- [README da raiz](../README.md)

Front-end, pagamento e transportadora reais, Kafka, CQRS e Event Sourcing estão
fora do escopo inicial. Kubernetes é uma fase opcional posterior, conforme o ADR.
