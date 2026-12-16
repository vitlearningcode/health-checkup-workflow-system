---
name: "Nhịp / Phase Task"
about: "Theo dõi mục tiêu, phạm vi công việc và tiêu chí hoàn thành (DoD) cho từng Nhịp phát triển"
title: "[Nhịp X] "
labels: enhancement
assignees: ''
---

## Mục tiêu

- 

## Phạm vi công việc

- [ ] 
- [ ] 
- [ ] 

## Tiêu chí hoàn thành (Definition of Done)

- [ ] Backend `dotnet build HealthCheck.slnx --no-incremental -p:TreatWarningsAsErrors=true` đạt **0 Error / 0 Warning**
- [ ] Unit Tests `dotnet test tests/Ksk.UnitTests` đạt **100% PASS**
- [ ] Frontend `client` chạy `npm run build` thành công
- [ ] GitHub Actions CI (`backend-build-and-test` & `frontend-build`) pass 100% trên Pull Request
- [ ] Đã kiểm thử thực tế trên Scalar UI + PostgreSQL (`health_check_db`) và cập nhật `Bang_Quan_Ly_Cong_Viec_KSK.xlsx`
