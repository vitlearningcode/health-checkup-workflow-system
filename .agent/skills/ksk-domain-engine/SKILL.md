---
name: ksk-domain-engine
description: Use when implementing HealthCheck core domain logic: ExamCase state machine, Guard Check readiness evaluation, Worst-Case Rule Engine (OCP), ConcludeCase, OpenForAmendment, CancelAmendment, ReConcludeCase, Station reopening, and Audit Log recording.
---

# Skill: HealthCheck Domain Engine (State Machine, Guard Check & Rule Engine)

## 1. ExamCase State Machine (6 States)
- `REGISTERED` → `IN_PROGRESS`:
  - `INDIVIDUAL`: via `ConfirmPayment` (`billing_status = 'PAID'`).
  - `CORPORATE_BATCH`: via `CheckInCorporateCase` (contract `ACTIVE`, `billing_status = 'CONTRACT_DEBT'`).
- `IN_PROGRESS` → `READY_FOR_CONCLUSION` (auto via `EvaluateReadiness`):
  - `vital_signs` exists if `requires_vitals == true`.
  - 100% `station_executions` where `is_required == true` are `COMPLETED` or `EXEMPTED`.
  - 100% `diagnostic_orders` where `is_required == true` (excluding `CANCELLED`) are `RESULTED`.
- `READY_FOR_CONCLUSION` → `IN_PROGRESS` (auto rollback):
  - Triggered whenever a doctor calls `AddSupplementalStation`, `AddSupplementalDiagnostic`, or `ReopenStation` (`COMPLETED → IN_PROGRESS`), preventing the concluding doctor from signing stale data.
- `READY_FOR_CONCLUSION` → `CONCLUDED_LOCKED` (`ConcludeCase`):
  - Verify concluding practitioner has `can_conclude_ksk == true` and valid non-expired `license_expiry_date`.
  - **Refresh `patient_snapshot_json` one final time from `ksk.patients`** right before locking (captures any typo fixes made during `IN_PROGRESS`), then freeze permanently.
  - Run `IConclusionRuleStrategy`, require `override_reason` (>= 5 chars) if `final_classification != suggested_classification`.
  - Create `ConclusionVersion` (`version_no = 1`, `is_current = true`), set `concluded_at`, `valid_until_date` (default +12 months for `STUDY_OR_WORK`/`PERIODIC`), write `AuditLog`.
- `CONCLUDED_LOCKED` → `AMENDED` (`OpenForAmendment`):
  - Restricted to `CONCLUDING_DOCTOR` or `CLINICAL_DIRECTOR`. Require `pending_amendment_reason` (>= 10 chars). Set `amendment_has_changes = false`.
  - **CRITICAL:** Any edits to `vital_signs`, `station_executions`, `clinical_observations`, or `diagnostic_orders` while in `AMENDED` MUST keep `exam_cases.status == 'AMENDED'` and set `amendment_has_changes = true`.
- `AMENDED` → `CONCLUDED_LOCKED` (`CancelAmendment` OR `ReConcludeCase`):
  - `CancelAmendment`: Allowed ONLY if `amendment_has_changes == false`. Clears pending amendment columns; creates NO v2 record.
  - `ReConcludeCase`: Re-runs 100% Guard Check + Rule Engine, flips old conclusion `is_current = false`, inserts `version_no + 1` with `supersedes_id = oldId`, clears amendment fields, locks `CONCLUDED_LOCKED`, writes `AuditLog`.
- `REGISTERED` / `IN_PROGRESS` → `CANCELLED` (`CancelCase`):
  - Requires `cancel_reason` (>= 5 chars). Forbidden if `CONCLUDED_LOCKED` or `AMENDED`.

## 2. Rule Engine (Open/Closed Principle)
Define `IConclusionRuleStrategy`:
- `bool CanHandle(ExamCaseContext ctx)`
- `RuleEvaluationResult Evaluate(ExamCaseContext ctx)`

Implementations for Phase 1:
1. `WorstCaseAdultRule` (`conclusion_mode == 'CLASSIFICATION_1_5'` and `purpose_type != 'ON_DEMAND'`):
   - Collect `vital_signs.physical_classification` (if present) and all `COMPLETED` `station_executions.specialty_classification` (ignoring `EXEMPTED`).
   - `suggested_classification = max(classifications)` (1..5 worst-case).
   - Aggregate all abnormal observations (`abnormal_flag != 'NORMAL'`) and abnormal diagnostic orders into `rule_evaluation_snapshot_json`.
2. `OnDemandNoClassificationRule` (`purpose_type == 'ON_DEMAND'`):
   - `suggested_classification = null`, `final_classification = null`; still aggregates abnormal flags for summary display.

## 3. Mandatory Audit Trail
Write to `audit.audit_logs` inside the same transaction for: `CONCLUDE_CASE_V1`, `OPEN_AMENDMENT`, `CANCEL_AMENDMENT`, `RECONCLUDE_CASE_V2`, `CANCEL_CASE`, `EXEMPT_STATION`, `REOPEN_STATION`, `OVERRIDE_CLASSIFICATION`, `ADD_SUPPLEMENTAL_SERVICE`, `TEMPLATE_ACTIVATED`.
