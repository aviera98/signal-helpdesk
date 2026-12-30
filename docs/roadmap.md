# Plan de Desarrollo por Etapas (Living Roadmap) — Signal Helpdesk

> **Documento vivo:** Este archivo registra el plan maestro de implementación de **Signal Helpdesk** y se actualiza al iniciar y completar cada etapa.
> **Última actualización:** 2026-12-29 — Creación del repositorio y definiciones iniciales.

---

## Resumen de Progreso

| Etapa | Nombre | Estado | Progreso |
| :--- | :--- | :--- | :--- |
| **Etapa 0** | Definición, Arquitectura, Scaffolding, Docker & CI Base | Completada | 100% |
| **Etapa 1** | Identidad, Multi-Tenancy, Onboarding & RBAC | Completada | 100% |
| **Etapa 2** | Core Helpdesk: Tickets, Comentarios, Notas Internas & Auditoría | Completada | 100% |
| **Etapa 3** | Tiempo Real con SignalR + Redis (Chat, Presencia & Notificaciones) | Completada | 100% |
| **Etapa 4** | Motor de SLA, Background Workers & Dashboard con Caché Redis | Completada | 100% |
| **Etapa 5** | Observabilidad (OpenTelemetry), Modo Demo 1-Click & Playwright E2E | Completada | 100% |
| **Etapa 6** | Despliegue Cloud ("Producción Real") & Pulido Final de Portfolio | Completada | 100% |

---

## Detalle de Etapas y Entregables

### Etapa 0 — Definición, Arquitectura, Scaffolding, Docker & CI Base
**Objetivo:** Dejar la base del monorepo compilando, contenedorizada y verificada automáticamente en GitHub Actions desde el primer día.

- [x] Crear repositorio `aviera98/signal-helpdesk` con licencia MIT, descripción y topics.
- [x] Definir contexto de ingeniería (`PROJECT_CONTEXT.md`), arquitectura (`docs/architecture.md`), modelo de dominio (`docs/domain-model.md`) y este roadmap.
- [x] Validar decisiones iniciales de stack y alcance con el autor (PostgreSQL 17, Custom CQRS `B2` sin MediatR, Tailwind + `shadcn/ui` Dark/Light, `i18n` extensible `en`/`es`/`pt`/`zh-CN`).
- [x] Crear solución .NET 9 (`SignalHelpdesk.sln`) con capas `Domain`, `Application` (CQRS puro `B2` + Decorators + Domain Events), `Infrastructure`, `Api` y proyectos de test (`UnitTests`, `IntegrationTests`).
- [x] Crear proyecto Frontend (`React 19 + TypeScript + Vite + Tailwind CSS v4 + shadcn/ui Dark/Light + i18n extensible en/es/pt/zh-CN + ESLint + Prettier + Vitest`).
- [x] Configurar `docker-compose.yml` con PostgreSQL 17, Redis 7, .NET Aspire Dashboard (OTLP), Backend y Frontend + Health Checks (`/health/live`, `/health/ready`).
- [x] Configurar workflow de GitHub Actions CI (`ci.yml`) ejecutando build, lint, typecheck y tests en cada push/PR.

**Criterio de cierre (Definition of Done):** `docker compose up --build` levanta todos los servicios saludables y el pipeline de CI pasa en verde.

---

### Etapa 1 — Identidad, Multi-Tenancy, Onboarding & RBAC
**Objetivo:** Implementar aislamiento multi-tenant estricto por organización y autenticación segura con roles.

- [x] Modelar `Organization`, `User`, `OrganizationMember` (`Owner`, `Admin`, `Agent`, `Requester`) y `RefreshToken`.
- [x] Configurar `AppDbContext` (EF Core 9 + PostgreSQL), migración inicial (`InitialIdentityAndMultiTenancy`) y **Global Query Filters** fail-closed por `OrganizationId`.
- [x] Implementar onboarding de organización (`POST /api/v1/auth/register-organization`), login JWT, rotación de Refresh Tokens con detección de reutilización, logout y `/api/v1/auth/me`.
- [x] Implementar gestión de miembros de la organización (`GET` / `POST` / `PATCH role` en `/api/v1/organization/members`) protegida con políticas RBAC (`RequireStaff` / `RequireOrgAdmin`).
- [x] Construir en Frontend: Login, Onboarding de organización, persistencia de sesión, interceptor automático de refresh token, guardas por rol (`ProtectedRoute` / `RoleGuard`), `AppShell` SaaS y pantalla de Equipo en los 4 idiomas (`en`, `es`, `pt`, `zh-CN`).
- [x] Tests unitarios y de integración verificando auth, refresh token reuse detection, RBAC y aislamiento cruzado entre dos organizaciones (con PostgreSQL 17 real en CI y SQLite In-Memory local).

**Criterio de cierre:** Un usuario puede registrar su organización, invitar/crear un `Agent` y un `Requester`, iniciar sesión con cada rol y los tests demuestran aislamiento total entre tenants.

---

### Etapa 2 — Core Helpdesk: Tickets, Comentarios, Notas Internas & Auditoría
**Objetivo:** Entregar el flujo completo de gestión de tickets con historial auditable y separación estricta entre respuestas públicas y notas internas.

- [x] Modelar `Category`, `Ticket` (con código secuencial por tenant `SIG-1001`), `TicketComment` y `TicketActivity` + migración PostgreSQL (`AddCoreHelpdeskTickets`) y Global Query Filters fail-closed.
- [x] Implementar máquina de estados del ticket (`Open` → `InProgress` → `WaitingOnCustomer` → `Resolved` → `Closed`) con validaciones de transición, permisos RBAC y auto-reapertura desde `WaitingOnCustomer` cuando responde el solicitante.
- [x] Implementar endpoints de listado paginado con filtros múltiples (`status`, `priority`, `assignedAgentId`, `categoryId`, búsqueda por texto), creación, cambio de estado/prioridad/asignación y categorías default en onboarding.
- [x] Implementar comentarios públicos y notas internas (`IsInternal = true`, filtradas en SQL y ocultas a `Requester` tanto en comentarios como en el timeline de auditoría).
- [x] Registrar automáticamente eventos en `TicketActivity` (timeline de auditoría).
- [x] Construir en Frontend: Bandeja de tickets con filtros y paginación (`TicketsPage`), formulario de nuevo ticket, vista de detalle (`TicketDetailPage`) con panel lateral de metadatos, toggle Respuesta Pública / Nota Interna para Staff y timeline de auditoría en los 4 idiomas (`en`, `es`, `pt`, `zh-CN`).
- [x] Tests unitarios de la máquina de estados y tests de integración de permisos (`Requester` nunca ve notas internas ni tickets ajenos, y Org B nunca accede a tickets de Org A).

**Criterio de cierre:** Flujo completo de creación, asignación, conversación (pública e interna) y resolución de tickets funcionando punta a punta con tests en verde.

---

### Etapa 3 — Tiempo Real con SignalR + Redis (Chat, Presencia & Notificaciones)
**Objetivo:** Transformar la aplicación en una experiencia colaborativa en vivo sin recargas manuales.

- [x] Configurar SignalR con autenticación JWT (`/hubs/helpdesk`) y backplane de **Redis** (`Microsoft.AspNetCore.SignalR.StackExchangeRedis`).
- [x] Implementar `HelpdeskHub` con aislamiento por grupos (`org:{orgId}:staff`, `user:{userId}`, `org:{orgId}:ticket:{ticketId}:staff` y `:public`) y validación estricta de tenant/propiedad al unirse a salas.
- [x] Emitir eventos en tiempo real vía **Domain Event Handlers** al crear/actualizar tickets y publicar comentarios (filtrando notas internas exclusivamente al canal de staff).
- [x] Implementar **Agent Collision Detection** con `RedisTicketPresenceTracker`: presencia en vivo de agentes viendo un ticket y evento *"escribiendo..."* (`NotifyTyping`).
- [x] Modelar e implementar `Notification` persistente (migración `AddNotifications` + Global Query Filter) + entrega instantánea por SignalR y REST API (`/api/v1/notifications`).
- [x] Integrar `@microsoft/signalr` en Frontend (`RealtimeContext`) sincronizado con **TanStack Query** + `NotificationBell`, `RealtimeToastContainer` y banner de presencia en vivo en los 4 idiomas (`en`, `es`, `pt`, `zh-CN`).
- [x] Tests de integración con 4 clientes reales `HubConnection` validando entrega de eventos SignalR, presencia en vivo, reserva de notas internas y rechazo cross-tenant (con PostgreSQL 17 + Redis 7 reales en CI).

**Criterio de cierre:** Dos pestañas abiertas (Cliente y Agente, o dos Agentes) ven comentarios, cambios de estado, notificaciones y presencia en tiempo real al instante.

---

### Etapa 4 — Motor de SLA, Background Workers & Dashboard con Caché Redis
**Objetivo:** Agregar inteligencia operativa asíncrona y analítica de alto rendimiento.

- [x] Modelar `SlaPolicy` por organización y prioridad (con seed automático de 4 políticas en onboarding, migración `AddSlaPoliciesAndTicketSla`, Global Query Filter y pantalla `SlaPoliciesPage` editable para `Owner`/`Admin`).
- [x] Calcular `FirstResponseDueAtUtc` y `ResolutionDueAtUtc` al crear tickets / cambiar prioridad y evaluar cumplimiento (`OnTrack`, `AtRisk`, `Breached`, `Met`) al responder/resolver.
- [x] Implementar `SlaMonitorService` y `SlaMonitorBackgroundService` (cada 60s) que detectan transiciones a `AtRisk` y `Breached`, registran auditoría de Sistema (`ActorId = null`) y disparan alertas SignalR + notificaciones en vivo.
- [x] Implementar endpoint `/api/v1/dashboard/summary` (backlog activo, % cumplimiento SLA, alertas `AtRisk`/`Breached`, MTTR, distribución por prioridad y carga por agente) cacheado en **Redis** (`RedisCacheService`) con invalidación automática por **Domain Events** y `DashboardInvalidated`.
- [x] Construir en Frontend: Badges de estado SLA + vencimiento en tickets, `SlaPoliciesPage` y Dashboard operativo con gráficos de barras en `OverviewPage` traducidos a los 4 idiomas (`en`, `es`, `pt`, `zh-CN`).
- [x] Tests unitarios del evaluador SLA (`SlaEvaluationTests`) y tests de integración (`SlaAndDashboardTests`) validando el worker, alertas y ciclo miss → hit → invalidación de caché Redis en CI.

**Criterio de cierre:** Los tickets muestran indicadores SLA dinámicos, el worker dispara alertas en vivo ante vencimientos y el dashboard carga métricas cacheadas desde Redis.

---

### Etapa 5 — Observabilidad (OpenTelemetry), Modo Demo 1-Click & Playwright E2E
**Objetivo:** Elevar la calidad operacional y hacer que el proyecto brille inmediatamente ante cualquier evaluador técnico.

- [x] Configurar **Serilog** estructurado (enriquecido vía `ObservabilityAndSecurityMiddleware` con `CorrelationId`, `OrganizationId` y `UserId`) + **OpenTelemetry** (trazas ASP.NET Core / HTTP / Application + métricas custom `signal_helpdesk.tickets.created`, `signal_helpdesk.sla.alerts` y `signal_helpdesk.auth.logins` exportables a Aspire Dashboard).
- [x] Agregar Rate Limiting nativo en `/api/v1/auth/*` con respuestas `429 ProblemDetails`, cabeceras HTTP de seguridad (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`) y eco de `X-Correlation-Id`.
- [x] Implementar **Seeder idempotente de Organización Demo (`Signal Demo Corp`)** + **1-Click Demo Login** (`POST /api/v1/auth/demo-login`) y tarjeta interactiva en `/login` (*Owner*, *Agent*, *Requester*) en los 4 idiomas (`en`, `es`, `pt`, `zh-CN`).
- [x] Crear suite E2E con **Playwright** (`src/frontend/e2e/realtime-collaboration.spec.ts`) validando i18n 4 idiomas + interacción en tiempo real entre dos contextos de navegador simultáneos (Agente + Solicitante) integrada como job `e2e` en GitHub Actions CI.

**Criterio de cierre:** Trazas y métricas visibles en Aspire Dashboard, modo demo 1-click operativo y suite E2E pasando en CI.

---

### Etapa 6 — Despliegue Cloud ("Producción Real") & Pulido Final de Portfolio
**Objetivo:** Publicar `signal-helpdesk` en internet con URL pública funcional y documentación lista para entrevistas.

- [x] Preparar Dockerfile multi-stage optimizado con soporte dinámico de `$PORT`, `ForwardedHeaders` para reverse proxies HTTPS y `ConnectionStringNormalizer` para URIs cloud (`postgresql://` Neon y `rediss://` Upstash).
- [x] Crear blueprints de despliegue gratuito/bajo costo (`render.yaml`, `fly.toml`, `src/frontend/vercel.json`, `src/frontend/public/_redirects`, `src/frontend/.env.example`) + guía paso a paso en `docs/deployment.md` y `.github/dependabot.yml`.
- [x] Redactar Architecture Decision Records (`docs/adr.md`), `CHANGELOG.md` (`v1.0.0`) y `README.md` final de portfolio con diagrama Mermaid, guía de demo en 2 pestañas y cobertura de tests.
- [x] Actualizar el Profile README (`aviera98/aviera98`) destacando `Signal Helpdesk` como proyecto insignia.

**Criterio de cierre:** Aplicación accesible públicamente por HTTPS con WebSockets/SignalR funcionando en producción.

---

## Bitácora de Actualizaciones

| Fecha | Etapa | Cambio registrado |
| :--- | :--- | :--- |
| 2026-12-29 | Etapa 0 | Creación del repositorio `signal-helpdesk`, definición de arquitectura, modelo de dominio y roadmap de 7 etapas. |
| 2026-12-29 | Etapa 0 | Decisiones arquitectónicas confirmadas: PostgreSQL 17, CQRS puro propio con Decorators (`B2`), UI con Tailwind + `shadcn/ui` (Dark/Light) e internacionalización extensible (`en`, `es`, `pt`, `zh-CN`). |
| 2026-12-29 | Etapa 0 | **Etapa 0 completada:** Scaffolding `.NET 9` (19 tests pasando) + `React 19` (lint, typecheck, Vitest 4 idiomas + Dark/Light y build pasando), `docker-compose.yml` con Aspire OTLP y workflow `ci.yml`. |
| 2026-12-29 | Etapa 1 | **Etapa 1 completada:** Identidad JWT + rotación de Refresh Tokens con detección de reuso, Multi-Tenancy fail-closed (EF Core Global Query Filters + migración PostgreSQL 17), RBAC (`Owner`/`Admin`/`Agent`/`Requester`), gestión de miembros y Frontend Auth/AppShell/Equipo en 4 idiomas (`en`, `es`, `pt`, `zh-CN`). CI ampliado con PostgreSQL 17 real. |
| 2026-12-29 | Etapa 2 | **Etapa 2 completada:** Core Helpdesk (`Category`, `Ticket` `SIG-1001`, máquina de estados RBAC, `TicketComment` con aislamiento SQL de notas internas y `TicketActivity`), migración `AddCoreHelpdeskTickets`, bandeja paginada/filtrable + vista detalle en Frontend (4 idiomas) y 30 tests backend + 4 suites frontend en verde. |
| 2026-12-30 | Etapa 3 | **Etapa 3 completada:** Colaboración en tiempo real con `HelpdeskHub` (SignalR + Redis Backplane), **Domain Event Handlers** desacoplados, **Agent Collision Detection** con `RedisTicketPresenceTracker`, centro de notificaciones persistente (`AddNotifications`) + campana y toasts en React (`@microsoft/signalr` + TanStack Query) en 4 idiomas, y CI ampliado con **PostgreSQL 17 + Redis 7 reales**. |
| 2026-12-30 | Etapa 4 | **Etapa 4 completada:** Motor de SLA (`SlaPolicy`, evaluador `OnTrack`/`AtRisk`/`Breached`/`Met`, `SlaMonitorBackgroundService`), migración `AddSlaPoliciesAndTicketSla`, Dashboard analítico (`/api/v1/dashboard/summary`) cacheado en **Redis** con invalidación automática por Domain Events, `SlaPoliciesPage` y badges SLA en Frontend (4 idiomas). 34 tests backend + 5 suites frontend en verde. |
| 2026-12-30 | Etapa 5 | **Etapa 5 completada:** Observabilidad OpenTelemetry (métricas custom `tickets.created`, `sla.alerts`, `auth.logins` + enriquecimiento `CorrelationId`/`OrganizationId`), hardening (Rate Limiting 429 `ProblemDetails` + cabeceras de seguridad), Modo Demo 1-Click idempotente (`Signal Demo Corp` en 4 idiomas) y suite E2E multi-navegador con **Playwright** ejecutándose en GitHub Actions CI contra PostgreSQL 17 + Redis 7. |
| 2026-12-30 | Etapa 6 | **Etapa 6 completada (`v1.0.0`):** Hardening cloud (`ConnectionStringNormalizer` Neon/Upstash, `ForwardedHeaders`, `$PORT` dinámico), blueprints (`render.yaml`, `fly.toml`, `vercel.json`, `_redirects`, `dependabot.yml`), ADRs (`docs/adr.md`), guía de despliegue (`docs/deployment.md`), `CHANGELOG.md`, `README.md` final y actualización del perfil `aviera98/aviera98`. |
