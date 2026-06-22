<!--
## Sync Impact Report
- **Version change**: N/A → 1.0.0（初次建立）
- **Modified principles**: N/A（全新建立，非修訂）
- **Added sections**: 核心原則（五項）、開發限制、工作流程、Governance
- **Removed sections**: N/A
- **Templates requiring updates**:
  - `.specify/templates/plan-template.md` ✅ 已確認（Constitution Check 段落與本原則相容）
  - `.specify/templates/spec-template.md` ✅ 已確認（使用者故事與獨立可測試要求相容）
  - `.specify/templates/tasks-template.md` ✅ 已確認（MVP 優先與增量交付策略相容）
- **Follow-up TODOs**: 無未決佔位符
-->

# SDD Lab 12 Constitution

## 核心原則

### I. 可測試性優先（非妥協）

每一項功能 MUST 在實作前先撰寫測試；測試 MUST 能獨立執行且可重複驗證結果；
驗收情境（Given / When / Then）MUST 在規格書中明確定義，不得以模糊描述替代。
紅燈 → 綠燈 → 重構（Red-Green-Refactor）循環 MUST 嚴格遵守，禁止在測試通過前提交功能實作。

### II. MVP 交付

每個使用者故事 MUST 可獨立實作、測試與部署，單獨交付即具備可展示的使用者價值。
P1 優先故事 MUST 在 P2 開始前完成並通過驗收情境。
發布前 MUST 驗證 MVP 可正常運行；禁止以「下個版本再修」延遲目前應交付的功能。

### III. 簡單優先（反過度設計）

實作 MUST 從最簡單可行方案開始（YAGNI — You Aren't Gonna Need It）；
若無具體需求，禁止引入抽象層、泛型框架或預備性架構；
三個相似片段出現後才考慮抽象化；
任何超出 MVP 範圍的複雜度 MUST 在計畫的 Complexity Tracking 中說明理由並取得批准。

### IV. 品質門檻

所有測試 MUST 通過方可合併（禁止帶紅燈合併）；
禁止使用 `--no-verify` 或同等旗標繞過品質閘道；
每項功能 MUST 有對應的驗收情境，且驗收通過率 MUST 達 100%；
程式碼 MUST 通過 linting 工具驗證，無錯誤輸出。

### V. 增量改進

每次提交 MUST 代表系統處於可運行狀態（不得提交半成品）；
功能 MUST 按使用者故事優先順序（P1 → P2 → P3）逐步交付；
重構 MUST 在現有全部測試通過後才進行，不得重構與功能開發同步進行；
新功能不得破壞已驗收的既有功能。

## 開發限制

- 技術選型 MUST 優先使用語言 / 框架原生測試工具（如 pytest、cargo test、Jest、JUnit）。
- 第三方依賴 MUST 有明確使用理由，禁止引入「以防萬一」的套件。
- 整合測試 MUST 使用真實環境或真實服務；禁止以純 Mock 替代整合層驗證。
- 效能目標若未在規格書中明確指定，預設以「功能正確性」為唯一衡量標準，不做預先優化。
- 文件（doc string、README）僅在「為何這樣做（WHY）」非顯而易見時才撰寫，禁止撰寫重複描述程式碼行為的注釋。

## 工作流程

- 功能開發完整流程：`/speckit-specify` → `/speckit-plan` → `/speckit-tasks` → `/speckit-implement`
- 每個使用者故事實作完成後 MUST 執行獨立驗證（checkpoint），確認通過後再進入下一個故事。
- 規格書（`spec.md`）變更 MUST 同步更新對應的驗收情境，並重新執行相關測試。
- Pull Request MUST 附上對應功能的測試通過紀錄（截圖或 CI 綠燈）。
- 本 Constitution 優先於所有其他開發慣例；發生衝突時以本文件為準。

## Governance

本 Constitution 修訂 MUST 遵循語義版本規則：
- **MAJOR**：原則移除或根本性重定義（不相容變更）。
- **MINOR**：新增原則或對現有原則進行實質擴充。
- **PATCH**：措辭修正、錯字更正、非語義性細化。

修訂 MUST 同步更新 `.specify/templates/` 下受影響的樣板，並在 Sync Impact Report 中完整列出變更項目。
所有 PR / Code Review MUST 驗證變更是否符合本 Constitution 核心原則，不符合者 MUST 拒絕合併。

**Version**: 1.0.0 | **Ratified**: 2026-06-22 | **Last Amended**: 2026-06-22
