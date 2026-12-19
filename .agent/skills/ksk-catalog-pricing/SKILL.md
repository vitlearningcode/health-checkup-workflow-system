---
name: ksk-catalog-pricing
description: Use when building Specialty 2-level hierarchy, Diagnostic Service catalog, Service Pricing, Template Versioning (DRAFT/ACTIVE/RETIRED/Clone), Clinical Parameter Definitions, Service Packages, and mid-exam supplemental service additions.
---

# Skill: Catalog, Service Pricing & Dynamic Packages

## 1. Two-Level Specialty Tree (`iam.specialties`)
- Root group `NOI` has `is_leaf = false`, `parent_specialty_id = null`, `default_price = 0`.
- Its 8 children (`NOI_TUAN_HOAN`..`NOI_TAM_THAN`) have `parent_specialty_id = NOI.id`, `is_leaf = true`.
- Standalone specialties (`NGOAI`, `SAN_PK`, `MAT`, `TMH`, `RHM`, `DA_LIEU`) have `parent_specialty_id = null`, `is_leaf = true`.
- Only `is_leaf == true` specialties can be attached to `clinical_parameter_defs`, `service_package_items`, or `station_executions`.

## 2. Template Versioning Lifecycle (`catalog.exam_template_versions`)
- `DRAFT`: Editable metadata + `clinical_parameter_defs`.
- `ActivateTemplate(id)`: Transactionally transitions any existing `ACTIVE` version of the same `form_code` to `RETIRED`, then sets target to `ACTIVE`.
- `CloneTemplate(id)`: Creates `version_no + 1` in `DRAFT` and copies all `clinical_parameter_defs`. Never mutate `ACTIVE`/`RETIRED` templates.

## 3. Service Packages & Dynamic Mid-Exam Additions
- A `service_package` bundles `CLINICAL_SPECIALTY` (leaf only) + `DIAGNOSTIC_SERVICE` (validated via `IDiagnosticServiceLookup`) with `base_price` and `applicable_gender` (`ALL`, `MALE`, `FEMALE`).
- When registering a case with a package:
  - Snapshot `exam_cases.package_price_snapshot = package.base_price`.
  - Filter items by `applicable_gender` (`ALL` or matching `patient.gender` — e.g., skip `SAN_PK` for `MALE`).
  - Spawn `station_executions` and `diagnostic_orders` with `order_source = 'PACKAGE_MANDATORY'` and `price_snapshot = 0` (covered by package price).
- When registering `ON_DEMAND` (no package) OR **adding extra services mid-exam while on a package**:
  - `order_source = 'ON_DEMAND_SELECTED'` (patient requests) or `'DOCTOR_SUPPLEMENTAL'` (doctor orders).
  - Snapshot `price_snapshot` from current `iam.specialties.default_price` or `diagnostics.diagnostic_services.default_price`.
  - Do NOT block exam execution when adding supplemental items (Upfront Intake Billing).
- **Total Case Cost Formula (Zero Double-Counting):**
  `Total = package_price_snapshot + SUM(stations.price_snapshot WHERE order_source != 'PACKAGE_MANDATORY') + SUM(diagnostic_orders.price_snapshot WHERE order_source != 'PACKAGE_MANDATORY' AND status != 'CANCELLED')`.
