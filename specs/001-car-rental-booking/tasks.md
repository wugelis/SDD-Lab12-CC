# Tasks: 線上租車預約系統

**Feature**: `001-car-rental-booking`
**Input**: `plan.md`, `spec.md`, `data-model.md`
**Organization**: 依檔案相依順序分層，非依使用者故事分組

---

## Layer 1: Setup（專案鷹架與基礎設定）

**目標**：建立可編譯的空白專案結構，所有後續任務的前提。

- [ ] **T001** 執行 `dotnet new mvc -n CarRentalSystem` 建立 MVC 主專案（`CarRentalSystem/CarRentalSystem.csproj`, `CarRentalSystem/Program.cs`, `CarRentalSystem/appsettings.json`）
- [ ] **T002** 執行 `dotnet new xunit -n CarRentalSystem.Tests` 建立測試專案，並加入主專案參照（`CarRentalSystem.Tests/CarRentalSystem.Tests.csproj`）
- [ ] **T003** [P] 安裝 NuGet 套件：`BCrypt.Net-Next`（主專案）、`Microsoft.AspNetCore.Mvc.Testing`（測試專案）
- [ ] **T004** [P] 更新 `CarRentalSystem/Views/Shared/_Layout.cshtml`：Bootstrap 5.1 CDN、Navbar（顯示登入狀態 / 登出連結）、RWD container

---

## Layer 2: Foundational（Domain 實體 + Repository 介面 + InMemory 實作）

**目標**：所有 Application 層與 Controller 依賴的資料結構與儲存契約。必須在 Core Work 開始前全數完成。

### Domain POCO（可並行）

- [ ] **T005** [P] 建立 `CarRentalSystem/Domain/Customer.cs`（欄位：`Id`, `Email`, `PasswordHash`, `Name`, `CreatedAt`）
- [ ] **T006** [P] 建立 `CarRentalSystem/Domain/Vehicle.cs`（欄位：`Id`, `Name`, `Category`, `DailyRate`）
- [ ] **T007** [P] 建立 `CarRentalSystem/Domain/Reservation.cs`（欄位：`Id`, `CustomerId`, `VehicleId`, `StartDate`, `EndDate`, `TotalFee`, `CreatedAt`）

### Repository 介面（依賴 Domain）

- [ ] **T008** [P] 建立 `CarRentalSystem/Application/Accounts/IAccountRepository.cs`（方法：`EmailExistsAsync`, `FindByEmailAsync`, `AddAsync`）
- [ ] **T009** [P] 建立 `CarRentalSystem/Application/Rentals/IVehicleRepository.cs`（方法：`GetAllAsync`, `GetByIdAsync`）
- [ ] **T010** [P] 建立 `CarRentalSystem/Application/Rentals/IReservationRepository.cs`（方法：`HasConflictAsync`, `AddAsync`, `GetByCustomerIdAsync`）

### InMemory 實作（依賴 Repository 介面）

- [ ] **T011** [P] 建立 `CarRentalSystem/Infrastructure/Repositories/InMemoryAccountRepository.cs`（`ConcurrentDictionary<int, Customer>`；Email 唯一以 `lock` 保護 Add；實作 `IAccountRepository`）
- [ ] **T012** [P] 建立 `CarRentalSystem/Infrastructure/Repositories/InMemoryVehicleRepository.cs`（`IReadOnlyList<Vehicle>` 含 3 筆 Seed Data；唯讀，天生執行緒安全；實作 `IVehicleRepository`）
- [ ] **T013** 建立 `CarRentalSystem/Infrastructure/Repositories/InMemoryReservationRepository.cs`（`ConcurrentDictionary<int, Reservation>`；`HasConflictAsync` + `AddAsync` 以 `lock` 包覆防競爭；實作 `IReservationRepository`）（FR-010）

### DI 註冊（依賴所有 InMemory 實作）

- [ ] **T014** 更新 `CarRentalSystem/Program.cs`：`AddSingleton` 註冊三個 Repository；`AddAuthentication().AddCookie()` 設定 `LoginPath = "/Account/Login"`；`AddControllersWithViews()`；`app.UseAuthentication()` / `app.UseAuthorization()`

---

## Layer 3: Core Work（Application Services + Command/Query DTO）

**目標**：業務邏輯核心，Controller 呼叫的唯一入口。

### Account Command DTO（可並行）

- [ ] **T015** [P] 建立 `CarRentalSystem/Application/Accounts/Commands/RegisterCustomerCommand.cs`（屬性：`Email`, `Password`, `Name`）
- [ ] **T016** [P] 建立 `CarRentalSystem/Application/Accounts/Commands/LoginCustomerCommand.cs`（屬性：`Email`, `Password`）

### AccountService（依賴 T008, T015, T016）

- [ ] **T017** 建立 `CarRentalSystem/Application/Accounts/AccountService.cs`（`RegisterAsync(RegisterCustomerCommand)`：Email 重複防護 + BCrypt 雜湊；`LoginAsync(LoginCustomerCommand)`：驗證 Email 存在 + BCrypt 比對；返回 `Customer?`）（FR-001～FR-003）

### Rental Command/Query DTO（可並行）

- [ ] **T018** [P] 建立 `CarRentalSystem/Application/Rentals/Commands/CreateReservationCommand.cs`（屬性：`CustomerId`, `VehicleId`, `StartDate`, `EndDate`）
- [ ] **T019** [P] 建立 `CarRentalSystem/Application/Rentals/Queries/GetAvailableVehiclesQuery.cs`（無過濾參數）
- [ ] **T020** [P] 建立 `CarRentalSystem/Application/Rentals/Queries/GetReservationHistoryQuery.cs`（屬性：`CustomerId`）

### RentalService（依賴 T009, T010, T018, T019, T020）

- [ ] **T021** 建立 `CarRentalSystem/Application/Rentals/RentalService.cs`：
  - `GetAvailableVehiclesAsync()` → 呼叫 `IVehicleRepository.GetAllAsync()`（FR-005）
  - `GetVehicleByIdAsync(int id)` → 呼叫 `IVehicleRepository.GetByIdAsync()`
  - `CalculateFee(Vehicle, DateOnly start, DateOnly end)` → `DailyRate × (end - start).Days`（FR-008）
  - `CreateReservationAsync(CreateReservationCommand)` → 驗證日期（start < end）+ `HasConflictAsync` + `AddAsync`（FR-007, FR-009, FR-010）
  - `GetHistoryAsync(GetReservationHistoryQuery)` → `GetByCustomerIdAsync()`（FR-011）

---

## Layer 4: Integration（Controllers + Views）

**目標**：將 Application Services 暴露給 HTTP 用戶端，並提供 Razor View UI。

### AccountController（依賴 T017, T014）

- [ ] **T022** 建立 `CarRentalSystem/Controllers/AccountController.cs`：
  - `GET Register` / `POST Register`（呼叫 `AccountService.RegisterAsync`，成功後重導至 Login）（FR-001, FR-002）
  - `GET Login` / `POST Login`（呼叫 `AccountService.LoginAsync`，成功後 `SignInAsync` + 重導至 Rental/Index）（FR-003, FR-004）
  - `POST Logout`（`SignOutAsync` + 重導至 Login）

### RentalController（依賴 T021, T014）

- [ ] **T023** 建立 `CarRentalSystem/Controllers/RentalController.cs`（`[Authorize]` 套用至 `Book` 與 `History`）：
  - `GET Index` → `GetAvailableVehiclesAsync()`（FR-005）
  - `GET Book(int vehicleId)` → `GetVehicleByIdAsync()`，傳遞 `DailyRate` 至 View（FR-006）
  - `POST Book` → `CreateReservationAsync()`，衝突時回傳 ModelError（FR-009, FR-010）
  - `GET History` → `GetHistoryAsync()`，從 Claims 取 `CustomerId`（FR-011）

### Account Views（依賴 T022）

- [ ] **T024** [P] 建立 `CarRentalSystem/Views/Account/Register.cshtml`（Bootstrap 5.1 form：Email、Password、Name；`asp-validation-summary`）
- [ ] **T025** [P] 建立 `CarRentalSystem/Views/Account/Login.cshtml`（Bootstrap 5.1 form：Email、Password；錯誤提示）

### Rental Views（依賴 T023）

- [ ] **T026** 建立 `CarRentalSystem/Views/Rental/Index.cshtml`（Bootstrap card grid：車型名稱、類別、每日租金、[選擇] 按鈕 → Book(vehicleId)）（FR-005）
- [ ] **T027** 建立 `CarRentalSystem/Views/Rental/Book.cshtml`（日期選擇器；hidden `vehicleId` + `dailyRate`；`rental-calculator.js` 即時計算；送出表單）（FR-006, FR-007, FR-008）
- [ ] **T028** 建立 `CarRentalSystem/Views/Rental/History.cshtml`（Bootstrap table：車型名稱、StartDate、EndDate、TotalFee、CreatedAt）（FR-011）

### Shared View 補完

- [ ] **T029** 建立 `CarRentalSystem/Views/Shared/_ValidationScriptsPartial.cshtml`（`jquery-validation` + `jquery-validation-unobtrusive` CDN）
- [ ] **T030** 建立 `CarRentalSystem/wwwroot/js/rental-calculator.js`（監聽日期欄位 change；讀取 `dailyRate`；計算 `days × rate`；即時顯示於頁面，符合 SC-003）

---

## Layer 5: Tests

**目標**：驗證業務規則正確性（單元）與 HTTP 流程完整性（整合）。

### 單元測試（可並行，依賴 T017, T021 + InMemory repos）

- [ ] **T031** [P] 建立 `CarRentalSystem.Tests/AccountServiceTests.cs`：
  - `RegisterAsync_新Email_建立Customer`
  - `RegisterAsync_重複Email_拋出例外`（FR-001, FR-002）
  - `LoginAsync_正確密碼_回傳Customer`
  - `LoginAsync_錯誤密碼_回傳null`（FR-003）

- [ ] **T032** [P] 建立 `CarRentalSystem.Tests/RentalServiceTests.cs`：
  - `CalculateFee_3天SUV_回傳正確金額`（FR-008）
  - `CreateReservationAsync_無衝突_建立成功`（FR-009）
  - `CreateReservationAsync_時間衝突_拋出例外`（FR-010）
  - `CreateReservationAsync_結束日早於開始日_拋出例外`（FR-007）
  - `GetHistoryAsync_回傳指定用戶的所有預約`（FR-011）

### 整合測試（依賴 T022, T023 + Testing infrastructure）

- [ ] **T033** 建立 `CarRentalSystem.Tests/IntegrationTests/AccountControllerTests.cs`（WebApplicationFactory；POST Register 成功 → 302；POST Login 正確 → 302 + Set-Cookie；POST Login 錯誤 → 200 + 錯誤訊息）
- [ ] **T034** 建立 `CarRentalSystem.Tests/IntegrationTests/RentalControllerTests.cs`（未登入 GET Book → 302 to Login；登入後 POST Book 成功 → 302；POST Book 衝突 → 200 + ModelError；GET History → 200 含預約資料）

---

## Layer 6: Polish

- [ ] **T035** 執行 `dotnet build` 驗證專案無編譯錯誤
- [ ] **T036** 執行 `dotnet test` 驗證所有測試通過（對應 SC-004、SC-005 驗收）
- [ ] **T037** 手動瀏覽器驗收：Register → Login → 車型列表 → Book（即時計費）→ 確認 → History，確認 SC-001、SC-002、SC-003、SC-006 符合預期

---

## Dependencies

```
T001, T002, T003 → 無前置（可立即開始）
T004             → T001（需要 Views/Shared 目錄）
T005, T006, T007 → T001
T008, T009, T010 → T005, T006, T007（需要 Domain 實體型別）
T011, T012       → T008, T009（實作介面）
T013             → T010（實作介面，含衝突邏輯）
T014             → T011, T012, T013（註冊前需要具體實作類別）
T015, T016       → T005（需要 Customer 型別）
T017             → T008, T015, T016
T018, T019, T020 → T006, T007（需要 Vehicle / Reservation 型別）
T021             → T009, T010, T018, T019, T020
T022             → T017, T014
T023             → T021, T014
T024, T025       → T022
T026, T027, T028 → T023
T029             → T004
T030             → T027（rental-calculator.js 供 Book.cshtml 使用）
T031             → T017, T011
T032             → T021, T012, T013
T033             → T022, T031
T034             → T023, T032
T035             → T030（所有程式碼完成後）
T036             → T034（所有測試完成後）
T037             → T036
```

## Parallel Opportunities

| 並行群組 | 任務 |
|----------|------|
| Setup 並行 | T001, T002 可同時建立兩個專案 |
| T003, T004 | T001 完成後可並行 |
| Domain POCO | T005, T006, T007（同層、不同檔案） |
| 介面定義 | T008, T009, T010（同層、不同檔案） |
| InMemory 實作 | T011, T012（T013 含衝突邏輯建議單獨執行） |
| Account DTO | T015, T016 |
| Rental DTO | T018, T019, T020 |
| Account Views | T024, T025（T022 完成後） |
| 單元測試 | T031, T032（各自依賴的 Service 完成後） |
