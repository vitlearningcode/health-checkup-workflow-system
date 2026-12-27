# Git Workflow & Commit Safety Rules (Solo + AI Agent)

## 1. Branch Protection
- NEVER commit directly to `main`. Before editing any code for a new feature or phase, verify the current branch (`git branch --show-current`). If currently on `main`, create and switch to a feature branch first (e.g., `feat/phase2-frontend-admin-catalog`, `fix/...`).
- NEVER push to `main` or merge locally into `main` automatically. Pushing feature branches and merging Pull Requests into `main` on GitHub are strictly manual steps performed by the user after full testing and green CI checks (`✓ 2/2`).

## 2. Atomic & Granular Functional Commits
- **Granular Functional Commits:** Split large features into small, independent functional milestones (e.g., rules/standards, shared primitives & navigation, API layer & queue view, review workspace, action/amendment forms, history & audit drawer, dashboard). Never bundle unrelated screens or layers into one giant commit so history remains easy to review, maintain, and revert safely.
- Before EVERY commit, MUST verify:
  1. For frontend milestones: `npm run lint` and `npm run build` in `client/` pass with **0 warnings / 0 errors**. For backend or full-phase verification: `dotnet build HealthCheck.slnx --no-incremental -p:TreatWarningsAsErrors=true` passes with **0 Error / 0 Warning**.
  2. Relevant unit tests pass (`dotnet test tests/Ksk.UnitTests`) for backend or end-of-phase checks.
  3. `git status` contains ONLY the files belonging to the current milestone — NO secrets (`appsettings.Development.json`, `.env`) and NO build artifacts (`bin/`, `obj/`, `node_modules/`).
- Use Conventional Commits format: `<type>(<scope>): <concise English summary>`
  - Types: `feat`, `fix`, `refactor`, `test`, `chore`, `docs`, `ci`
  - Scopes: `shared`, `iam`, `catalog`, `ksk`, `billing`, `diagnostics`, `webapi`, `client`, `db`, `github`, `agent`

## 3. Progress Tracking & Pull Request Workflow (`GitHub Projects + Milestones + Issues`)
- **Single Source of Truth:** **GitHub Projects + Milestones + Issues** is the sole official progress-tracking system (no external Excel spreadsheet updates are required after each PR).
- **Phase Slice Rule:** Each Phase is split by layer (`Backend` / `Frontend`), where **`1 Phase Layer = 1 Issue + 1 Pull Request`** targeting `main` and grouped under that Phase's Milestone so GitHub automatically computes `%` completion.
- **Unified Naming Convention** (enforced for `Phase 2 - Frontend` and `Phase 3+`):
  - **Branch:** `feat/phase<X>-<backend|frontend>-<mo-ta-ngan>` (e.g., `feat/phase2-frontend-admin-catalog`, `feat/phase3-backend-reception-billing`)
  - **Milestone:** `Phase <X> — <Tên giai đoạn>` (e.g., `Phase 2 — IAM, Catalog, Pricing & Packages`)
  - **Issue:** `[Phase <X> - Backend] <Mô tả ngắn>` or `[Phase <X> - Frontend] <Mô tả ngắn>`
  - **PR Title:** `feat(phase<X>-<layer>): <English summary>` (e.g., `feat(phase2-backend): ...`, `feat(phase2-frontend): ...`)
- **End-of-Phase Handover:** After completing all atomic commits on the feature branch and verifying builds/tests pass, the Agent MUST draft ready-to-copy GitHub handover content for the user:
  1. **Milestone name** & **Issue draft** matching `.github/ISSUE_TEMPLATE/phase-task.md`.
  2. **PR Title** (`feat(phase<X>-<layer>): <English summary>`) and **PR Body** matching `.github/PULL_REQUEST_TEMPLATE.md` with `Closes #<issue>`, summary of changes, commit list, and test/governance checklist.

## 4. Forbidden Git Commands
- NEVER execute `git push --force`, `git reset --hard`, `git clean -fd`, or `git rebase` on pushed branches without explicit user approval.
- After completing all sub-tasks, report the list of commits created (`git log --oneline -n 10`) along with the PR draft and `git push -u origin <branch>` command so the user can review, test on Scalar/UI, and open the PR on GitHub.
