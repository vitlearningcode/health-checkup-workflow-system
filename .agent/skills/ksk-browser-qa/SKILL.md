---
name: ksk-browser-qa
description: Use when running full end-to-end Browser QA on the HealthCheck KSK React 19 UI against the live ASP.NET Core API and PostgreSQL database: enforces 6-role RBAC checks, 1440×900 & 1280×800 viewports, zero console/network errors, zero technical leaks on DOM text, seed data preservation, and P0/P1/P2 reporting.
---

# Skill: HealthCheck KSK Browser QA (`ksk-browser-qa`)

> **Companion References:** Pair with `.agent/skills/ksk-clinical-design/SKILL.md` and `client/DESIGN.md`. All rules in `.agent/rules/` take highest priority.

## 1. Environment Setup & Mandatory Teardown
1. Verify or launch Backend (`src/Ksk.WebApi`) on `http://localhost:5235`:
   ```powershell
   dotnet run --project src/Ksk.WebApi --launch-profile http
   ```
2. Verify or launch Frontend (`client/`) on `http://localhost:5173`:
   ```powershell
   Push-Location client; npm run dev; Pop-Location
   ```
3. Run both as managed background/daemon processes during QA.
4. **Mandatory Teardown:** Terminate **all** background Backend and Frontend processes cleanly as soon as QA finishes (verify no stray `dotnet` / `node` dev server processes remain listening on `:5235` or `:5173`).

## 2. 6-Role Verification Matrix (`Ksk@2026!`)
| Username | Primary Role(s) | Key Verification |
| :--- | :--- | :--- |
| `admin` | `ADMIN` | Full sidebar access (`/admin/*`, `/catalog/*`, `/reception`, `/billing`, `/corporate-contracts`, `/vitals`, `/clinical-stations`, `/diagnostics`, `/conclusions`, `/dashboard`). |
| `letan01` | `RECEPTIONIST` | Shows Reception, Corporate, Dashboard, Read-only Catalog; hides `/admin/*`, `/billing`, `/vitals`, `/clinical-stations`, `/diagnostics`, `/conclusions`; direct URL access is blocked by `RoleGuard`. |
| `thungan01` | `CASHIER` | Shows Billing, Dashboard, Read-only Catalog; blocks Reception/Clinical/Admin URLs. |
| `dieuduong01` | `NURSE` | Shows Vitals, Read-only Catalog; blocks Billing/Admin/Conclusions URLs. |
| `bs.noi01` | `SPECIALTY_DOCTOR`, `CONCLUDING_DOCTOR`, `CLINICAL_DIRECTOR` | Shows Vitals, Clinical Stations (with Internal Medicine `a–h` batch view), Diagnostics, Conclusions, Dashboard; blocks `/admin/*` and `/billing`. |
| `cls.khoa01` | `LAB_TECH`, `DIAGNOSTIC_DOCTOR` | Shows Diagnostics worklist, Read-only Catalog; blocks Reception/Billing/Conclusions/Admin URLs. |

Verify **both** sidebar visibility **and** direct URL navigation blocking via `RoleGuard`.

## 3. 2-Viewport Responsive Matrix
Test every critical screen at both viewports:
- **`1440×900`** — primary clinical workstation desktop.
- **`1280×800`** — standard hospital laptop.

Assertions per screen & viewport:
- No broken/overlapping headers, modals, drawers, or summary strips.
- No page-level horizontal overflow: `document.documentElement.scrollWidth <= window.innerWidth`.
- Primary action column in data tables remains visible or cleanly reachable without clipping.
- On long clinical review pages (`/conclusions/:caseId`), `<StickyPatientContextBar />` stays pinned cleanly (`sticky top-[52px] z-20`) directly below the `52px` topbar during deep scrolling.

## 4. Zero Runtime Errors Standard
Across all navigated screens, tabs, modals, and drawers:
- **0 Console Errors** (`console.error`).
- **0 Uncaught Page Errors** (`window.onerror` / unhandled promise rejections).
- **0 Network `4xx/5xx`** responses (excluding intentional negative security/concurrency tests such as `403 Forbidden` or `409 Conflict`).

## 5. Zero Technical Leaks DOM Standard
Inspect `document.body.innerText` across every visited page (including open modals, drawers, filters, selects, and table footers) for forbidden technical leakage:
- **Raw backend enums:** `READY_FOR_CONCLUSION`, `CONCLUDED_LOCKED`, `AMENDED`, `REGISTERED`, `IN_PROGRESS`, `EXEMPTED`, `PENDING`, `ORDERED`, `RESULTED`, `CANCELLED`, `DOCTOR_SUPPLEMENTAL`, `PACKAGE_MANDATORY`, `ON_DEMAND_SELECTED`, `CONTRACT_DEBT`, `UNPAID`, `PAID`, `ON_DEMAND`, `STUDY_OR_WORK`, `PERIODIC`, `DRIVER_LICENSE`, `ACTIVE`, `DRAFT`, `RETIRED`, `NUMERIC`, `TEXT`, `BOOLEAN`, `ENUM`, `PANEL_JSON`, `CASH`, `BANK_TRANSFER`, `CORPORATE_DEBT`, `DIABETES`, `HIGH`, `LOW`, `ABNORMAL`, `CRITICAL`, `PERSONAL_ID`, `SPECIALTY_DOCTOR`, `CONCLUDING_DOCTOR`, `CLINICAL_DIRECTOR`, `RECEPTIONIST`, `CASHIER`, `NURSE`, `LAB_TECH`, `DIAGNOSTIC_DOCTOR`, `ADMIN`.
- **Database schema/table/column names:** `IAM.USER_ACCOUNTS`, `IAM.PRACTITIONERS`, `patient_snapshot_json`, `medical_history_json`, `vital_signs`, `rowVersion`, `priceSnapshot`, `audit_logs`, `override_reason`, `is_current`, `supersedes_id`.
- **Raw API route strings:** `/api/v1/...`, `GET /api/...`, `POST /api/...`.
- **Internal engine/architecture/library terms:** `Cách A`, `Mode A`, `Rule Engine`, `Guard Check`, `Worst-Case`, `Dapper`, `ClosedXML`, `QuestPDF`, `RBAC`, `Argon2id`.

Every status, role, data type, purpose, order source, and abnormal flag must render in natural Vietnamese matching Thông tư 25/2026/TT-BYT via `client/src/shared/constants/domain.ts`.

## 6. Seed Data Preservation (`health_check_db`)
- **NEVER** modify, conclude, amend, or cancel **Case 4 (`0004/GKSK-2026`, `00000014-0000-4000-8000-000000000004`)** or **Case 6 (`0006/GKSK-2026`, `00000014-0000-4000-8000-000000000006`)**.
- Prefer read-only inspection against seeded records. If performing an E2E write verification on the UI, create a temporary patient/case and clean/revert safely after testing.

## 7. QA Report Format
Classify every finding cleanly by severity:
- **`P0 (Blocker)`:** Crash, blank screen, runtime/network error blocking a workflow, or broken authorization boundary.
- **`P1 (Workflow & Technical Leak)`:** Incorrect business flow, stale state/cache, or any raw enum / DB identifier / `/api/...` / internal term exposed on the DOM.
- **`P2 (UI & Responsive)`:** Overflow, clipping, misalignment, contrast issue, or spacing polish at `1440×900` or `1280×800`.

Store optional QA screenshots or JSON logs exclusively inside `artifacts/qa-reports/` (gitignored via `.gitignore`). Never commit screenshots or temporary logs.
