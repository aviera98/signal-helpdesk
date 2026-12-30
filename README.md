# Signal Helpdesk

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![Status](https://img.shields.io/badge/Stage-0%20%E2%80%94%20Definition%20%26%20Setup-blue)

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
- **1-Click Portfolio Demo Mode:** Built-in sandbox login allowing reviewers to open two browser tabs (as *Requester* and *Agent*) and experience real-time SignalR collaboration immediately.

---

## Planned Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Frontend** | React 19, TypeScript, Vite, TanStack Query, `@microsoft/signalr`, React Router, Tailwind CSS, React Hook Form, Zod |
| **Backend** | ASP.NET Core 9 Web API, SignalR, Entity Framework Core 9, FluentValidation, BackgroundService, ProblemDetails (RFC 9457) |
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
| **Stage 0** | Architecture Definition, Monorepo Scaffolding, Docker & CI | In Progress |
| **Stage 1** | Identity, Multi-Tenancy, Onboarding & RBAC (JWT + Refresh Tokens) | Planned |
| **Stage 2** | Core Helpdesk: Tickets, Lifecycle, Comments, Internal Notes & Audit Timeline | Planned |
| **Stage 3** | Real-Time Collaboration: SignalR Hubs, Live Presence & Notifications | Planned |
| **Stage 4** | SLA Engine, Background Workers & Redis-Cached Analytics Dashboard | Planned |
| **Stage 5** | Observability (OpenTelemetry), Security Hardening, Demo Mode & Playwright E2E | Planned |
| **Stage 6** | Cloud Production Deployment & Portfolio Showcase | Planned |

---

## License

This project is licensed under the [MIT License](LICENSE).
