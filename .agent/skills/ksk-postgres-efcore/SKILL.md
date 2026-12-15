---
name: ksk-postgres-efcore
description: Use when creating or updating EF Core 10 entities, IEntityTypeConfiguration mappings, DbContext configurations, PostgreSQL queries, or debugging Npgsql / Trigger / Constraint interactions against the 6-schema 22-table KSK database.
---

# Skill: PostgreSQL & EF Core 10 Mapping (KSK Database)

## Schema Inventory (6 Schemas, 22 Tables — Database-First)
1. `iam`: `user_accounts`, `practitioners`, `specialties`, `practitioner_specialties`
2. `catalog`: `exam_template_versions`, `clinical_parameter_defs`, `service_packages`, `service_package_items`
3. `ksk`: `patients`, `corporate_contracts`, `exam_cases`, `batch_import_jobs`, `batch_import_rows`, `vital_signs`, `station_executions`, `clinical_observations`, `conclusion_versions`, `integration_outbox`
4. `billing`: `payment_records` (0 Cross-Schema FK)
5. `diagnostics`: `diagnostic_services`, `diagnostic_orders` (0 Cross-Schema FK)
6. `audit`: `audit_logs` (Append-only `bigint GENERATED ALWAYS AS IDENTITY`)

## Critical EF Core 10 + Npgsql Mapping Rules
- **Arrays (`iam.user_accounts.roles`, `audit.audit_logs.actor_roles`):** Map to `string[]` with `.HasColumnType("varchar(40)[]")`.
- **JSONB Columns:** Map `patient_snapshot_json`, `guardian_snapshot_json`, `medical_history_json`, `enum_options_json`, `raw_payload_json`, `validation_errors_json`, `extra_metrics_json`, `structured_conclusion_json`, `rule_evaluation_snapshot_json`, `payload_json`, `result_details_json`, `before_snapshot`, `after_snapshot` using `.HasColumnType("jsonb")` (serialize with `System.Text.Json`, `JsonDocument`, or typed POCO via `NpgsqlDataSourceBuilder.EnableDynamicJson()`).
- **Computed Stored Column (`ksk.vital_signs.bmi`):** Configure as `.ValueGeneratedOnAddOrUpdate()` and `.HasComputedColumnSql(..., stored: true)` with `PropertySaveBehavior.Ignore` on insert/update so EF Core never sends `bmi` in `INSERT`/`UPDATE`.
- **Optimistic Concurrency (`row_version`):** On `corporate_contracts`, `exam_cases`, `vital_signs`, `station_executions`, `diagnostic_orders`, configure `.IsConcurrencyToken()` and explicitly increment `RowVersion++` inside domain methods before `SaveChangesAsync()`. Map `DbUpdateConcurrencyException` to HTTP `409 Conflict`.
- **INET (`audit.audit_logs.ip_address`):** Map to `System.Net.IPAddress?` with `.HasColumnType("inet")`.
- **No Cross-Schema Navigation Properties for Satellites:** Do NOT configure `.HasOne<ExamCase>()` on `PaymentRecord` or `DiagnosticOrder`, and do NOT configure `.HasOne<DiagnosticService>()` on `ServicePackageItem`. Keep scalar `Guid` properties only.

## Trigger-Safe Save Order (CRITICAL)
PostgreSQL enforces 9 integrity triggers. Always sequence operations inside a single `IDbContextTransaction`:
1. **Template editing:** Only insert/update `clinical_parameter_defs` while parent `exam_template_versions.status == 'DRAFT'`. Never update an `ACTIVE`/`RETIRED` template's structural columns—clone to `version_no + 1` instead.
2. **Conclusion v2+ (Amendment):** First `UPDATE ksk.conclusion_versions SET is_current = FALSE WHERE id = oldId` and call `SaveChangesAsync()`, THEN `INSERT` the new version with `version_no + 1`, `supersedes_id = oldId`, `is_current = TRUE`, and finally `UPDATE ksk.exam_cases SET status = 'CONCLUDED_LOCKED', ...` in the same transaction.
3. **Exemption (`EXEMPTED`):** Delete any draft `clinical_observations` for that `station_execution_id` BEFORE setting `status = 'EXEMPTED'` (`trg_station_integrity_guard` blocks orphan observations).
4. **Audit Logs:** Strictly `INSERT` only. Never track/update/delete `AuditLog` entities (`trg_audit_immutable_row`).

## PostgreSQL Error Translation
Catch `PostgresException` (via `DbUpdateException.InnerException`) and map:
- `23505` (`unique_violation`): Return `409 Conflict` with specific Vietnamese message based on `ConstraintName` (e.g., `uq_exam_cases_open_per_patient_purpose`, `uq_batch_file_idempotency`, `uq_diag_order_pending`).
- `23514` (`check_violation`) & `P0001` (Trigger `RAISE EXCEPTION`): Return `422 Unprocessable Entity` with clear Vietnamese domain message.
