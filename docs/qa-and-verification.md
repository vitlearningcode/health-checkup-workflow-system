# Báo cáo Kiểm thử, Kiểm toán Bảo mật & Nghiệm thu (Phase 5)

Tài liệu tổng hợp kết quả xác minh toàn diện hệ thống **HealthCheck KSK** (chuẩn Mẫu số 03 — Phụ lục XXIV, Thông tư 32/2023/TT-BYT sửa đổi, bổ sung bởi Thông tư 25/2026/TT-BYT) trước khi bàn giao và bảo vệ thực tập.

---

## 1. Ma trận Kiểm thử Tự động

| Hạng mục | Dự án / Hạ tầng | Số lượng test | Kết quả |
| :--- | :--- | :---: | :---: |
| **Unit Tests** (Domain, Guard Check, Worst-Case Rule Engine, Argon2id, RBAC, Catalog, DbContext Mapping) | `tests/Ksk.UnitTests` (`xUnit`) | **87** | **87/87 PASS** |
| **Integration Tests** (PostgreSQL 17 thật + `WebApplicationFactory<Program>`) | `tests/Ksk.IntegrationTests` (`Testcontainers.PostgreSql`, `postgres:17-alpine`) | **21** | **21/21 PASS** |
| **Tổng cộng** | | **108** | **108/108 PASS** |

### Chi tiết độ bao phủ Integration Tests (`tests/Ksk.IntegrationTests`)

1. **Smoke Tests (`Smoke/PostgreSqlSmokeTests.cs` — 8 tests):**
   - Nạp sạch `database/01_schema.sql` và `database/02_seed_mau03.sql` vào container PostgreSQL 17 tách biệt.
   - Xác nhận đủ 6 schema, 22 bảng, ≥ 9 nhóm trigger và dữ liệu nền seed Mẫu 03 (lọc theo UUID prefix seed cố định để không phụ thuộc thứ tự chạy test): `9` tài khoản, `15` chuyên khoa, `38` tham số lâm sàng, `10` dịch vụ CLS, `5` gói khám, `7` hồ sơ mẫu.
   - Xác nhận đăng nhập JWT Bearer và `GET /api/v1/auth/me` cho đủ 6 vai trò lõi (`admin`, `letan01`, `thungan01`, `dieuduong01`, `bs.noi01`, `cls.khoa01`) cùng kiểm thử âm tính sai mật khẩu (`401 ProblemDetails`).
2. **Phân quyền 2 lớp (`Security/TwoLayerRbacAuthorizationTests.cs` — 3 tests):**
   - Chặn `403` khi `letan01` cố gọi thu phí cổng vào hoặc chốt kết luận.
   - `bs.noi01` (gán khoa cha `NOI`) ký được mục con `NOI_TUAN_HOAN`, bị chặn `403` (`Iam.SpecialtyNotAuthorized`) khi ghi vào `MAT` hoặc `RHM`.
   - Chặn `403` (`Iam.CannotConcludeKsk` / `Iam.LicenseExpired`) khi bác sĩ thiếu cờ kết luận hoặc GPHN hết hạn.
3. **Database Triggers, Concurrency & Idempotency (`Integrity/DatabaseTriggersAndConcurrencyTests.cs` — 5 tests):**
   - Hồ sơ `CONCLUDED_LOCKED` chặn tuyệt đối mọi thao tác sửa sinh hiệu, chuyên khoa, kết quả CLS.
   - Xung đột `rowVersion` lỗi thời trả chuẩn `409 Conflict` RFC 7807 `ProblemDetails` trên cả sinh hiệu, kết quả CLS và kết luận.
   - Upload trùng tệp Excel khám đoàn (`SHA-256`) trả `409 Conflict` (`BatchImport.DuplicateFileHash`).
   - Miễn khám (`EXEMPTED`) trên trạm đã có observations nháp tự dọn nháp và vượt sạch `trg_station_integrity_guard`.
   - Mở đính chính (`AMENDED`) bắt buộc lý do ≥ 10 ký tự; kết luận khác gợi ý bắt buộc `overrideReason` ≥ 10 ký tự.
4. **Luồng Nghiệp vụ E2E Khép kín (`EndToEnd/` — 2 tests):**
   - **`IndividualLifecycleEndToEndTests`:** `letan01` tạo bệnh nhân & tiếp nhận `PKG_PER_BASIC_M` → `thungan01` thu phí `CASH` (mở khóa `IN_PROGRESS`/`PAID` + biên lai) → `dieuduong01` đo sinh hiệu (PostgreSQL tự tính `bmi = 23.53`) → `bs.noi01` ký gom 8 mục `NOI` `a–h` + chỉ định `CLS_ECG` bổ sung (`DOCTOR_SUPPLEMENTAL`, `priceSnapshot = 120000`, `isRequired = false`) → `bs.ngoai01` & `bs.lienck01` hoàn tất `NGOAI`, `DA_LIEU`, `TMH`, `RHM`, `MAT` (Loại II) → `cls.khoa01` trả kết quả 100% CLS bắt buộc (bỏ qua ECG tùy chọn) → xác nhận tự nâng `READY_FOR_CONCLUSION` → chốt `v1` (Loại II) → xuất PDF Mẫu 03 (`%PDF-`) → mở `AMENDED` → sửa `CLS_GLU = 8.2` (`HIGH`) & `NOI_NOI_TIET` (Loại III) → chốt `v2` (`supersedesId = v1.Id`) → xuất cả PDF `v2` & PDF `v1?versionId=...` → xác nhận `audit-logs` và `exam-history`.
   - **`CorporateBatchAndDashboardEndToEndTests`:** Tạo hợp đồng đoàn → tải file mẫu Excel (`DanhSachNhanSu`) → sinh file `.xlsx` 2 nhân sự bằng `ClosedXML` → `validate` → `commit` → `check-in` 1 nhân sự kèm 22 câu tiền sử → tải báo cáo tổng hợp `summary-report` (đọc ngược kiểm tra đủ 2 sheet `Tong_Hop` & `Danh_Sach_Ket_Qua`) → xác nhận `GET /api/v1/dashboard/overview?contractId={id}` trả chính xác KPI.
5. **OWASP Security Hardening (`Security/SecurityHardeningTests.cs` — 3 tests):**
   - Xác nhận mọi phản hồi HTTP có đủ header `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `X-Permitted-Cross-Domain-Policies: none`, `Permissions-Policy`.
   - Xác nhận tải lên tệp `.xlsx` giả (không có ZIP magic bytes `PK\x03\x04`) hoặc đuôi `.txt` bị chặn `400 Bad Request` (`BatchImport.InvalidExcelFormat`) và không rò rỉ `Exception`, `StackTrace` hay tên thư viện nội bộ.

> **Lưu ý chạy Integration Tests cục bộ:**
> Mặc định bộ test tự khởi chạy container `postgres:17-alpine` qua Docker Desktop (`Testcontainers.PostgreSql`). Trên máy chưa bật Docker, có thể chỉ định DB test tách biệt qua biến môi trường `KSK_INTEGRATION_TEST_CS` (tuyệt đối có guard chặn trỏ vào `health_check_db`).

---

## 2. Kết quả Kiểm toán Kiến trúc SOLID & Bảo mật OWASP

Rà soát theo 2 skill `.agent/skills/code-review-and-quality/SKILL.md` và `.agent/skills/security-and-hardening/SKILL.md`:

- **Kiến trúc Modular Monolith:** Xác nhận 0 tham chiếu chéo giữa implementation projects, 0 Cross-Schema FK giữa `ksk` với `billing`/`diagnostics`, 0 nối chuỗi SQL trong Dapper/EF Core (100% parameterized queries).
- **Bảo mật HTTP & CORS (`src/Ksk.WebApi/Program.cs`):** Bổ sung 5 Security Headers bắt buộc và chính sách CORS chặt chẽ đọc từ `Cors:AllowedOrigins` (chỉ mặc định `localhost:5173` / `127.0.0.1:5173` ở môi trường `Development`/`Testing`, không `AllowAnyOrigin` kèm credentials).
- **Phòng chống DoS & Upload an toàn (`CorporateContractEndpoints.cs`, `ValidateCorporateBatchImportCommand.cs`, `ClosedXmlCorporateBatchExcelService.cs`):** Giới hạn dung lượng tải lên `10 MB` (`RequestSizeLimitAttribute` + kiểm tra tường minh), xác thực đuôi `.xlsx`, kiểm tra magic bytes OOXML ZIP (`50 4B 03 04`), giới hạn tối đa `5.000` dòng mỗi lần import và không trả `ex.Message` thô ra API.
- **Ẩn chi tiết nội bộ (`GlobalExceptionHandler.cs`):** Loại bỏ chuỗi `{messageText}` gốc của PostgreSQL trong thông báo fallback khi gặp trigger chưa map, thay bằng thông điệp tiếng Việt an toàn.
- **Lazy `IConfiguration` trong DI (`*ModuleExtensions.cs`):** Cả 4 module resolve `ConnectionStrings:HealthCheckDb` lazily qua `IServiceProvider` thay vì capture sớm khi đăng ký `AddDbContext`.

---

## 3. Kết quả Full Browser QA & Tối ưu Frontend

Thực thi theo `.agent/skills/ksk-browser-qa/SKILL.md` trên trình duyệt thật kết nối `Ksk.WebApi` (`:5235`) + Vite (`:5173`) + `health_check_db`:

- **Ma trận kiểm tra:** 6 tài khoản (`admin`, `letan01`, `thungan01`, `dieuduong01`, `bs.noi01`, `cls.khoa01`, mật khẩu `Ksk@2026!`) × 2 độ phân giải (`1440×900` và `1280×800`), **chế độ chỉ đọc** bảo toàn nguyên vẹn Case 4 (`0004/GKSK-2026`) và Case 6 (`0006/GKSK-2026`).
- **Kết quả sau sửa lỗi & tái kiểm chứng:**
  - **0 Console Errors** / **0 Uncaught Page Errors** / **0 unexpected Network `4xx/5xx`**.
  - **0 P0 Blocker** / **0 P1 Technical Leak** trên toàn bộ màn hình đã xác minh lại: đã chuyển toàn bộ role pill topbar/sidebar sang tiếng Việt, gỡ bỏ `Argon2id`/`RBAC`/raw role codes ở `/login`, `/`, `/admin/users`, gỡ bỏ chuỗi route `/api/v1/...`, `IAM.USER_ACCOUNTS`, `IAM.PRACTITIONERS`, `priceSnapshot`, `DOCTOR_SUPPLEMENTAL`, `POST batch-examine`, raw `DRAFT`/`ACTIVE`/`RETIRED`/`NUMERIC`/`TEXT`/`ENUM`/`BOOLEAN`/`PANEL_JSON` ở các màn hình Phase 2–4.
  - **Responsive & Sticky UI:** `StickyPatientContextBar` ghim sạch ở `y = 52px` ngay dưới topbar khi cuộn sâu `/conclusions/:caseId`; khắc phục triệt để cắt nhãn tham số trên Case 4 (`ClinicalStationsReviewSection.tsx`) và gói gọn các bảng `/catalog/templates`, `/reception`, `/corporate-contracts`, `/diagnostics`, `/catalog/diagnostic-services`.
  - **Kiểm tra `impeccable detect`:** `0` anti-pattern / `0` advisory trên `client/src/` (144 tệp) và `http://localhost:5173/login`.
- **Tối ưu Bundle Vite 8 (`client/vite.config.ts` — Rolldown `manualChunks`):**
  - Chunk chính `index.js`: **`609.40 kB` → `55.39 kB`** (gzip `15.14 kB`).
  - Tách cacheable vendor chunks: `react-vendor` (`249.77 kB`), `form-vendor` (`138.08 kB`), `http-vendor` (`58.27 kB`), `query-vendor` (`39.24 kB`), `ui-icons` (`20.21 kB`).
  - **0 cảnh báo chunk > 500 kB**, build hoàn tất trong `573 ms`.

---

## 4. Kịch bản Demo Bảo vệ Thực tập (10 Phút)

> Tất cả tài khoản dùng chung mật khẩu demo: **`Ksk@2026!`**
> **Lưu ý:** Khi demo trực tiếp trước hội đồng, nên tạo 1 bệnh nhân tạm mới để giữ nguyên dữ liệu seed `Case 4` (`0004/GKSK-2026`) và `Case 6` (`0006/GKSK-2026`).

| Phút | Vai trò | Màn hình & Điểm nhấn trình bày |
| :---: | :--- | :--- |
| **0–1'** | `admin` | Đăng nhập `/login` → giới thiệu tổng quan `/` (Swiss Clinical Workstation) và cây chuyên khoa 2 tầng `/catalog/specialties` (`NOI` → `a–h`), biểu mẫu `TT25_PL24_MAU03_ADULT` v1 (`Đang áp dụng` — khóa bất biến) tại `/catalog/templates`. |
| **1–2.5'** | `letan01` | Minh họa `RoleGuard` ẩn menu ngoài quyền → vào `/reception/new` tạo bệnh nhân tạm (CCCD 12 số), khai 22 câu tiền sử, chọn gói `PKG_PER_BASIC_M` → xác nhận trạng thái `Đã tiếp nhận` / `Chờ thanh toán đầu vào`. |
| **2.5–3.5'** | `thungan01` | Vào `/billing` thu phí đầu vào (`Tiền mặt`) → mở khóa hồ sơ sang `Đang khám` và mở phiếu thu in nhanh. |
| **3.5–4.5'** | `dieuduong01` | Vào `/vitals` nhập chiều cao/cân nặng/huyết áp → nhấn mạnh **BMI tự tính tại PostgreSQL (`GENERATED ALWAYS`)** và phân loại thể lực. |
| **4.5–6'** | `bs.noi01` | Vào `/clinical-stations` mở màn hình **Khám gom Nội khoa (`a–h`)** lưu/ký 1 giao dịch duy nhất, thêm 1 chỉ định CLS bổ sung không chặn luồng (tự chụp giá). |
| **6–7'** | `cls.khoa01` | Vào `/diagnostics` minh họa nhập kết quả định lượng (`Glucose` tự cảnh báo cao/thấp theo ngưỡng Nam/Nữ) và bảng đa thông số. |
| **7–8.5'** | `bs.noi01` | Mở `/conclusions/00000014-0000-4000-8000-000000000004` (**Case 4**, chỉ xem không khóa nếu muốn giữ seed): trình diễn `StickyPatientContextBar`, gợi ý phân loại tổng hợp, cảnh báo bất thường và xuất **PDF Mẫu số 03** trên **Case 6** (`/conclusions/00000014-0000-4000-8000-000000000006` — `Đã khóa sổ`) + xem Nhật ký kiểm toán bất biến. |
| **8.5–10'** | `admin` / `letan01` | Mở `/corporate-contracts` giới thiệu quy trình import Excel đoàn chống trùng `SHA-256` & báo cáo tổng hợp 2 sheet, kết thúc tại **`/dashboard`** (KPI doanh thu, công nợ đoàn, phân bố Loại I–V, điểm nghẽn trạm & CLS). |
