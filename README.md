# CommerceFlow

Projeto de estudo de e-commerce em .NET 10 com os serviços Order e Inventory
implementados em Clean Architecture e PostgreSQL isolado por serviço. A
arquitetura prevê integração assíncrona com RabbitMQ, Outbox, Inbox, Saga e
gateway YARP em fases posteriores.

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

Para a integração da fase 4, a seção `RabbitMq` dos `appsettings.json` de Order
e Inventory define o broker em `localhost:5672`, o usuário `commerceflow` e o
exchange `commerceflow.events`.

O Docker Compose usa `RABBITMQ_DEFAULT_PASS` de `deploy/.env` para configurar
a senha do broker. O `dotnet run` não carrega esse arquivo automaticamente.
Antes de iniciar as APIs, defina `RabbitMq__Password` no ambiente dos processos
com a mesma senha. Se alterar `RABBITMQ_DEFAULT_USER` no Compose, defina
`RabbitMq__UserName` no ambiente das APIs com o mesmo usuário.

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
    { "productId": "11111111-1111-4111-8111-111111111111", "quantity": 2, "unitPrice": 19.90 }
  ]
}
```

Veja também [`Order.API.http`](src/Services/Order/Order.API/Order.API.http).

O exemplo usa o ID de um produto de demonstração do Inventory. O Order ainda
aceita IDs de produto sem consultar o Inventory nem reservar estoque.

## Banco e migrations do Inventory

O Inventory usa PostgreSQL (`inventory-db`, porta local `5434`) e o schema
`public`. Ao iniciar, a `Inventory.API` cria o banco se ele estiver ausente e
aplica migrations pendentes com FluentMigrator. A conexão do perfil de
desenvolvimento aponta para `inventory_db` com usuário e senha `commerceflow`.
Para usar essa configuração, ajuste `INVENTORY_DB_PASSWORD=commerceflow` em
`deploy/.env` e mantenha o banco e o usuário do arquivo de exemplo.

```powershell
docker compose --env-file deploy/.env -f deploy/docker-compose.yml up -d inventory-db
dotnet run --project src/Services/Inventory/Inventory.API --launch-profile http
```

Se usar outras credenciais ou outro ambiente, configure a variável de ambiente
`ConnectionStrings__Inventory`. A API também aceita
`INVENTORY_DB_CONNECTION_STRING` quando `ConnectionStrings:Inventory` estiver
ausente. A conexão precisa permitir aplicar migrations e, se necessário, criar o
banco.

A migration inicial cadastra dois produtos de demonstração, ambos com zero
unidades reservadas.

| ID | SKU | Quantidade disponível inicial |
| --- | --- | --- |
| `11111111-1111-4111-8111-111111111111` | `DEMO-IN-STOCK` | 10 |
| `22222222-2222-4222-8222-222222222222` | `DEMO-OUT-OF-STOCK` | 0 |

## API de estoque

O perfil HTTP usa `http://localhost:5094`. Em Development, o Swagger UI fica
em `http://localhost:5094/swagger` e o documento OpenAPI em
`http://localhost:5094/openapi/v1.json`.

| Operação | Resposta de sucesso | Erros esperados |
| --- | --- | --- |
| `POST /products` com `sku`, `name` e `initialQuantity` | `201 Created` com o produto e o cabeçalho `Location` | `400` para dados inválidos, `409` para SKU duplicado |
| `GET /products` | `200 OK` com os produtos ordenados por SKU | |
| `GET /products/{id}` | `200 OK` com o produto | `400` para GUID vazio, `404` para produto inexistente |
| `POST /products/{id}/stock/increase` com `quantity` | `200 OK` com as quantidades atualizadas | `400` para dados inválidos, `404` para produto inexistente, `409` para conflito de concorrência ou estouro do saldo |

As respostas incluem `availableQuantity` e `reservedQuantity`. Reserva e
liberação de estoque são casos de uso internos da Application. As rotas de
Inventory operam sem autenticação e a API funciona sem RabbitMQ.

## Documentação

- [Guia do projeto e estado atual](docs/README.md)
- [ADR-0001 — Arquitetura inicial do CommerceFlow](<docs/ADR001 - Arquitetura inicial.md>)
- [Estrutura do projeto](docs/CommerceFlow-Project-Structure.md)
