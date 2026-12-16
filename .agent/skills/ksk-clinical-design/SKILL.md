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
