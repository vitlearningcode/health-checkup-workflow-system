# HealthCheck KSK — Design Tokens & UI Specification (`Swiss Clinical Workstation`)

Reference screen: **Figma — Chi tiết phiên bản biểu mẫu (`Mẫu số 03` · TT 25/2026/TT-BYT)**.
Applies across **Phase 2, Phase 3, and Phase 4** frontend implementations. Always load `.agent/skills/ksk-clinical-design/SKILL.md` alongside this file.

---

## 1. Color Tokens

| Token / Role | Hex | Tailwind / CSS Mapping | Usage |
| :--- | :--- | :--- | :--- |
| **Canvas Background** | `#F6F7F9` | `bg-[#F6F7F9]` / `--color-canvas` | Main page workspace background |
| **Primary Surface** | `#FFFFFF` | `bg-white` / `--color-surface` | Cards, tables, summary strips, topbar, inputs |
| **Sidebar / Footer Surface** | `#FAFBFC` | `bg-[#FAFBFC]` / `--color-sidebar` | Left sidebar (`240px`), table footer bars |
| **Subtle Header / Notice** | `#F8FAFC` | `bg-slate-50` | Table headers (`<thead>`), legal lock strips |
| **Hairline Border** | `#E2E8F0` | `border-slate-200` (`1px solid`) | All cards, tables, summary dividers, sidebar/topbar |
| **Row Hairline** | `#F1F5F9` | `border-slate-100` | Internal table row dividers |
| **Brand Clinical Teal** | `#0F766E` | `teal-700` / `--color-clinical` | Primary buttons, active nav bar (`2px`), focus ring |
| **Brand Clinical Hover** | `#115E59` | `teal-800` | Primary button hover state |
| **Active Nav Tint** | `#F0FDFA` | `bg-teal-50` | Active sidebar link background & subtle outline button hover |
| **Ink Primary** | `#0F172A` | `text-slate-900` | Page titles, codes, primary cell values |
| **Ink Secondary** | `#334155` | `text-slate-700` | Standard body text, clinical descriptions |
| **Ink Muted** | `#64748B` | `text-slate-500` | Table headers, breadcrumbs, metadata labels |
| **Status: Legal Active** | `#047857` / `#10B981` | `text-emerald-700`, dot `bg-emerald-500`, `bg-emerald-50` | `ACTIVE`, `CONCLUDED_LOCKED`, active account/license |
| **Status: Draft / Amended** | `#B45309` / `#F59E0B` | `text-amber-700`, dot `bg-amber-500`, `bg-amber-50` | `DRAFT`, `AMENDED`, pending review |
| **Status: Retired / Locked** | `#475569` / `#94A3B8` | `text-slate-600`, dot `bg-slate-400`, `bg-slate-100` | `RETIRED`, deactivated user/service |
| **Alert: Clinical / Error** | `#B91C1C` / `#EF4444` | `text-red-700`, dot `bg-red-500`, `bg-red-50` | `ABNORMAL`, `HIGH`/`LOW` critical, expired CCHN |

---

## 2. Typography & Numeric Formatting

| Role | Font Family | Weights | Size / Line Height | Rules |
| :--- | :--- | :--- | :--- | :--- |
| **Sans (Vietnamese UI)** | `Be Vietnam Pro` | `400, 500, 600, 700` | Base `13px–14px` | Clean Vietnamese diacritics at high density |
| **Monospace (Clinical/Codes)** | `IBM Plex Mono` | `400, 500` | `11.5px–13px` | Mandatory `font-variant-numeric: tabular-nums` |
| **Eyebrow / Section Label** | `Be Vietnam Pro` | `600` | `11px` (`tracking-wider`, uppercase) | Page eyebrows, sidebar groups, table `<th>` |
| **Page Title (`h1`)** | `Be Vietnam Pro` | `700` | `20px` (`text-xl`, `tracking-tight`) | Main screen header |
| **Card / Section Title (`h2`)** | `Be Vietnam Pro` | `600–700` | `15px` (`text-[15px]`) | Table card headers, modal headers |
| **Table Body Cell** | `Be Vietnam Pro` | `400–500` | `13px` (`text-[13px]`) | Default table cell content |

- Always apply `tabular-nums` (or `font-mono tabular-nums`) to **VND prices (`450.000 đ`)**, **row indices (`01`)**, **template/service/parameter codes**, **age/vital thresholds**, and **counts (`Hiển thị 10 / 38 chỉ tiêu`)**.

---

## 3. Layout, Spacing & Radii

- **Sidebar:** `240px` width (`w-60`), `#FAFBFC`, `border-r border-slate-200`. Active item: `bg-[#F0FDFA] text-[#0F766E] font-semibold` with a `2px solid #0F766E` left indicator bar. Account block + sign-out icon button fixed at bottom.
- **Topbar:** `52px` height (`h-[52px]`), `#FFFFFF`, `border-b border-slate-200`. Left: dynamic breadcrumb. Right: compact role indicator (`• ADMIN`).
- **Workspace Container:** `max-w-[1400px]`, padding `px-6 py-5`, vertical section gap `space-y-4`.
- **Border Radius:**
  - `rounded-md` (`6px`): Cards, tables, summary strips, buttons, inputs, selects, banners, modals.
  - `rounded-sm` (`4px`): Compact semantic status tags.
  - **Disallowed:** `rounded-2xl`, `rounded-3xl`, card `shadow-sm/md/lg`.
- **Summary Strip Pattern:** Single `bg-white border border-slate-200 rounded-md grid divide-x divide-slate-200`, cell padding `px-4 py-3`, zero decorative icon circles.

---

## 4. High-Density Table & Badge Rules

- **Table Density (`1440×900` target: 8–10 visible rows):**
  - Header `<th>`: `bg-[#F8FAFC] px-3 py-2 text-[11px] font-semibold uppercase tracking-wider text-slate-500 border-b border-slate-200`.
  - Body `<td>`: `px-3 py-2 text-[13px] text-slate-700 border-b border-slate-100 align-middle`.
  - Text overflow: `truncate` or `line-clamp-1`; pair codes + names in a tight 2-line cell (`font-mono text-[12px] font-medium text-slate-900` over `text-[13px] text-slate-600`).
  - Footer: `bg-[#FAFBFC] px-4 py-2.5 border-t border-slate-200 text-[12px] text-slate-500 flex items-center justify-between`.
- **Badge Discipline (Anti-Pastel-Spam):**
  - **Semantic Status Only:** Use status dot + subtle semantic tag (`ACTIVE`, `DRAFT`, `RETIRED`, `CONCLUDED_LOCKED`, `AMENDED`, `ABNORMAL`, `HIGH`, `LOW`, expired license).
  - **Plain Metadata:** Render `NUMERIC`, `TEXT`, `ENUM`, `BOOLEAN` in plain `font-mono text-[11.5px] text-slate-500`. Render applicability/flags as dot-joined text (`Tất cả · Bắt buộc`, `Chỉ Nữ · Tùy chọn`).

---

## 5. Phase 3A Operational Patterns (Reception, Billing & Corporate)

- **Compact Binary Segmented Toggle (`[Không] [Có]`):** Used in `MedicalHistoryForm` (22 questions Mẫu số 03) with crisp `1px solid #E2E8F0` group framing, `rounded-md`, keyboard-navigable buttons, and inline detail input revealed strictly beneath rows marked `"Có"`.
- **Medical Print Receipt (`@media print`):** When `PaymentReceiptModal` is open, `body.printing-receipt-modal` isolates `#ksk-printable-receipt` cleanly on a pure `#FFFFFF` page, hiding Sidebar, Topbar, and `.no-print` action buttons without modal scroll clipping.
- **Standardized Billing Terminology:** Always use **"Xác nhận thanh toán đầu vào"** (short nav label: **"Thanh toán đầu vào"**) across every UI label, toast, breadcrumb, and receipt.

---

## 6. Phase 3B Operational Patterns (Vitals, Parallel Specialty Exam & Diagnostics Worklist)

- **Live BMI & Clinical Threshold Feedback:** Vital signs (`heightCm`, `weightKg`, `systolicBp`, `diastolicBp`, `pulseRate`, `temperatureC`), dynamic clinical observations, and diagnostic results render numeric values in `IBM Plex Mono tabular-nums` and reserve semantic badges (`LOW`, `HIGH`, `ABNORMAL`, `CRITICAL`) strictly for out-of-range clinical alerts.
- **Dynamic Clinical Parameter Form & Internal Medicine (`NOI` `a–h`) Batch View:** `DynamicParameterField` renders `NUMERIC`, `TEXT`, `BOOLEAN`, and `ENUM` controls directly from gender-filtered `clinical_parameter_defs`, strictly nulling unused value fields to satisfy Backend strategy validators. Doctors authorized for parent specialty `NOI` can switch seamlessly between single-station exam and the tabbed/accordion batch view (`batch-examine`).
- **Structured `PANEL_JSON` Editor & Concurrency Conflict Banner:** Multi-metric diagnostic orders (`CLS_CBC`, `CLS_URINE`) default to a high-density structured table with optional bidirectional JSON inspection/editing. All Phase 3B write forms track `rowVersion` and display a flat `warning` banner with **"Tải lại dữ liệu mới nhất"** upon HTTP `409 Conflict`.

---

## 7. Clinical Safety & Zero Technical Leaks (Phase 4 & System-wide)

- **Zero Technical Leaks:** Never surface raw enums (`READY_FOR_CONCLUSION`, `CONCLUDED_LOCKED`, `AMENDED`, `IN_PROGRESS`, `REGISTERED`, `EXEMPTED`, `DOCTOR_SUPPLEMENTAL`, `ON_DEMAND`, `STUDY_OR_WORK`, `PERIODIC`, `PANEL_JSON`, `HIGH`, `LOW`, `ABNORMAL`, `CRITICAL`, diagnostic categories), DB names (`patient_snapshot_json`, `medical_history_json`, `vital_signs`, `rowVersion`, `audit_logs`, `override_reason`, `is_current`, `supersedes_id`), or technical/library names (`Rule Engine`, `Guard Check`, `Worst-Case`, `Dapper`, `ClosedXML`, `QuestPDF`, `Cách A`, `Mode A`) in UI copy. Use the Vietnamese dictionaries in `src/shared/constants/domain.ts`.
- **Anti-Alert Fatigue & Squint Test:** Max 1 primary CTA (`#0F766E`) per screen. Reserve clinical rose (`text-[#BE123C]`, `bg-[#FFF1F2]`, `border-[#FECDD3]`) and clinical amber (`text-[#B45309]`, `bg-[#FFFBEB]`, `border-[#FDE68A]`) strictly for real clinical/operational alerts. No green pills on normal values; no emojis; no pastel icon bubbles; no card/table shadows; no `rounded-2xl`/`rounded-3xl`.
- **3-Layer Abnormal Signaling:** Always combine soft background/border + directional/alert symbol + Vietnamese text (`↓ Thấp`, `↑ Cao`, `! Bất thường`, `!! Nguy kịch`). Use `<AbnormalFlagBadge />` everywhere abnormal status is rendered.
- **Number & Unit Separation:** Render clinical values, currency, codes, and percentages with `IBM Plex Mono` (`tabular-nums lining-nums`), and place units (`mmHg`, `mmol/L`, `kg/m²`, `đ`, `%`) at `text-[11px] font-normal text-slate-500` separated from the number using `<ClinicalMetricValue />`.
- **Sticky Patient Context Bar:** On multi-section clinical review screens (`/conclusions/:caseId`), pin `<StickyPatientContextBar />` (`sticky top-[52px] z-20`, `#FFFFFF`, `border-b border-slate-200`) showing identity, age/gender, case code, CCCD, exam purpose, Vietnamese status, quick medical history trigger (amber callout only when positive items exist), and right-side actions.
- **Flat Clinical Dashboard:** Compose KPIs inside one flat `#FFFFFF` `divide-x divide-slate-200` strip. Build daily trend charts with lightweight responsive pure SVG (`#94A3B8` Registered vs. `#0F766E` Concluded, `#F1F5F9` gridlines, flat tooltips). Keep horizontal classification bars restrained (teal/slate for Loại I–III & Khám theo yêu cầu; amber/rose strictly for Loại IV–V).
