# Git Workflow & Commit Safety Rules (Solo + AI Agent)

## 1. Branch Protection
- NEVER commit directly to `main`. Before editing any code for a new feature or phase, verify the current branch (`git branch --show-current`). If currently on `main`, create and switch to a feature branch first (e.g., `feat/nhip2-catalog-pricing`, `fix/...`).
- NEVER push to `main` automatically. Merging into `main` and pushing to `origin main` are strictly manual steps performed by the user after full testing.

## 2. Atomic Commits per Sub-Task
- Split large tasks into logical, self-contained sub-tasks (e.g., per module or vertical slice).
- Before EVERY commit, MUST verify:
  1. `dotnet build` passes with **0 Error / 0 Warning** (and `npm run build` passes if `client/` was modified).
  2. Relevant unit tests pass (`dotnet test tests/Ksk.UnitTests`).
  3. `git status` contains NO secrets (`appsettings.Development.json`, `.env`) and NO build artifacts (`bin/`, `obj/`, `node_modules/`).
- Use Conventional Commits format: `<type>(<scope>): <concise English summary>`
  - Types: `feat`, `fix`, `refactor`, `test`, `chore`, `docs`
  - Scopes: `shared`, `iam`, `catalog`, `ksk`, `billing`, `diagnostics`, `webapi`, `client`, `db`

## 3. Forbidden Git Commands
- NEVER execute `git push --force`, `git reset --hard`, `git clean -fd`, or `git rebase` on pushed branches without explicit user approval.
- After completing all sub-tasks, report the list of commits created (`git log --oneline -n 10`) so the user can review, test on Scalar/UI, and merge to `main`.