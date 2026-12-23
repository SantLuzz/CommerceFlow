# CommerceFlow

Plataforma distribuída de e-commerce em .NET 10 com microsserviços, Clean Architecture e EDA usando RabbitMQ, PostgreSQL isolado por serviço, Outbox/Inbox, Saga e YARP.

## Infraestrutura local

Os serviços de apoio são executados via Docker Compose:

| Serviço | Imagem | Porta(s) | Descrição |
| --- | --- | --- | --- |
| `rabbitmq` | `rabbitmq:4-management` | `5672` (AMQP), `15672` (Management UI) | Broker de mensageria |
| `order-db` | `postgres:17` | `5433:5432` | Banco PostgreSQL isolado do serviço de pedidos |
| `inventory-db` | `postgres:17` | `5434:5432` | Banco PostgreSQL isolado do serviço de estoque |

## Pré-requisitos

- [Docker](https://www.docker.com/) com Docker Compose
- [.NET 10 SDK](https://dotnet.microsoft.com/) (para o desenvolvimento dos serviços)

## Como executar

1. Copie o arquivo de exemplo de variáveis de ambiente:

   ```bash
   cp deploy/.env.example deploy/.env
   ```

   No PowerShell:

   ```powershell
   Copy-Item deploy/.env.example deploy/.env
   ```

2. Ajuste as credenciais no arquivo `deploy/.env` conforme necessário.

3. Suba a infraestrutura local:

   ```bash
   docker compose -f deploy/docker-compose.yml up -d
   ```

4. Confira se os containers estão em execução:

   ```bash
   docker compose -f deploy/docker-compose.yml ps
   ```

Para parar os containers (mantendo os dados nos volumes):

```bash
docker compose -f deploy/docker-compose.yml down
```

## Variáveis de ambiente

O arquivo `deploy/.env` não é versionado. Consulte [`deploy/.env.example`](deploy/.env.example) para a lista de variáveis necessárias (`RABBITMQ_DEFAULT_*`, `ORDER_DB_*` e `INVENTORY_DB_*`).

## Documentação

- [ADR-0001 — Arquitetura inicial do CommerceFlow](<docs/ADR001 - Arquitetura inicial.md>)
- [Estrutura do projeto](docs/CommerceFlow-Project-Structure.md)
