---
name: "Phase Task (Backend / Frontend)"
about: "Theo dõi mục tiêu, phạm vi công việc và tiêu chí hoàn thành (DoD) cho từng Phase (Backend / Frontend)"
title: "[Phase X - Backend/Frontend] <Tên tính năng ngắn gọn>"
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
- [ ] Đã kiểm thử thực tế trên Scalar UI / giao diện Web với PostgreSQL (`health_check_db`)
- [ ] GitHub Actions CI (`backend-build-and-test` & `frontend-build`) pass 100% (`✓ 2/2`) và đã liên kết Pull Request đóng Issue (`Closes #...`)
