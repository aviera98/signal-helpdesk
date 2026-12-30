# Changelog

All notable changes to **Signal Helpdesk** are documented in this file.

## [1.0.0] — 2026-12-30

### Stage 6 — Cloud Production Readiness & Portfolio Showcase
- Added `ConnectionStringNormalizer` supporting cloud `postgresql://` (Neon) and `rediss://` (Upstash TLS) URIs with unit tests.
- Added `ForwardedHeaders` middleware for TLS-terminating cloud proxies and dynamic `$PORT` binding in backend `Dockerfile`.
- Added deployment blueprints: `render.yaml`, `fly.toml`, `src/frontend/vercel.json`, `src/frontend/public/_redirects`, and `.github/dependabot.yml`.
- Authored Architecture Decision Records (`docs/adr.md`), $0 Cloud Deployment Guide (`docs/deployment.md`), and final portfolio `README.md`.

### Stage 5 — Observability, Security Hardening, Demo Mode & Playwright E2E
- Added OpenTelemetry custom business meters (`signal_helpdesk.tickets.created`, `signal_helpdesk.sla.alerts`, `signal_helpdesk.auth.logins`).
- Added `ObservabilityAndSecurityMiddleware` (`X-Correlation-Id`, Serilog `LogContext` enrichment, HTTP security headers) and ASP.NET Core Rate Limiting (`429 ProblemDetails`).
- Added idempotent `DemoDataSeeder` (`Signal Demo Corp`) + `POST /api/v1/auth/demo-login` and 1-Click Interactive Sandbox UI in 4 languages.
- Added Playwright multi-browser real-time SignalR E2E suite (`e2e/realtime-collaboration.spec.ts`) integrated into GitHub Actions CI.

### Stage 4 — SLA Engine, BackgroundService Monitor & Redis-Cached Analytics Dashboard
- Added `SlaPolicy` entity, automatic onboarding defaults, PostgreSQL migration `AddSlaPoliciesAndTicketSla`, and `/api/v1/sla-policies` endpoints.
- Added domain SLA evaluation (`OnTrack`, `AtRisk`, `Breached`, `Met`) and `SlaMonitorService` + `SlaMonitorBackgroundService` (60s loop) emitting System audit entries and live SignalR alerts.
- Added `/api/v1/dashboard/summary` cached via `RedisCacheService` with event-driven Domain Event invalidation + live React Analytics Dashboard and `SlaPoliciesPage`.

### Stage 3 — Real-Time Collaboration with SignalR & Redis
- Implemented strongly-typed `HelpdeskHub` (`/hubs/helpdesk`) with Redis backplane and strictly isolated `:staff` vs. `:public` ticket rooms.
- Implemented Agent Collision Detection (`RedisTicketPresenceTracker`) and live typing indicators.
- Added persistent `Notification` entity (`AddNotifications` migration), `/api/v1/notifications`, React `RealtimeContext`, `NotificationBell`, and floating toasts.
- Upgraded CI with real `redis:7-alpine` service container and 4-client SignalR integration tests.

### Stage 2 — Core Helpdesk: Tickets, Lifecycle, Internal Notes & Audit Timeline
- Added `Category`, `Ticket` (`SIG-1001` sequential per-tenant code), `TicketComment`, and `TicketActivity` with PostgreSQL migration `AddCoreHelpdeskTickets`.
- Implemented RBAC ticket state machine, SQL-level internal note isolation, paginated/filterable `TicketsPage`, and split-view `TicketDetailPage`.

### Stage 1 — Identity, Multi-Tenancy, Onboarding & RBAC
- Added `Organization`, `User`, `OrganizationMember`, and `RefreshToken` with fail-closed EF Core Global Query Filters and `InitialIdentityAndMultiTenancy` PostgreSQL migration.
- Implemented SaaS onboarding, PBKDF2-SHA256 hashing, HS256 JWT + rotating Refresh Tokens with reuse detection, RBAC team management, and React Auth/AppShell/Team UI.

### Stage 0 — Architecture Foundation, Custom CQRS, 4-Locale `i18n`, Docker & CI
- Scaffolded `.NET 9` Clean Architecture monorepo with zero-dependency Custom CQRS (`B2`) pipeline decorators and `React 19` + Tailwind v4 + `shadcn/ui` (Dark/Light) + extensible 4-locale `i18n` (`en`, `es`, `pt`, `zh-CN`).
- Added `docker-compose.yml` (PostgreSQL 17, Redis 7, .NET Aspire Dashboard, API, Web) and GitHub Actions CI.
