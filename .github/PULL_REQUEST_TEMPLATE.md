## What does this change?

Closes #

- 

## How was it tested?

- [ ] `dotnet build --no-incremental -p:TreatWarningsAsErrors=true` (0 Error / 0 Warning) & Frontend `npm run build` thành công
- [ ] `dotnet test tests/Ksk.UnitTests` đạt 100% PASS
- [ ] Đã test thực tế các endpoint trên Scalar UI + PostgreSQL (`health_check_db`)
- [ ] Không chứa secrets (`appsettings.Development.json`, mật khẩu DB) hay mock data cứng
- [ ] Đã cập nhật tiến độ vào `Bang_Quan_Ly_Cong_Viec_KSK.xlsx`
