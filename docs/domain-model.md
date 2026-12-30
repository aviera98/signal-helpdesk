# Modelo de Dominio y Contratos — Signal Helpdesk

## 1. Diagrama Entidad-Relación (Core MVP)

```mermaid
erDiagram
    ORGANIZATION ||--o{ ORGANIZATION_MEMBER : "has"
    USER ||--o{ ORGANIZATION_MEMBER : "belongs to"
    USER ||--o{ REFRESH_TOKEN : "owns"
    ORGANIZATION ||--o{ SLA_POLICY : "configures"
    ORGANIZATION ||--o{ CATEGORY : "defines"
    ORGANIZATION ||--o{ TICKET : "owns"
    CATEGORY ||--o{ TICKET : "classifies"
    USER ||--o{ TICKET : "creates (Requester)"
    USER ||--o{ TICKET : "assigned to (Agent)"
    TICKET ||--o{ TICKET_COMMENT : "contains"
    TICKET ||--o{ TICKET_ACTIVITY : "audits"
    USER ||--o{ NOTIFICATION : "receives"

    ORGANIZATION {
        uuid Id PK
        string Name
        string Slug UK
        int NextTicketSequence
        datetimeoffset CreatedAt
    }

    USER {
        uuid Id PK
        string Email UK
        string PasswordHash
        string FullName
        string AvatarUrl
        bool IsActive
        datetimeoffset CreatedAt
    }

    ORGANIZATION_MEMBER {
        uuid Id PK
        uuid OrganizationId FK
        uuid UserId FK
        string Role "Owner | Admin | Agent | Requester"
        datetimeoffset JoinedAt
    }

    TICKET {
        uuid Id PK
        uuid OrganizationId FK
        string Code "e.g. SIG-1001"
        string Title
        string Description
        string Status "Open | InProgress | WaitingOnCustomer | Resolved | Closed"
        string Priority "Low | Medium | High | Critical"
        uuid CategoryId FK
        uuid RequesterId FK
        uuid AssignedAgentId FK
        string SlaStatus "OnTrack | AtRisk | Breached | Met"
        datetimeoffset FirstResponseDueAt
        datetimeoffset FirstRespondedAt
        datetimeoffset ResolutionDueAt
        datetimeoffset ResolvedAt
        datetimeoffset CreatedAt
        datetimeoffset UpdatedAt
    }

    TICKET_COMMENT {
        uuid Id PK
        uuid OrganizationId FK
        uuid TicketId FK
        uuid AuthorId FK
        string Body
        bool IsInternal "true = solo visible para Staff"
        datetimeoffset CreatedAt
    }

    TICKET_ACTIVITY {
        uuid Id PK
        uuid OrganizationId FK
        uuid TicketId FK
        uuid ActorId FK "nullable for System/SLA Worker"
        string ActivityType "Created | StatusChanged | PriorityChanged | Assigned | SlaAtRisk | SlaBreached"
        string MetadataJson
        datetimeoffset CreatedAt
    }

    SLA_POLICY {
        uuid Id PK
        uuid OrganizationId FK
        string Priority
        int FirstResponseTargetMinutes
        int ResolutionTargetMinutes
    }

    NOTIFICATION {
        uuid Id PK
        uuid OrganizationId FK
        uuid RecipientUserId FK
        uuid TicketId FK
        string Type
        string Title
        string Message
        bool IsRead
        datetimeoffset CreatedAt
    }
```

---

## 2. Matriz de Permisos (RBAC)

| Acción | `Owner` / `Admin` | `Agent` | `Requester` |
| :--- | :---: | :---: | :---: |
| Gestionar organización, miembros, categorías y políticas SLA | Sí | No | No |
| Ver dashboard operativo global y alertas SLA | Sí | Sí | No |
| Ver todos los tickets de la organización | Sí | Sí | No (solo los propios) |
| Crear tickets | Sí | Sí | Sí |
| Asignarse / reasignar tickets y cambiar prioridad/estado | Sí | Sí | Solo cerrar/reabrir propios |
| Escribir respuestas públicas en tickets autorizados | Sí | Sí | Sí (en los propios) |
| Ver y escribir **Notas Internas** (`IsInternal = true`) | Sí | Sí | **Nunca** |
| Ver presencia de otros agentes (Agent Collision Detection) | Sí | Sí | No |

---

## 3. Máquina de Estados del Ticket

```mermaid
stateDiagram-v2
    [*] --> Open : Ticket creado
    Open --> InProgress : Agente toma / responde
    InProgress --> WaitingOnCustomer : Requiere info del cliente
    WaitingOnCustomer --> InProgress : Cliente responde
    Open --> Resolved : Resolución directa
    InProgress --> Resolved : Solución aplicada
    WaitingOnCustomer --> Resolved : Resuelto por agente
    Resolved --> Closed : Confirmado por cliente / Auto-cierre
    Resolved --> InProgress : Cliente reabre el ticket
    Closed --> InProgress : Reapertura excepcional (Staff)
```

---

## 4. Superficie Principal de la API REST (`/api/v1`)

- **Auth & Onboarding**
  - `POST /api/v1/auth/register-organization` — Crea organización + usuario `Owner` + políticas SLA default.
  - `POST /api/v1/auth/login` — Emite JWT + Refresh Token.
  - `POST /api/v1/auth/refresh` — Rota Refresh Token.
  - `POST /api/v1/auth/demo-login` — *(Etapa 5)* Acceso 1-click para evaluación de portfolio (`role: Admin | Agent | Requester`).
  - `GET /api/v1/auth/me` — Perfil actual, organización activa y permisos.
- **Organizations & Team**
  - `GET /api/v1/organization/members` | `POST /api/v1/organization/members` | `PATCH /api/v1/organization/members/{id}/role`
  - `GET /api/v1/categories` | `POST /api/v1/categories`
  - `GET /api/v1/sla-policies` | `PUT /api/v1/sla-policies`
- **Tickets & Collaboration**
  - `GET /api/v1/tickets` — Filtros por `status`, `priority`, `slaStatus`, `assignedTo`, `categoryId`, `search`, paginación y ordenamiento.
  - `POST /api/v1/tickets` — Crea ticket con código secuencial por tenant (ej. `SIG-1001`) y calcula metas SLA.
  - `GET /api/v1/tickets/{id}` — Detalle completo + SLA + contadores.
  - `PATCH /api/v1/tickets/{id}/status` | `PATCH /api/v1/tickets/{id}/assign` | `PATCH /api/v1/tickets/{id}/priority`
  - `GET /api/v1/tickets/{id}/comments` (filtra `IsInternal` automáticamente si el usuario es `Requester`).
  - `POST /api/v1/tickets/{id}/comments`
  - `GET /api/v1/tickets/{id}/activities` — Timeline de auditoría.
- **Analytics & Notifications**
  - `GET /api/v1/dashboard/summary` — KPIs operativos cacheados en Redis.
  - `GET /api/v1/notifications` | `PATCH /api/v1/notifications/{id}/read` | `POST /api/v1/notifications/read-all`
