# Hệ thống Quản lý Quy trình Khám Sức Khỏe (HealthCheck KSK)

**Hệ thống số hóa trọn vòng đời hồ sơ Khám Sức Khỏe (KSK) cá nhân và khám đoàn doanh nghiệp theo chuẩn Mẫu số 03 — Phụ lục XXIV, Thông tư 32/2023/TT-BYT sửa đổi, bổ sung bởi Thông tư 25/2026/TT-BYT.**

[![HealthCheck CI](https://github.com/vitlearningcode/health-checkup-workflow-system/actions/workflows/ci.yml/badge.svg)](https://github.com/vitlearningcode/health-checkup-workflow-system/actions/workflows/ci.yml)
![Phase 1-5 Complete](https://img.shields.io/badge/Status-Phase_1--5_Complete_(100%25)-0F766E)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19.3-61DAFB?logo=react&logoColor=black)
![TypeScript Strict](https://img.shields.io/badge/TypeScript-Strict-3178C6?logo=typescript&logoColor=white)
![Tailwind CSS v4](https://img.shields.io/badge/Tailwind_CSS-v4.3-06B6D4?logo=tailwindcss&logoColor=white)
![PostgreSQL 16+](https://img.shields.io/badge/PostgreSQL-16%2B-4169E1?logo=postgresql&logoColor=white)
![Modular Monolith](https://img.shields.io/badge/Architecture-Modular_Monolith-0F766E)

---

## Mục lục

1. [Tổng quan Bài toán và Nguyên tắc Thiết kế Cốt lõi](#1-tổng-quan-bài-toán-và-nguyên-tắc-thiết-kế-cốt-lõi)
2. [Quy trình Nghiệp vụ 5 Chặng và Vòng đời Hồ sơ](#2-quy-trình-nghiệp-vụ-5-chặng-và-vòng-đời-hồ-sơ)
3. [Các Luồng Chạy Kỹ Thuật Cốt Lõi](#3-các-luồng-chạy-kỹ-thuật-cốt-lõi)
4. [Kiến trúc Modular Monolith và Thiết kế Cơ sở dữ liệu](#4-kiến-trúc-modular-monolith-và-thiết-kế-cơ-sở-dữ-liệu)
5. [Giao diện Hệ thống (Swiss Clinical Workstation)](#5-giao-diện-hệ-thống-swiss-clinical-workstation)
6. [Tech Stack và Cấu trúc Thư mục](#6-tech-stack-và-cấu-trúc-thư-mục)
7. [Hướng dẫn Cài đặt, Chạy cục bộ và Kiểm chứng](#7-hướng-dẫn-cài-đặt-chạy-cục-bộ-và-kiểm-chứng)
8. [Quản trị Dự án và Tác giả](#8-quản-trị-dự-án-và-tác-giả)

---

## 1. Tổng quan Bài toán và Nguyên tắc Thiết kế Cốt lõi

Trong thực tế vận hành khám sức khỏe định kỳ, tuyển dụng, học tập và khám đoàn doanh nghiệp tại cơ sở y tế, quy trình xử lý hồ sơ đòi hỏi độ chính xác pháp lý cao: phân định rạch ròi phạm vi hành nghề theo Giấy phép hành nghề (GPHN/CCHN), thực hiện song song tại nhiều phòng chuyên khoa và cận lâm sàng (CLS) không nghẽn cổ chai, bảo toàn dữ liệu lịch sử khi biểu mẫu Bộ Y tế hoặc bảng giá thay đổi, đồng thời lưu vết kiểm toán bất biến cho mọi quyết định kết luận hoặc đính chính.

**HealthCheck KSK** giải quyết trọn vẹn bài toán trên dựa trên **6 trụ cột thiết kế**:

| # | Trụ cột thiết kế | Cơ chế thực thi trong hệ thống |
| :-: | :--- | :--- |
| 1 | **Modular Monolith tách ranh giới chặt** | Chia thành 4 module nghiệp vụ (`Iam`, `Diagnostics`, `HealthCheck`, `Billing`) và 6 schema PostgreSQL; **0 Cross-Schema Foreign Key** giữa `ksk` với `billing` và `diagnostics`. Giao tiếp xuyên module 100% qua các contract (`IPractitionerAuthorizer`, `ISpecialtyLookup`, `IDiagnosticServiceLookup`). |
| 2 | **Phân quyền 2 lớp (RBAC + Phạm vi hành nghề)** | Kết hợp 9 vai trò hệ thống (`KskRoles`) với `PractitionerAuthorizer`: kiểm tra GPHN/CCHN còn hạn (`license_expiry_date`), cờ `can_conclude_ksk` và cây chuyên khoa 2 tầng (phân công khoa cha `NOI` tự động kế thừa quyền ký cho cả 8 mục con `a–h`). |
| 3 | **Biểu mẫu động có Versioning** | Vòng đời `DRAFT → ACTIVE → RETIRED` với Partial Unique Index `uq_template_single_active`. Khi đã `ACTIVE`, cấu trúc biểu mẫu và danh sách `clinical_parameter_defs` được khóa bất biến bằng Trigger (`trg_template_version_immutability`, `trg_clinical_param_guard`); mọi điều chỉnh phải nhân bản sang `version_no + 1`. |
| 4 | **Tính bất biến dữ liệu pháp lý (Snapshots & Versioning)** | Chụp `patient_snapshot_json`, `guardian_snapshot_json`, `package_price_snapshot`, `item_price_snapshot`, `price_snapshot`, `service_name_snapshot`, `ref_range_snapshot` tại thời điểm tiếp nhận/chỉ định; lưu chuỗi phiên bản kết luận (`v1 → v2+` qua `supersedes_id` và `trg_conclusion_immutability`). |
| 5 | **Toàn vẹn dữ liệu 2 tầng** | Kết hợp Validate ở tầng ứng dụng (FluentValidation qua MediatR `ValidationBehavior` + Domain Engine + `Result<T>`) với tầng PostgreSQL (`CHECK` Constraints, Partial Unique Indexes, 9 nhóm PL/pgSQL Triggers và Optimistic Concurrency `row_version`). |
| 6 | **Kiểm toán bất biến (Append-only Audit Trail)** | Bảng `audit.audit_logs` bị khóa cứng ở tầng DB qua `trg_audit_immutable_row` (cấm `UPDATE`/`DELETE`) và `trg_audit_immutable_truncate` (cấm `TRUNCATE`); ghi qua `IAuditLogWriter` (`EfAuditLogWriter`) lưu đầy đủ `before_snapshot`/`after_snapshot` (`JSONB`), `actor_user_id`, `actor_roles`, `trace_id`, `ip_address`. |

---

## 2. Quy trình Nghiệp vụ 5 Chặng và Vòng đời Hồ sơ

![Sơ đồ quy trình nghiệp vụ KSK](docs/images/Design_SoDoQuyTrinh.png)

### Máy trạng thái Hồ sơ Khám (`ksk.exam_cases`)

```mermaid
stateDiagram-v2
    [*] --> REGISTERED : Tiếp nhận cá nhân / Commit batch đoàn
    REGISTERED --> IN_PROGRESS : Thu phí cổng vào 1 lần (PAID) hoặc Check-in đoàn (CONTRACT_DEBT)
    REGISTERED --> CANCELLED : Khách hủy hồ sơ (cancel_reason >= 5 ký tự)

    IN_PROGRESS --> READY_FOR_CONCLUSION : Guard Check đạt Sinh hiệu + 100% Khoa & CLS bắt buộc
    IN_PROGRESS --> CANCELLED : Khách bỏ khám giữa chừng (cancel_reason >= 5 ký tự)

    READY_FOR_CONCLUSION --> IN_PROGRESS : BS mở sửa trạm hoặc BS Kết luận chỉ định thêm CLS/Khoa
    READY_FOR_CONCLUSION --> CONCLUDED_LOCKED : Chốt Kết luận v1 (gán concluded_at)

    CONCLUDED_LOCKED --> AMENDED : Mở đính chính có lý do (pending_amendment_reason >= 10 ký tự)
    AMENDED --> CONCLUDED_LOCKED : Hủy đính chính (chưa sửa dữ liệu) hoặc Chốt v2+ sau Guard + Rule Engine

    CANCELLED --> [*]
```

### Diễn giải 5 Chặng Nghiệp vụ (Chặng 0 → Chặng 4)

| Chặng | Đối tượng tham gia | Luồng xử lý & Quy tắc nghiệp vụ trọng yếu |
| :---: | :--- | :--- |
| **Chặng 0** | **HR Doanh nghiệp** | Chuẩn bị danh sách nhân sự khám đoàn định kỳ theo file Excel mẫu để bàn giao cho bộ phận Tiếp nhận; tiếp nhận file phản hồi dòng lỗi (nếu có) để chỉnh sửa và gửi lại. |
| **Chặng 1** | **Lễ tân / Thu ngân** | **• Khám cá nhân (`INDIVIDUAL`):** Tra cứu/tạo hồ sơ `ksk.patients` (CCCD/Mã định danh 12 số VN hoặc Hộ chiếu), khai 22 câu tiền sử (`medical_history_json`), chọn gói khám (`service_packages`) hoặc khám lẻ theo yêu cầu (`ON_DEMAND`). Thực hiện **Thu phí cổng vào 1 lần (Upfront Gatekeeping Payment)** tại quầy Thu ngân (`billing.payment_records` → `PAID`) để mở khóa hồ sơ từ `REGISTERED` sang `IN_PROGRESS`.<br>**• Khám đoàn (`CORPORATE_BATCH`):** Khởi tạo Hợp đồng đoàn (`ksk.corporate_contracts`), upload file Excel kiểm tra chống trùng bằng `file_hash_sha256` (`uq_batch_file_idempotency`), validate từng dòng (`batch_import_rows`) và xuất file báo lỗi nếu chưa đạt. Khi Lễ tân xác nhận Commit, hệ thống tạo hàng loạt hồ sơ ở trạng thái `REGISTERED` với `billing_status = CONTRACT_DEBT`; ngày khám thực tế chỉ cần Check-in để mở khóa từng nhân viên sang `IN_PROGRESS`. |
| **Chặng 2** | **Điều dưỡng / BS Chuyên khoa / BS & KTV CLS** | Các trạm thực hiện **song song, không phụ thuộc thứ tự**:<br>1. **Điều dưỡng:** Ghi nhận Sinh hiệu (`ksk.vital_signs`, cột `bmi` tự tính `GENERATED ALWAYS AS ... STORED`).<br>2. **BS Chuyên khoa:** Nhập chỉ số lâm sàng (`ksk.clinical_observations`) theo tham số động của biểu mẫu và ký kết luận trạm trên khoa lá, hoặc đánh dấu miễn khám (`EXEMPTED` khi `allow_exemption = true` và chưa phát sinh dữ liệu chỉ số).<br>3. **BS / KTV CLS:** Nhập kết quả xét nghiệm / chẩn đoán hình ảnh (`diagnostics.diagnostic_orders` → `RESULTED`).<br>Trong lúc khám, bác sĩ có thể tạo **chỉ định bổ sung** (`DOCTOR_SUPPLEMENTAL`) tự động chụp `price_snapshot` tại thời điểm chỉ định mà không chặn luồng khám các trạm khác. |
| **Chặng 3** | **Domain Engine** | Mỗi khi một trạm hoàn tất hoặc có chỉ định bổ sung, **Guard Check** kiểm tra toàn diện: đã có Sinh hiệu (nếu `requires_vitals = true`), 100% trạm chuyên khoa bắt buộc đã `COMPLETED`/`EXEMPTED` và 100% CLS bắt buộc đã `RESULTED`. Khi đạt 100%, hồ sơ tự chuyển sang `READY_FOR_CONCLUSION` và **Rule Engine** đánh giá phân loại sức khỏe I–V (trừ `ON_DEMAND`) kèm danh sách cờ bất thường. |
| **Chặng 4** | **BS Kết luận / Giám đốc Chuyên môn** | Rà soát toàn bộ kết quả và gợi ý từ Rule Engine: nếu chưa đủ cơ sở có thể chỉ định thêm CLS/Khoa (hệ thống tự kéo ngược hồ sơ về `IN_PROGRESS`), hoặc chốt **Kết luận (`v1`)** khóa cứng hồ sơ (`CONCLUDED_LOCKED`) và xuất PDF Mẫu số 03 / Báo cáo tổng hợp đoàn. Nếu phát hiện sai sót sau khi khóa, chỉ tài khoản đủ thẩm quyền mới được mở đính chính (`AMENDED`) kèm lý do tối thiểu 10 ký tự: chưa sửa gì có thể hủy đính chính quay lại `CONCLUDED_LOCKED`, đã sửa dữ liệu bắt buộc chạy lại Guard Check + Rule Engine để chốt phiên bản kết luận tiếp theo **`v2+`**. |

---

## 3. Các Luồng Chạy Kỹ Thuật Cốt Lõi

### Luồng A — Đường ống xử lý Request End-to-End (8 Chặng)

```mermaid
flowchart LR
    U["1. React 19 Form\n(RHF + Zod)"] --> AX["2. Axios apiClient\n(JWT + 401 Handler)"]
    AX --> MW["3. ASP.NET Core Pipeline\n(GlobalExceptionHandler + AuthN/Z)"]
    MW --> EP["4. Minimal API Endpoint\n(/api/v1/*)"]
    EP --> VB["5. MediatR ValidationBehavior\n(FluentValidation)"]
    VB --> HD["6. Command/Query Handler\n(+ Cross-Module Contracts)"]
    HD --> DB["7. EF Core 10 + PostgreSQL\n(Constraints / Indexes / Triggers)"]
    DB --> MP["8. ResultHttpMapper\n(JSON / RFC 7807 ProblemDetails)"]
    MP --> TQ["TanStack Query\n(Cache Invalidation + UI)"]
```

1. **Client Validation (`React Hook Form` + `Zod`):** Kiểm tra ràng buộc đầu vào tức thì trước khi gửi request.
2. **HTTP Interceptor (`apiClient.ts`):** Tự động đính kèm `Authorization: Bearer <token>` từ `tokenStorage.ts`; nếu API trả về `401 Unauthorized` (ngoại trừ `/api/v1/auth/login`), kích hoạt `notifyUnauthorized()` dọn session và điều hướng về `/login`.
3. **Middleware Pipeline (`Program.cs`):** `UseExceptionHandler()` (`GlobalExceptionHandler`) → `UseAuthentication()` (JWT Bearer, `ClockSkew = 30s`, trả RFC 7807 `ProblemDetails` cho 401/403) → `UseAuthorization()`.
4. **Minimal APIs:** Nhóm route theo nghiệp vụ dưới tiền tố `/api/v1/*` (`AuthEndpoints`, `UserEndpoints`, `PractitionerEndpoints`, `SpecialtyEndpoints`, `DiagnosticServiceEndpoints`, `TemplateEndpoints`, `ServicePackageEndpoints`).
5. **MediatR Pipeline (`ValidationBehavior<TRequest, TResponse>`):** Chạy song song toàn bộ `IValidator<TRequest>` (FluentValidation). Nếu có lỗi, cắt mạch ngay tại pipeline và trả về `Result.Failure(Error.Validation(...))` thay vì ném exception.
6. **Application Handler & Cross-Module Contracts:** Thực thi nghiệp vụ trong ranh giới module hiện tại; mọi nhu cầu tra cứu sang module khác đi qua interface thuộc `*.Contracts`.
7. **Persistence & DB Integrity:** EF Core 10 ánh xạ xuống PostgreSQL 6 schema. Nếu vi phạm ràng buộc song song/DB (`UniqueViolation 23505`, `CheckViolation 23514`, Trigger `RaiseException P0001`, `DbUpdateConcurrencyException`), `GlobalExceptionHandler` dịch chính xác tên constraint/trigger sang thông điệp tiếng Việt chuẩn **RFC 7807 `ProblemDetails`** kèm `code` và `traceId`.
8. **Response & UI Sync:** `ResultHttpMapper` ánh xạ `Result`/`Result<T>` sang HTTP `200`/`201`/`204` hoặc `400`/`401`/`403`/`404`/`409`/`422`; frontend cập nhật cache qua TanStack Query (`invalidateQueries`) và hiển thị phản hồi.

---

### Luồng B — Xác thực & Kiểm tra Quyền Ký 2 Tầng

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng / Bác sĩ
    participant UI as React 19 (AuthProvider)
    participant API as AuthEndpoints / Clinical Endpoint
    participant Auth as LoginCommandHandler / Argon2
    participant Authz as PractitionerAuthorizer (Layer 2)
    participant DB as PostgreSQL (iam schema)

    User->>UI: Nhập username & mật khẩu
    UI->>API: POST /api/v1/auth/login
    API->>Auth: LoginCommand
    Auth->>DB: Lấy UserAccount + Practitioner
    Auth->>Auth: Argon2PasswordHasher.Verify (m=19456, t=2, p=1)
    Auth->>Auth: JwtTokenGenerator.GenerateToken (HS256, 480 phút)
    API-->>UI: 200 OK (accessToken + user profile + authorizedLeafSpecialties)

    Note over UI,DB: Khi tải lại trang, AuthProvider gọi GET /api/v1/auth/me

    User->>API: Thao tác ký trạm chuyên khoa lá (targetSpecialtyId)
    API->>API: Layer 1 RBAC (RequireRole SPECIALTY_DOCTOR)
    API->>Authz: AuthorizeSpecialtyStationAsync(userId, targetSpecialtyId)
    Authz->>DB: Load Practitioner + PractitionerSpecialties + TargetSpecialty
    Authz->>Authz: Check IsActive & LicenseExpiryDate >= clock.Today
    Authz->>Authz: Check targetSpecialty.IsLeaf && IsActive
    Authz->>Authz: Check phân công trực tiếp HOẶC kế thừa từ ParentSpecialtyId (NOI -> 8 mục con a..h)
    alt Hợp lệ
        Authz-->>API: AuthorizedPractitionerDto
    else Vi phạm GPHN / phạm vi chuyên khoa
        Authz-->>API: 403 Forbidden (Iam.LicenseExpired / Iam.SpecialtyNotAuthorized)
    end
```

- **Lớp 1 (RBAC):** Kiểm tra `roles` trong JWT claims (`ADMIN`, `RECEPTIONIST`, `CASHIER`, `NURSE`, `SPECIALTY_DOCTOR`, `LAB_TECH`, `DIAGNOSTIC_DOCTOR`, `CONCLUDING_DOCTOR`, `CLINICAL_DIRECTOR`).
- **Lớp 2 (`PractitionerAuthorizer`):** Triển khai `IPractitionerAuthorizer` với 3 mức thẩm định:
  - `AuthorizeActiveLicenseAsync`: Tài khoản phải liên kết `iam.practitioners` đang hoạt động và GPHN/CCHN còn hiệu lực.
  - `AuthorizeSpecialtyStationAsync`: Bắt buộc chuyên khoa đích phải là khoa lá (`is_leaf = true`), còn hoạt động, và bác sĩ có văn bản phân công (`iam.practitioner_specialties`) đang hiệu lực cho chính khoa lá đó **hoặc** khoa cha (`targetSpecialty.ParentSpecialtyId`, ví dụ phân công `NOI` cho phép ký cả 8 mục `NOI_TUAN_HOAN` → `NOI_TAM_THAN`).
  - `AuthorizeConclusionAsync`: Kiểm tra bổ sung cờ `can_conclude_ksk = true`.

---

### Luồng C — Kích hoạt & Nhân bản Phiên bản Biểu mẫu (ACID Transaction)

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên (ADMIN)
    participant EP as TemplateEndpoints
    participant Act as ActivateTemplateCommandHandler
    participant Clone as CloneTemplateCommandHandler
    participant DB as PostgreSQL (catalog + audit)

    Admin->>EP: POST /api/v1/templates/{id}/activate
    EP->>Act: ActivateTemplateCommand(id)
    Act->>DB: Load target template + parameters
    Note over Act: Kiểm tra status == DRAFT (ACTIVE -> 409, RETIRED -> 422)
    Act->>DB: BEGIN TRANSACTION (ExecuteInTransactionAsync)
    Act->>DB: Hạ bản ACTIVE cũ cùng form_code -> RETIRED (SaveChanges)
    Act->>DB: Nâng target -> ACTIVE (SaveChanges, bảo vệ bởi uq_template_single_active)
    Act->>DB: INSERT audit.audit_logs (TEMPLATE_ACTIVATED + before/after JSONB)
    Act->>DB: COMMIT
    EP-->>Admin: 200 OK (ExamTemplateDetailDto)

    Admin->>EP: POST /api/v1/templates/{id}/clone
    EP->>Clone: CloneTemplateCommand(id)
    Clone->>DB: Lấy GetMaxVersionNoAsync(form_code) -> nextVersionNo = max + 1
    Clone->>DB: BEGIN TRANSACTION -> Insert bản DRAFT mới + Deep-copy toàn bộ clinical_parameter_defs
    Clone->>DB: COMMIT
    EP-->>Admin: 201 Created (phiên bản DRAFT mới v(N+1))
```

- Khi phiên bản đã chuyển sang `ACTIVE` hoặc `RETIRED`, trigger `trg_template_version_immutability` và `trg_clinical_param_guard` ở tầng PostgreSQL sẽ chặn mọi câu lệnh `UPDATE`/`DELETE` làm sai lệch các trường cấu trúc (`form_code`, `version_no`, `min_age_years`, `max_age_years`, `conclusion_mode`, `effective_from`) hoặc thêm/sửa/xóa tham số lâm sàng.

---

### Luồng D — Lắp ghép Gói khám & Chụp Giá Xuyên Module (Zero N+1, Zero Cross-Schema FK)

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên
    participant Add as AddServicePackageItemCommandHandler
    participant Get as GetServicePackageByIdQueryHandler
    participant Iam as ISpecialtyLookup (Iam.Contracts)
    participant Diag as IDiagnosticServiceLookup (Diagnostics.Contracts)
    participant DB as PostgreSQL (catalog / iam / diagnostics)

    Admin->>Add: POST /api/v1/service-packages/{id}/items
    Add->>Add: Kiểm tra XOR (CLINICAL_SPECIALTY xor DIAGNOSTIC_SERVICE)
    alt itemType == CLINICAL_SPECIALTY
        Add->>Iam: GetByIdAsync(specialtyId)
        Iam->>DB: Query iam.specialties (AsNoTracking)
        Add->>Add: Xác nhận IsLeaf && IsActive, chụp item_price_snapshot = request ?? DefaultPrice
    else itemType == DIAGNOSTIC_SERVICE
        Add->>Diag: GetByIdAsync(diagnosticServiceId)
        Diag->>DB: Query diagnostics.diagnostic_services (AsNoTracking)
        Add->>Add: Xác nhận IsActive, chụp item_price_snapshot = request ?? DefaultPrice
    end
    Add->>DB: INSERT catalog.service_package_items

    Note over Admin,DB: Đọc chi tiết gói khám — Zero N+1 Query

    Admin->>Get: GET /api/v1/service-packages/{id}
    Get->>DB: Load ServicePackage + Items (1 query catalog)
    Get->>Get: Gom Distinct specialtyIds & diagnosticIds
    Get->>Iam: GetByIdsAsync(specialtyIds) trả về Dictionary[Guid, SpecialtyLookupDto]
    Get->>Diag: GetByIdsAsync(diagnosticIds) trả về Dictionary[Guid, DiagnosticServiceLookupDto]
    Get->>Get: Hash Join trên RAM O(K + M) & tính totalRetailPrice vs basePrice
    Get-->>Admin: 200 OK (ServicePackageDto)
```

- Vì `catalog.service_package_items` không tạo Foreign Key trỏ sang `diagnostics.diagnostic_services`, mọi kiểm chứng tồn tại, trạng thái `is_active` và đơn giá mặc định được thực hiện qua `IDiagnosticServiceLookup` và `ISpecialtyLookup`.
- Khi người dùng thay đổi đơn giá mặc định trên danh mục chuyên khoa (`PATCH /api/v1/specialties/{id}/price`) hoặc danh mục CLS (`PATCH /api/v1/diagnostic-services/{id}/price`), các giá trị `item_price_snapshot` đã chụp trong gói khám và `price_snapshot` trên hồ sơ khám lịch sử được bảo toàn nguyên vẹn.

---

### Luồng E — Khám song song, Guard Check, Rule Engine & Đính chính phiên bản

```mermaid
flowchart TD
    S["Hồ sơ IN_PROGRESS"] --> P1["Điều dưỡng: Sinh hiệu\n(ksk.vital_signs + BMI tự tính)"]
    S --> P2["BS Chuyên khoa: Khám trạm lá\n(ksk.station_executions + clinical_observations)"]
    S --> P3["BS/KTV CLS: Cận lâm sàng\n(diagnostics.diagnostic_orders -> RESULTED)"]

    P2 -.->|"Phát sinh yêu cầu"| SUP["Chỉ định bổ sung\n(DOCTOR_SUPPLEMENTAL + price_snapshot)"]
    SUP -.-> P2
    SUP -.-> P3

    P1 --> GC{"Guard Check\nĐủ Sinh hiệu + 100% Trạm & CLS bắt buộc?"}
    P2 --> GC
    P3 --> GC

    GC -->|"Chưa đủ"| WAIT["Giữ IN_PROGRESS\n(Trả danh sách trạm còn thiếu)"]
    GC -->|"Đủ 100%"| READY["READY_FOR_CONCLUSION"]

    READY --> RE["Rule Engine (Worst-Case I-V)\nLoại trừ ON_DEMAND, gom cờ bất thường"]
    RE --> DOC{"BS Kết luận rà soát"}
    DOC -->|"Cần thêm CLS/Khoa"| BACK["Kéo ngược về IN_PROGRESS"]
    BACK -.-> SUP

    DOC -->|"Chốt v1 (chọn khác gợi ý phải có override_reason >= 5 ký tự)"| LOCK["CONCLUDED_LOCKED\n(ksk.conclusion_versions v1)"]
    LOCK -->|"Mở đính chính (reason >= 10 ký tự)"| AMD["AMENDED"]
    AMD -->|"Chưa sửa dữ liệu -> Hủy đính chính"| LOCK
    AMD -->|"Đã sửa -> Chạy lại Guard + Rule Engine"| V2["Chốt ConclusionVersion v2+\n(supersedes_id -> v1) -> CONCLUDED_LOCKED"]
```

---

## 4. Kiến trúc Modular Monolith và Thiết kế Cơ sở dữ liệu

### Kiến trúc Tổng thể

```mermaid
flowchart TB
    Client["Client SPA\nReact 19 · TypeScript Strict · Tailwind CSS v4"]
    Api["Ksk.WebApi\nASP.NET Core Minimal APIs · JWT Auth · Scalar OpenAPI · GlobalExceptionHandler"]
    SK["Ksk.SharedKernel\nResult · ValidationBehavior · ResultHttpMapper · Abstractions"]

    subgraph Modules["Modular Monolith (.NET 10)"]
        direction TB
        IamMod["Ksk.Modules.Iam\n(Auth · Users · Practitioners · 2-Level Specialties)"]
        DiagMod["Ksk.Modules.Diagnostics\n(Diagnostic Services · Orders)"]
        HkMod["Ksk.Modules.HealthCheck\n(Catalog Templates/Packages · KSK Engine · Audit)"]
        BillMod["Ksk.Modules.Billing\n(Upfront Gatekeeping Payment)"]

        IamC["Iam.Contracts\n(IPractitionerAuthorizer · ISpecialtyLookup)"]
        DiagC["Diagnostics.Contracts\n(IDiagnosticServiceLookup)"]
        HkC["HealthCheck.Contracts"]
        BillC["Billing.Contracts"]
    end

    subgraph Postgres["PostgreSQL 16+ (6 Schemas · 22 Tables)"]
        SIam[("iam\n4 bảng")]
        SCat[("catalog\n4 bảng")]
        SKsk[("ksk\n10 bảng")]
        SBill[("billing\n1 bảng")]
        SDiag[("diagnostics\n2 bảng")]
        SAudit[("audit\n1 bảng")]
    end

    Client -->|"HTTPS / JSON + Bearer JWT"| Api
    Api --> Modules
    Modules --> SK

    HkMod -.->|"Contracts Only"| IamC
    HkMod -.->|"Contracts Only"| DiagC
    HkMod -.->|"Contracts Only"| BillC
    DiagMod -.->|"Contracts Only"| IamC
    DiagMod -.->|"Contracts Only"| HkC
    BillMod -.->|"Contracts Only"| HkC

    IamMod --> SIam
    HkMod --> SCat
    HkMod --> SKsk
    HkMod -->|"Append-only INSERT"| SAudit
    BillMod --> SBill
    DiagMod --> SDiag
```

### Tổng hợp 6 Schema & 22 Bảng (`database/01_schema.sql`)

| Schema | Số bảng | Danh sách bảng | Trách nhiệm nghiệp vụ |
| :--- | :---: | :--- | :--- |
| **`iam`** | 4 | `user_accounts`, `practitioners`, `specialties`, `practitioner_specialties` | Quản lý tài khoản đăng nhập (9 roles), hồ sơ nhân sự hành nghề (GPHN/CCHN), cây chuyên khoa 2 tầng (`NOI` → 8 mục con `a–h` và các khoa độc lập) cùng quyết định phân công. |
| **`catalog`** | 4 | `exam_template_versions`, `clinical_parameter_defs`, `service_packages`, `service_package_items` | Quản trị phiên bản biểu mẫu động (`DRAFT`/`ACTIVE`/`RETIRED`), 4 kiểu tham số lâm sàng (`NUMERIC`, `TEXT`, `BOOLEAN`, `ENUM`), gói khám dịch vụ và bảng giá cấu thành. |
| **`ksk`** | 10 | `patients`, `corporate_contracts`, `exam_cases`, `batch_import_jobs`, `batch_import_rows`, `vital_signs`, `station_executions`, `clinical_observations`, `conclusion_versions`, `integration_outbox` | Lõi vận hành hồ sơ khám cá nhân/đoàn, import Excel theo batch `SHA-256`, sinh hiệu (cột `bmi` `STORED`), trạm khám song song, chỉ số lâm sàng, chuỗi phiên bản kết luận và bảng outbox tích hợp. |
| **`billing`** | 1 | `payment_records` | Ghi nhận chứng từ thanh toán cổng vào (`CASH`, `BANK_TRANSFER`, `CORPORATE_DEBT`) tách độc lập qua tham chiếu logic `exam_case_id` và `confirmed_by`. |
| **`diagnostics`** | 2 | `diagnostic_services`, `diagnostic_orders` | Danh mục dịch vụ CLS (`HEMATOLOGY`, `BIOCHEMISTRY`, `URINALYSIS`, `IMAGING`) và phiếu chỉ định/trả kết quả CLS có snapshot giá, đơn vị, khoảng tham chiếu. |
| **`audit`** | 1 | `audit_logs` | Nhật ký kiểm toán tuân thủ pháp lý dạng append-only, lưu `before_snapshot`/`after_snapshot` (`JSONB`), vai trò người thao tác, `trace_id` và `ip_address`. |

> **Lưu ý:** Tổng cộng `4 + 4 + 10 + 1 + 2 + 1 = 22` bảng, kèm **9 Partial/Conditional Unique Indexes** bảo vệ duy nhất biểu mẫu `ACTIVE`, chống trùng hạng mục gói, chống trùng hồ sơ mở cùng mục đích, chống trùng batch Excel `SHA-256`, giữ duy nhất phiên bản kết luận hiện hành (`is_current = TRUE`) và chống thanh toán trùng.

### 9 Nhóm Triggers Bảo vệ Toàn vẹn Dữ liệu Tầng PostgreSQL

| # | Trigger | Bảng áp dụng | Quy tắc bảo vệ |
| :-: | :--- | :--- | :--- |
| 1 | `trg_specialty_hierarchy_guard` | `iam.specialties` | Khóa cây chuyên khoa đúng 2 cấp (Cha → Con lá) cả 2 chiều; chặn chuyển cha thành lá khi còn con hoặc chuyển lá thành cha khi đã có dữ liệu lâm sàng. |
| 2 | `trg_template_version_immutability` | `catalog.exam_template_versions` | Cấm xóa biểu mẫu khác `DRAFT`; khóa cứng toàn bộ trường cấu trúc khi đã `ACTIVE` và khóa bất biến hoàn toàn khi đã `RETIRED`. |
| 3 | `trg_clinical_param_guard` | `catalog.clinical_parameter_defs` | Chỉ cho phép thêm/sửa/xóa tham số khi biểu mẫu ở trạng thái `DRAFT`; ép `specialty_id` phải là chuyên khoa lá (`is_leaf = TRUE`). |
| 4 | `trg_pkg_item_leaf_guard` | `catalog.service_package_items` | Chặn gắn nhóm chuyên khoa cha (`is_leaf = FALSE`) vào hạng mục gói khám. |
| 5 | `trg_vitals_case_state_guard` | `ksk.vital_signs` | Chỉ cho phép ghi/sửa sinh hiệu khi hồ sơ đang ở `IN_PROGRESS`, `READY_FOR_CONCLUSION` hoặc `AMENDED`. |
| 6 | `trg_station_integrity_guard` | `ksk.station_executions` | Chặn sửa trạm khi hồ sơ đã khóa/hủy; ép khoa lá; cấm chuyển `EXEMPTED` nếu đã phát sinh dữ liệu `clinical_observations`. |
| 7 | `trg_obs_validate_integrity` | `ksk.clinical_observations` | Kiểm tra chéo 5 chiều: trạng thái hồ sơ & trạm, đúng chuyên khoa & template, đúng giới tính áp dụng, khớp kiểu dữ liệu và biên `valid_min`/`valid_max` hoặc mã `ENUM`. |
| 8 | `trg_conclusion_immutability` | `ksk.conclusion_versions` | Cấm `DELETE`; trên `UPDATE` chỉ cho phép hạ cờ `is_current` từ `TRUE` xuống `FALSE`, khóa bất biến mọi nội dung kết luận và snapshot đánh giá. |
| 9 | `trg_audit_immutable_row` & `trg_audit_immutable_truncate` | `audit.audit_logs` | Cấm tuyệt đối `UPDATE`, `DELETE` và `TRUNCATE` trên nhật ký kiểm toán. |

### Sơ đồ Thực thể Quan hệ (ERD)

![Thiết kế cơ sở dữ liệu HealthCheck ERD](docs/images/Design_Database_erd.svg)

> **Vì sao 5 bảng (`billing.payment_records`, `diagnostics.diagnostic_services`, `diagnostics.diagnostic_orders`, `audit.audit_logs`, `ksk.integration_outbox`) tách độc lập không có đường nối FK chéo?**
> - **`billing.payment_records`** và **`diagnostics.diagnostic_services` / `diagnostics.diagnostic_orders`** thuộc các module vệ tinh độc lập: chỉ liên kết bằng tham chiếu logic (`UUID` không ràng buộc FK xuyên schema) để bảo toàn ranh giới Modular Monolith và sẵn sàng tách microservice hoặc đấu nối trực tiếp HIS/LIS/RIS của bệnh viện mà không cần tháo gỡ khóa ngoại.
> - **`audit.audit_logs`** tách độc lập khỏi mọi quan hệ FK để bảo đảm nhật ký kiểm toán tuyệt đối không bị ảnh hưởng dây chuyền bởi thao tác dọn dữ liệu hay ràng buộc tham chiếu, lưu vết đa hình theo `(entity_schema, entity_name, entity_id)`.
> - **`ksk.integration_outbox`** lưu sự kiện tích hợp bất đồng bộ theo mẫu Transactional Outbox với định danh đa hình `aggregate_id` (`payload_json` dạng `JSONB`), không gắn cứng vào một bảng thực thể duy nhất.

---

## 5. Giao diện Hệ thống (Swiss Clinical Workstation)

Giao diện người dùng được xây dựng theo hệ thống thiết kế **`Swiss Clinical Workstation`** (`client/DESIGN.md`), ưu tiên tốc độ đọc quét lâm sàng và độ chính xác dữ liệu:

- **Bảng màu y khoa tinh giản:** Nền workspace `#F6F7F9`, bề mặt card/bảng `#FFFFFF`, sidebar cố định `240px` `#FAFBFC`, topbar `52px`, viền hairline `1px` `#E2E8F0` (không đổ bóng card nặng, không bo góc `rounded-2xl`), màu nhấn Clinical Teal `#0F766E`.
- **Mật độ hiển thị cao:** Tối ưu **8–10 dòng/bảng** trên màn hình `1440×900`, cấu trúc Summary Strip chia cột bằng hairline và bảng dữ liệu 2 dòng gọn gàng (`mã đơn vị` trên `tên chỉ tiêu`).
- **Typography chuẩn tiếng Việt & số liệu:** Kết hợp `Be Vietnam Pro` (`13px–14px`) cho nội dung tiếng Việt sắc nét và `IBM Plex Mono` với `font-variant-numeric: tabular-nums` bắt buộc cho mã chỉ tiêu, giá VND, ngưỡng tham chiếu và bộ đếm.
- **Kỷ luật màu trạng thái (Anti-Pastel-Spam):** Chỉ sử dụng thẻ màu ngữ nghĩa + status dot cho trạng thái pháp lý và cảnh báo lâm sàng (`ACTIVE`/`CONCLUDED_LOCKED` xanh ngọc, `DRAFT`/`AMENDED` hổ phách, `RETIRED` xám đá, `ABNORMAL`/`HIGH`/`LOW`/CCHN hết hạn đỏ); metadata kiểu dữ liệu và quy tắc áp dụng hiển thị dạng text monospace thuần.

### Ảnh chụp Giao diện Thực tế (`1440×900`)

| Màn hình Đăng nhập (`/login`) | Chi tiết Biểu mẫu Mẫu số 03 (`/catalog/templates/:id`) |
| :---: | :---: |
| ![Màn hình đăng nhập trạm làm việc HealthCheck KSK](docs/images/ui-login.png) | ![Chi tiết phiên bản biểu mẫu Mẫu số 03 ACTIVE với 38 tham số lâm sàng](docs/images/ui-template-detail.png) |
| *Xác thực tài khoản nội bộ với Argon2id & phân quyền 2 lớp RBAC + GPHN.* | *Biểu mẫu `TT25_PL24_MAU03_ADULT` v1 (`ACTIVE`) khóa bất biến cấu trúc, 38 chỉ tiêu / 14 khoa lá.* |

| Cây Chuyên khoa 2 Tầng (`/catalog/specialties`) | Chi tiết Gói khám & So sánh Giá (`/catalog/service-packages/:id`) |
| :---: | :---: |
| ![Danh mục cây chuyên khoa 2 tầng NOI và các khoa lá](docs/images/ui-specialties.png) | ![Chi tiết gói khám dịch vụ kèm snapshot giá từng hạng mục](docs/images/ui-package-detail.png) |
| *Cấu trúc 2 tầng: nhóm cha `NOI` quản lý 8 mục con `a–h` cùng 6 chuyên khoa độc lập.* | *Gói `PKG_WORK_BASIC` (14 khoa lá / 8 CLS) đối chiếu trực tiếp giá trọn gói và tổng giá lẻ cấu thành.* |

---

## 6. Tech Stack và Cấu trúc Thư mục

### Tech Stack

| Thành phần | Công nghệ & Thư viện (phiên bản thực tế trong repo) |
| :--- | :--- |
| **Backend** | `.NET 10` (`net10.0`), ASP.NET Core Minimal APIs, `MediatR` `15.0.0`, `FluentValidation` `12.2.0`, `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.4`, `Dapper` `2.1.100`, `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.12`, `System.IdentityModel.Tokens.Jwt` `8.25.0`, `Isopoh.Cryptography.Argon2` `2.0.0`, `ClosedXML` `0.105.1`, `QuestPDF` `2026.9.2`, `Microsoft.AspNetCore.OpenApi` `10.0.12`, `Scalar.AspNetCore` `3.5.0` |
| **Frontend** | `React` `19.3.1`, `TypeScript` `~7.0.2` (`strict: true`), `Vite` `8.4.3`, `Tailwind CSS` `4.3.5` (`@tailwindcss/vite`), `React Router` `7.18.7`, `TanStack Query` `5.108.7`, `TanStack Table` `9.3.1`, `React Hook Form` `7.93.0` + `Zod` `4.6.7`, `Axios` `1.22.0`, `Lucide React` `1.92.0`, `Oxlint` `1.97.0` |
| **Database** | `PostgreSQL 16+` (`pgcrypto`, `JSONB`, Generated Column `bmi`, Partial Unique Indexes, PL/pgSQL Triggers) |
| **Testing & Quality Gate** | `xUnit` `2.9.3`, `Microsoft.AspNetCore.Mvc.Testing` `10.0.12`, `Testcontainers.PostgreSql` `4.17.0`, `coverlet.collector` `6.0.4`, GitHub Actions CI (`ubuntu-latest`, `.NET 10.0.x` + `Node.js 22`, `-p:TreatWarningsAsErrors=true`) |

### Cấu trúc Thư mục Dự án

```text
HealthCheck/
├── .github/workflows/
│   └── ci.yml                          # Pipeline CI kiểm tra Backend (.NET 10 + xUnit) & Frontend (Vite build)
├── database/
│   ├── 01_schema.sql                   # DDL 6 schemas, 22 bảng, constraints, indexes & 9 nhóm triggers
│   └── 02_seed_mau03.sql               # Seed Mẫu số 03: 9 tài khoản, 15 chuyên khoa, 38 tham số, 10 CLS, 5 gói khám
├── docs/
│   ├── images/                         # Sơ đồ quy trình, ERD SVG và ảnh chụp giao diện thực tế
│   └── qa-and-verification.md          # Báo cáo Unit/Integration Tests, OWASP/SOLID Audit, Browser QA & Kịch bản Demo 10 phút
├── src/
│   ├── BuildingBlocks/
│   │   └── Ksk.SharedKernel/           # Result<T>, Error, ValidationBehavior, ResultHttpMapper, Abstractions
│   ├── Modules/
│   │   ├── Iam/                        # Auth (Argon2id + JWT), Users, Practitioners, 2-Level Specialties & Contracts
│   │   ├── Diagnostics/                # Danh mục CLS, tra cứu liên module (IDiagnosticServiceLookup) & Orders
│   │   ├── HealthCheck/                # Templates/Packages, Reception, Corporate, Clinical, Conclusions, PDF/Excel & Dashboard
│   │   └── Billing/                    # Quản lý thu phí cổng vào 1 lần & Contracts
│   └── Ksk.WebApi/                     # Host ứng dụng, DI, JWT Bearer, GlobalExceptionHandler & Scalar OpenAPI
├── client/
│   ├── DESIGN.md                       # Đặc tả Design System Swiss Clinical Workstation
│   └── src/
│       ├── app/                        # AppRouter, AppLayout, AuthProvider, RoleGuard, queryClient
│       ├── features/                   # Các module UI theo nghiệp vụ (auth, iam, diagnostics, catalog, reception, billing, corporate, vitals, clinical, diagnostics-worklist, conclusions, patients-history, dashboard)
│       └── shared/                     # apiClient (Axios), problemDetails parser, constants/domain.ts, UI primitives & formatters
├── tests/
│   ├── Ksk.UnitTests/                  # Unit tests Domain, Authorization, Argon2id, Catalog & DbContext Mapping
│   └── Ksk.IntegrationTests/           # Integration tests với WebApplicationFactory & Testcontainers PostgreSQL
└── HealthCheck.slnx                    # Solution file .NET 10
```

---

## 7. Hướng dẫn Cài đặt, Chạy cục bộ và Kiểm chứng

### Yêu cầu môi trường

- **.NET 10 SDK** (`10.0.x`)
- **Node.js 22+** & **npm**
- **PostgreSQL 16+**

### Các bước khởi chạy cục bộ

1. **Clone repository và cấu hình kết nối PostgreSQL / JWT Secret:**

```bash
git clone https://github.com/vitlearningcode/health-checkup-workflow-system.git
cd health-checkup-workflow-system
```

Cập nhật chuỗi kết nối `ConnectionStrings:HealthCheckDb` và `Jwt:SecretKey` (tối thiểu 32 bytes) trong `src/Ksk.WebApi/appsettings.Development.json` (hoặc cấu hình qua `dotnet user-secrets` trong `src/Ksk.WebApi`).

2. **Tạo cơ sở dữ liệu và nạp Schema + Seed Data Mẫu số 03:**

```bash
createdb -h localhost -U postgres health_check_db
psql -h localhost -U postgres -d health_check_db -f database/01_schema.sql
psql -h localhost -U postgres -d health_check_db -f database/02_seed_mau03.sql
```

3. **Khởi chạy Backend (.NET 10 Web API):**

```bash
dotnet run --project src/Ksk.WebApi --launch-profile http
```

- API Base URL: `http://localhost:5235`
- **Scalar API Docs:** `http://localhost:5235/scalar/v1` (OpenAPI spec tại `http://localhost:5235/openapi/v1.json`)

4. **Khởi chạy Frontend (React 19 + Vite 8):**

```bash
cd client
npm install
npm run dev
```

- Ứng dụng web: `http://localhost:5173` (Vite tự động proxy `/api` sang `http://localhost:5235`).

5. **Chạy bộ kiểm tra chất lượng khớp với GitHub Actions CI:**

```bash
# Backend: Build nghiêm ngặt 0 Warning & chạy Unit + Integration Tests (Testcontainers PostgreSQL)
dotnet build HealthCheck.slnx --no-incremental -p:TreatWarningsAsErrors=true
dotnet test tests/Ksk.UnitTests/Ksk.UnitTests.csproj --no-build --verbosity normal
dotnet test tests/Ksk.IntegrationTests/Ksk.IntegrationTests.csproj --no-build --verbosity normal

# Frontend: Lint (Oxlint) + Typecheck & Production Build (Vite 8 code-splitting)
cd client
npm run lint
npm run build
```

> **Ghi chú:** Bộ `Ksk.IntegrationTests` tự khởi chạy container `postgres:17-alpine` qua Docker (`Testcontainers.PostgreSql`). Nếu chạy trên máy chưa bật Docker, đặt biến môi trường `KSK_INTEGRATION_TEST_CS` trỏ tới một database test tách biệt (tuyệt đối không trỏ vào `health_check_db`).

### Tài liệu Nghiệm thu & Kịch bản Demo Thực tập

Xem chi tiết ma trận **87 Unit Tests + 21 Integration Tests**, kết quả **Kiểm toán SOLID & OWASP Security Hardening**, **Full Browser QA (6 vai trò × 2 độ phân giải `1440×900` & `1280×800`)**, tối ưu Vite bundle và **Kịch bản Demo bảo vệ 10 phút** tại [docs/qa-and-verification.md](docs/qa-and-verification.md).

### Bảng Tài khoản Demo (Seed Data)

Toàn bộ 9 tài khoản thử nghiệm trong `database/02_seed_mau03.sql` được băm bằng **Argon2id** (`m=19456 KiB, t=2, p=1`) và dùng chung mật khẩu demo: **`Ksk@2026!`**

| Username | Họ tên | Vai trò (`iam.user_accounts.roles`) | Mã nhân sự / GPHN & Phạm vi chuyên khoa |
| :--- | :--- | :--- | :--- |
| `admin` | Quản trị hệ thống KSK | `ADMIN` | Quản trị danh mục, biểu mẫu, gói khám, tài khoản & nhân sự |
| `letan01` | Nguyễn Thị Hồng Nhung | `RECEPTIONIST` | Tiếp nhận cá nhân, hợp đồng & import danh sách đoàn |
| `thungan01` | Trần Minh Quân | `CASHIER` | Thu phí cổng vào 1 lần, xác nhận thanh toán |
| `dieuduong01` | ĐD. Nguyễn Thị Ngọc Lan | `NURSE` | `DD-001` · `004512/AG-CCHN` (hết hạn `2032-03-15`) |
| `bs.noi01` | BS.CKII Nguyễn Minh Tuấn | `SPECIALTY_DOCTOR`, `CONCLUDING_DOCTOR`, `CLINICAL_DIRECTOR` | `BS-001` · `001829/AG-GPHN` (`can_conclude_ksk = TRUE`) · Khoa cha `NOI` (kế thừa 8 mục con `a–h`) |
| `bs.ngoai01` | BS.CKI Trần Văn Hùng | `SPECIALTY_DOCTOR` | `BS-002` · `002314/AG-GPHN` · `NGOAI`, `DA_LIEU` |
| `bs.san01` | BS.CKI Lê Thị Thanh Thảo | `SPECIALTY_DOCTOR` | `BS-003` · `002985/AG-GPHN` · `SAN_PK` |
| `bs.lienck01` | BS.CKI Phạm Quốc Bảo | `SPECIALTY_DOCTOR` | `BS-004` · `003140/AG-GPHN` · `MAT`, `TMH`, `RHM` |
| `cls.khoa01` | KTV. Võ Đăng Khoa | `LAB_TECH`, `DIAGNOSTIC_DOCTOR` | `CLS-001` · `003766/AG-CCHN` (thực hiện & trả kết quả CLS) |

---

## 8. Quản trị Dự án và Tác giả

- **Theo dõi tiến độ & Backlog trực tiếp:** Xem trên [GitHub Milestones](https://github.com/vitlearningcode/health-checkup-workflow-system/milestones) và [GitHub Projects](https://github.com/vitlearningcode/health-checkup-workflow-system/projects) của repository.
- **Quy ước đóng góp:** Tuân thủ chuẩn **Conventional Commits** (`feat:`, `fix:`, `refactor:`, `docs:`, `test:`, `perf:`, `chore:`, `ci:`). Mọi Pull Request vào `main` đều bắt buộc vượt qua `2/2` CI checks (`Backend (.NET 10 Build & Unit Tests)` gồm cả Testcontainers PostgreSQL Integration Tests và `Frontend (React 19 + TypeScript + Vite Build)` gồm Oxlint + Typecheck + Vite Build).
- **Tác giả:** **Lê Minh Đức** (`@vitlearningcode`) — Trường Đại học An Giang (AGU).
