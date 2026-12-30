# Architecture Decision Records (ADRs) — Signal Helpdesk

This document summarizes the key architectural decisions made in **Signal Helpdesk**, the trade-offs considered, and the rationale behind each choice.

---

## ADR-001: Clean Modular Monolith with Zero-Dependency Custom CQRS (`B2`)
- **Context:** Helpdesk operations combine lightweight read queries (paginated inbox, Redis-cached analytics) with side-effect-heavy write commands (ticket state machine, audit logging, SLA calculation, SignalR broadcasting, cache invalidation).
- **Decision:** Separate every use case into explicit `ICommandHandler<TCommand, TResult>` and `IQueryHandler<TQuery, TResult>` interfaces wrapped automatically at startup in DI decorators (`ValidationDecorator` using `FluentValidation` → `LoggingDecorator` emitting OpenTelemetry `Activity` spans), plus a decoupled `IDomainEventDispatcher` — without adopting `MediatR`.
- **Consequences:**
  - Direct IDE navigation (`F12` / `Ctrl+Click`) from Controllers straight to use-case handlers.
  - Zero third-party commercial/dual-licensing mediator dependencies.
  - Side effects (SignalR broadcasts, Redis invalidation, user notifications, OpenTelemetry counters) live in dedicated `IDomainEventHandler<T>` classes, keeping core domain commands concise and testable.

---

## ADR-002: Shared-Schema Multi-Tenancy with Fail-Closed Global Query Filters
- **Context:** A B2B SaaS Helpdesk hosts multiple organizations while guaranteeing strict logical isolation between tenants.
- **Decision:** Use shared-database, shared-schema isolation via `ITenantEntity` (`OrganizationId`) combined with **fail-closed EF Core Global Query Filters** (`CurrentOrganizationId.HasValue && e.OrganizationId == CurrentOrganizationId.Value`) and tenant-first composite indexes.
- **Consequences:**
  - `TenantContext` exclusively trusts the signed JWT `org_id` claim (never client-supplied headers) and supports explicit scoped binding (`SetTenant`) for SignalR Hub invocations and background workers.
  - Any accidental unauthenticated query returns zero rows instead of leaking data.
  - Cross-tenant ID probes return `404 Not Found` consistently across REST endpoints and SignalR `JoinTicketRoom`.

---

## ADR-003: PostgreSQL 17 with Native UTF-8 & Cloud URI Normalization
- **Context:** Prior SQL Server portfolio deployments faced high memory requirements and paid-tier friction on cloud hosts, and Signal Helpdesk requires native multi-script support including Simplified Mandarin Chinese (`zh-CN`).
- **Decision:** Adopt **PostgreSQL 17** (`Npgsql.EntityFrameworkCore.PostgreSQL`) with automatic `ConnectionStringNormalizer` supporting both standard key-value strings and cloud `postgresql://` URIs (Neon/Render/Supabase).
- **Consequences:**
  - Full native UTF-8 support for Latin and CJK scripts without `NVARCHAR`/collation caveats.
  - Seamless $0 free-tier cloud deployment on Neon and lightweight Docker containers locally and in CI.

---

## ADR-004: Strongly-Typed SignalR Hub with Separate `:staff` and `:public` Ticket Rooms
- **Context:** Agents collaborate via **Internal Notes** and **Agent Collision Detection** (live viewers + typing indicators) that must never leak to customers (`Requester` role).
- **Decision:** Partition SignalR ticket subscriptions into `org:{orgId}:ticket:{ticketId}:staff` and `org:{orgId}:ticket:{ticketId}:public`, backed by `Microsoft.AspNetCore.SignalR.StackExchangeRedis` and `RedisTicketPresenceTracker` (with graceful in-memory fallback when Redis is disabled).
- **Consequences:**
  - Internal notes and staff presence updates are physically isolated to `:staff` groups, reinforced by SQL-level `IsInternal` filtering on REST queries and audit activities.
  - Scales horizontally across multiple API replicas via Redis Pub/Sub backplane.

---

## ADR-005: Event-Driven Redis Dashboard Caching & Background SLA Monitoring
- **Context:** Operational analytics (backlog, SLA compliance %, MTTR, agent workload) are read frequently by staff, while SLA clocks must trigger alerts proactively without user polling.
- **Decision:** Cache `/api/v1/dashboard/summary` in Redis (`ICacheService`, 2-minute TTL) and invalidate deterministically on `TicketCreated`, `TicketStatusChanged`, `TicketAssigned`, and `TicketSlaStatusChanged` domain events, while pushing `DashboardInvalidated` over SignalR. Evaluate active ticket SLAs via `SlaMonitorService` + `SlaMonitorBackgroundService` every 60 seconds.
- **Consequences:**
  - Fast sub-millisecond cache hits for staff dashboards without stale metrics after mutations.
  - `SlaMonitorService` is directly invocable in automated integration tests for deterministic time-travel verification.

---

## ADR-006: Extensible Multi-Locale `i18n` (`en`, `es`, `pt`, `zh-CN`) & 1-Click Demo Mode
- **Context:** Portfolio reviewers and global SaaS teams benefit from immediate hands-on evaluation and clean multi-language extensibility.
- **Decision:** Centralize frontend locales in `supportedLocales.ts` + `react-i18next` synced with `<html lang>` and HTTP `Accept-Language` negotiated by ASP.NET Core `RequestLocalization`, and provide an idempotent `DemoDataSeeder` + `POST /api/v1/auth/demo-login` sandbox.
- **Consequences:**
  - Adding a new language requires only adding one JSON catalog and one registry entry.
  - Reviewers can open two tabs (`Agent` and `Requester`) in 10 seconds to witness live SignalR collaboration without creating an account.
