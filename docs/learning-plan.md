# Prompt Vault 4 週實戰學習計畫（每天 30～60 分鐘）

> **專案主題**：`prompt-vault`（個人 Prompt & 指令百寶箱）  
> **技術棧**：React + TypeScript (Vite) ｜ .NET 8 Web API + EF Core + xUnit ｜ PostgreSQL 16 ｜ Docker / Docker Compose ｜ GitHub Actions  
> **免費雲端部署**：Cloudflare Pages（前端）＋ Google Cloud Run（後端）＋ Neon / Supabase（DB）  
> **跨視窗交接方式**：開新視窗或切換 Codex CLI 時，請先閱讀根目錄 `AGENTS.md` 與本檔，從下一個未勾選 `[ ]` 的 Day 接續。

---

## 建議目錄結構

```text
prompt-vault/
├── AGENTS.md                 # AI 協作規範與安全紅線
├── docs/learning-plan.md     # 本學習進度與驗收清單
├── docker-compose.yml        # 本地一鍵啟動 DB / Backend / Frontend
├── .env.example              # 環境變數範本（不含真實機密）
├── backend/
│   ├── PromptVault.Api/      # .NET 8 Web API + EF Core + Swagger
│   └── PromptVault.Tests/    # xUnit 單元／整合測試
├── frontend/                 # React + TypeScript + Vite + Tailwind (pnpm)
└── .github/workflows/        # GitHub Actions CI / CD
```

---

## Week 1：Git 工作流 ＋ .NET 8 Web API ＋ 本地 Docker DB

> **本週驗收目標**：本地 `docker compose up -d db` 起 DB、`dotnet run` 起 API、Swagger CRUD 正常、`dotnet test` 全綠並完成首支 PR 合併。

- [x] **Day 1（已完成）**：建立 `prompt-vault` Repo、設定 `AGENTS.md`、`.gitignore`、`.env.example`，完成初始 Commit 並推上 GitHub `main`。
- [ ] **Day 2（45 分）**：切出 `feat/local-postgres-docker` 分支；複製 `.env.example` 為 `.env`；撰寫 `docker-compose.yml` 啟動 `postgres:16-alpine`（含 Named Volume 與 `pg_isready` healthcheck），以 `docker compose config` 與本地連線確認 DB 正常。
- [ ] **Day 3（60 分）**：建立 `backend/PromptVault.Api`（.NET 8 Web API），接上 EF Core + Npgsql，建立 `Snippets` 單表模型（`Id`, `Title`, `Content`, `Category`, `Tags`, `CopyCount`, `CreatedAt`, `UpdatedAt`）、初始 Migration 與基本 `/api/v1/snippets` CRUD，於 Swagger UI 手動點測。
- [ ] **Day 4（45 分）**：補齊後端實戰細節：DTO 分離（不直接回傳 Entity）、`/api/v1/snippets/{id}/copy` 次數累加端點、`/health` 健康檢查端點、全域錯誤處理與由環境變數注入的 CORS 設定。
- [ ] **Day 5（60 分）**：建立 `backend/PromptVault.Tests`（xUnit），撰寫 3～5 個與真實 DB 隔離的單元測試並跑通 `dotnet test backend/`；用另一個 AI 做一次 Code Review 後發 PR 合併回 `main`。

---

## Week 2：現代前端（React + TypeScript）與前後端串接

> **本週驗收目標**：前後端完整串接、`pnpm lint` / `typecheck` / `build` 全過，能從瀏覽器完成新增、搜尋、標籤篩選、一鍵複製與刪除。

- [ ] **Day 6（30 分）**：在 `frontend/` 用 `pnpm` 初始化 `Vite + React + TypeScript + Tailwind CSS`，確認 `dev`、`lint`、`typecheck`、`build` 指令皆正常。
- [ ] **Day 7（45 分）**：建立前端 `.env`（`VITE_API_BASE_URL`）、API Client 與對應後端 Swagger 的 `Snippet` TypeScript 型別定義。
- [ ] **Day 8（60 分）**：完成百寶箱列表顯示、分類／關鍵字搜尋與新增表單，透過瀏覽器 DevTools Network 確認 CORS 與 JSON 契約一致。
- [ ] **Day 9（45 分）**：補完編輯、刪除、**一鍵複製（呼叫 `/copy` 更新次數）**、Loading 狀態與友善錯誤提示（測試後端關閉時不會白畫面）。
- [ ] **Day 10（60 分）**：撰寫 1 支基礎 **Playwright** E2E 驗收腳本（自動開瀏覽器新增一筆 Snippet 並驗證畫面出現），Review 後開 PR 合併回 `main`。

---

## Week 3：容器化（Docker）與自動化驗證（GitHub Actions CI）

> **本週驗收目標**：`docker compose up --build` 本地一鍵啟動全棧；GitHub 任何 PR 自動執行前後端驗證與 Docker 建置檢查。

- [ ] **Day 11（60 分）**：為 `backend/` 撰寫 Multi-stage `Dockerfile`（`sdk:8.0` 建置 → `aspnet:8.0` 非 root 執行，監聽 `PORT` 環境變數），本地 `docker build` & `docker run` 驗證 `/health`。
- [ ] **Day 12（45 分）**：為 `frontend/` 撰寫 `Dockerfile` 並整合進 `docker-compose.yml`（DB + Backend + Frontend 一鍵啟動）。
- [ ] **Day 13（45 分）**：建立 `.github/workflows/ci.yml`，設定 Push / PR 自動執行後端 `dotnet build` 與 `dotnet test`。
- [ ] **Day 14（45 分）**：將前端 `pnpm lint`、`typecheck`、`build` 加入 `ci.yml`；刻意製造一個型別錯誤發 PR，驗證 CI 會紅燈阻擋。
- [ ] **Day 15（30 分）**：在 `ci.yml` 加入 `docker build` 驗證，並在 GitHub Repo 開啟 `main` 的 Branch Protection（要求 CI 通過才可合併）。

---

## Week 4：零月租雲端部署與自動化 CD

> **本週驗收目標**：免費上線可公開訪問的 `prompt-vault`，且達成「發 PR 預覽驗收 → Merge `main` 自動部署」。

- [ ] **Day 16（30 分）**：建立 **Neon**（或 **Supabase**）免費 PostgreSQL，取得連線字串（含 `SSL Mode=Require;`），由本機手動驗證執行 EF Core Migration 到雲端 DB。
- [ ] **Day 17（60 分）**：建立 GCP 專案（**優先設定 \$1～\$5 Budget Alert**），啟用 Cloud Run 與 Artifact Registry，手動部署後端映像檔、設定環境變數並確認公開 `/health` 正常。
- [ ] **Day 18（45 分）**：將 GitHub Repo 綁定 **Cloudflare Pages**（根目錄設 `frontend`、`VITE_API_BASE_URL` 指向 Cloud Run 網址），將 Cloudflare 網域加入後端 CORS 白名單，測試公開網址完整操作與 PR Preview URL。
- [ ] **Day 19（60 分）**：建立 `.github/workflows/deploy-backend.yml`，將 GCP 部署權限存入 GitHub Secrets，達成合併 `main` 後自動建置並部署後端到 Cloud Run。
- [ ] **Day 20（45 分）**：**總驗收演練**：開一個小功能分支（如「常用次數排行排序」）→ AI 規劃與實作 → 另一 AI Review → 發 PR 看 CI 全綠與 Cloudflare Preview → 合併 `main` → 線上正式網址驗收。

---

## 4 個上雲避坑備忘

1. **Cloud Run Port**：容器監聽 `PORT` 環境變數（.NET 8 官方映像預設 `8080`，勿寫死 `5000`）。
2. **雲端 DB SSL**：Neon / Supabase 的 Npgsql 連線字串需含 `SSL Mode=Require;`。
3. **CORS 動態注入**：允許的來源網域透過環境變數設定，同時支援本地與上線前端網址。
4. **GCP 免費額度防護**：建立專案後立刻設 **Budget Alert**，並確認 Cloud Run `min-instances = 0`。
