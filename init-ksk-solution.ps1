<#
.SYNOPSIS
    Khoi tao khung Modular Monolith .NET 10 + React 19 (Vite) cho du an Quan ly Quy trinh Kham suc khoe.
    Khong can mo Visual Studio — chay truc tiep tren PowerShell hoac Terminal cua Antigravity Desktop.
.EXAMPLE
    .\init-ksk-solution.ps1
    .\init-ksk-solution.ps1 -SkipFrontend
#>
param(
    [switch]$SkipPackages,
    [switch]$SkipFrontend
)

$ErrorActionPreference = "Stop"

Write-Host "=== 1. KIEM TRA MOI TRUONG (.NET SDK & NODE) ===" -ForegroundColor Cyan
$dotnetVer = dotnet --version
Write-Host "  .NET SDK: $dotnetVer" -ForegroundColor Green
if (-not $dotnetVer.StartsWith("10.")) {
    Write-Warning "Dang phat hien .NET SDK $dotnetVer (de tai chot .NET 10). Kiem tra 'dotnet --list-sdks' neu can cai them SDK 10."
}

$targetFramework = "net10.0"

Write-Host "`n=== 2. TAO CAU TRUC THU MUC & SOLUTION ===" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path "database", "src/BuildingBlocks", "src/Modules/Iam", "src/Modules/HealthCheck", "src/Modules/Billing", "src/Modules/Diagnostics", "tests" | Out-Null

if (-not (Test-Path "HealthCheck.sln") -and -not (Test-Path "HealthCheck.slnx")) {
    dotnet new sln -n HealthCheck
}

function New-KskProject {
    param([string]$Template, [string]$Path)
    if (-not (Test-Path $Path)) {
        dotnet new $Template -f $targetFramework -o $Path --no-restore
        $csproj = Get-ChildItem -Path $Path -Filter "*.csproj" | Select-Object -First 1
        dotnet sln add $csproj.FullName
    } else {
        Write-Host "  [Skip] Da ton tai: $Path" -ForegroundColor Yellow
    }
}

# SharedKernel
New-KskProject -Template "classlib" -Path "src/BuildingBlocks/Ksk.SharedKernel"

# 4 Modules (Contracts + Implementation)
$modules = @("Iam", "HealthCheck", "Billing", "Diagnostics")
foreach ($m in $modules) {
    New-KskProject -Template "classlib" -Path "src/Modules/$m/Ksk.Modules.$m.Contracts"
    New-KskProject -Template "classlib" -Path "src/Modules/$m/Ksk.Modules.$m"
    # Clean Architecture internal folders inside each module
    foreach ($sub in @("Domain", "Application", "Infrastructure", "Presentation")) {
        New-Item -ItemType Directory -Force -Path "src/Modules/$m/Ksk.Modules.$m/$sub" | Out-Null
    }
}

# WebApi Composition Root
New-KskProject -Template "webapi" -Path "src/Ksk.WebApi"

# Tests (Unit + Integration)
New-KskProject -Template "xunit" -Path "tests/Ksk.UnitTests"
New-KskProject -Template "xunit" -Path "tests/Ksk.IntegrationTests"

# Remove boilerplate Class1.cs files
Get-ChildItem -Path "src" -Recurse -Filter "Class1.cs" | Remove-Item -Force -ErrorAction SilentlyContinue

Write-Host "`n=== 3. NOI PROJECT REFERENCES (CHUAN MODULAR MONOLITH - 0 VONG LAP) ===" -ForegroundColor Cyan
# Contracts -> SharedKernel
foreach ($m in $modules) {
    dotnet add "src/Modules/$m/Ksk.Modules.$m.Contracts/Ksk.Modules.$m.Contracts.csproj" reference "src/BuildingBlocks/Ksk.SharedKernel/Ksk.SharedKernel.csproj"
    dotnet add "src/Modules/$m/Ksk.Modules.$m/Ksk.Modules.$m.csproj" reference "src/Modules/$m/Ksk.Modules.$m.Contracts/Ksk.Modules.$m.Contracts.csproj"
}

# Cross-module references ONLY via *.Contracts!
dotnet add "src/Modules/Billing/Ksk.Modules.Billing/Ksk.Modules.Billing.csproj" reference "src/Modules/HealthCheck/Ksk.Modules.HealthCheck.Contracts/Ksk.Modules.HealthCheck.Contracts.csproj"

dotnet add "src/Modules/Diagnostics/Ksk.Modules.Diagnostics/Ksk.Modules.Diagnostics.csproj" reference "src/Modules/HealthCheck/Ksk.Modules.HealthCheck.Contracts/Ksk.Modules.HealthCheck.Contracts.csproj"
dotnet add "src/Modules/Diagnostics/Ksk.Modules.Diagnostics/Ksk.Modules.Diagnostics.csproj" reference "src/Modules/Iam/Ksk.Modules.Iam.Contracts/Ksk.Modules.Iam.Contracts.csproj"

dotnet add "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj" reference "src/Modules/Iam/Ksk.Modules.Iam.Contracts/Ksk.Modules.Iam.Contracts.csproj"
dotnet add "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj" reference "src/Modules/Billing/Ksk.Modules.Billing.Contracts/Ksk.Modules.Billing.Contracts.csproj"
dotnet add "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj" reference "src/Modules/Diagnostics/Ksk.Modules.Diagnostics.Contracts/Ksk.Modules.Diagnostics.Contracts.csproj"

# WebApi Composition Root -> All Modules + SharedKernel
dotnet add "src/Ksk.WebApi/Ksk.WebApi.csproj" reference "src/BuildingBlocks/Ksk.SharedKernel/Ksk.SharedKernel.csproj"
foreach ($m in $modules) {
    dotnet add "src/Ksk.WebApi/Ksk.WebApi.csproj" reference "src/Modules/$m/Ksk.Modules.$m/Ksk.Modules.$m.csproj"
}

# Test Projects
dotnet add "tests/Ksk.UnitTests/Ksk.UnitTests.csproj" reference "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj"
dotnet add "tests/Ksk.UnitTests/Ksk.UnitTests.csproj" reference "src/Modules/Iam/Ksk.Modules.Iam/Ksk.Modules.Iam.csproj"
dotnet add "tests/Ksk.IntegrationTests/Ksk.IntegrationTests.csproj" reference "src/Ksk.WebApi/Ksk.WebApi.csproj"

if (-not $SkipPackages) {
    Write-Host "`n=== 4. CAI DAT GOI NUGET COT LOI ===" -ForegroundColor Cyan
    # SharedKernel
    dotnet add "src/BuildingBlocks/Ksk.SharedKernel/Ksk.SharedKernel.csproj" package MediatR
    dotnet add "src/BuildingBlocks/Ksk.SharedKernel/Ksk.SharedKernel.csproj" package FluentValidation

    # IAM (Argon2id + EF Core + JWT)
    dotnet add "src/Modules/Iam/Ksk.Modules.Iam/Ksk.Modules.Iam.csproj" package Npgsql.EntityFrameworkCore.PostgreSQL
    dotnet add "src/Modules/Iam/Ksk.Modules.Iam/Ksk.Modules.Iam.csproj" package Isopoh.Cryptography.Argon2
    dotnet add "src/Modules/Iam/Ksk.Modules.Iam/Ksk.Modules.Iam.csproj" package System.IdentityModel.Tokens.Jwt

    # HealthCheck (EF Core + Dapper + ClosedXML + QuestPDF)
    dotnet add "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj" package Npgsql.EntityFrameworkCore.PostgreSQL
    dotnet add "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj" package Dapper
    dotnet add "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj" package ClosedXML
    dotnet add "src/Modules/HealthCheck/Ksk.Modules.HealthCheck/Ksk.Modules.HealthCheck.csproj" package QuestPDF

    # Billing & Diagnostics
    dotnet add "src/Modules/Billing/Ksk.Modules.Billing/Ksk.Modules.Billing.csproj" package Npgsql.EntityFrameworkCore.PostgreSQL
    dotnet add "src/Modules/Diagnostics/Ksk.Modules.Diagnostics/Ksk.Modules.Diagnostics.csproj" package Npgsql.EntityFrameworkCore.PostgreSQL
    dotnet add "src/Modules/Diagnostics/Ksk.Modules.Diagnostics/Ksk.Modules.Diagnostics.csproj" package Dapper

    # WebApi (JWT Bearer + Scalar OpenAPI + FluentValidation DI)
    dotnet add "src/Ksk.WebApi/Ksk.WebApi.csproj" package Microsoft.AspNetCore.Authentication.JwtBearer
    dotnet add "src/Ksk.WebApi/Ksk.WebApi.csproj" package Scalar.AspNetCore
    dotnet add "src/Ksk.WebApi/Ksk.WebApi.csproj" package FluentValidation.DependencyInjectionExtensions
    dotnet add "src/Ksk.WebApi/Ksk.WebApi.csproj" package Npgsql.EntityFrameworkCore.PostgreSQL

    # Integration Tests (Testcontainers PostgreSQL + WebApplicationFactory)
    dotnet add "tests/Ksk.IntegrationTests/Ksk.IntegrationTests.csproj" package Testcontainers.PostgreSql
    dotnet add "tests/Ksk.IntegrationTests/Ksk.IntegrationTests.csproj" package Microsoft.AspNetCore.Mvc.Testing
}

Write-Host "`n=== 5. KIEM TRA BUILD BACKEND ===" -ForegroundColor Cyan
dotnet build

if (-not $SkipFrontend) {
    Write-Host "`n=== 6. KHOI TAO FRONTEND REACT 19 + TYPESCRIPT (VITE) ===" -ForegroundColor Cyan
    if (-not (Test-Path "client")) {
        npm create vite@latest client -- --template react-ts
        Push-Location client
        npm install
        npm install @tanstack/react-query @tanstack/react-table react-hook-form @hookform/resolvers zod axios react-router-dom lucide-react
        Pop-Location
    } else {
        Write-Host "  [Skip] Thu muc client/ da ton tai." -ForegroundColor Yellow
    }
}

Write-Host "`n[HOAN TAT] Khung du an HealthCheck (.NET 10 + React 19) da san sang!" -ForegroundColor Green
Write-Host "Buoc tiep theo:" -ForegroundColor Yellow
Write-Host "  1. Copy 2 file SQL (DDL & SeedData) vao thu muc database/"
Write-Host "  2. Mo thu muc goc trong Antigravity Desktop (tu dong nhan .agent/rules va .agent/skills)"
Write-Host "  3. Dan prompt trong file PROMPT_NHIP1_ANTIGRAVITY.md de Agent bat dau code Nhip 1."
