# Signal Helpdesk

[![Live Demo](https://img.shields.io/badge/Live%20Demo-signal--helpdesk.vercel.app-000000?logo=vercel)](https://signal-helpdesk.vercel.app/login)
[![CI](https://github.com/aviera98/signal-helpdesk/actions/workflows/ci.yml/badge.svg)](https://github.com/aviera98/signal-helpdesk/actions/workflows/ci.yml)
[![Release](https://img.shields.io/badge/Version-v1.0.0-brightgreen)](https://github.com/aviera98/signal-helpdesk/releases/tag/v1.0.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![i18n](https://img.shields.io/badge/i18n-EN%20%7C%20ES%20%7C%20PT%20%7C%20%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87-blue)

**Signal Helpdesk** is a production-oriented, **real-time multi-tenant SaaS Helpdesk & Incident Management platform** engineered with **ASP.NET Core 9**, **Custom Zero-Dependency CQRS + Domain Events**, **SignalR**, **PostgreSQL 17**, **Redis 7**, **OpenTelemetry**, **React 19**, and **TypeScript**.

Built to go far beyond standard CRUD applications, it demonstrates practical solutions to real-world enterprise challenges: **fail-closed tenant isolation**, **granular RBAC**, **rotating refresh tokens with reuse detection**, **real-time SignalR rooms & Redis-backed Agent Collision Detection**, **asynchronous SLA monitoring**, **event-driven Redis dashboard caching**, **extensible 4-language internationalization**, **OpenTelemetry observability**, and **multi-browser Playwright E2E CI**.

---

## Live Production Demo

- **Web App (Vercel):** https://signal-helpdesk.vercel.app/login *(includes **1-Click Demo Login** for `Owner`, `Agent`, and `Requester`)*
- **Backend API Status (Render + Neon PostgreSQL 17):** https://signal-helpdesk-api.onrender.com/api/v1/system/status
- **Health Check (Database Readiness):** https://signal-helpdesk-api.onrender.com/health/ready

> **Try Real-Time Collaboration Live (10 seconds):** Open https://signal-helpdesk.vercel.app/login in **two browser tabs** — click **Agent** in Tab 1 and **Requester** in Tab 2, open ticket `SIG-1001`, post an **Internal Note** (hidden from Requester) and a **Public Reply** (delivered instantaneously over SignalR WebSockets!). *(Note: the API runs on Render's free tier, so the very first request after idle may take ~30–50s to wake up.)*

---

## System Architecture

```mermaid
flowchart LR
    subgraph Web["Frontend SPA (React 19 + TS + shadcn/ui)"]
        UI["Dashboard · Tickets · SLA · Team\nDark/Light · i18n (en, es, pt, zh-CN)"]
        TQ["TanStack Query Cache"]
        SR["@microsoft/signalr"]
    end

    subgraph Backend["ASP.NET Core 9 (Clean Architecture)"]
        API["REST API v1\nRate Limiting · Security Headers · ProblemDetails"]
        Hub["HelpdeskHub (SignalR)\n:staff vs :public rooms"]
        CQRS["Custom CQRS Pipeline (Zero-Mediator)\nLogging/OTel -> FluentValidation -> Handler"]
        Events["Domain Event Handlers\nSignalR · Notifications · Cache Invalidation"]
        Worker["SlaMonitorBackgroundService\n(60s SLA Evaluator)"]
        Domain["Domain Layer\nState Machine · SLA Rules · Entities"]
    end

    subgraph Infra["Data, Cache & Observability"]
        PG[("PostgreSQL 17\nEF Core 9 + Global Query Filters")]
        RD[("Redis 7\nCache · Presence · SignalR Backplane")]
        OTel["OpenTelemetry + Serilog\n(.NET Aspire Dashboard)"]
    end

    UI --> TQ
    TQ <-->|"HTTPS / REST + JWT + Accept-Language"| API
    SR <-->|"WebSockets + JWT"| Hub
    SR -.->|"Live Cache Sync"| TQ
    API --> CQRS
    Hub --> Domain
    Worker --> Domain
    CQRS --> Domain
    Domain --> Events
    Events --> Hub
    Events --> RD
    CQRS --> PG
    CQRS --> RD
    Hub <--> RD
    Backend -.->|"OTLP Traces & Metrics"| OTel
```

---

## Key Capabilities

- **Fail-Closed Multi-Tenant SaaS:** Logical organization isolation (`OrganizationId`) enforced automatically via EF Core Global Query Filters bound strictly to signed JWT `org_id` claims.
- **Security & RBAC (`Owner`, `Admin`, `Agent`, `Requester`):** PBKDF2-SHA256 password hashing (100k iterations, unique salt, constant-time compare), HS256 JWT, rotating SHA-256 Refresh Tokens with automatic **token reuse detection**, ASP.NET Core Rate Limiting (`429 ProblemDetails`), and HTTP security headers.
- **Core Helpdesk & Audit Timeline:** Per-tenant sequential ticket codes (`SIG-1001`), RBAC lifecycle state machine (`Open` → `InProgress` → `WaitingOnCustomer` → `Resolved` → `Closed`), paginated/filterable inbox, SQL-isolated **Internal Agent Notes**, and immutable `TicketActivity` audit timeline.
- **Real-Time Collaboration (SignalR + Redis):**
  - Strictly separated `:staff` and `:public` ticket rooms so internal notes never reach customers.
  - **Agent Collision Detection:** Live Redis-backed viewer presence and typing indicators for staff.
  - Persistent in-app Notification Center with live bell badge and toast notifications.
- **Automated SLA Engine & Redis-Cached Analytics:** Configurable response & resolution targets per priority (`Critical`, `High`, `Medium`, `Low`), `SlaMonitorBackgroundService` emitting live `AtRisk` and `Breached` alerts, and `/api/v1/dashboard/summary` cached in **Redis** with event-driven invalidation.
- **Observability:** Structured Serilog logs enriched with `CorrelationId`, `OrganizationId`, and `UserId` + OpenTelemetry traces and custom business meters (`signal_helpdesk.tickets.created`, `signal_helpdesk.sla.alerts`, `signal_helpdesk.auth.logins`) exported to **.NET Aspire Dashboard**.
- **Extensible Multi-Language `i18n` & Modern UI:** Built with **Tailwind CSS v4 + `shadcn/ui` (Radix)**, persistent **Dark / Light** theme, and full translations in **English (`en`)**, **Spanish (`es`)**, **Portuguese (`pt`)**, and **Mandarin Chinese (`zh-CN`)** synchronized with backend `Accept-Language`.
- **1-Click Interactive Portfolio Demo:** Instant sandbox login on `/login` (`Owner`, `Agent`, `Requester`) pre-seeded with realistic tickets and internal notes — open two tabs to test real-time SignalR collaboration in seconds.

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend** | C#, ASP.NET Core 9, Custom Zero-Dependency CQRS & Domain Events, SignalR, EF Core 9, FluentValidation, ProblemDetails (RFC 9457), Rate Limiting |
| **Frontend** | React 19, TypeScript (strict), Vite, TanStack Query, `@microsoft/signalr`, React Router, Tailwind CSS v4, `shadcn/ui` (Radix), `react-i18next`, React Hook Form, Zod |
| **Data & Messaging** | PostgreSQL 17, Redis 7 (Distributed Cache, SignalR Backplane, Live Presence) |
| **Observability** | Serilog, OpenTelemetry (Traces & Custom Business Metrics), .NET Aspire Dashboard |
| **Testing & CI/CD** | xUnit, FluentAssertions, Vitest, React Testing Library, Playwright (Multi-Browser Real-Time E2E), GitHub Actions (PostgreSQL 17 + Redis 7 services), Dependabot |
| **Deployment** | Docker Compose, Render (`render.yaml`), Fly.io (`fly.toml`), Vercel (`vercel.json`), Cloudflare Pages (`_redirects`), Neon PostgreSQL, Upstash Redis |

---

## Quick Start

### Option A — Full Stack with Docker Compose (Recommended)
```bash
docker compose up --build
```
- **Web App (with 1-Click Demo Login):** `http://localhost:3000`
- **Backend API Status:** `http://localhost:5080/api/v1/system/status`
- **OpenTelemetry (.NET Aspire Dashboard):** `http://localhost:18888`

> **Try Real-Time Collaboration in 10 Seconds:** Open `http://localhost:3000/login` in two browser windows — click **Agent** in Window 1 and **Requester** in Window 2, open ticket `SIG-1001`, post an **Internal Note** (hidden from Requester) and a **Public Reply** (delivered live without page reload!).

### Option B — Local Development
```bash
# Backend (.NET 9 SDK)
dotnet test SignalHelpdesk.sln
dotnet run --project src/backend/SignalHelpdesk.Api

# Frontend (Node.js 22+)
cd src/frontend
npm install
npm run test
npm run dev
```

---

## Automated Verification & CI Pipeline

Every Pull Request runs a 3-job GitHub Actions pipeline (`.github/workflows/ci.yml`):
1. **Backend (`.NET 9` + Real `postgres:17-alpine` + Real `redis:7-alpine`):** Restores, builds, runs all EF Core PostgreSQL migrations, and executes **39 automated tests** covering CQRS decorators, ticket state machine, SLA engine, multi-tenant isolation, RBAC, token reuse detection, 4 concurrent SignalR clients, Redis cache invalidation, security headers, and cloud URI normalization.
2. **Frontend (`Node 22`):** Runs ESLint, strict TypeScript check, Vitest + React Testing Library suites, and Vite production build.
3. **E2E (`Playwright Chromium`):** Launches the real API + Frontend against PostgreSQL 17 & Redis 7 and drives **two simultaneous Chromium contexts** (Agent + Customer) verifying 4-language switching, 1-Click Demo Login, Internal Note isolation, and live SignalR message delivery.

---

## Documentation Index

- **[System Architecture](docs/architecture.md)** — Layering, multi-tenancy, SignalR + Redis design, SLA engine, and `i18n`.
- **[Domain Model & API Specification](docs/domain-model.md)** — ER diagram, RBAC matrix, ticket state machine, and REST endpoints.
- **[Architecture Decision Records (ADRs)](docs/adr.md)** — Technical rationale behind every major design choice.
- **[Cloud Deployment Guide ($0 Blueprint)](docs/deployment.md)** — Step-by-step production setup on Neon, Upstash, Render/Fly.io, and Vercel.
- **[Development Roadmap](docs/roadmap.md)** — Complete 7-stage delivery history (Stages 0–6).
- **[Project Context & Engineering Rules](PROJECT_CONTEXT.md)** — Coding standards and architectural invariants.
- **[Changelog](CHANGELOG.md)** — Release history (`v1.0.0`).

---

## License

This project is licensed under the [MIT License](LICENSE).
