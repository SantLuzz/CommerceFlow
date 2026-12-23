# ADR-0001 — Arquitetura inicial do CommerceFlow

- **Status:** Aceito
- **Data:** 2026-12-23

## Contexto

O CommerceFlow é um projeto de estudo e portfólio para aplicar, na prática,
microsserviços e arquitetura orientada a eventos (EDA) com .NET, simulando o
fluxo de uma compra online: criação do pedido, reserva de estoque, pagamento,
expedição e notificação.

O objetivo principal é aprender os conceitos de forma separada e progressiva,
sem misturar tudo ao mesmo tempo. Por isso, as decisões iniciais priorizam
clareza e evolução em fases, mesmo que isso signifique deixar ferramentas
conhecidas de fora no começo.

Também existe uma restrição prática: o projeto é desenvolvido em uma máquina
com 8 GB de RAM. A arquitetura precisa permitir subir apenas os serviços e
bancos necessários para a fase atual, sem exigir todos os componentes rodando
ao mesmo tempo.

## Decisão

### Serviços

O sistema será dividido em cinco serviços de negócio independentes:

- **Order** — criação e ciclo de vida do pedido.
- **Inventory** — produtos, disponibilidade e reserva de estoque.
- **Payment** — processamento simulado do pagamento.
- **Shipping** — criação e acompanhamento da entrega.
- **Notification** — registro das notificações do fluxo.

Além deles, haverá um **API Gateway com YARP** como porta de entrada e
roteamento para os serviços, implementado somente na fase 9, quando os
serviços já estiverem funcionando.

Cada serviço seguirá Clean Architecture, com separação entre API, Application,
Domain e Infrastructure, e as dependências apontando para o domínio.

### Banco isolado por serviço

Cada serviço será dono dos próprios dados e terá seu PostgreSQL isolado.
Nenhum serviço acessará diretamente a tabela de outro serviço.

Quando um serviço precisar de uma informação de outro contexto, ele deverá
obtê-la por API, quando a resposta precisar ser imediata, ou por evento,
quando a colaboração for assíncrona.

### Comunicação orientada a eventos

A colaboração assíncrona entre os serviços será feita por eventos publicados
no RabbitMQ, usando `RabbitMQ.Client` diretamente, sem MassTransit no início.

A escolha pelo cliente direto é intencional: o objetivo é aprender na prática
exchange, fila, binding, routing key, publisher confirms, ACK manual, retry,
Dead Letter Queue e idempotência, sem uma abstração escondendo esses conceitos.

Os eventos iniciais do fluxo são:

- `OrderCreated`
- `StockReserved`
- `StockRejected`
- `PaymentApproved`
- `PaymentRejected`
- `StockReleased`
- `ShipmentCreated`
- `ShipmentDelivered`

A EDA é a espinha dorsal do fluxo inteiro, não apenas da notificação. O
serviço de Notification é somente um dos consumidores dos eventos.

### Evolução em fases

O projeto será construído em fases:

1. Fundação
2. Order
3. Inventory
4. RabbitMQ básico entre Order e Inventory
5. Payment
6. Shipping e Notification
7. Confiabilidade
8. Consistência distribuída com Outbox, Inbox e Saga
9. API Gateway e observabilidade
10. Portfólio
11. Kubernetes, como fase opcional posterior

As fases 1 a 3 não dependem de mensageria. A EDA entra de forma prática na
fase 4. Outbox, Inbox e Saga entram somente na fase 8, depois que o fluxo
básico estiver funcionando e os problemas de consistência estiverem claros.

### Fora do escopo inicial

Ficam fora do escopo inicial:

- Front-end
- Gateway de pagamento real
- Integração com transportadora real
- Kafka
- Kubernetes nas fases obrigatórias
- MassTransit
- CQRS
- Event Sourcing

Kafka, CQRS e Event Sourcing serão estudados em blocos separados, para não
misturar conceitos. Kubernetes poderá entrar depois, como fase 11 opcional,
com cluster local leve e apenas um ou dois serviços por vez.

## Alternativas consideradas

### Monolito modular

Seria mais simples de desenvolver e operar, mas não atenderia ao objetivo de
aprender independência entre serviços, banco por serviço, comunicação
assíncrona e consistência eventual.

### Banco de dados compartilhado

Facilitaria consultas e transações no início, mas criaria acoplamento entre
os serviços e transformaria o projeto em um monolito distribuído. Foi
rejeitado por contrariar o objetivo de estudo.

### MassTransit desde o início

Reduziria código repetitivo de mensageria e traria recursos prontos de retry
e Outbox. Porém, esconderia justamente os conceitos que o projeto quer
ensinar. Poderá ser avaliado depois que o uso direto do RabbitMQ estiver
dominado.

### Kafka desde o início

Kafka é adequado para log de eventos, streaming e reprocessamento histórico,
mas o fluxo inicial do CommerceFlow é de eventos de integração e distribuição
de trabalho entre serviços, cenário em que o RabbitMQ atende bem. Kafka fica
para projeto separado.

### Kubernetes desde o início

Adicionaria complexidade de orquestração antes de o fluxo de negócio existir
e pesaria na máquina de desenvolvimento. Fica como evolução opcional depois
que o projeto estiver funcionando com Docker Compose.

## Consequências

### Positivas

- Cada serviço pode evoluir e ser testado de forma independente.
- O limite de responsabilidade de cada contexto fica explícito.
- O aprendizado de mensageria acontece sem abstração escondendo os conceitos.
- Novos consumidores podem reagir aos eventos sem alterar o produtor.
- O projeto demonstra decisões reais de arquitetura, com trade-offs registrados.

### Negativas e custos aceitos

- Não existe transação única atravessando os serviços.
- A consistência entre serviços é eventual, com estados intermediários visíveis.
- Mensagens podem duplicar, atrasar ou chegar fora de ordem.
- Será necessário implementar idempotência, retry com limite, DLQ, Outbox,
  Inbox e compensações.
- Operar vários serviços e bancos é mais trabalhoso do que operar um monolito.
- Na máquina de desenvolvimento, será preciso subir somente os componentes
  da fase atual e derrubar os containers ao terminar.

## Revisão futura

Esta decisão deverá ser revisitada se:

- O uso direto do `RabbitMQ.Client` gerar repetição excessiva, justificando
  avaliar MassTransit em um novo ADR.
- Surgir necessidade real de replay histórico ou streaming, justificando
  avaliar Kafka em projeto ou ADR separado.
- O projeto passar a exigir orquestração, escala e rollout controlados,
  justificando a fase opcional de Kubernetes.
- Alguma fronteira entre serviços se mostrar errada na prática.

Decisões futuras relevantes devem ser registradas em novos ADRs, sem apagar
este registro histórico.
