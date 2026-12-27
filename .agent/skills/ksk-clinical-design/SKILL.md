---
name: ksk-clinical-design
description: Mandatory visual design system and anti-AI-slop rules for the HealthCheck React 19 UI. Always load alongside ksk-react-ui when creating, styling, or refining any layout, component, table, form, or dashboard.
---

# Skill: Swiss Clinical Workstation Design System (`ksk-clinical-design`)

> **Mandatory Companion Reference:** Always pair this skill with [`client/DESIGN.md`](../../../client/DESIGN.md) and `ksk-react-ui`. Every Phase 2–4 screen, modal, drawer, table, form, and dashboard must conform strictly to this visual language derived from the Figma reference (`Chi tiết phiên bản biểu mẫu — Mẫu 03`).

## 1. Aesthetic Direction — Swiss Clinical Workstation
HealthCheck KSK is a legal, clinical workstation aligned with **Thông tư 25/2026/TT-BYT** — not a consumer SaaS landing page. Interfaces must feel surgical, calm, scannable, and high-density so nurses, technicians, cashiers, doctors, and administrators can inspect clinical records and legal catalogs accurately on `1440×900` displays without visual fatigue.

## 2. Surfaces, Borders & Elevation
- **Application Canvas:** `#F6F7F9` (`--color-canvas`, light clinical neutral gray).
- **Panels / Cards / Tables / Topbar:** Pure `#FFFFFF` (`--color-surface`) framed by a crisp `1px solid #E2E8F0` (`border-slate-200`) border.
- **Secondary / Chrome Surfaces:** `#FAFBFC` for the left sidebar and subtle table footers; `#F8FAFC` (`bg-slate-50`) for table headers and legal immutability strips.
- **Zero Card Shadow Rule:** Remove blurry drop shadows (`shadow-sm`, `shadow-md`, `shadow-lg`, `shadow-xl`) from all cards, summary strips, and data tables. Separation comes strictly from `1px` borders and surface contrast.
- **Floating Overlays Only:** Subtle elevation (`shadow-lg` / `shadow-xl`) is reserved exclusively for floating layers (`Modal`, `Drawer`, `ConfirmDialog`, `Toast`, `Popover`).

## 3. Sidebar & Topbar Architecture
- **Light Clinical Sidebar (NEVER dark navy/slate-900):**
  - Background `#FAFBFC`, fixed width `240px` (`w-60` on desktop), right border `1px solid #E2E8F0`.
  - Brand header: `32×32` medical teal (`#0F766E`) rounded-md emblem with crisp white medical cross, title `HealthCheck KSK` (`14px` bold `#0F172A`), subtitle `TT 25/2026/TT-BYT` (`11px` monospace `#64748B`).
  - Section headers: `11px` uppercase, `tracking-wider`, semibold `#64748B`.
  - **Active Nav Item:** Background `#F0FDFA`, left indicator bar `2px solid #0F766E`, icon + label `#0F766E` (`font-semibold`).
  - **Inactive Nav Item:** `#475569` (`text-slate-600`), `13px`, hover `#F1F5F9` (`hover:bg-slate-100/80 hover:text-slate-900`).
  - **Sidebar Footer:** Pinned at bottom (`border-t border-slate-200`), displaying compact account identity (full name + role code in monospace) and a clean icon action button to sign out.
  - **Real Routes Only:** Only render navigation links for implemented, working routes of the current phases. Never render dead links or unimplemented placeholder menus.
- **Compact Topbar (`52px` / `h-13`):**
  - Background `#FFFFFF`, bottom border `1px solid #E2E8F0`.
  - **Left:** Dynamic contextual Breadcrumb (`Section > Page > Entity Code`), with `>` separators and the terminal entity/page highlighted in `#0F172A` (`font-medium`, monospace when showing a code).
  - **Right:** Compact role status indicator (`• ADMIN`, `• DOCTOR`, etc. — dot + monospace role code). Do not duplicate the logout button in the topbar, and never render fake `Ctrl+K` search inputs unless global command search is genuinely implemented.

## 4. Geometry, Summary Strips & High-Density Data Tables
- **Tight Radii:**
  - Cards, panels, buttons, inputs, selects, banners: `rounded-md` (`6px`).
  - Inline status tags & code chips: `rounded-sm` (`4px`).
  - **FORBIDDEN:** `rounded-2xl` or `rounded-3xl` on data cards, tables, or forms.
- **Unified Summary Strip (KPI / Metadata Bar):**
  - Group 3–5 top-level metrics inside **one single `#FFFFFF` container** (`border border-slate-200 rounded-md`) split vertically with `divide-x divide-slate-200` (stacking cleanly on small screens via `divide-y sm:divide-y-0 sm:divide-x`).
  - Each cell uses pure typographic hierarchy: `12px` muted label (`text-slate-500`) over `14px–16px` semibold `#0F172A` value (`font-mono` / `tabular-nums` where numeric or coded).
- **High-Density Clinical Tables:**
  - Must comfortably display **8–10 rows above the fold** on a `1440×900` viewport.
  - Header row: `bg-[#F8FAFC]`, `border-b border-slate-200`, `11px` (`text-[11px]`), `uppercase`, `tracking-wider`, `font-semibold`, `text-slate-500`, cell padding `py-2 px-3`.
  - Data cells: `py-2 px-3`, base font size `13px` (`text-[13px]`), `leading-snug`, row divider `border-b border-slate-100`, subtle hover `hover:bg-slate-50/80`.
  - Prevent ugly multi-line wrapping with `truncate`, `line-clamp-1`, or intentional 2-line code+label stacking (`CODE` in `12px` `font-mono font-medium text-slate-900` above `Vietnamese Name` in `13px` `text-slate-600`).
  - Table footer bar: `px-4 py-2.5 bg-[#FAFBFC] border-t border-slate-200 text-[12px] text-slate-500` showing exact live row count (`Hiển thị X / Y ...` with `tabular-nums`).

## 5. Typography & Numeric Precision
- **Primary UI Font (Vietnamese):** `Be Vietnam Pro` (`400`, `500`, `600`, `700`) — engineered specifically for Vietnamese diacritics at compact `12px–14px` clinical densities.
- **Technical / Clinical Monospace Font:** `IBM Plex Mono` (`400`, `500`) paired with `tabular-nums`.
- **Mandatory `font-mono` + `tabular-nums` Targets:**
  - Case codes, template codes (`TT25_PL24_MAU03_ADULT`), specialty/service/package/parameter codes (`TH_HEART_RATE`).
  - Data types (`NUMERIC`, `TEXT`, `ENUM`, `BOOLEAN`).
  - Row index numbers (`01`, `02`, ...), version tags (`v1`, `v2`), license numbers (`CCHN`), timestamps, vital signs, lab reference ranges, and **VND currency amounts** (`450.000 đ`).

## 6. Anti-AI-Slop Ban List (STRICT ENFORCEMENT)
1. **NO Pastel Pill Spam on Routine Metadata:**
   - **FORBIDDEN:** Wrapping routine technical metadata (`NUMERIC`, `TEXT`, `ENUM`, `BOOLEAN`, `Tất cả`, `Bắt buộc`, `Tùy chọn`, `Cấp 1`, `Cấp 2`, `Khám chuyên khoa`, `CLS`) in colorful pastel pill badges.
   - **REQUIRED:** Render data types as clean uppercase monospace text (`font-mono text-[11.5px] text-slate-500`). Render applicability/attributes as concise dot-separated text (`Tất cả · Bắt buộc`, `Chỉ Nữ · Tùy chọn`, `Chỉ Nam · Bắt buộc`).
   - **Semantic Color Exception:** Semantic colors (dot + colored label or compact `rounded-sm` border tag) are strictly reserved for:
     - **Legal / Lifecycle Lifecycle States:** `ACTIVE` (emerald/teal dot), `DRAFT` (amber), `RETIRED` / `INACTIVE` (slate), `CONCLUDED_LOCKED` (teal/emerald), `AMENDED` (amber/indigo).
     - **Clinical & Compliance Alerts:** `ABNORMAL`, `HIGH`, `LOW`, expired practicing certificate (`Hết hạn CCHN`), or locked/error alerts.
2. **NO Decorative Pastel Icon Circles on KPI / Summary Cards:**
   - Never add rounded pastel icon bubbles next to summary counters or metadata strips. Let numbers and labels speak clearly through typographic contrast.
3. **NO Gradients, Glassmorphism, Fake Search Boxes, or Dead Menus:**
   - Never use `bg-gradient-to-*` buttons/headers, `backdrop-blur` glass cards, non-functional `Ctrl+K` inputs, or disabled/fake sidebar items for future phases.
4. **Clinical Preview Semantics for Gender Filters:**
   - Gender filters on clinical parameter or package catalogs must clearly express **patient-centric clinical preview semantics**:
     - `Xem trước theo người khám: Tất cả` (shows all parameters)
     - `Người khám: Nam` (shows `ALL` + `MALE`, hiding `FEMALE` items such as Sản phụ khoa)
     - `Người khám: Nữ` (shows `ALL` + `FEMALE`, hiding `MALE`-only items)

## 7. Clinical Safety & Zero Technical Leaks
1. **Zero Technical Leaks (Hard Rule):**
   - **FORBIDDEN** on any user-facing screen, title, column header, filter option, badge, button, tooltip, or error banner:
     - Raw backend enums (`READY_FOR_CONCLUSION`, `CONCLUDED_LOCKED`, `AMENDED`, `IN_PROGRESS`, `REGISTERED`, `EXEMPTED`, `DOCTOR_SUPPLEMENTAL`, `ON_DEMAND`, `STUDY_OR_WORK`, `PERIODIC`, `PANEL_JSON`, `HIGH`, `LOW`, `ABNORMAL`, `CRITICAL`, `HEMATOLOGY`, `BIOCHEMISTRY`, `URINALYSIS`, `IMAGING`).
     - Database table/column names (`patient_snapshot_json`, `medical_history_json`, `vital_signs`, `rowVersion`, `audit_logs`, `override_reason`, `is_current`, `supersedes_id`).
     - Internal engine or library names (`Rule Engine`, `Guard Check`, `Worst-Case`, `Dapper`, `ClosedXML`, `QuestPDF`, `Cách A`, `Mode A`).
   - Always map statuses, purposes, order sources, abnormal flags, diagnostic categories, and audit actions through centralized Vietnamese clinical dictionaries in `client/src/shared/constants/domain.ts`.
   - Never render un-sanitized backend summary strings that embed raw enum or table names directly in the UI; construct clean Vietnamese clinical text from structured DTO fields.
2. **Anti-Alert Fatigue & 3-Second Squint Test:**
   - Each screen exposes **at most 1 primary CTA** (`#0F766E`). Secondary and tertiary actions use `outline` or `ghost`.
   - Reserve clinical rose (`text-[#BE123C] bg-[#FFF1F2] border-[#FECDD3]`) and clinical amber (`text-[#B45309] bg-[#FFFBEB] border-[#FDE68A]`) strictly for real clinical or operational risks (out-of-range metrics, positive medical history warnings, missing mandatory exam items, Health Classification IV–V, high station backlog).
   - Never wrap normal/unremarkable results in green or colorful pills; render them neutrally or omit the flag badge entirely.
   - No emojis (`🩺`, `💊`, `🏥`, etc.), no pastel icon circles on KPI strips, no card/table `shadow-*`, and no `rounded-2xl`/`rounded-3xl`.
3. **3-Layer Abnormal Signaling (Never Color Alone):**
   - Always communicate abnormal clinical values using **three simultaneous cues**: soft semantic surface/border + directional/warning symbol + Vietnamese text label:
     - `LOW` → amber surface/border + `↓ Thấp`
     - `HIGH` → rose surface/border + `↑ Cao`
     - `ABNORMAL` → rose surface/border + `! Bất thường`
     - `CRITICAL` → intensified rose border/text + `!! Nguy kịch`
4. **Number & Unit Separation:**
   - Format all clinical measurements, currency amounts, case codes, counts, and percentages using `IBM Plex Mono` with `tabular-nums lining-nums`.
   - Visually separate units (`mmHg`, `mmol/L`, `kg/m²`, `lần/phút`, `đ`, `%`) in a smaller, muted style (`text-[11px] font-normal text-slate-500`) so clinicians never misread numeric values alongside units.
5. **Sticky Patient Context Bar (`StickyPatientContextBar`):**
   - Long clinical review screens (such as `/conclusions/:caseId`) must pin a compact white context bar (`sticky top-[52px] z-20`, bottom border `1px solid #E2E8F0`) directly beneath the `52px` Topbar containing: Full Name, Age & Gender, Case Code (`font-mono`), Citizen ID (`font-mono`), Exam Purpose/Package, Vietnamese Status Tag, a quick Medical History trigger (compact amber indicator when positive answers exist), and a right-aligned action slot.
6. **Flat Clinical Dashboard Standard:**
   - Use a single flat `#FFFFFF` KPI summary strip (`divide-x divide-slate-200`) without icon bubbles or drop shadows.
   - Render daily trends using crisp, lightweight pure SVG line/area charts (`#94A3B8` for intake vs. `#0F766E` for concluded) with hairline horizontal gridlines and clean flat hover tooltips.
   - Keep classification distribution bars restrained (teal/slate for I–III & On-Demand; amber/rose strictly for IV–V).
