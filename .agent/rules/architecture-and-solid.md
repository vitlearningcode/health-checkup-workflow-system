# Architecture & SOLID Rules — HealthCheck (Quản lý Quy trình Khám Sức Khỏe)

## 1. Tech Stack & Architectural Style
- **Architecture:** Pragmatic Modular Monolith + Clean Architecture (DDD-lite).
- **Backend:** .NET 10 (LTS), ASP.NET Core Web API, EF Core 10 (Npgsql) for writes/aggregates, Dapper for read-heavy queries (Dashboard, Patient History, Search), MediatR (CQRS), FluentValidation, QuestPDF, ClosedXML.
- **Database:** PostgreSQL 17/18 — Database-First SQL already finalized (6 Schemas: `iam`, `catalog`, `ksk`, `billing`, `diagnostics`, `audit`; 22 tables; 9 Triggers; 9 Partial Unique Indexes). **NEVER alter the schema or drop DB triggers/constraints without explicit user approval.**
- **Frontend:** React 19 + TypeScript (Vite, strict mode), TanStack Query, TanStack Table, React Hook Form + Zod, shadcn/ui.
- **Password Hashing:** Argon2id PHC standard (`$argon2id$v=19$m=19456,t=2,p=1$...`, 16-byte salt, 32-byte hash) via `Isopoh.Cryptography.Argon2`, wrapped behind `IPasswordHasher`.

## 2. Module Boundaries (STRICT)
There are 4 bounded modules: `Iam`, `HealthCheck` (owns `ksk` + `catalog` + `audit` writes), `Billing`, and `Diagnostics`.
- Each module consists of two projects: `Ksk.Modules.<Name>.Contracts` (public interfaces & DTOs) and `Ksk.Modules.<Name>` (internal Domain/Application/Infrastructure/Presentation).
- **Rule 1 (No Direct Cross-Module Implementation Reference):** Module A may ONLY reference `Ksk.Modules.B.Contracts`. NEVER reference `Ksk.Modules.B` directly.
- **Rule 2 (Zero Cross-Schema FK to Satellites):** Never add foreign keys in EF Core or SQL crossing into/out of `billing` or `diagnostics`. Validate cross-module IDs (`exam_case_id`, `diagnostic_service_id`, `ordered_from_station_id`) via Contract interfaces (`IExamCaseExistenceChecker`, `IDiagnosticServiceLookup`).
- **Rule 3 (Composition Root Only in WebApi):** Only `Ksk.WebApi` registers all module DI extensions (`AddIamModule`, `AddHealthCheckModule`, `AddBillingModule`, `AddDiagnosticsModule`).

## 3. Practical SOLID Enforcement
- **S — Single Responsibility (SRP):** One MediatR Command/Query + Handler + Validator per use case (e.g., `RegisterExamCaseCommand`, `CheckInCorporateCaseCommand`, `ConcludeCaseCommand`). No God Services (>300 lines). Endpoints/Controllers stay thin (validate → `sender.Send(...)` → map `Result<T>` to HTTP).
- **O — Open/Closed (OCP):** Use Strategy Pattern for extensible clinical rules:
  - `IConclusionRuleStrategy` (`WorstCaseAdultRule` for Mẫu 03, `OnDemandNoClassificationRule` for `ON_DEMAND`; future Mẫu 01/02/04 add new classes without modifying `ConcludeCaseHandler`).
  - `IParameterValueValidator` (one implementation per `NUMERIC`, `TEXT`, `BOOLEAN`, `ENUM`).
  - `IPdfFormRenderer` (one renderer per `form_code`).
- **L — Liskov Substitution (LSP):** All implementations of `IBillingGateway`, `IParameterValueValidator`, `IConclusionRuleStrategy` must honor base contracts and return consistent `Result` / `ValidationResult` objects without throwing `NotImplementedException` or silently skipping checks.
- **I — Interface Segregation (ISP):** Split write repositories from read queries (`IExamCaseRepository` for Aggregates vs `IExamCaseReadQueries` / `IDashboardReadQueries` via Dapper). Expose narrow cross-module contracts (e.g., `IExamCaseExistenceChecker` instead of exposing full `ExamCase` entities).
- **D — Dependency Inversion (DIP):** `Domain` and `Application` layers depend ONLY on abstractions (`IClock`, `IPasswordHasher`, `IAuditLogWriter`, `IUnitOfWork`, `IExcelParser`, `IPdfGenerator`). Concrete Npgsql/EF Core/QuestPDF/ClosedXML/Argon2 code lives strictly in `Infrastructure`.
- **Anti-Overengineering Guard:** Do NOT create redundant interfaces for DTOs, Records, Value Objects, Entities, or pure static helper functions.
