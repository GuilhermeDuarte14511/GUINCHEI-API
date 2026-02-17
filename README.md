# Guinchei API (.NET 8)

API V1 do app Guinchei (rider/driver/admin) com arquitetura DDD + Clean Architecture, Postgres + PostGIS, EF Core + Dapper, JWT, Scalar/OpenAPI, SignalR, Serilog, OpenTelemetry e worker de dispatch.

## Stack

- .NET 8
- ASP.NET Core Web API com Controllers
- PostgreSQL 15 + PostGIS
- EF Core 8 (migrations + repositories)
- Dapper (queries geoespaciais + dispatch concorrente)
- NetTopologySuite (geography Point,4326)
- FluentValidation
- Serilog
- OpenTelemetry (tracing + metrics)
- SignalR (tempo real)
- JWT com roles/policies (`Rider`, `Driver`, `Admin`)
- xUnit + FluentAssertions

## Estrutura

```text
src/
  Guinchei.Api/
  Guinchei.Application/
  Guinchei.Domain/
  Guinchei.Infrastructure/
  Guinchei.Worker/
tests/
  Guinchei.Domain.Tests/
  Guinchei.Application.Tests/
  Guinchei.Integration.Tests/
```

## Arquitetura

- `Domain`: entidades, VOs, eventos e invariantes (`Ride` como aggregate root).
- `Application`: use cases, interfaces, validators e serviços de pricing/dispatch.
- `Infrastructure`: EF Core + Dapper + implementações de repositório/queries + seed/migrations.
- `Api`: controllers finos, autenticação, policies, Scalar/OpenAPI, middlewares.
- `Worker`: retries/timeout de dispatch e expiração de corrida.

## Unit of Work e transações

- `IUnitOfWork` abstrai o commit da unidade de trabalho da request/use case.
- `EfUnitOfWork` usa transação explícita no `SaveChangesAsync` (`BeginTransactionAsync` + `Commit` + `Rollback`).
- Se já existir transação ativa, o `EfUnitOfWork` apenas delega para `DbContext.SaveChangesAsync`.
- Repositórios com SQL atômico via Dapper (ex.: `TryAcceptRideAsync`) continuam gerindo sua própria transação local.

## Modelo Identity/Perfis

- `Account` (Identity): identidade de login/autenticação (nome, telefone, email, status).
- `Rider` (domínio de cliente): perfil do solicitante de corrida, separado de autenticação.
- `Driver` (domínio de motorista): perfil operacional (approval status, online, raio, rating).

Essa separação evita entidade genérica de usuário misturando domínios e permite políticas distintas por contexto.

## Requisitos

- .NET SDK 8+
- Docker + Docker Compose (para stack completa)

## Rodando local (sem Docker)

1. Suba um PostgreSQL com PostGIS e ajuste `ConnectionStrings:DefaultConnection` em `src/Guinchei.Api/appsettings.Development.json` e `src/Guinchei.Worker/appsettings.Development.json`.
2. Build:

```bash
dotnet build Guinchei.slnx
```

3. Testes:

```bash
dotnet test Guinchei.slnx
```

Obs.: o teste de concorrência de `TryAcceptRideAsync` usa Testcontainers (PostGIS). Se Docker não estiver disponível no host, ele não executa a parte de container.

4. API:

```bash
dotnet run --project src/Guinchei.Api/Guinchei.Api.csproj
```

5. Worker:

```bash
dotnet run --project src/Guinchei.Worker/Guinchei.Worker.csproj
```

Docs (Scalar): `http://localhost:8080/docs` (quando API rodar na porta 8080).

Hub de tempo real: `ws://localhost:8080/hubs/ride` (ou `http://localhost:8080/hubs/ride` para negociação).

## Rodando com Docker Compose

```bash
docker compose up -d --build
```

Serviços:

- Postgres/PostGIS: `localhost:5432`
- API: `http://localhost:8080`
- Worker: em background

A API e o Worker aplicam migrations automaticamente no startup (com retry).

## Migrations

Tool local já configurada em `dotnet-tools.json`.

Criar migration nova:

```bash
dotnet ef migrations add NomeDaMigration \
  --project src/Guinchei.Infrastructure/Guinchei.Infrastructure.csproj \
  --startup-project src/Guinchei.Api/Guinchei.Api.csproj \
  --output-dir Persistence/Migrations
```

Aplicar manualmente:

```bash
dotnet ef database update \
  --project src/Guinchei.Infrastructure/Guinchei.Infrastructure.csproj \
  --startup-project src/Guinchei.Api/Guinchei.Api.csproj
```

## Seed inicial

Inclui:

- Região default: `SP_CAPITAL`
- Tow service types: `LEVE`, `SUV`, `PESADO`, `MOTO`, `MUNCK`
- Fuel price diesel S10 ativo
- Pricing rules fuel-based por tipo
- Modifiers: `NIGHT` (+15%), `WEEKEND` (+10%)
- Contas seed:
  - Rider: `+5511999990001`
  - Driver 1: `+5511999990002`
  - Driver 2: `+5511999990003`
  - Admin: `+5511999990004`
- Perfis seed:
  - `riders`: conta rider já criada
  - `drivers`: driver 1 e driver 2 já criados e aprovados (`approval_status = Approved`)

## Driver: criação e aprovação

Na V1 deste repositório, o caminho padrão é via endpoint:

1. `POST /api/accounts/drivers` para criar conta/perfil de driver (inicia como `Pending`)
2. `POST /api/admin/drivers/{accountId}/approval` com token de admin para `Approved` ou `Rejected`

Ainda existe seed com drivers aprovados para facilitar smoke local.

## Admin endpoints mínimos (V1)

Todos protegidos por policy `AdminOnly`:

- `POST /api/admin/drivers/{accountId}/approval`
- `GET|POST|PUT|DELETE /api/admin/pricing/rules`
- `GET|POST|PUT|DELETE /api/admin/pricing/modifiers`
- `GET|PUT /api/admin/pricing/fuel-prices`
- `GET /api/admin/rides/active`
- `GET /api/admin/rides/{rideId}`

Exemplo atualização de diesel por região:

```bash
curl -X PUT http://localhost:8080/api/admin/pricing/fuel-prices \
  -H "Authorization: Bearer <ADMIN_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "regionId":"11111111-1111-1111-1111-111111111111",
    "fuelType":"DieselS10",
    "priceCentsPerLiter":648
  }'
```

## Tempo real com SignalR

- Hub: `GET/WS /hubs/ride` (JWT obrigatório).
- Claim de autenticação: `sub = accountId`.
- Grupos:
  - `ride:{rideId}`: atualizações da corrida.
  - `driver:{driverAccountId}`: ofertas para motorista.
  - `rider:{riderAccountId}`: notificações gerais do rider.

### Eventos emitidos

- `RideCreated`
  - Destino: `rider:{riderAccountId}` e `ride:{rideId}`
  - Payload: `rideId`, `riderAccountId`, `status`, `estimatedDistanceKm`, `estimatedDurationMinutes`, `estimatedPriceCents`, `pricingVersion`, `occurredAt`
- `RideOffered`
  - Destino: `driver:{driverAccountId}`
  - Payload: `rideId`, `dispatchId`, `attemptNumber`, `radiusMeters`, `riderAccountId`, `driverAccountId`, `distanceMeters`, `estimatedPriceCents`, `expiresAt`, `origin`, `destination`, `occurredAt`
- `RideAccepted`
  - Destino: `ride:{rideId}`, `rider:{riderAccountId}`, `driver:{driverAccountId}`
  - Payload: `rideId`, `riderAccountId`, `driverAccountId`, `status`, `acceptedAt`, `occurredAt`
- `RideStatusChanged`
  - Destino: `ride:{rideId}` e perfis da corrida
  - Payload: `rideId`, `riderAccountId`, `driverAccountId`, `status`, `reason`, `finalPriceCents`, `occurredAt`
- `RideCanceled`
  - Destino: `ride:{rideId}` e perfis da corrida
  - Payload: `rideId`, `riderAccountId`, `driverAccountId`, `canceledByAccountId`, `reason`, `status`, `canceledAt`, `occurredAt`
- `RideExpired`
  - Destino: `ride:{rideId}` e `rider:{riderAccountId}`
  - Payload: `rideId`, `riderAccountId`, `reason`, `status`, `expiredAt`, `occurredAt`

### Teste manual do hub

1. Instale a dependência do cliente de exemplo:

```bash
npm init -y
npm install @microsoft/signalr
```

2. Gere tokens (`/api/auth/token`) para rider e driver.

3. Rode dois terminais com o cliente:

```bash
node scripts/signalr-client.js <RIDER_TOKEN> <RIDE_ID> rider
```

```bash
node scripts/signalr-client.js <DRIVER_TOKEN> <RIDE_ID> driver
```

4. Crie a corrida via `POST /api/rides`, aceite via `POST /api/rides/{id}/accept` e acompanhe os eventos em tempo real no console.

## Push fallback (FCM)

- Contrato de notificacao: `INotificationService` (Application).
- Implementacoes:
  - `MockNotificationService` (desenvolvimento, apenas log).
  - `FcmNotificationService` (Infrastructure, `HttpClient` + tabela `devices`).
- Estrategia:
  - `RideOffered`: se `driver:{driverId}` conectado no SignalR -> envia realtime; se nao conectado -> envia push `type=ride_offer`.
  - `RideAccepted`, `RideCanceled`, `RideExpired`: push para rider quando estiver offline no SignalR.
  - Eventos publicados no processo do Worker tambem disparam push via handler dedicado.

### Configuracao (Mock em DEV)

`appsettings.Development.json`:

```json
"Notifications": {
  "UseMock": true,
  "Fcm": {
    "Enabled": false
  }
}
```

### Configuracao FCM com Server Key (legacy)

Via variaveis de ambiente:

```bash
Notifications__UseMock=false
Notifications__Fcm__Enabled=true
Notifications__Fcm__Endpoint=https://fcm.googleapis.com/fcm/send
Notifications__Fcm__ServerKey=<FCM_SERVER_KEY>
```

### Configuracao FCM com Service Account (HTTP v1)

Via variaveis de ambiente:

```bash
Notifications__UseMock=false
Notifications__Fcm__Enabled=true
Notifications__Fcm__ProjectId=<GCP_PROJECT_ID>
Notifications__Fcm__ServiceAccountJsonPath=<CAMINHO_JSON_SERVICE_ACCOUNT>
Notifications__Fcm__Endpoint=
```

Se `ServiceAccountJsonPath` estiver configurado, o servico usa autenticacao `Bearer` e endpoint v1 (`/v1/projects/{projectId}/messages:send`).

### Payload minimo de oferta

Data enviada em `ride_offer`:

- `type=ride_offer`
- `rideId`
- `expiresAt`
- `origin`
- `destination`

### Como testar com Mock

1. Garanta `Notifications:UseMock=true`.
2. Suba API/Worker.
3. Crie uma corrida e acompanhe os logs:
   - se motorista conectado no SignalR: evento realtime.
   - se desconectado: log `Mock notification dispatched`.

## Pricing fechado (V1)

- No `CreateRide`, o sistema persiste snapshot de preço: `pricing_version`, `pricing_breakdown` e `estimated_price_cents`.
- Esse snapshot não é recalculado depois.
- Regra padrão V1: `final_price_cents = estimated_price_cents` quando a corrida é finalizada sem valor explícito.
- Alterações de `pricing_rules` e `fuel_prices` são versionadas (nova versão ativa e anterior desativada).

## Pagamentos offline (V1)

- O pagamento e sempre offline, combinado entre rider e driver (sem gateway online).
- Registro profissional em `ride_payments` com:
  - `method`: `cash`, `pix`, `card_external`, `other`
  - `amount_cents`
  - `status`: `declared`, `confirmed`, `disputed` (V1 usa principalmente `declared` e `confirmed`)
  - `notes` e `evidence_json` (opcional)
  - `created_at`, `updated_at`, `confirmed_at`
- Regras:
  - pagamento so pode ser registrado quando a corrida estiver `Finished`
  - apenas participantes da corrida (rider/driver) podem registrar e consultar
  - confirmacao e feita pelo rider (`POST /api/rides/{id}/payment/confirm`)

## Fluxo cURL (V1)

### 0. Criar conta Rider (público)

```bash
curl -X POST http://localhost:8080/api/accounts/riders \
  -H "Content-Type: application/json" \
  -d '{
    "fullName": "Rider Novo",
    "phone": "+5511999990010",
    "email": "rider.novo@teste.local",
    "defaultRegionId": "11111111-1111-1111-1111-111111111111"
  }'
```

### 0.1 Criar conta Driver (público, status inicial Pending)

```bash
curl -X POST http://localhost:8080/api/accounts/drivers \
  -H "Content-Type: application/json" \
  -d '{
    "fullName": "Driver Novo",
    "phone": "+5511999990011",
    "email": "driver.novo@teste.local",
    "serviceRadiusKm": 12,
    "vehicle": {
      "towServiceTypeId": "22222222-2222-2222-2222-222222222221",
      "plate": "AAA1B23",
      "model": "Iveco Daily",
      "isPrimary": true
    },
    "initialLatitude": -23.55052,
    "initialLongitude": -46.633308
  }'
```

### 0.2 Aprovar driver (admin)

```bash
curl -X POST http://localhost:8080/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"phone":"+5511999990004","role":"Admin"}'
```

```bash
curl -X POST http://localhost:8080/api/admin/drivers/<DRIVER_ACCOUNT_ID>/approval \
  -H "Authorization: Bearer <ADMIN_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"approvalStatus":"Approved"}'
```

### 1. Token Rider

```bash
curl -X POST http://localhost:8080/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"phone":"+5511999990001","role":"Rider"}'
```

### 2. Estimativa

```bash
curl -X POST http://localhost:8080/api/rides/estimate \
  -H "Content-Type: application/json" \
  -d '{
    "originLatitude": -23.55052,
    "originLongitude": -46.633308,
    "destinationLatitude": -23.56288,
    "destinationLongitude": -46.65432,
    "serviceTypeCode": "LEVE",
    "regionCode": "SP_CAPITAL",
    "surgeMultiplier": 1.0,
    "modifierCodes": ["NIGHT"]
  }'
```

### 3. Criar corrida

```bash
curl -X POST http://localhost:8080/api/rides \
  -H "Authorization: Bearer <RIDER_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "originLatitude": -23.55052,
    "originLongitude": -46.633308,
    "destinationLatitude": -23.56288,
    "destinationLongitude": -46.65432,
    "serviceTypeCode": "LEVE",
    "regionCode": "SP_CAPITAL",
    "surgeMultiplier": 1.0,
    "modifierCodes": ["NIGHT"]
  }'
```

### 4. Token Driver

```bash
curl -X POST http://localhost:8080/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"phone":"+5511999990002","role":"Driver"}'
```

### 5. Aceitar corrida (ou recusar)

```bash
curl -X POST http://localhost:8080/api/rides/<RIDE_ID>/accept \
  -H "Authorization: Bearer <DRIVER_TOKEN>"
```

```bash
curl -X POST http://localhost:8080/api/rides/<RIDE_ID>/decline \
  -H "Authorization: Bearer <DRIVER_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"reason":"fora da area de acesso"}'
```

### 6. Atualizar status

```bash
curl -X POST http://localhost:8080/api/rides/<RIDE_ID>/status \
  -H "Authorization: Bearer <DRIVER_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"status":"OnTheWay"}'
```

(Repita para `Arrived`, `InService`, `Finished`.)

### 7. Registrar pagamento

```bash
curl -X POST http://localhost:8080/api/rides/<RIDE_ID>/payment \
  -H "Authorization: Bearer <DRIVER_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "method":"pix",
    "amountCents":78000,
    "notes":"Pagamento PIX combinado no local",
    "evidenceUrls":["https://cdn.guinchei.local/evidencias/recibo-ride-123.jpg"]
  }'
```

### 7.1 Confirmar pagamento (rider)

```bash
curl -X POST http://localhost:8080/api/rides/<RIDE_ID>/payment/confirm \
  -H "Authorization: Bearer <RIDER_TOKEN>"
```

### 7.2 Consultar pagamento

```bash
curl -X GET http://localhost:8080/api/rides/<RIDE_ID>/payment \
  -H "Authorization: Bearer <RIDER_TOKEN>"
```

### 8. Rating

```bash
curl -X POST http://localhost:8080/api/rides/<RIDE_ID>/rating \
  -H "Authorization: Bearer <RIDER_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"toAccountId":"33333333-3333-3333-3333-333333333332","score":5,"comment":"Excelente"}'
```

## Dispatch worker

- Poll configurável (`Dispatch:WorkerPollSeconds`)
- Procura rides em `AwaitingDriverAccept` com timeout por tentativa (backoff)
- Marca targets pendentes como timeout
- Cria nova tentativa com raio crescente (`5km -> 8km -> 12km` por padrão)
- Não reenvia para motoristas já notificados na mesma corrida
- Expira ride após `MaxAttempts` ou após timeout total (`Dispatch:MaxRideAwaitingSeconds`)
- Idempotência de dispatch:
  - `ride_dispatches` protegido por índice único (`ride_id`, `attempt_number`)
  - `ride_dispatch_targets` protegido por índice único global (`ride_id`, `driver_account_id`)
  - inserção de targets no repositório filtra duplicatas já persistidas e locais no mesmo contexto

## Observabilidade

- Correlation id em todas as requests (`X-Correlation-Id`)
- Serilog com contexto estruturado (ex.: `RideId`, `DriverAccountId`, `RiderAccountId`, `AccountId`, `CorrelationId`)
- Audit logs estruturados para acoes criticas:
  - `ride_created`
  - `ride_accepted`
  - `ride_canceled`
  - `driver_approval_updated`
- OpenTelemetry trace + métricas com exporter de console
- Counters de negócio:
  - `rides.created`
  - `rides.accepted`
  - `rides.expired`

## Rate limiting

- `POST /api/drivers/location`: `1` request a cada `5s` por driver
- `POST /api/rides`: `3` requests por minuto por rider

Configuracao em `src/Guinchei.Api/appsettings.json`:

```json
"RateLimiting": {
  "DriverLocation": {
    "PermitLimit": 1,
    "WindowSeconds": 5
  },
  "RiderCreateRide": {
    "PermitLimit": 3,
    "WindowSeconds": 60
  }
}
```

## Seguranca operacional

- Policy `DriverOnly`: exige role `Driver` e perfil de driver com `ApprovalStatus = Approved`.
- Policy `RiderOnly`: exige role `Rider` e garante perfil `riders` (auto-criacao quando conta ativa e perfil ausente).
- Protecoes de fluxo:
  - driver offline nao pode aceitar corrida (`POST /api/rides/{id}/accept`)
  - update de status so pode ser feito pelo driver atribuido na corrida (`POST /api/rides/{id}/status`)

## Decisões V1 (assumidas)

- Auth simplificado por telefone + role (sem OTP/senha).
- Roteamento V1 sem provedor externo: Haversine * 1.25 e 35 km/h.
- Modifiers aplicados apenas quando enviados no request.
- Pagamento V1 e offline com registro interno auditavel (sem gateway externo).
- Fallback de notificacao: SignalR prioritario, push para contas offline.
- Event bus interno é in-memory (escopo do processo). Para fan-out distribuído entre API e Worker em processos separados, a evolução natural é broker/outbox.
- Para criar corrida com segurança em retries, mantenha chamadas idempotentes no cliente (mesmo request lógico não deve ser disparado em paralelo sem controle).

## Próximas evoluções

- Integração de roteamento real (Google/OSRM/Mapbox).
- Motor de surge dinâmico por demanda/região.
- Integração de pagamento real (PIX/adquirente).
- Event bus distribuído (ex.: RabbitMQ/Kafka + outbox) para realtime cross-processo.


