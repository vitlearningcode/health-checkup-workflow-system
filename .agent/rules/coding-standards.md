# Coding Standards & Conventions — HealthCheck

## 1. Language & Naming
- **Code, Identifiers, Endpoints, DB Columns:** English (`PascalCase` for C# types/methods, `camelCase` for JSON/TS variables, `snake_case` for PostgreSQL columns).
- **UI Labels, Validation Messages, Error Descriptions, PDF/Excel Reports:** Natural Vietnamese matching Thông tư 25/2026/TT-BYT (Mẫu số 03 Phụ lục XXIV).
- **No Fake Data / No Hardcoded Bypasses:** Every endpoint must authenticate, authorize, and persist real data to PostgreSQL. Never return mock arrays from API endpoints.

## 2. Backend (.NET 10 / C#)
- Enable `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>`; maintain **0 build warnings**.
- **Error Handling:** Use `Result` / `Result<T>` (`Ksk.SharedKernel`) for expected business/domain failures. Reserve exceptions for truly unexpected infrastructure errors. Map failures to RFC 7807 `ProblemDetails` (`400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict` for concurrency `row_version` or unique index conflicts, `422 Unprocessable Entity` for domain rule violations).
- **Async Everywhere:** Pass `CancellationToken` through every endpoint, handler, repository, and EF/Dapper call.
- **Time:** Inject `IClock` (`DateTimeOffset UtcNow`) instead of calling `DateTime.UtcNow` directly.
- **Database Mapping:** Never rename or drop existing PostgreSQL columns. Use explicit `ToTable("table_name", "schema_name")` and `HasColumnName("snake_case")` in `IEntityTypeConfiguration<T>`.

## 3. Frontend (React 19 / TypeScript)
- `strict: true` in `tsconfig.json`. **Forbid `any`** (use `unknown` + Zod parsing or generated/shared TypeScript interfaces).
- **Mandatory Design System:** Every task creating or modifying React UI screens, layouts, tables, forms, modals, or dashboards MUST load and strictly enforce `.agent/skills/ksk-clinical-design/SKILL.md` and `client/DESIGN.md` (*Swiss Clinical Workstation* — `Be Vietnam Pro` + `IBM Plex Mono` `tabular-nums`, light `#FAFBFC` sidebar, `1px` crisp borders without card shadows, high-density tables, and strict Anti-AI-Slop rules).
- Separate API client functions (`src/features/<feature>/api.ts`), Zod schemas (`schemas.ts`), TanStack Query hooks (`hooks.ts`), and UI components.
- Always invalidate exact TanStack Query keys after mutations (e.g., `['exam-cases', caseId]`, `['stations', specialtyId]`, `['dashboard']`).
- Format currency in VND (`vi-VN`, e.g., `450.000 đ` with `tabular-nums`) and dates in `dd/MM/yyyy` (or `dd/MM/yyyy HH:mm`).
