# CommerceFlow

Plataforma de e-commerce distribuída para estudo e demonstração de
**Microsserviços**, **Clean Architecture** e **Event-Driven Architecture
(EDA)** com .NET 10 e RabbitMQ.

> Projeto de portfólio, sem aplicação Front-end. A interação será feita
> por APIs REST, Swagger/OpenAPI, RabbitMQ Management e testes
> automatizados.

## 1. Objetivos

-   Construir serviços independentes, cada um com responsabilidade de
    negócio bem definida.
-   Manter persistência isolada por microsserviço.
-   Utilizar HTTP quando a comunicação síncrona fizer sentido.
-   Utilizar RabbitMQ para comunicação assíncrona baseada em eventos.
-   Implementar confiabilidade de mensagens, idempotência e consistência
    eventual.
-   Evoluir a solução gradualmente, documentando decisões arquiteturais
    e cenários de falha.

## 2. Tecnologias previstas

  Tecnologia                Responsabilidade
  ------------------------- --------------------------------------------
  .NET 10 / C#              Plataforma de desenvolvimento
  ASP.NET Core Web API      APIs dos serviços
  Entity Framework Core     Persistência e acesso a dados
  PostgreSQL                Banco de dados, com isolamento por serviço
  RabbitMQ.Client           Integração direta com RabbitMQ
  RabbitMQ                  Broker de mensagens
  YARP                      API Gateway
  Docker / Docker Compose   Ambiente local e containers
  xUnit                     Testes automatizados
  Serilog                   Logging estruturado
  OpenTelemetry             Métricas e tracing distribuído

As tecnologias e versões de pacotes devem ser confirmadas no momento da
implementação. MassTransit poderá ser avaliado posteriormente, depois de
compreender a integração nativa com RabbitMQ.Client.

## 3. Estrutura de diretórios

``` text
CommerceFlow/
├── CommerceFlow.slnx
├── README.md
├── LICENSE
├── .gitignore
├── .editorconfig
├── Directory.Build.props
├── docker-compose.yml
│
├── src/
│   ├── ApiGateway/
│   │   └── CommerceFlow.ApiGateway/
│   │       ├── CommerceFlow.ApiGateway.csproj
│   │       └── ...
│   │
│   ├── Services/
│   │   ├── Order/
│   │   │   ├── Order.API/
│   │   │   ├── Order.Application/
│   │   │   ├── Order.Domain/
│   │   │   └── Order.Infrastructure/
│   │   │
│   │   ├── Inventory/
│   │   │   ├── Inventory.API/
│   │   │   ├── Inventory.Application/
│   │   │   ├── Inventory.Domain/
│   │   │   └── Inventory.Infrastructure/
│   │   │
│   │   ├── Payment/
│   │   │   ├── Payment.API/
│   │   │   ├── Payment.Application/
│   │   │   ├── Payment.Domain/
│   │   │   └── Payment.Infrastructure/
│   │   │
│   │   ├── Shipping/
│   │   │   ├── Shipping.API/
│   │   │   ├── Shipping.Application/
│   │   │   ├── Shipping.Domain/
│   │   │   └── Shipping.Infrastructure/
│   │   │
│   │   └── Notification/
│   │       ├── Notification.API/
│   │       ├── Notification.Application/
│   │       ├── Notification.Domain/
│   │       └── Notification.Infrastructure/
│   │
│   └── BuildingBlocks/
│       └── Contracts/
│           ├── Contracts.csproj
│           └── ...
│
├── tests/
│   ├── UnitTests/
│   │   ├── Order.UnitTests/
│   │   ├── Inventory.UnitTests/
│   │   ├── Payment.UnitTests/
│   │   ├── Shipping.UnitTests/
│   │   └── Notification.UnitTests/
│   │
│   └── IntegrationTests/
│       ├── Order.IntegrationTests/
│       ├── Inventory.IntegrationTests/
│       ├── Payment.IntegrationTests/
│       ├── Shipping.IntegrationTests/
│       ├── Notification.IntegrationTests/
│       └── CommerceFlow.EndToEndTests/
│
├── deploy/
│   └── docker/
│       ├── rabbitmq/
│       └── postgres/
│
└── docs/
    ├── architecture/
    │   ├── overview.md
    │   └── diagrams/
    ├── decisions/
    │   └── ADR-0001-initial-architecture.md
    ├── messaging/
    │   ├── exchanges-and-queues.md
    │   └── events-catalog.md
    └── runbooks/
        └── local-development.md
```

> A árvore representa a estrutura-alvo. Os diretórios e projetos serão
> criados por etapas; não é necessário gerar todos de uma vez.

## 4. Responsabilidade dos microsserviços

### Order Service

Responsável pelo ciclo de vida dos pedidos.

-   Receber e validar solicitações de criação de pedido.
-   Registrar pedidos e seus itens.
-   Controlar estados do pedido, como `Pending`, `Confirmed` e
    `Cancelled`.
-   Publicar eventos de integração relacionados ao pedido.
-   Reagir aos resultados de estoque e pagamento.

### Inventory Service

Responsável pelo catálogo operacional e disponibilidade de estoque.

-   Manter produtos e quantidades disponíveis.
-   Reservar itens para um pedido.
-   Rejeitar reservas sem disponibilidade.
-   Liberar reservas quando houver compensação.
-   Publicar eventos de reserva e liberação.

### Payment Service

Responsável pelo processamento de pagamentos simulado.

-   Receber solicitações de pagamento.
-   Registrar tentativas e resultados.
-   Publicar aprovação ou rejeição.
-   Permitir simular falhas para exercitar o fluxo distribuído.

### Shipping Service

Responsável pela preparação e acompanhamento da entrega.

-   Receber pedidos confirmados.
-   Criar registros de envio.
-   Atualizar estados da entrega.
-   Publicar eventos de envio.

### Notification Service

Responsável por reagir aos eventos relevantes e registrar notificações.

-   Consumir eventos de pedido, pagamento e entrega.
-   Registrar notificações enviadas ou pendentes.
-   Simular envio de e-mail ou mensagem, sem depender inicialmente de um
    provedor externo.

### API Gateway

Responsável por oferecer um ponto de entrada HTTP para os clientes.

-   Encaminhar requisições aos serviços.
-   Centralizar configurações de roteamento.
-   Não concentrar regras de negócio dos microsserviços.

## 5. Organização interna de cada serviço

Cada microsserviço seguirá inicialmente a seguinte separação:

``` text
Order/
├── Order.API/
├── Order.Application/
├── Order.Domain/
└── Order.Infrastructure/
```

  -----------------------------------------------------------------------
  Projeto                             Responsabilidade
  ----------------------------------- -----------------------------------
  `.API`                              Endpoints HTTP, configuração,
                                      autenticação futura e composição da
                                      aplicação

  `.Application`                      Casos de uso, orquestração, DTOs e
                                      abstrações necessárias aos casos de
                                      uso

  `.Domain`                           Entidades, objetos de valor, regras
                                      e eventos de domínio

  `.Infrastructure`                   EF Core, repositórios, integração
                                      RabbitMQ e implementações técnicas
  -----------------------------------------------------------------------

Direção de dependências pretendida:

-   `Domain` não depende dos demais projetos.
-   `Application` depende de `Domain`.
-   `Infrastructure` implementa abstrações definidas nas camadas
    internas.
-   `API` é o ponto de composição e conecta as implementações às
    abstrações.

A estrutura deve permanecer pragmática: não criar abstrações ou projetos
adicionais sem uma necessidade concreta.

## 6. Bancos de dados e isolamento

Cada microsserviço será proprietário de seus dados. No ambiente local,
os bancos podem estar hospedados na mesma instância PostgreSQL, mas cada
serviço terá seu próprio banco ou schema isolado e suas próprias
credenciais/permissões quando viável.

Nenhum serviço deve consultar diretamente as tabelas de outro serviço. A
integração entre contextos ocorrerá por APIs ou mensagens/eventos
publicados.

## 7. Estratégia de mensageria

A primeira implementação utilizará `RabbitMQ.Client` diretamente para
compreender os conceitos do broker.

Tópicos a implementar progressivamente:

-   Exchanges e bindings.
-   Queues duráveis.
-   Routing keys.
-   Publicação e consumo de mensagens.
-   ACK, NACK e rejeição.
-   Publisher confirms.
-   Prefetch e controle de concorrência.
-   Retry e Dead Letter Exchange (DLX).
-   Idempotência dos consumidores.
-   Versionamento de contratos.
-   Transactional Outbox e Inbox, quando aplicáveis.

### Primeiros eventos de integração

Os nomes abaixo são propostas iniciais; os contratos serão definidos e
documentados antes da implementação.

  Evento                Publicador   Consumidores esperados
  --------------------- ------------ ----------------------------------
  `OrderCreated`        Order        Inventory
  `StockReserved`       Inventory    Order / Payment
  `StockRejected`       Inventory    Order
  `PaymentApproved`     Payment      Order / Shipping / Notification
  `PaymentRejected`     Payment      Order / Inventory / Notification
  `StockReleased`       Inventory    Order
  `ShipmentCreated`     Shipping     Notification
  `ShipmentDelivered`   Shipping     Notification

Eventos representam fatos que ocorreram. Comandos representam
solicitações para que outro componente execute uma ação. Essa distinção
será respeitada no desenho das mensagens.

## 8. Fluxo principal de negócio

1.  O cliente solicita a criação de um pedido pela API.
2.  Order Service valida e persiste o pedido como pendente.
3.  Order Service publica `OrderCreated`.
4.  Inventory Service consome o evento e tenta reservar os itens.
5.  Inventory Service publica `StockReserved` ou `StockRejected`.
6.  Se o estoque for reservado, o fluxo solicita o processamento do
    pagamento.
7.  Payment Service processa o pagamento simulado e publica o resultado.
8.  Order Service atualiza o estado do pedido.
9.  Se o pagamento for rejeitado, o fluxo solicita a liberação do
    estoque.
10. Após a confirmação do pagamento, Shipping Service cria a entrega.
11. Notification Service reage aos eventos relevantes.

O fluxo será implementado incrementalmente. A coordenação distribuída e
as ações compensatórias serão formalizadas ao estudar Saga Pattern.

## 9. Qualidade e confiabilidade

O projeto deverá evoluir para demonstrar:

-   Testes unitários das regras de domínio.
-   Testes de integração com banco e RabbitMQ.
-   Testes de fluxo ponta a ponta.
-   Idempotência para lidar com entregas duplicadas.
-   Tratamento de mensagens inválidas.
-   Retry com política controlada e DLQ.
-   Outbox para reduzir o risco de inconsistência entre gravação no
    banco e publicação de eventos.
-   Logs estruturados e correlação entre requisições e mensagens.
-   Métricas e tracing distribuído com OpenTelemetry.
-   Health checks dos serviços e dependências.

Não será assumida entrega exatamente uma vez de ponta a ponta. O desenho
deverá considerar entregas duplicadas e consumidores idempotentes.

## 10. Fases de implementação

1.  **Fundação:** solução, convenções, Docker Compose, PostgreSQL e
    RabbitMQ.
2.  **Order Service:** domínio, casos de uso, API, persistência e
    testes.
3.  **Inventory Service:** produtos, disponibilidade e reserva.
4.  **RabbitMQ básico:** primeiro fluxo de publicação e consumo entre
    Order e Inventory.
5.  **Payment Service:** processamento simulado e resultado assíncrono.
6.  **Shipping e Notification:** conclusão do fluxo principal.
7.  **Confiabilidade:** ACK/NACK, confirms, retry, DLQ e idempotência.
8.  **Consistência distribuída:** Outbox, Inbox e Saga com compensações.
9.  **Gateway e observabilidade:** YARP, logs, métricas, tracing e
    health checks.
10. **Portfólio:** documentação, diagramas, testes e instruções
    reproduzíveis.

## 11. Padrões para o GitHub

-   Commits pequenos e com mensagens claras.
-   Código e nomes técnicos em inglês.
-   README principal em inglês, podendo ter uma versão em português.
-   Diagramas de arquitetura e sequência.
-   ADRs para decisões arquiteturais relevantes.
-   Exemplos de mensagens e contratos documentados.
-   Instruções para executar a infraestrutura e os serviços localmente.
-   Nenhuma senha, token ou segredo versionado.

## 12. Fora do escopo inicial

Para manter o foco, a primeira versão não terá:

-   Front-end.
-   Integração com gateway de pagamento real.
-   Integração com transportadora real.
-   Kubernetes.
-   Kafka.
-   MassTransit como dependência inicial.

Esses itens poderão ser avaliados em etapas futuras, depois que a
implementação fundamental com RabbitMQ estiver funcionando e bem
compreendida.
