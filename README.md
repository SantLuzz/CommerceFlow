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
   docker compose --env-file deploy/.env -f deploy/docker-compose.yml up -d
   ```

4. Confira se os containers estão em execução:

   ```bash
   docker compose --env-file deploy/.env -f deploy/docker-compose.yml ps
   ```

Para parar os containers (mantendo os dados nos volumes):

```bash
docker compose --env-file deploy/.env -f deploy/docker-compose.yml down
```

## Variáveis de ambiente

O arquivo `deploy/.env` não é versionado. Consulte [`deploy/.env.example`](deploy/.env.example) para a lista de variáveis necessárias (`RABBITMQ_DEFAULT_*`, `ORDER_DB_*` e `INVENTORY_DB_*`).

## Banco e migrations do Order

O Order usa sua própria instância PostgreSQL (`order-db`, porta local `5433`) e
o schema padrão `public`. As tabelas são versionadas por FluentMigrator e a
`Order.API` cria `order_db` se ele não existir e aplica as migrations pendentes
ao iniciar. A conexão local fica em
`src/Services/Order/Order.API/appsettings.Development.json`, com senha local
`commerceflow`. Use `ORDER_DB_PASSWORD=commerceflow` em `deploy/.env` antes de
executar a API:

```powershell
docker compose --env-file deploy/.env -f deploy/docker-compose.yml up -d order-db
dotnet run --project src/Services/Order/Order.API --launch-profile http
```

Em outros ambientes, configure `ConnectionStrings__Order` como variável de
ambiente. O usuário da conexão precisa poder criar o banco na instância
PostgreSQL. Se a conexão, a criação do banco ou a migration falhar, a API
interrompe a inicialização;
ela não cria tabelas por `EnsureCreated` ou migrations do EF Core.

## API de pedidos

Com `order-db` em execução, inicie a API com o comando acima. Em Development,
abra `http://localhost:5093/swagger` para testar as operações ou
`http://localhost:5093/openapi/v1.json` para consultar o documento OpenAPI.

| Operação | Resposta de sucesso | Erros esperados |
| --- | --- | --- |
| `POST /orders` | `201 Created`, corpo do pedido e cabeçalho `Location` | `400` com `ValidationProblem` e erros por campo |
| `GET /orders/{id}` | `200 OK` com o pedido | `400` para ID vazio; `404` para pedido inexistente |

Exemplo de criação:

```json
{
  "items": [
    { "productId": "11111111-1111-1111-1111-111111111111", "quantity": 2, "unitPrice": 19.90 }
  ]
}
```

Veja também [`Order.API.http`](src/Services/Order/Order.API/Order.API.http).

## Documentação

- [Guia do projeto e estado atual](docs/README.md)
- [ADR-0001 — Arquitetura inicial do CommerceFlow](<docs/ADR001 - Arquitetura inicial.md>)
- [Estrutura do projeto](docs/CommerceFlow-Project-Structure.md)
