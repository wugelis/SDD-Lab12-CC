# Implementation Plan: 線上租車預約系統

**Branch**: `001-car-rental-booking` | **Date**: 2026-06-22 | **Spec**: [spec.md](./spec.md)

## Summary

建立以 ASP.NET Core 10 MVC 為基礎的線上租車預約 Web 應用程式，架構分為 Domain（實體）、Application（CQRS Command/Query + Application Services）、Infrastructure（EF Core + SQLite）、Controllers 與 Razor Views 五層。Controller 透過注入的 Application Service 呼叫對應 Command 或 Query 方法，不直接存取資料庫。UI 採用 Bootstrap 5.1 RWD 佈局，支援帳戶註冊 / 登入與完整租車預約流程（選車型 → 選日期 → 計算租金 → 確認）。

## Technical Context

- **Language/Version**: C# 13 / .NET 10
- **Framework**: ASP.NET Core 10 MVC（Razor Views，.cshtml）
- **UI**: Bootstrap 5.1（CDN）
- **Authentication**: ASP.NET Core Cookie Authentication（不使用 Identity，自行處理密碼雜湊）
- **Password Hashing**: `BCrypt.Net-Next`（NuGet）
- **Storage**: InMemory Repositories（`ConcurrentDictionary<int, T>`）透過 Repository 介面注入，以 Singleton 生命週期維持狀態；無外部資料庫、無 ORM、無 Migration
- **Testing**: xUnit + `Microsoft.AspNetCore.Mvc.Testing`（整合測試；測試直接使用相同 InMemory 實作，無需 Mock）
- **Target Platform**: Web（Windows / Linux）
- **Hard Constraints**:
  - Controller 只呼叫 Application Service，絕不直接存取 Repository
  - CQRS 以手動 Command/Query DTO 實現，**不使用 MediatR**（符合簡單優先原則）
  - Repository 介面定義於 `Application/` 層；InMemory 實作位於 `Infrastructure/Repositories/`
  - 衝突檢查（FR-010）MUST 在 `InMemoryReservationRepository` 中以 `lock` 確保執行緒安全

## Constitution Check

| 原則 | 狀態 | 說明 |
|------|------|------|
| I. 可測試性優先 | ✅ | xUnit 整合測試覆蓋所有 FR；AccountService / RentalService 可獨立單元測試 |
| II. MVP 交付 | ✅ | 僅實作 FR-001～FR-011；無後台管理、金流、行動 App |
| III. 簡單優先 | ✅ | 無 MediatR、無 Repository Pattern、無 AutoMapper；EF Core 直接在 Service 使用 |
| IV. 品質門檻 | ✅ | 所有 xUnit 測試全數通過後方可合併 |
| V. 增量改進 | ✅ | 依 Domain → Infrastructure → Application → Controllers → Views 逐層建立，每層可獨立驗證 |

## Approach & Structure

```text
CarRentalSystem/                              ← MVC 主專案
├── CarRentalSystem.csproj
├── Program.cs                                ← DI 註冊（Singleton Repos）、Cookie Auth、路由
├── appsettings.json
│
├── Domain/
│   ├── Customer.cs                           ← 帳戶實體（Id, Email, PasswordHash, Name, CreatedAt）
│   ├── Vehicle.cs                            ← 車型實體（Id, Name, Category, DailyRate）
│   └── Reservation.cs                        ← 預約實體（Id, CustomerId, VehicleId, StartDate, EndDate, TotalFee, CreatedAt）
│
├── Application/
│   ├── Accounts/
│   │   ├── Commands/
│   │   │   ├── RegisterCustomerCommand.cs    ← DTO（Email, Password, Name）
│   │   │   └── LoginCustomerCommand.cs       ← DTO（Email, Password）
│   │   ├── IAccountRepository.cs             ← interface：FindByEmail() / Add() / EmailExists()
│   │   └── AccountService.cs                 ← Register() / Login()；透過 IAccountRepository 存取資料
│   └── Rentals/
│       ├── Commands/
│       │   └── CreateReservationCommand.cs   ← DTO（CustomerId, VehicleId, StartDate, EndDate）
│       ├── Queries/
│       │   ├── GetAvailableVehiclesQuery.cs  ← DTO（無過濾條件，傳回全部可用車型）
│       │   └── GetReservationHistoryQuery.cs ← DTO（CustomerId）
│       ├── IVehicleRepository.cs             ← interface：GetAll()
│       ├── IReservationRepository.cs         ← interface：HasConflict() / Add() / GetByCustomerId()
│       └── RentalService.cs                  ← GetAvailableVehicles() / CalculateFee() / CreateReservation() / GetHistory()
│
├── Infrastructure/
│   └── Repositories/
│       ├── InMemoryAccountRepository.cs      ← ConcurrentDictionary<int, Customer>；Email 唯一性以 lock 保護
│       ├── InMemoryVehicleRepository.cs      ← List<Vehicle> 含 3 筆 Seed Data（唯讀，建構子初始化）
│       └── InMemoryReservationRepository.cs  ← ConcurrentDictionary<int, Reservation>；HasConflict 以 lock 防競爭
│
├── Controllers/
│   ├── AccountController.cs                  ← GET/POST Register、GET/POST Login、POST Logout
│   └── RentalController.cs                   ← GET Index（車型列表）、GET/POST Book、GET History
│                                               （[Authorize] 保護 Book、History）
│
├── Views/
│   ├── Shared/
│   │   ├── _Layout.cshtml                    ← Bootstrap 5.1 Navbar + RWD container + 登入狀態顯示
│   │   └── _ValidationScriptsPartial.cshtml
│   ├── Account/
│   │   ├── Register.cshtml                   ← 表單：Email、Password、Name
│   │   └── Login.cshtml                      ← 表單：Email、Password
│   └── Rental/
│       ├── Index.cshtml                      ← Bootstrap 卡片：車型名稱、類別、每日租金、[選擇] 按鈕
│       ├── Book.cshtml                       ← 日期選擇器 + 即時租金計算（rental-calculator.js）+ 送出確認
│       └── History.cshtml                    ← 表格：車型、開始日、結束日、租金、預約日期
│
└── wwwroot/
    └── js/
        └── rental-calculator.js              ← 前端計算（DailyRate × 天數），觸發 SC-003（2 秒內）

CarRentalSystem.Tests/                        ← xUnit 測試專案
├── CarRentalSystem.Tests.csproj
├── AccountServiceTests.cs                    ← Register（重複 Email / 格式錯誤）、Login（正確 / 錯誤密碼）
├── RentalServiceTests.cs                     ← CreateReservation（正常 / 日期錯誤 / 衝突）、CalculateFee、GetHistory
└── IntegrationTests/
    ├── AccountControllerTests.cs             ← HTTP 流程：Register → Login → Logout
    └── RentalControllerTests.cs              ← HTTP 流程：未登入導向 → 登入 → 選車 → 訂車 → 衝突拒絕 → 查歷史
```

### 實作順序（依賴序）

1. **專案鷹架**：`dotnet new mvc -n CarRentalSystem`，新增 `CarRentalSystem.Tests` xUnit 專案；安裝 NuGet：`BCrypt.Net-Next`、`Microsoft.AspNetCore.Mvc.Testing`（無需任何 EF Core 套件）。
2. **Domain**：建立 `Customer`、`Vehicle`、`Reservation` 三個純 POCO（無業務邏輯、無 ORM 屬性）。
3. **Repository Interfaces + InMemory 實作**：在 `Application/` 定義 `IAccountRepository`、`IVehicleRepository`、`IReservationRepository`；在 `Infrastructure/Repositories/` 建立三個 InMemory 實作（含 Vehicle Seed Data）；於 `Program.cs` 以 `AddSingleton` 註冊介面對應實作。
4. **Application/Accounts**：`RegisterCustomerCommand`、`LoginCustomerCommand` DTO；`AccountService`（透過 `IAccountRepository` 進行重複 Email 檢查、BCrypt 雜湊與 Login 驗證）。
5. **Application/Rentals**：Query/Command DTO；`RentalService`（`GetAvailableVehicles`、`CalculateFee`（DailyRate × days）、`CreateReservation`（透過 `IReservationRepository.HasConflict()` + `lock` 防競爭）、`GetHistory`）。
6. **Cookie Auth**：`Program.cs` 加入 `AddAuthentication().AddCookie()`，設定 `LoginPath = "/Account/Login"`；`AccountController.Login` 成功後呼叫 `HttpContext.SignInAsync`。
7. **AccountController**：注入 `AccountService`；`Register` / `Login` / `Logout` Action。
8. **RentalController**：注入 `RentalService`；`Index`（車型列表）、`Book` GET（帶 VehicleId）/ POST（送出預約）、`History`（`[Authorize]`）。
9. **Views**：`_Layout.cshtml`（Bootstrap 5.1 Navbar）→ `Account/Register` → `Account/Login` → `Rental/Index` → `Rental/Book`（含 `rental-calculator.js`）→ `Rental/History`。
10. **Tests**：單元測試（AccountService、RentalService）→ 整合測試（Controller HTTP 流程）。

## Out of Scope

- 車型後台管理（Vehicle CRUD）
- 線上金流 / 付款整合
- 行動裝置原生 App（iOS / Android）
- 帳戶管理（修改密碼、更新資料、刪除帳戶）
- 動態定價 / 折扣碼 / 促銷方案
- 電子郵件驗證 / 發送通知信
- 管理員後台介面
- 角色 / 權限管理（RBAC）
