# Prompt Nhịp 1 — Dán vào Antigravity Desktop sau khi chạy `init-ksk-solution.ps1`

> **Lưu ý trước khi dán:** Đảm bảo bạn đã copy 2 file SQL (tạo bảng và `KSK_SeedData_Mau03.sql`) vào thư mục `database/` để Agent đọc trực tiếp làm nguồn sự thật duy nhất (Single Source of Truth).

---

```text
Hãy đọc kỹ toàn bộ rules trong `.agent/rules/` cùng 2 file SQL trong thư mục `database/` (DDL 6 schemas / 22 bảng và Seed Data Mẫu 03), đồng thời kích hoạt các skill `ksk-postgres-efcore` và `ksk-api-cqrs-security`.

Thực hiện **Nhịp 1 — Nền tảng & Xác thực 2 lớp (Task 1.3.2 & Task 2.1.1)** theo đúng kiến trúc Modular Monolith + SOLID:

1. **Ksk.SharedKernel:**
   - Tạo `Result`, `Result<T>`, `Error` (phân loại Validation, NotFound, Conflict, Forbidden, Unauthorized), `IClock`, `IPasswordHasher`, `ICurrentUser`, `IAuditLogWriter`.
2. **Kết nối PostgreSQL & EF Core 10:**
   - Cấu hình `appsettings.Development.json` trỏ vào PostgreSQL local `health_check_db` (không hardcode mật khẩu thật, để placeholder rõ ràng cho tôi điền).
   - Map chính xác 4 bảng của schema `iam` (`user_accounts`, `practitioners`, `specialties`, `practitioner_specialties`) bằng `IEntityTypeConfiguration<T>`, đúng `varchar(40)[]` cho `roles`.
   - Cấu hình `GlobalExceptionHandler` trả RFC 7807 `ProblemDetails` và bắt `PostgresException` (`23505`, `23514`, `P0001`).
3. **Module IAM — Auth (Argon2id + JWT) & Phân quyền 2 lớp:**
   - Cài đặt `Argon2PasswordHasher` dùng `Isopoh.Cryptography.Argon2` tương thích 100% với chuỗi PHC `$argon2id$v=19$m=19456,t=2,p=1$...` trong `database/02_seed_mau03.sql`.
   - Xây dựng endpoint `POST /api/v1/auth/login` và `GET /api/v1/auth/me` (trả user info, `roles[]`, và thông tin `practitioner` + danh sách chuyên khoa được phân công nếu có).
   - Cài đặt `IPractitionerAuthorizer` (trong `Ksk.Modules.Iam.Contracts`) kiểm tra hạn GPHN và quyền ký theo cây 2 tầng (`NOI` cha ký được cả 8 mục con a–h).
4. **Kiểm chứng bắt buộc trước khi báo xong:**
   - Viết Unit Test trong `Ksk.UnitTests` kiểm chứng `Argon2PasswordHasher` xác thực thành công hash mẫu từ Seed Data với mật khẩu `Ksk@2026!`, và test `IPractitionerAuthorizer` (BS `NOI` ký được `NOI_TUAN_HOAN`, bị chặn ở `MAT`).
   - Chạy `dotnet build` (0 Error / 0 Warning) và `dotnet test` (100% PASS).
   - Liệt kê các file đã tạo và cách test nhanh `POST /api/v1/auth/login` trên Scalar UI.
```
