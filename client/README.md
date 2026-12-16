# HealthCheck KSK — Frontend SPA (React 19 + TypeScript)

Ứng dụng Web SPA quản lý quy trình khám sức khỏe theo chuẩn **Thông tư 32/2023/TT-BYT** và **Thông tư 25/2026/TT-BYT** (Mẫu số 03 Phụ lục XXIV).

## Công nghệ sử dụng

- **Core:** React 19, TypeScript (`strict: true`, 0 `any`), Vite 8
- **Styling:** Tailwind CSS v4 (`@tailwindcss/vite`), `clsx`, `tailwind-merge`, `lucide-react`
- **Data & Forms:** TanStack Query v5, Axios (JWT Bearer + RFC 7807 `ProblemDetails`), React Hook Form + Zod v4

## Khởi chạy môi trường phát triển

1. Khởi chạy Backend API (`Ksk.WebApi`) tại `http://localhost:5235`:
   ```powershell
   dotnet run --project src/Ksk.WebApi
   ```
2. Khởi chạy Frontend Vite Dev Server (đã cấu hình sẵn proxy `/api` → `http://localhost:5235`):
   ```powershell
   cd client
   npm ci
   npm run dev
   ```
3. Kiểm tra TypeScript strict & build sản xuất:
   ```powershell
   npm run lint
   npm run build
   ```
