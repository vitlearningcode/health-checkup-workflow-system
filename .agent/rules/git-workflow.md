# Git Workflow & Commit Safety Rules (Solo + AI Agent)

## 1. Branch Protection
- NEVER commit directly to `main`. Before editing any code for a new feature or phase, verify the current branch (`git branch --show-current`). If currently on `main`, create and switch to a feature branch first (e.g., `feat/nhip2-iam-catalog-pricing`, `fix/...`).
- NEVER push to `main` or merge locally into `main` automatically. Pushing feature branches and merging Pull Requests into `main` on GitHub are strictly manual steps performed by the user after full testing and green CI checks.

## 2. Atomic Commits per Sub-Task
- Split large tasks into logical, self-contained sub-tasks (e.g., per module or vertical slice).
- Before EVERY commit, MUST verify:
  1. `dotnet build HealthCheck.slnx --no-incremental -p:TreatWarningsAsErrors=true` passes with **0 Error / 0 Warning** (and `npm run build` in `client/` passes if frontend or CI was modified).
  2. Relevant unit tests pass (`dotnet test tests/Ksk.UnitTests`).
  3. `git status` contains NO secrets (`appsettings.Development.json`, `.env`) and NO build artifacts (`bin/`, `obj/`, `node_modules/`).
- Use Conventional Commits format: `<type>(<scope>): <concise English summary>`
  - Types: `feat`, `fix`, `refactor`, `test`, `chore`, `docs`, `ci`
  - Scopes: `shared`, `iam`, `catalog`, `ksk`, `billing`, `diagnostics`, `webapi`, `client`, `db`, `github`, `agent`

## 3. Pull Request Workflow (`1 Nhịp = 1 Issue + 1 Pull Request`)
- Follow the **`1 Nhịp = 1 Issue + 1 Pull Request`** rule targeting `main` (instead of merging locally into `main`).
- At the end of each Nhịp (Phase), after completing all atomic commits on the `feat/...` branch and verifying all builds/tests pass, the Agent MUST draft ready-to-copy Pull Request content for the user, including:
  1. **PR Title** in Conventional Commits format.
  2. **`Closes #<issue>`** line to automatically close the corresponding GitHub Issue upon merge.
  3. **Summary of changes** (bullet points matching `.github/PULL_REQUEST_TEMPLATE.md`) and **test verification results** (checklist + commit list).

## 4. Forbidden Git Commands
- NEVER execute `git push --force`, `git reset --hard`, `git clean -fd`, or `git rebase` on pushed branches without explicit user approval.
- After completing all sub-tasks, report the list of commits created (`git log --oneline -n 10`) along with the PR draft and `git push -u origin <branch>` command so the user can review, test on Scalar/UI, and open the PR on GitHub.