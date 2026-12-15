---
name: ksk-dashboard-history
description: Use when building Dapper read-models for the Management Dashboard (daily KPIs, station bottleneck queues, classification I-V distribution, revenue breakdown, corporate progress) and Patient KSK History timeline.
---

# Skill: Dashboard & Patient History (Dapper Read-Models)

## 1. Strict CQRS Read Separation (ISP)
- Implement `IDashboardReadQueries` and `IPatientHistoryReadQueries` using **Dapper** with parameterized raw SQL (no EF Core change tracking overhead).
- Leverage existing DB indexes: `ix_exam_cases_status_date`, `ix_exam_cases_contract`, `ix_stations_specialty_queue`, `ix_diag_orders_case`, `ix_audit_entity`.

## 2. Dashboard Metrics (`/api/v1/dashboard/summary?from=...&to=...&contractId=...`)
- **Case Funnel Counts:** `REGISTERED`, `IN_PROGRESS`, `READY_FOR_CONCLUSION`, `CONCLUDED_LOCKED`, `AMENDED`, `CANCELLED`.
- **Health Classification Distribution:** Count of `final_classification` (Loại I–V) from `ksk.conclusion_versions WHERE is_current = TRUE`.
- **Station Queue Bottlenecks:** Pending/In-Progress counts grouped by `iam.specialties` leaf name.
- **Revenue Breakdown:**
  - Package revenue: `SUM(ec.package_price_snapshot)` where `billing_status IN ('PAID', 'CONTRACT_DEBT')` and `status != 'CANCELLED'`.
  - Supplemental specialty revenue: `SUM(se.price_snapshot)` where `se.order_source != 'PACKAGE_MANDATORY'`.
  - Supplemental CLS revenue: `SUM(do.price_snapshot)` where `do.order_source != 'PACKAGE_MANDATORY' AND do.status != 'CANCELLED'`.
- **Corporate Contract Progress:** Expected headcount vs Registered vs Checked-in (`IN_PROGRESS`+) vs Concluded.

## 3. Patient KSK History (`/api/v1/patients/{patientId}/exam-history`)
- List all `ksk.exam_cases` for `patient_id` ordered by `registered_at DESC`.
- Include each case's `patient_snapshot_json` (showing historical workplace/address at that exam date), `vital_signs` (BMI/BP trend), full `conclusion_versions` history (`v1`, `v2+` with `amendment_reason`), and abnormal flags.
