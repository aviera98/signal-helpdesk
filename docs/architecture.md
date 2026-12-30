# Arquitectura del Sistema — Signal Helpdesk

## 1. Visión General

**Signal Helpdesk** sigue una arquitectura **Clean / Modular Layered Monolith** preparada para entornos cloud containerizados. Esta decisión evita la complejidad accidental de microservicios prematuros, pero incorpora patrones empresariales reales: aislamiento multi-tenant, mensajería en tiempo real respaldada por Redis, workers asíncronos y telemetría OpenTelemetry.

```mermaid
flowchart LR
    subgraph Client["Frontend SPA (React 19 + TS)"]
        UI["UI & Views"]
        TQ["TanStack Query Cache"]
        SRClient["SignalR Client"]
    end

    subgraph Backend["ASP.NET Core 9 Backend"]
        API["REST API Controllers / Endpoints"]
        Hubs["SignalR Typed Hubs\n(TicketHub / NotificationHub)"]
        App["Application Layer\n(Use Cases, Validation, DTOs)"]
        Worker["SLA Monitor Worker\n(BackgroundService)"]
        Domain["Domain Layer\n(Entities, State Machine, SLA Rules)"]
    end

    subgraph Infra["Data & Observability"]
        PG[("PostgreSQL 17\nPrimary Store")]
        Redis[("Redis 7\nCache, Presence & SignalR Backplane")]
        OTLP["OpenTelemetry / Aspire Dashboard\nLogs, Traces & Metrics"]
    end

    UI --> TQ
    TQ <-->|"HTTPS / REST + JWT"| API
    SRClient <-->|"WebSockets + JWT"| Hubs
    SRClient -.->|"Update / Invalidate"| TQ

    API --> App
    Hubs --> App
    Worker --> App
    App --> Domain

    App --> PG
    App --> Redis
    Hubs <--> Redis
    Backend -.->|"OTLP"| OTLP
```

---

## 2. Capas del Backend

1. **`SignalHelpdesk.Domain`**
   - Entidades ricas (`Organization`, `User`, `OrganizationMember`, `Ticket`, `TicketComment`, `TicketActivity`, `SlaPolicy`, `Notification`).
   - Máquina de estados del ticket (transiciones válidas y reglas por rol).
   - Lógica pura de cálculo de vencimientos y estados de SLA (`OnTrack`, `AtRisk`, `Breached`, `Met`).
2. **`SignalHelpdesk.Application`**
   - **CQRS Ligero Propio (Sin dependencias externas de mediador):**
     - **Commands (`ICommand<T>`, `ICommandHandler<TCommand, T>`):** mutan estado usando el modelo rico de `Domain`, persisten cambios y despachan `IDomainEvent`.
     - **Queries (`IQuery<T>`, `IQueryHandler<TQuery, T>`):** lecturas optimizadas (`AsNoTracking` proyectando directo a DTOs en PostgreSQL o leyendo desde Redis).
     - **Pipeline por Decorators en DI:** cada handler es envuelto automáticamente por decoradores de validación (`FluentValidation`) y observabilidad (`Logging` / `OpenTelemetry Activity`).
     - **Domain Events (`IDomainEventDispatcher`, `IDomainEventHandler<T>`):** desacoplan notificaciones de SignalR, creación de alertas e invalidación de caché Redis de la transacción principal de negocio.
   - Organizado por *Feature Folders* (`Features/Tickets/CreateTicket/`, `Features/System/GetSystemStatus/`).
   - Abstracciones (`ITenantContext`, `ICurrentUser`, `ITicketRealtimeNotifier`, `IPresenceTracker`, `ICacheService`).
3. **`SignalHelpdesk.Infrastructure`**
   - `AppDbContext` con **EF Core 9 + Npgsql (PostgreSQL)**, configuraciones Fluent API, índices compuestos por `OrganizationId` y **Global Query Filters**.
   - Integración con **Redis** (`StackExchange.Redis`): caché distribuida, tracking de presencia en vivo con TTL y backplane de SignalR.
   - Autenticación JWT + generación/rotación de Refresh Tokens.
   - `SlaMonitorBackgroundService`: worker periódico que evalúa tickets activos próximos a vencer o vencidos.
4. **`SignalHelpdesk.Api`**
   - Controladores REST versionados (`/api/v1/...`) + OpenAPI/Swagger.
   - Hubs tipados de SignalR (`/hubs/helpdesk`).
   - Middlewares de `ExceptionHandling` (`ProblemDetails`), resolución de Tenant, Rate Limiting, CORS y Health Checks (`/health/live`, `/health/ready`).

---

## 3. Estrategia Multi-Tenant

Se utiliza el modelo **Shared Database, Shared Schema con `OrganizationId` discriminador** (el estándar más pragmático y rentable para SaaS B2B):

- El JWT incluye el claim `org_id` y el `role` activo del usuario dentro de esa organización.
- Un `TenantResolutionMiddleware` / `ITenantContext` extrae y valida `OrganizationId` por request y por conexión SignalR.
- Todas las consultas EF Core sobre entidades `ITenantEntity` aplican automáticamente `.Where(e => e.OrganizationId == _tenantContext.OrganizationId)`.
- Todos los índices principales en PostgreSQL comienzan por `OrganizationId` (ej. `(OrganizationId, Status, Priority)`, `(OrganizationId, TicketNumber)` único) garantizando rendimiento óptimo y aislamiento.

---

## 4. Diseño de Tiempo Real (SignalR + Redis)

El Hub principal (`/hubs/helpdesk`) organiza las conexiones en grupos seguros:

| Grupo SignalR | Suscriptores | Eventos emitidos |
| :--- | :--- | :--- |
| `org:{orgId}:staff` | `Owner`, `Admin`, `Agent` de la org | `TicketCreated`, `TicketUpdated`, `SlaWarning`, `SlaBreached`, `DashboardInvalidated` |
| `user:{userId}` | Sesiones activas de un usuario específico | `NotificationReceived`, `AssignedToTicket`, `TicketReplyReceived` |
| `org:{orgId}:ticket:{ticketId}` | Usuarios autorizados viendo un ticket concreto | `CommentAdded`, `TicketStatusChanged`, `PresenceUpdated`, `UserTyping` |

**Prevención de colisiones entre agentes (Agent Presence):**
Cuando un agente abre un ticket, el cliente invoca `JoinTicketRoom(ticketId)`. El backend registra la presencia en Redis con expiración automática (TTL renovado por heartbeat / desconexión) y notifica `PresenceUpdated` a la sala para mostrar avatares en vivo (*"Ana está viendo este ticket"* / *"Ana está escribiendo..."*).

---

## 5. Motor de SLA y Background Processing

Cada organización posee políticas `SlaPolicy` por prioridad (pre-cargadas con valores por defecto al crear la organización):

| Prioridad | Primera Respuesta (Default) | Resolución (Default) | Umbral `AtRisk` |
| :--- | :--- | :--- | :--- |
| `Critical` | 15 min | 2 horas | 75% del tiempo consumido |
| `High` | 1 hora | 8 horas | 80% del tiempo consumido |
| `Medium` | 4 horas | 24 horas | 80% del tiempo consumido |
| `Low` | 8 horas | 72 horas | 85% del tiempo consumido |

- Al crearse el ticket se calculan `FirstResponseDueAt` y `ResolutionDueAt`.
- Cuando un agente envía la primera respuesta pública, se sella `FirstRespondedAt` y se evalúa si cumplió el SLA.
- Cuando el ticket pasa a `WaitingOnCustomer`, el reloj de resolución puede pausarse (o registrarse) y al pasar a `Resolved` se sella `ResolvedAt`.
- `SlaMonitorBackgroundService` corre cada 60 segundos buscando tickets abiertos cuyo umbral haya cambiado a `AtRisk` o `Breached`, registra un evento en `TicketActivity`, crea notificaciones y emite alertas por SignalR al grupo `org:{orgId}:staff`.

---

## 6. Observabilidad y Despliegue Cloud

- **Local (`docker-compose.yml`):** Levanta PostgreSQL 17, Redis 7, `.NET Aspire Dashboard` (visor ligero de logs, trazas distribuidas y métricas OTLP sin requerir cuenta externa), API y Frontend.
- **Producción Cloud (Etapa 6 — pensado para costo $0 / Free Tiers):**
  - **Base de datos:** PostgreSQL serverless en **Neon** (o Supabase).
  - **Redis:** **Upstash** o Redis container/addon.
  - **Backend (.NET 9 + WebSockets):** **Render**, **Fly.io** o **Azure Container Apps** (todos soportan contenedores Docker con WebSockets para SignalR).
  - **Frontend:** **Vercel** o **Cloudflare Pages**.

---

## 7. Internacionalización (`i18n`) y Sistema Visual UI

- **UI Design System:** **Tailwind CSS + arquitectura `shadcn/ui` (Radix UI)** con tokens semánticos (`background`, `foreground`, `primary`, `muted`, `destructive`, `border`) y soporte nativo **Light / Dark / System**.
- **Arquitectura Multi-Idioma Extensible:**
  - Frontend utiliza `i18next` + `react-i18next` con catálogos desacoplados por idioma y namespace (`en`, `es`, `pt`, `zh-CN`), persistencia en `localStorage` y detección automática del navegador.
  - El cliente HTTP envía automáticamente `Accept-Language` en cada request.
  - Backend configura `RequestLocalizationMiddleware` (`en`, `es`, `pt`, `zh-CN`) y devuelve códigos de error semánticos en `ProblemDetails` para permitir mensajes localizados precisos en cualquier idioma futuro.
  - PostgreSQL 17 almacena todo contenido en `UTF-8` nativo, garantizando soporte completo para escritura y búsqueda en caracteres latinos y CJK (Chino Mandarín `zh-CN`).
