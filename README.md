# Signal Helpdesk

[![CI](https://github.com/aviera98/signal-helpdesk/actions/workflows/ci.yml/badge.svg)](https://github.com/aviera98/signal-helpdesk/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Status](https://img.shields.io/badge/Stage%205-Completed-success)

**Signal Helpdesk** is a real-time, multi-tenant SaaS Helpdesk & Incident Management platform built to showcase production-grade fullstack engineering with **ASP.NET Core 9**, **SignalR**, **PostgreSQL**, **Redis**, **React 19**, and **TypeScript**.

The goal of this project is to go beyond standard CRUD applications by addressing real enterprise challenges: **tenant isolation**, **granular RBAC**, **real-time agent collaboration & collision detection**, **background SLA monitoring**, **distributed caching**, **OpenTelemetry observability**, and **cloud-ready deployment**.

---

## Key Capabilities (Target Scope)

- **Multi-Tenant SaaS Architecture:** Strict tenant data isolation per organization (`OrganizationId` + EF Core Global Query Filters) and self-service workspace onboarding.
- **Role-Based Access Control (RBAC):** Distinct capabilities for `Owner`, `Admin`, `Agent`, and `Requester` roles, backed by JWT authentication and rotating Refresh Tokens.
- **Real-Time Collaboration (SignalR + Redis):**
  - Instant ticket board and status/assignment updates across connected clients.
  - Live ticket rooms with public replies and private internal agent notes.
  - **Agent Collision Detection:** Live presence & typing indicators showing who is currently viewing or replying to an incident.
  - Real-time in-app notification center.
- **SLA Engine & Background Workers:** Configurable response and resolution SLA policies per priority (`Critical`, `High`, `Medium`, `Low`) with automated `AtRisk` and `Breached` detection and live alerts.
- **Operational Analytics & Caching:** Real-time dashboard metrics (open backlog, SLA compliance %, MTTR, agent workload) cached in **Redis** with event-driven invalidation.
- **Observability & Quality Gates:** Structured logging with **Serilog**, traces and metrics via **OpenTelemetry** (visualized locally with .NET Aspire Dashboard), **Testcontainers** integration tests, frontend Vitest tests, Playwright E2E smoke tests, and GitHub Actions CI/CD.
- **Internationalization (`i18n`) & Modern UI:** Extensible multi-language support out of the box (**English `en`**, **Spanish `es`**, **Portuguese `pt`**, and **Mandarin Chinese `zh-CN`**), built with **Tailwind CSS + `shadcn/ui` (Radix)** and **Dark / Light** theme support.
- **1-Click Portfolio Demo Mode:** Built-in sandbox login allowing reviewers to open two browser tabs (as *Requester* and *Agent*) and experience real-time SignalR collaboration immediately.

---

## Planned Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Frontend** | React 19, TypeScript, Vite, TanStack Query, `@microsoft/signalr`, React Router, Tailwind CSS, `shadcn/ui` (Radix), `react-i18next` (`en`, `es`, `pt`, `zh-CN`), React Hook Form, Zod |
| **Backend** | ASP.NET Core 9 Web API, Custom Lightweight CQRS & Domain Events (zero external mediator deps), SignalR, EF Core 9, FluentValidation, BackgroundService, ProblemDetails (RFC 9457) |
| **Data & Messaging** | PostgreSQL 17, Redis 7 (Distributed Cache + SignalR Backplane + Presence) |
| **Observability** | Serilog, OpenTelemetry (Traces & Metrics), .NET Aspire Dashboard (local OTLP viewer) |
| **Testing** | xUnit, FluentAssertions, Testcontainers (PostgreSQL & Redis), Vitest, React Testing Library, Playwright |
| **DevOps & Cloud** | Docker Compose, GitHub Actions CI/CD, Cloud-ready free-tier deployment (Neon + Upstash + Render/Fly.io + Vercel/Cloudflare) |

---

## Documentation Index

- **[Project Context & Engineering Rules](PROJECT_CONTEXT.md)** — Coding standards, architectural invariants, security rules, and testing guidelines.
- **[System Architecture](docs/architecture.md)** — Solution layering, multi-tenancy strategy, SignalR + Redis design, observability, and deployment architecture.
- **[Domain Model & API Specification](docs/domain-model.md)** — Entities, ER relationships, ticket state machine, RBAC matrix, REST endpoints, and SignalR events.
- **[Development Roadmap (Living Plan)](docs/roadmap.md)** — Staged development plan (Stages 0–6) tracked and updated continuously as implementation progresses.

---

## Roadmap Snapshot

| Stage | Focus | Status |
| :--- | :--- | :--- |
| **Stage 0** | Architecture Definition, Monorepo Scaffolding, Docker & CI | Completed |
| **Stage 1** | Identity, Multi-Tenancy, Onboarding & RBAC (JWT + Refresh Tokens) | Completed |
| **Stage 2** | Core Helpdesk: Tickets, Lifecycle, Comments, Internal Notes & Audit Timeline | Completed |
| **Stage 3** | Real-Time Collaboration: SignalR Hubs, Live Presence & Notifications | Completed |
| **Stage 4** | SLA Engine, Background Workers & Redis-Cached Analytics Dashboard | Completed |
| **Stage 5** | Observability (OpenTelemetry), Security Hardening, Demo Mode & Playwright E2E | Completed |
| **Stage 6** | Cloud Production Deployment & Portfolio Showcase | Next |

---

## Quick Start

### Option A — Full Stack with Docker Compose
```bash
docker compose up --build
```
- **Web App:** `http://localhost:3000`
- **Backend API Status:** `http://localhost:5080/api/v1/system/status`
- **OpenTelemetry (.NET Aspire Dashboard):** `http://localhost:18888`

### Option B — Local Development
```bash
# Backend (.NET 9)
dotnet test SignalHelpdesk.sln
dotnet run --project src/backend/SignalHelpdesk.Api

# Frontend (Node.js 22+)
cd src/frontend
npm install
npm run dev
```

---

## License

This project is licensed under the [MIT License](LICENSE).
