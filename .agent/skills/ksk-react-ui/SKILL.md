---
name: ksk-react-ui
description: Use when building React 19 + TypeScript UI screens, TanStack Query/Table hooks, React Hook Form + Zod forms, role-based navigation, or the Dynamic Clinical Parameter Form Renderer. MUST always be loaded together with ksk-clinical-design.
---

# Skill: Frontend React 19 + TypeScript (Clinical SPA)

> **MANDATORY VISUAL DESIGN RULE:** Every task that creates, edits, or styles any React layout, page, component, table, modal, drawer, form, or dashboard **MUST** strictly comply with [`.agent/skills/ksk-clinical-design/SKILL.md`](../ksk-clinical-design/SKILL.md) and [`client/DESIGN.md`](../../../client/DESIGN.md) (*Swiss Clinical Workstation* — light `#FAFBFC` sidebar, `#F6F7F9` canvas, `1px solid #E2E8F0` flat cards without drop shadows, `rounded-md` geometry, `Be Vietnam Pro` + `IBM Plex Mono` `tabular-nums`, high-density tables, and zero pastel pill spam).

## 1. Architecture & Feature Folders (`client/src/`)
- `app/`: Router, AuthProvider, QueryClientProvider, RoleGuard.
- `shared/`: `apiClient` (Axios with JWT interceptor + 401 refresh + RFC 7807 Vietnamese toast), shadcn/ui primitives, currency/date formatters.
- `features/`:
  - `auth` (Login + role switcher display)
  - `catalog` (Specialties 2-level tree, Diagnostic Services & Pricing, Template Versions & Parameters, Service Packages)
  - `reception` (Patient lookup/create, Individual Registration + 22-question History Form, ON_DEMAND picker)
  - `corporate` (Contracts, Excel Upload/Validate/Error Download/Commit, Exam-Day Check-In desk)
  - `billing` (Cashier intake confirmation — Upfront Intake Billing)
  - `stations` (Nurse Vitals with live BMI preview, Specialty Doctor Queue + Dynamic Clinical Form + Supplemental Order modal + Exempt modal)
  - `diagnostics` (CLS Queue + Numeric/Text/Panel JSON result entry with live abnormal preview)
  - `conclusion` (Concluding Doctor review cockpit, Rule Engine suggestion vs Override, v1 Lock, Amended v2+, PDF Mẫu 03 download)
  - `history` (Patient multi-year KSK timeline & version diff viewer)
  - `dashboard` (KPI cards, Classification I–V chart, Station queue monitor, Revenue summary)

## 2. Dynamic Clinical Parameter Form Renderer
- Fetch `clinical_parameter_defs` for `(templateVersionId, specialtyId)` filtered by `patient.gender`.
- Render inputs dynamically by `data_type`:
  - `NUMERIC`: `<Input type="number" step="any" />` with `unit` suffix, client-side Zod check for `[valid_min, valid_max]`, live badge highlight (`LOW`/`HIGH`) using gender-specific `[normal_min, normal_max]`.
  - `ENUM`: `<Select>` populated from `enum_options_json` (`code` → `label`).
  - `BOOLEAN`: `<Checkbox>` or `<Switch>`.
  - `TEXT`: `<Textarea>` / `<Input>`.
- For `NOI` multi-station convenience: allow an Internal Medicine doctor assigned to `NOI` to switch smoothly across tabs `a. Tuần hoàn` .. `h. Tâm thần` within the same case drawer.
