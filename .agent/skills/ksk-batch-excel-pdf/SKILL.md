---
name: ksk-batch-excel-pdf
description: Use when building Corporate Contract Excel batch import (ClosedXML validation, SHA-256 idempotency, error feedback file, Commit, Check-in) and PDF Mẫu 03 / Corporate Summary export (QuestPDF).
---

# Skill: Corporate Batch Excel (ClosedXML) & PDF Mẫu 03 (QuestPDF)

## 1. Corporate Batch Import Flow (ClosedXML)
1. **Upload & Validate (`POST /api/v1/corporate-contracts/{id}/batch-imports`):**
   - Compute SHA-256 hash of uploaded `.xlsx`. Rely on `uq_batch_file_idempotency` (excludes `FAILED`/`CANCELLED`) to reject duplicate uploads with `409 Conflict`.
   - Parse rows into `ksk.batch_import_rows`: validate 12-digit VN CCCD, DOB age >= 18, gender `MALE`/`FEMALE`, no duplicate CCCD inside file (`SKIPPED_DUPLICATE`) or already active in contract.
   - Set job status to `VALIDATED` (never auto-commit silently).
2. **Cancel Validated Job (`POST .../cancel`):** Allowed while `status == 'VALIDATED'` → sets `CANCELLED` so HR/Receptionist can fix contract packages and re-upload the exact same file.
3. **Export Row Errors (`GET .../error-report`):** Generate `.xlsx` highlighting `INVALID` and `SKIPPED_DUPLICATE` rows with exact Vietnamese error messages for HR.
4. **Commit Valid Rows (`POST .../commit`):**
   - For each `VALID` row: upsert `ksk.patients`, create `ksk.exam_cases` with `status = 'REGISTERED'`, `billing_status = 'CONTRACT_DEBT'`, `exam_mode = 'CORPORATE_BATCH'`, package selected by gender (`default_package_male_id` / `default_package_female_id`), spawn `PENDING` stations & `ORDERED` CLS.
   - Update job status to `COMPLETED` (all valid) or `PARTIALLY_IMPORTED`.
5. **Exam-Day Check-In (`POST /api/v1/exam-cases/{id}/check-in`):**
   - Transitions corporate `REGISTERED` case → `IN_PROGRESS`, creates `billing.payment_records` (`CORPORATE_DEBT`, `CONFIRMED`), records `history_declared_at`.

## 2. PDF Mẫu 03 Export (QuestPDF)
- Use `QuestPDF.Settings.License = LicenseType.Community`.
- Read **frozen `patient_snapshot_json`** (NEVER live `ksk.patients`) + `medical_history_json` (22 questions + family + treatment + obstetric) + `vital_signs` + all 14 clinical leaf stations (grouping 8 `NOI_*` sub-items a–h under "1. Nội khoa") + `diagnostic_orders` (using `service_name_snapshot` & `ref_range_snapshot`) + current `conclusion_versions` (with version badge if `version_no > 1`).
- Ensure Vietnamese Unicode font (e.g., Times New Roman / Noto Serif / DejaVu Serif) is bundled cleanly so PDF never renders tofu boxes.
