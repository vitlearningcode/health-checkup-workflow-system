---
name: ksk-api-cqrs-security
description: Use when implementing ASP.NET Core Minimal APIs/Controllers, MediatR CQRS pipelines, FluentValidation, JWT Authentication, Argon2id password verification, and 2-layer RBAC + Practitioner Specialty Authorization.
---

# Skill: API, CQRS & Two-Layer Security (JWT + Argon2id + GPHN)

## 1. Password Hashing (Argon2id — Must Match Seed Data)
- Package: `Isopoh.Cryptography.Argon2`.
- Parameters: Type `Argon2Type.HybridAddressing` (`argon2id`), `Version = Argon2Version.Nineteen`, `MemoryCost = 19456` (19 MiB), `TimeCost = 2`, `Lanes = 1`, `Threads = 1`, `HashLength = 32`, random 16-byte salt.
- PHC string format: `$argon2id$v=19$m=19456,t=2,p=1$<b64salt>$<b64hash>`.
- Verify via `Argon2.Verify(user.PasswordHash, plainPassword)` inside `Argon2PasswordHasher : IPasswordHasher`.

## 2. Two-Layer Authorization
- **Layer 1 (RBAC from `iam.user_accounts.roles[]`):**
  - Emit each role in `roles[]` as a `ClaimTypes.Role` claim in the JWT.
  - Valid roles: `ADMIN`, `RECEPTIONIST`, `CASHIER`, `NURSE`, `SPECIALTY_DOCTOR`, `LAB_TECH`, `DIAGNOSTIC_DOCTOR`, `CONCLUDING_DOCTOR`, `CLINICAL_DIRECTOR`.
- **Layer 2 (Clinical License & Specialty Scope via `IPractitionerAuthorizer`):**
  - Before signing vitals, specialty station, diagnostic result, or conclusion:
    1. Load active `iam.practitioners` linked to `currentUser.UserId`.
    2. Reject (`403 Forbidden`) if missing, `is_active == false`, or `license_expiry_date < today`.
    3. For a clinical station (`specialtyId`): verify an active `iam.practitioner_specialties` record (`effective_from <= today` and `effective_to IS NULL OR effective_to >= today`) matching EITHER `specialty_id == targetSpecialtyId` OR `specialty_id == targetSpecialty.parent_specialty_id` (so a doctor assigned to `NOI` is authorized for all 8 sub-specialties a–h).
    4. For `ConcludeCase` / `ReConcludeCase`: verify `practitioner.can_conclude_ksk == true`.

## 3. CQRS & API Conventions
- Route prefix: `/api/v1/<resource>` (kebab-case plural, e.g., `/api/v1/exam-cases`, `/api/v1/service-packages`, `/api/v1/diagnostic-orders`).
- Register MediatR `ValidationBehavior<TRequest, TResponse>` using FluentValidation.
- Return RFC 7807 `ProblemDetails` with `traceId` on all errors. Expose OpenAPI 3.1 + Scalar UI in Development.
