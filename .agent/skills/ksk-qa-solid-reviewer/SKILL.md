---
name: ksk-qa-solid-reviewer
description: Use after completing any feature or before committing/merging: runs dotnet build/test (xUnit + Testcontainers PostgreSQL), audits SOLID and Modular Monolith boundaries, checks RBAC/IDOR security, and verifies frontend TypeScript build.
---

# Skill: QA, Integration Testing & SOLID Reviewer

## 1. Automated Verification Commands
1. `dotnet build --no-incremental` → MUST pass with **0 Errors, 0 Warnings**.
2. `dotnet test` → Run `Ksk.UnitTests` and `Ksk.IntegrationTests` (Testcontainers PostgreSQL executing `database/01_schema.sql` + `database/02_seed_mau03.sql`).
3. `cd client && npm run build` (`tsc -b && vite build`) → MUST pass with **0 TypeScript errors**.

## 2. Mandatory Integration Tests (Real PostgreSQL Container)
- Verify Argon2id login works against all 9 seeded accounts (`Ksk@2026!`).
- Verify `bs.noi01` (assigned to parent `NOI`) can sign `NOI_TUAN_HOAN`..`NOI_TAM_THAN`, while `bs.ngoai01` gets `403 Forbidden` on `MAT` or `SAN_PK`.
- Verify `ConcludeCase` blocks when any required station/CLS is incomplete, refreshes `patient_snapshot_json`, and locks against subsequent edits.
- Verify `OpenForAmendment` → edit keeps `AMENDED` → `ReConcludeCase` creates `v2` (`is_current=true`) and flips `v1` (`is_current=false`) + writes `audit.audit_logs`.
- Verify `CancelAmendment` works when `amendment_has_changes == false` and is rejected once data has been modified.
- Verify `row_version` concurrency conflict returns `409 Conflict`.
- Verify adding supplemental CLS/specialty mid-exam (`DOCTOR_SUPPLEMENTAL` / `ON_DEMAND_SELECTED`) preserves package price snapshot without double-counting.

## 3. SOLID & Boundary Audit Checklist
- [ ] No module references another module's non-Contracts project.
- [ ] No Cross-Schema FK added to `billing` or `diagnostics`.
- [ ] No handler/service exceeds SRP (~200–300 lines max).
- [ ] No `if/else` switch-explosion replacing `IConclusionRuleStrategy` or `IParameterValueValidator`.
- [ ] No `any` in TypeScript; no raw exception stack traces leaked to client.
