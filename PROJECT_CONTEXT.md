# Signal Helpdesk — Project Context & Engineering Rules

## 1. Purpose

**Signal Helpdesk** es un proyecto Full Stack SaaS de nivel producción diseñado para portfolio profesional y entrevistas técnicas Mid/Senior.

Sus objetivos técnicos principales son demostrar dominio práctico en:

- Arquitectura limpia y modular en **.NET 9 (ASP.NET Core)** con **CQRS puro propio (`ICommandHandler` / `IQueryHandler` + Decorators en DI)** y **Eventos de Dominio**, sin dependencias comerciales externas.
- **Multi-tenancy** seguro con aislamiento lógico por organización (`OrganizationId`).
- Comunicación bidireccional en **tiempo real con SignalR** escalable mediante **Redis**.
- Procesamiento asíncrono en segundo plano (**Background Workers**) para monitoreo de **SLAs**.
- Persistencia relacional con **PostgreSQL 17 + EF Core 9** (UTF-8 nativo) y caché distribuida con **Redis 7**.
- Frontend reactivo moderno con **React 19 + TypeScript + TanStack Query + Tailwind CSS + `shadcn/ui` (Radix)** con soporte **Dark / Light mode** e **internacionalización extensible (`i18n`: `en`, `es`, `pt`, `zh-CN`)**.
- **Observabilidad** moderna (Serilog + OpenTelemetry), **Testing automatizado** (xUnit + Testcontainers + Vitest + Playwright) y **CI/CD + Deploy Cloud real**.

---

## 2. Repository Structure (Monorepo)

```text
signal-helpdesk/
├── .github/workflows/          # Pipelines CI/CD (build, lint, test, coverage, deploy)
├── docs/                       # Documentación viva de arquitectura, dominio y roadmap
│   ├── architecture.md
│   ├── domain-model.md
│   └── roadmap.md
├── src/
│   ├── backend/
│   │   ├── SignalHelpdesk.Domain/          # Entidades, enums, reglas de dominio, eventos, sin dependencias externas
│   │   ├── SignalHelpdesk.Application/     # Casos de uso / Servicios, DTOs, validadores, interfaces (puertos)
│   │   ├── SignalHelpdesk.Infrastructure/  # EF Core (PostgreSQL), Redis, Auth/JWT, Workers, Repositorios/ Servicios infra
│   │   └── SignalHelpdesk.Api/             # Endpoints REST, SignalR Hubs, Middlewares, DI, OpenAPI
│   └── frontend/                           # React 19 + TypeScript + Vite SPA
│       └── src/
│           ├── api/                        # Cliente HTTP, interceptores refresh token y cliente SignalR
│           ├── components/                 # Componentes UI reutilizables y accesibles
│           ├── features/                   # Módulos por dominio (auth, tickets, realtime, sla, dashboard, admin)
│           ├── hooks/                      # Hooks transversales
│           ├── layouts/                    # AppShell SaaS, AuthLayout
│           ├── pages/                      # Vistas por ruta (lazy loaded)
│           ├── routes/                     # Rutas públicas, protegidas y guardas RBAC
│           ├── types/                      # Contratos TypeScript alineados con la API
│           └── utils/                      # Utilidades puras
├── tests/
│   ├── SignalHelpdesk.UnitTests/           # Reglas de dominio, máquina de estados, cálculo de SLA, validadores
│   └── SignalHelpdesk.IntegrationTests/    # Contratos HTTP, Multi-tenancy, SignalR con Testcontainers
├── docker-compose.yml                      # Entorno local completo (Postgres, Redis, Aspire OTLP, API, Web)
├── SignalHelpdesk.sln
├── PROJECT_CONTEXT.md
└── README.md
```

---

## 3. Architectural & Coding Rules

### 3.1 Backend (.NET 9)
1. **Dirección de dependencias estricta:**
   - `Domain` no referencia a ningún otro proyecto ni paquetes de infraestructura.
   - `Application` solo referencia a `Domain`.
   - `Infrastructure` referencia a `Application` y `Domain`.
   - `Api` compone la inyección de dependencias y expone controladores/endpoints y Hubs de SignalR, delegando toda lógica a `Application`.
2. **Aislamiento Multi-Tenant obligatorio:**
   - Toda entidad perteneciente a una organización implementa `ITenantEntity` (`OrganizationId`).
   - `AppDbContext` aplica **Global Query Filters** basados en `ITenantContext` para impedir fugas de datos entre organizaciones (*cross-tenant data leaks*).
   - Los grupos de SignalR siempre se prefijan con el tenant (`org:{organizationId}` y `org:{organizationId}:ticket:{ticketId}`).
3. **Patrón CQRS Propio (`B2` — Zero External Mediator):**
   - Cada caso de uso se modela como `ICommand<TResponse>` / `ICommandHandler<TCommand, TResponse>` o `IQuery<TResponse>` / `IQueryHandler<TQuery, TResponse>`.
   - Los controladores/endpoints inyectan directamente el handler tipado del caso de uso (preservando navegación `Ctrl+Click` / `F12` directa sin reflexión opaca).
   - Los aspectos transversales (**validación con `FluentValidation`** y **logging/telemetría**) se aplican mediante **Decorators registrados en DI**.
   - Las escrituras publican **Eventos de Dominio (`IDomainEvent`)** despachados a `IDomainEventHandler<TEvent>` para efectos secundarios desacoplados (notificaciones SignalR, invalidación de caché Redis).
4. **Contratos, Localización y Errores:**
   - Nunca exponer entidades de dominio o EF Core directamente en respuestas HTTP ni mensajes de SignalR; usar siempre **DTOs inmutables (`record`)**.
   - Validación de entrada con **FluentValidation** y errores HTTP estandarizados mediante **ProblemDetails (RFC 9457)** con códigos de error estables (`errorCode`) traducibles en el cliente y soporte de cabecera `Accept-Language` (`en`, `es`, `pt`, `zh-CN`).
   - Fechas y tiempos almacenados y transmitidos exclusivamente en **UTC (`DateTimeOffset`)**.

### 3.2 Security
- Contraseñas hasheadas con algoritmos seguros (`PasswordHasher<User>` / PBKDF2 o Argon2), jamás almacenadas ni logueadas en texto plano.
- **Access Tokens JWT** de corta duración (ej. 15 min) + **Refresh Tokens** con rotación y detección de reutilización.
- Autenticación JWT en **SignalR** soportando token por query string únicamente en rutas `/hubs/*` sobre HTTPS/WebSockets.
- Nunca commitear secretos reales; mantener `.env.example` actualizado con valores seguros de desarrollo local.

### 3.3 Frontend (React 19 + TypeScript)
- **TypeScript estricto** (`strict: true`, sin `any` implícitos ni explícitos salvo justificación documentada).
- Estado de servidor gestionado con **TanStack Query**; los eventos de **SignalR** actualizan o invalidan las queries correspondientes de forma determinística para evitar recargas innecesarias.
- Formularios tipados con **React Hook Form + Zod**.
- Sistema de diseño basado en **Tailwind CSS + `shadcn/ui` (Radix Primitives)** con variables CSS semánticas para **Light / Dark mode**.
- **Internacionalización obligatoria (`i18n`):** ningún texto visible al usuario debe estar hardcodeado en componentes; todo copy vive en archivos de traducción por namespace bajo `src/i18n/locales/{en,es,pt,zh-CN}/`, diseñado para agregar nuevos idiomas añadiendo únicamente un archivo de locale y registrándolo en el catálogo.

### 3.4 Testing & Quality Gates
- Cada etapa del `docs/roadmap.md` requiere pruebas automatizadas verdes antes de cerrarse:
  - **Unit Tests:** máquina de estados del ticket, cálculo de SLA, reglas RBAC.
  - **Integration Tests:** aislamiento multi-tenant (verificar que Org A nunca pueda leer/editar datos de Org B), flujos Auth y CRUD de tickets.
  - **Frontend Tests:** componentes críticos, guardas de rol y hooks.
- Al finalizar cada etapa o hito, **actualizar obligatoriamente el estado en `docs/roadmap.md`**.

### 3.5 Git & Pull Request Workflow
- Todo desarrollo de etapa o funcionalidad se realiza en ramas dedicadas (`feat/stage-<n>-<slug>`, `fix/<slug>`, `docs/<slug>`).
- Nunca pushear código de aplicación directamente a `main`; abrir siempre **Pull Request** hacia `main`, validar que el pipeline de **GitHub Actions CI** pase en verde y luego integrar mediante merge.
