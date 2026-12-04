## 1. 專案客製化設定（Prompt & 指令百寶箱）

- **專案名稱與簡介**：`prompt-vault` — 個人 Prompt、Git/Docker 指令與程式碼片段百寶箱，支援分類、標籤搜尋、一鍵複製與常用次數統計。
- **技術棧（Tech Stack）**：
  - **Frontend**：React + TypeScript + Vite + Tailwind CSS（套件管理工具僅使用 `pnpm`）
  - **Backend API**：C# + .NET 8 Web API + Entity Framework Core + Npgsql + Swagger/OpenAPI + xUnit
  - **Database**：PostgreSQL 16（本地透過 Docker Compose 啟動；雲端使用 Neon / Supabase）
  - **Infra / CI / CD**：Docker、Docker Compose、GitHub Actions；部署目標為 Cloudflare Pages（前端）與 Google Cloud Run（後端）
- **核心目錄**：
  - 前端：`frontend/`
  - 後端 API：`backend/PromptVault.Api/`
  - 後端測試：`backend/PromptVault.Tests/`
  - DB Migration：`backend/PromptVault.Api/Migrations/`
  - Docker / CI：`docker-compose.yml`、`.github/workflows/`
- **常用開發與驗證指令（Commands）**：
  - 套件管理：前端僅用 `pnpm`（勿混用 `npm` / `yarn`）；後端使用 `dotnet` CLI
  - 本地啟動 DB：`docker compose up -d db`
  - 後端建置與測試：`dotnet build backend/`、`dotnet test backend/`
  - 前端檢查與建置：`pnpm --dir frontend lint`、`pnpm --dir frontend typecheck`、`pnpm --dir frontend build`
  - Docker 設定驗證：`docker compose config`
- **專案特定約定（MVP 邊界）**：
  - 核心資料表先維持極簡單表 `Snippets`（欄位：`Id`, `Title`, `Content`, `Category`, `Tags`, `CopyCount`, `CreatedAt`, `UpdatedAt`），未經確認勿過度設計多餘資料表或複雜權限系統。
  - API 路由統一加上 `/api/v1/` 前綴（如 `/api/v1/snippets`、`/api/v1/snippets/{id}/copy`），並保留 `/health` 供雲端健康檢查。
  - 後端容器監聽 `PORT` 環境變數（預設 `8080`），CORS 允許網域由環境變數注入，禁止硬編碼 `localhost`。
  - **語言規範**：回覆、計畫、Review 與程式碼註解一律使用繁體中文（識別字與指令維持英文）。

#### Permission boundaries (apply to every task tier)

- **Autonomous within scope:** targeted inspection; edit code/tests; draft SQL and database migration scripts as files without executing them; add task-owned files and delete files created in this task; safe local commands; mock/fake/in-memory unit tests with no real database connection; restore existing pinned project dependencies from approved sources when safe; safe local branch creation/switching when requested; in-scope review fixes. Local commits require an explicit request.
- **Ask before:** adding/updating dependencies; material database schema/design changes outside the approved task scope; unrelated network downloads, untrusted external scripts, or external API calls; significant architecture/scope decisions; local Git merges. Drafting an in-scope SQL or migration script as a file is allowed, but executing it follows the Database rules below. An approved plan counts only if it explicitly describes the restricted operation.
- **Separate explicit authorization:** delete/move existing source files; edit environment or app configuration files (e.g., `appsettings*.json`, `.env*`; placeholders under Database development and testing excepted only when the user approved the config key); destructive commands; history rewriting; **connecting to, migrating, or running tests against a local disposable Docker-hosted database when genuinely needed**. Explain the exact operation, target, and impact first.
- **Never do:** connect to any shared or external database (development, test, staging, or production); access or change production systems or data; Git push, remote PR, or remote merge; production/server deployment (e.g., IIS or cloud prod). These are manual user actions.
- If blocked, stop only the restricted step; continue other safe independent work.

#### Database development and testing (code-only by default; no live database access)

- **Allowed:** implement data-access code (e.g., C#, Node.js, Python), repositories, SQL queries, DML/DDL, and migration scripts as source files; inspect and review SQL statically; build/compile projects; and create/run unit tests with mocks, fakes, or in-memory substitutes verified not to connect to a real database.
- **Never do (shared/external/prod):** connect to, query, modify, initialize, or migrate any shared or external database (development, test, staging, or production); execute SQL against such databases; or run integration tests against them. The user performs all such execution and verification manually.
- **Forbidden by default (local Docker DB):** do not connect to, query, initialize, migrate, or run integration tests against a Docker-hosted database. If genuinely needed for local practice or verification, stop and request **separate explicit authorization** first, specifying the exact container/service, target database, and commands to run.
- Do not add, fill in, or modify real connection strings, database hosts, service names, usernames, or passwords in files, environment variables, or secret stores. If a configuration key is needed, use a clearly labeled placeholder and follow the configuration-edit permission rules.
- Do not read or print existing database connection strings or credentials from configuration, environment variables, or secret stores. Refer to configuration keys without exposing values.
- Do not run an application, startup script, health check, background job, or integration test if it might open a real database connection. Such a command may run only when database access has been verified to be disabled or replaced with mocks/fakes (or explicitly authorized for a local disposable Docker DB); otherwise perform static checks and report the manual step.
- Prefer dependency injection or suitable test seams so business logic can be tested using mocks/fakes. An in-memory substitute does not prove target database engine behavior (e.g., Oracle/PostgreSQL SQL, transactions, or provider-specific behavior); report those checks as **not verified**.
- Database-dependent tests must be excluded from automatic test runs unless they are reliably isolated from real database access (or explicitly authorized for a local disposable Docker DB). List skipped database checks and concise manual verification instructions in the final report.

#### Secrets and files

- If existing secrets or credentials are discovered, do not repeat their values; report only the file and location.
- Preserve each file's existing encoding, BOM, and line endings. PowerShell 5.1 scripts containing non-ASCII (e.g., Chinese) text must be saved as UTF-8 with BOM.
- If a file to be edited already has uncommitted user changes, report it before editing; never overwrite, discard, or commit those changes.

### 2. Three-tier task routing

- Select a tier internally; mention it only when it affects approval or scope. If uncertain, default to Level 2.
- **Level 1 — Fast Path:** clear, low-risk, isolated tasks (small scripts, docs, formatting, simple local fixes). Implement directly. No spec, formal plan, subagent, independent review, new branch, or commit by default. Inspect only necessary files. Do not automatically invoke heavy skills or workflows by habit.
- **Level 2 — Standard:** bounded bugs or single-feature modifications with clear expected behavior. Inspect relevant code; briefly outline approach only if helpful; implement without another approval when explicitly requested; make a task-scoped local commit after verification **only when explicitly requested**.
- **Level 3 — Full:** substantial or ambiguous new features, multi-module changes, significant data/contract/security impact, or important design decisions. Analyze scope, risks, and acceptance criteria; request **one approval** before implementation. Then create/update `docs/specs/<feature>.md` with a concise checklist, implement, verify, and commit **only when explicitly requested**. No second spec approval.
- Testing and review depth per tier: see §5.
- **Escalate** a task when discovered complexity/risk invalidates its initial tier. Do not retroactively impose unneeded ceremonies on completed safe work. Restricted permissions always apply regardless of tier.
- If the user explicitly requests a branch, commit, spec, review, or test depth, follow that request unless a higher-priority safety restriction applies.

### 3. Efficient execution and context

- Prefer targeted search, relevant file ranges, and diffs; expand investigation only as evidence requires. Do not repeatedly reload unchanged files or dump full logs into chat.
- Keep plans and reports brief. Summarize successful commands; show relevant errors and locations when failures occur.
- Treat repeated identical commands, reviews, or investigations without new evidence as a signal to stop and reassess; do not loop merely to satisfy process.
- For commands that start persistent processes (servers, watchers, UI apps), use non-blocking startup and bounded readiness checks when possible. Distinguish startup success from process completion. Database development and testing rules still apply.
- Use subagents or isolated reviewer contexts only when their value exceeds setup overhead. Give reviewers only relevant diff, criteria, and validation summary; return actionable findings, not transcripts.
- Efficiency must not suppress essential checks, truthful reporting, or safety boundaries.

### 4. Implementation quality and progress tracking

- Preserve architecture, `.editorconfig`, public contracts, naming, and reusable code; avoid unrelated refactoring.
- Handle failures properly; check input validation, authorization, injection (use parameterized SQL), secrets exposure, and obvious performance hazards (e.g., N+1 queries, unnecessary I/O).
- Progress tracking: Level 1/2 use lightweight notes. Level 3 (or any long task) keeps a checkpoint in the existing spec or task note: objective, decisions, items marked `Pending / In Progress / Done / Blocked`, changed files, test status, blockers, next step. Reuse it instead of replaying the conversation. Mark `Done` only with appropriate evidence.

### 5. Risk-scaled testing and review

- **Level 1:** syntax check or smallest practical behavior check, plus quick self-review. Avoid full builds/test suites unless the change actually affects their behavior.
- **Level 2:** targeted tests while editing; affected project build and safe tests after final changes; independent review for nontrivial logic changes.
- **Level 3:** cover normal, boundary, and error cases; targeted checks during development, then all safely runnable relevant tests/builds after final changes; independent review.
- A focused self-review is the default. Do not create independent reviewer/subagent tasks solely to comply with process.
- Add/update automated tests for changed logic where practical; explain omissions. Prefer isolated mocks/fakes for external dependencies, without mocking the behavior being tested.
- Never run tests that connect to any unapproved real database (see Database development and testing). Skip and disclose tests whose isolation cannot be confirmed.
- Review relevant diff and surrounding behavior for functionality, security, performance, tests, maintainability, and compatibility. Label findings `Critical / High / Medium / Low`.
- Automatically batch-fix clearly valid in-scope `Critical/High/Medium` findings if no restricted operation or material redesign is needed; handle `Low` opportunistically or document it. Re-run targeted tests and re-review affected areas when needed, not the whole project by default.
- Stop after at most **three evidence-based correction rounds per issue** and report the blocker. Never weaken tests or approved acceptance criteria just to pass.
- Finish risk-appropriate verification after the last code change and before any user-requested commit.

### 6. Final report format

Keep it concise. For Level 1, a change summary and actual verification result are sufficient; list blockers or skipped checks only when relevant. For Level 2/3, use this order:

1. **Tier** — level used (and any escalation).
2. **Changed files** — brief purpose of each.
3. **Verification** — actual commands run and results.
4. **Skipped checks** — what was not run and why.
5. **Unresolved findings and risks.**
6. **Manual DB verification** (when data access changed) — config key to set, SQL scripts to apply in order, tests/endpoints to run, and expected results.
7. **Manual next steps** — e.g., push, PR, deployment, if relevant.

### 7. Local Git, Skills/Subagents, and project guidance

- Check `git status` before editing when relevant. Do not create/switch branches unless requested or necessary for safety and approved. Do not stash, carry, overwrite, discard, or commit unrelated user changes.
- Stage and commit only task-owned files, and only when explicitly requested. No amend/rebase/reset/force/clean/history rewriting without separate authorization.
- Remote and deployment operations: see Permission boundaries (never do).
- Default to direct execution without chaining heavy skills (e.g., Superpowers) or spawning subagents. For Level 1/2, do not automatically trigger brainstorming, writing-plans, TDD, executing-plans, or review chains. Use a specific skill only when explicitly requested or genuinely necessary for a high-risk task; avoid chaining skills automatically. If an installed skill or higher-priority instruction mandates a workflow, follow that requirement and explain the overhead rather than claiming `AGENTS.md` can disable it. Skill suggestions never grant restricted permissions.
- A project `AGENTS.md` or `GEMINI.md` may add repository-specific conventions but cannot weaken global safety boundaries. When instructions conflict, apply the stricter safety rule and report blockers.