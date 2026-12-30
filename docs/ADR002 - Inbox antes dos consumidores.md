# ADR-0002 — Inbox antes dos consumidores de Order e Inventory

- **Status:** Aceito
- **Data:** 2026-12-29
- **Altera:** [ADR-0001](<ADR001 - Arquitetura inicial.md>) quanto à fase da Inbox.

## Contexto

Uma falha após o commit local e antes do ACK pode levar o RabbitMQ a entregar
o mesmo evento novamente. O Inventory também pode receber eventos distintos de
criação para o mesmo pedido. Em ambos os casos, repetir a reserva alteraria
o saldo duas vezes.

## Decisão

Antecipar a Inbox de Order e Inventory para a fase 4. Cada serviço prepara
`public.processed_messages` no próprio banco antes de implementar o primeiro
consumidor. A chave primária é `event_id`. O índice em `order_id` permite
consultar o histórico de eventos distintos do pedido.

O Inventory também registra um único resultado por pedido em
`public.stock_reservations`, com chave primária `order_id`, estado `Reserved`
ou `Rejected`, motivo opcional e data de criação.

Os consumidores deverão gravar a mensagem e os efeitos locais na mesma
transação. No Inventory, isso inclui o resultado e as eventuais alterações
de saldo. A política de reentrega da fase 4 será a seguinte.

- Para um `EventId` já processado, enviar ACK sem repetir os efeitos nem
  republicar eventos.
- Para um novo `OrderCreated` com outro `EventId` e um `OrderId` já decidido,
  registrar o novo evento na Inbox, preservar o resultado original e enviar
  ACK após o commit, sem reservar novamente nem republicar o resultado.

## Consequências

Se o Inventory parar entre o commit e a publicação de `StockReserved` ou
`StockRejected`, a reentrega descartada pode deixar o Order sem resposta.
A Outbox transacional para cobrir essa janela continua prevista para a fase 8,
assim como a Saga.
