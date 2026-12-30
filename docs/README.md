# Guia do projeto CommerceFlow

Este documento é o ponto de entrada para trabalhar no repositório. Ele separa o
que já existe do que está planejado. A visão arquitetural detalhada está em
[Estrutura do projeto](CommerceFlow-Project-Structure.md), e as decisões já
aceitas estão no [ADR-0001](<ADR001 - Arquitetura inicial.md>) e no
[ADR-0002](<ADR002 - Inbox antes dos consumidores.md>).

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
| Evolução | A Inbox de Order e Inventory começa na fase 4, antes dos consumidores. Outbox e Saga continuam na fase 8. |

A árvore no documento de estrutura representa o **alvo futuro**. Para o
ambiente local, o [ADR-0001](<ADR001 - Arquitetura inicial.md>) e o Compose
atual usam instâncias PostgreSQL separadas por serviço.

## Estado do repositório em 29/12/2026

| Área | O que existe agora | O que falta para o fluxo de negócio |
| --- | --- | --- |
| Solução | `CommerceFlow.slnx` reúne API, Application, Domain e Infrastructure de Order e Inventory em `net10.0`, além da biblioteca comum e dos testes unitários. | Projetos das fases seguintes. |
| Biblioteca comum | `CommerceFlow.Common` contém `IDto<TId>`, `ValidationErrorMapper`, `ErrorOrHttpMapper` e os contratos `OrderCreated`, `StockReserved` e `StockRejected`. | Integrar os contratos aos serviços. |
| Order API | `POST /orders`, `GET /orders/{id}`, OpenAPI e Swagger UI em Development; cria o banco Order ausente e aplica migrations ao iniciar. | Testes HTTP e evolução dos contratos. |
| Order Domain | `Order`, `OrderItem` e `EOrderStatus` com validações e transições de estado. | Acionar as transições a partir do fluxo entre serviços. |
| Order Application | Casos de uso para criar e consultar pedido, DTOs, validators com FluentValidation, resultados `ErrorOr<T>` e `IOrderRepository`. | Coordenação com os demais serviços. |
| Order Infrastructure | EF Core/Npgsql, `IOrderRepository`, modelo de persistência e migrations FluentMigrator no schema `public` do banco exclusivo do Order. | Testes de integração e evolução do modelo. |
| Inventory API | Cadastro, listagem, consulta de disponibilidade e reposição de produtos. Swagger UI e OpenAPI em Development. | Integração com Order. |
| Inventory Domain e Application | `Product` mantém os saldos disponível e reservado. Os casos de uso tratam cadastro, consulta, listagem, reposição, reserva e liberação. | Acionar reserva e liberação no fluxo entre serviços. |
| Inventory Infrastructure | `IProductRepository` com EF Core/Npgsql, controle de concorrência otimista por versão e transação para atualizar saldos. A API cria o banco ausente e aplica migrations FluentMigrator ao iniciar. | |
| Infraestrutura local | `deploy/docker-compose.yml` com RabbitMQ, `order-db` e `inventory-db`, configurados por `deploy/.env`. | Ligar Order e Inventory ao RabbitMQ na fase 4. |
| Testes | `Order.UnitTests` cobre domínio e Application. `Inventory.UnitTests` cobre domínio, Application e mapeamento de conflitos para HTTP 409. | |
| Payment, Shipping, Notification e gateway | Planejados para as próximas fases. | Implementação nas fases previstas no ADR. |

As APIs de Order e Inventory operam de forma independente. O Order persiste
pedidos sem validar o produto no Inventory nem acionar reserva. O RabbitMQ
está disponível no Compose para a fase de integração.

Na fase 4, os dois serviços já têm mapeamentos EF Core e migrations para
`public.processed_messages` em seus bancos isolados. No Inventory,
`public.stock_reservations` guardará um resultado por pedido. A gravação
transacional da Inbox com os efeitos locais depende dos consumidores futuros.

A validação da fase 3 se restringiu a testes unitários. A execução das migrations
no PostgreSQL e das rotas da Inventory API ficou fora dessa validação.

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

### Casos de uso de pedidos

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

### Produtos e estoque na fase 3

- `Product` normaliza o SKU com remoção de espaços nas extremidades e conversão
  para maiúsculas. O SKU é único e os saldos disponível e reservado são mantidos
  como inteiros não negativos.
- A reposição adiciona unidades ao saldo disponível. A reserva move unidades
  do saldo disponível para o reservado e a liberação faz a movimentação
  inversa. Os casos de uso de reserva e liberação validam todos os itens antes
  de pedir a gravação em uma transação. Uma alteração concorrente gera conflito
  pela verificação da versão do produto.
- A API expõe `POST /products`, `GET /products`, `GET /products/{id}` e
  `POST /products/{id}/stock/increase`, sem autenticação. As reservas e
  liberações ficam na Application, sem rotas HTTP.
- A migration inicial do Inventory cria `public.products` e insere os produtos
  de demonstração `DEMO-IN-STOCK` e `DEMO-OUT-OF-STOCK`, com 10 e 0 unidades
  disponíveis, respectivamente. Os dois começam com saldo reservado zero.
  Consulte os IDs e as instruções de uso no
  [README da raiz](../README.md#banco-e-migrations-do-inventory).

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
dotnet test CommerceFlow.slnx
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

A API de Inventory pode ser executada separadamente com
`dotnet run --project src/Services/Inventory/Inventory.API --launch-profile http`.
O perfil HTTP usa `http://localhost:5094`. Em Development, a API expõe Swagger
em `/swagger` e OpenAPI em `/openapi/v1.json`. Use as instruções de conexão de
cada API para ajustar as credenciais locais.
[Banco do Order](../README.md#banco-e-migrations-do-order) e
[banco do Inventory](../README.md#banco-e-migrations-do-inventory).

## Próxima etapa de implementação

A fase 4 prevê a primeira integração entre Order e Inventory com RabbitMQ.
Os [contratos iniciais](../src/BuildingBlocks/Common/Contracts/Integrations/Events)
usam `EventId` para identificar o evento e `OrderId` para correlacionar o
pedido. A implementação dos consumidores deverá seguir a política de
reentrega do [ADR-0002](<ADR002 - Inbox antes dos consumidores.md>).

## Referências e escopo

- [Estrutura e plano de fases](CommerceFlow-Project-Structure.md)
- [ADR-0001: arquitetura inicial](<ADR001 - Arquitetura inicial.md>)
- [ADR-0002 — Inbox antes dos consumidores](<ADR002 - Inbox antes dos consumidores.md>)
- [README da raiz](../README.md)

Front-end, pagamento e transportadora reais, Kafka, CQRS e Event Sourcing estão
fora do escopo inicial. Kubernetes é uma fase opcional posterior, conforme o ADR.
