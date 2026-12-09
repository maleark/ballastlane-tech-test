# IT Equipment Inventory — Full Stack .NET Technical Assessment

## 1. Project Overview & User Story

This project is a full-stack IT Equipment Inventory management system built with **.NET 10 (ASP.NET Core Web API)** and an **Angular 20** frontend, following **Clean Architecture** principles and **Test-Driven Development (TDD)** without using Entity Framework, Dapper, or MediatR.

### User Story
> **As an** authenticated IT administrator,  
> **I want to** securely log in and manage the company's equipment inventory (create, view, update status/assignment, and delete assets),  
> **So that** I can maintain accurate, up-to-date visibility of all hardware assets.

### Core Business Rules
- **Unique Asset Tag:** Two equipment items cannot share the same `AssetTag` (case-insensitive, normalized to uppercase).
- **Required Fields:** `AssetTag`, `Name`, and `Category` are mandatory.
- **Controlled Lifecycle Status:** Equipment status must be one of `Available`, `Assigned`, `Maintenance`, or `Retired`.
- **Assignment Consistency:** An item marked as `Assigned` must specify `AssignedTo`; moving an item to `Available` automatically clears `AssignedTo`.

---

## 2. Architecture & Solution Structure

The backend follows **Clean Architecture** (Dependency Rule: inner layers have zero knowledge of outer layers) with two decoupled Web APIs sharing stateless JWT authentication:

```mermaid
flowchart TB
    FE[Angular 20 SPA] -->|Register / Login / Public & Protected Status| AUTH[Auth.Api]
    FE -->|CRUD Operations + Bearer JWT| INV[Inventory.Api]

    AUTH --> APP[Application Layer<br/>Services, Validations, DTOs, Interfaces]
    INV --> APP
    AUTH --> INFRA[Infrastructure Layer<br/>Pure ADO.NET Repositories & Seeder]
    INV --> INFRA

    APP --> DOM[Domain Layer<br/>Entities & Enums]
    INFRA --> APP
    INFRA --> DOM
    INFRA -->|Microsoft.Data.Sqlite| DB[(SQLite Database<br/>Users & Equipment)]
```

### Repository Layout
- `/README.md` — Project overview, thought process, architecture, and setup guide.
- `/GENAI.md` — Generative AI task management API exercise and critical code review.
- `/backend/` — `.NET 10` solution (`Domain`, `Application`, `Infrastructure`, `Auth.Api`, `Inventory.Api`, `UnitTests`).
- `/frontend/` — Angular 20 SPA (Standalone Components, Signals, Reactive Forms, JWT interceptor & route guard).

---

## 3. Thought Process & Architectural Decisions

| Area | Decision | Rationale & Trade-offs |
| :--- | :--- | :--- |
| **Data Persistence** | **SQLite + Pure ADO.NET** (`Microsoft.Data.Sqlite`) | Complies with the no-EF / no-Dapper constraint while demonstrating parameterized SQL, manual `DbDataReader` mapping, and SQL Injection prevention. Zero external setup or exposed cloud credentials in a public repo. *Trade-off:* Not meant for high-concurrency production writes, but swappable via repository interfaces. |
| **API Style** | **Controller-based Web API** | Aligns directly with the ASP.NET Web API requirement, keeps HTTP concerns strictly separated from business logic, and simplifies constructor-injected unit testing. |
| **Service Split** | **Two Web APIs** (`Auth.Api` & `Inventory.Api`) | Fulfils the explicit requirement for a second user/auth API. Both share stateless JWT Bearer validation so services remain decoupled. |
| **Business Orchestration** | **Explicit Services** (No MediatR) | Keeps use cases readable, traceable, and lightweight through standard Dependency Injection without mediator indirection. |
| **Domain Exceptions** | **Semantic Application Exceptions** | `ValidationException`, `NotFoundException`, `ConflictException`, and `UnauthorizedException` keep business rules completely decoupled from HTTP status codes while enabling consistent API error mapping. |
| **DTOs & Mapping** | **C# `record` DTOs + Manual Mapping** | Immutable contracts prevent over-posting (e.g., injecting roles during registration) and avoid third-party mapping overhead. |
| **TDD & Isolation** | **xUnit + Moq (Test Doubles)** | Business logic is tested in complete isolation from SQLite, BCrypt, and JWT generation via injected interfaces (`IEquipmentRepository`, `IPasswordHasher`, `ITokenGenerator`), ensuring fast, deterministic feedback. |
| **Security & Dependencies** | **Pinned `.NET 10` packages + BCrypt** | Resolved transitive vulnerability (`NU1903` in `Microsoft.OpenApi`) by pinning compatible `10.0.*` packages. Passwords are salted and hashed with BCrypt. |
| **ADO.NET & SQL Safety** | **Parameterized `SqliteCommand` + Manual `DbDataReader`** | Every query uses bound parameters to eliminate SQL Injection risks, explicit `DBNull` handling, ISO-8601 UTC timestamps, and `await using` scopes for deterministic resource disposal. |
| **Data Layer Testing** | **Shared In-Memory SQLite (`Mode=Memory;Cache=Shared`)** | Repository tests run against real SQLite SQL execution in memory without touching disk, verifying actual queries, constraints, and mappings fast and deterministically. |
| **Error Handling** | **Global `ExceptionHandlingMiddleware`** | Translates semantic application exceptions into consistent JSON HTTP status codes (`400`, `401`, `404`, `409`) and hides internal stack traces on `500` errors. |
| **Shared Local DB** | **Deterministic SQLite Path** | Both decoupled APIs resolve the same SQLite file under `LocalApplicationData` (configurable via `appsettings.json`), preventing split-database issues regardless of working directory. |
| **Frontend Stack** | **Angular (Standalone + TypeScript)** | Strong compile-time typing aligned with backend DTOs, native Dependency Injection, functional `HttpInterceptor` for automatic Bearer JWT attachment, and route guards for clean access control. |

### AI-Assisted Code Review & Hardening Triage

After merging the Angular 20 frontend into `main`, a read-only code review was performed on a dedicated hardening branch using an AI coding agent. Findings were triaged based on the local demo scope:

**Implemented Improvements (Medium Priority):**
- **Whitespace Validation (`requiredTrimmed`):** Added a custom Angular `ValidatorFn` in `inventory.ts` so whitespace-only values are rejected on the client before triggering unnecessary HTTP requests (while keeping backend validation as the final source of truth).
- **Conditional Cross-Field Validation:** Added a `FormGroup`-level validator requiring a non-blank `Assigned To` value whenever `Status` is set to `Assigned`, displaying an immediate validation message and avoiding manual `valueChanges` subscriptions.
- **Automated Frontend Test Suite (8/8 Passing):** Replaced stale placeholder specs (`app.spec.ts`, `login.spec.ts`, `inventory.spec.ts`) with isolated unit tests using mocked `HttpClient` and router providers to verify component rendering, login flows, and the new form validation rules.

**Production Hardening (Intentionally Deferred for Local Demo):**
- **Externalized JWT Secret:** Demo signing keys are stored in `appsettings.json` so evaluators can run both APIs immediately without manual setup; in production, secrets should be injected via environment variables or a secret manager (e.g., Azure Key Vault) and rotated.
- **Environment-Gated Seeding:** `DatabaseInitializer` seeds the demo admin (`admin@demo.com`) when the table is empty for turnkey evaluation; in production, demo seeding must be restricted to `IsDevelopment()` or disabled.
- **Environment-Specific API URLs:** `api.config.ts` targets `localhost:5001` and `localhost:5002` for local execution; deployed environments should use Angular `environment.ts` file replacements or runtime configuration.

---

## 4. Getting Started

### Prerequisites
- .NET 10 SDK
- Node.js (LTS)

### Running the Backend

Run both APIs simultaneously (either via **Multiple Startup Projects** in Visual Studio or in two separate terminals):

```bash
# Terminal 1 — Auth API (http://localhost:5001)
cd backend
dotnet run --project src/Auth.Api
```

```bash
# Terminal 2 — Inventory API (http://localhost:5002)
cd backend
dotnet run --project src/Inventory.Api
```

OpenAPI specification documents are available in Development mode at:
- `http://localhost:5001/openapi/v1.json`
- `http://localhost:5002/openapi/v1.json`

### Running the Frontend (Angular 20)

```bash
cd frontend
npm install
npm start
```

The web application will be available at `http://localhost:4200`.

### Demo Credentials & Seeded Data
On first startup, `DatabaseInitializer` automatically creates the SQLite schema and seeds sample data if the tables are empty:
- **Demo Admin User:** `admin@demo.com` / `Demo123!`
- **Seeded Equipment:** 4 IT assets (`LT-1001`, `LT-1002`, `MN-2001`, `DK-3001`) across `Available`, `Assigned`, and `Maintenance` states.

### Running Automated Tests (25 Passing)

**Backend (.NET 10 — xUnit + Moq + In-Memory SQLite, 17 tests):**
```bash
cd backend
dotnet test
```

**Frontend (Angular 20 — Jasmine + Karma Headless, 8 tests):**
```bash
cd frontend
npx ng test --watch=false --browsers=ChromeHeadless
```

---

## 5. Generative AI Exercise

The full prompt engineering workflow, generated API sample, and critical code review for the Task Management RESTful API are documented in [GENAI.md](./GENAI.md) at the repository root.