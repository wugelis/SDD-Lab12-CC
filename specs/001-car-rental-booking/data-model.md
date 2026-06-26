# Data Model: 線上租車預約系統

**Feature**: `001-car-rental-booking`
**Storage**: InMemory Repositories（`ConcurrentDictionary<int, T>`），以 Singleton 生命週期維持狀態

## Entities（純 POCO）

### Customer（帳戶）

| 欄位 | 型別 | 說明 |
|------|------|------|
| `Id` | `int` | 自動遞增（Repository 內部管理） |
| `Email` | `string` | 唯一，非空，最大 256 字元 |
| `PasswordHash` | `string` | BCrypt 雜湊，非空 |
| `Name` | `string` | 顯示名稱，非空，最大 100 字元 |
| `CreatedAt` | `DateTime` | UTC，建立時由 Repository 設定 |

---

### Vehicle（車型）

| 欄位 | 型別 | 說明 |
|------|------|------|
| `Id` | `int` | 固定值（Seed Data 預設） |
| `Name` | `string` | 車型名稱，非空 |
| `Category` | `string` | 類別（如：轎車、SUV、廂型車） |
| `DailyRate` | `decimal` | 每日租金，非負 |

**Seed Data**（`InMemoryVehicleRepository` 建構子初始化，唯讀）：

| Id | Name | Category | DailyRate |
|----|------|----------|-----------|
| 1 | Toyota Corolla | 轎車 | 1500.00 |
| 2 | Toyota RAV4 | SUV | 2200.00 |
| 3 | Ford Transit | 廂型車 | 2800.00 |

---

### Reservation（預約）

| 欄位 | 型別 | 說明 |
|------|------|------|
| `Id` | `int` | 自動遞增（Repository 內部管理） |
| `CustomerId` | `int` | 對應 Customer.Id |
| `VehicleId` | `int` | 對應 Vehicle.Id |
| `StartDate` | `DateOnly` | 租用開始日（含）；MUST < EndDate |
| `EndDate` | `DateOnly` | 租用結束日（含）；MUST > StartDate |
| `TotalFee` | `decimal` | 計算值：`DailyRate × (EndDate - StartDate).Days` |
| `CreatedAt` | `DateTime` | UTC，建立時由 Repository 設定 |

**衝突判斷邏輯**（FR-010，於 `InMemoryReservationRepository.HasConflict` 中執行）：

```csharp
// 給定 vehicleId、新 startDate（s）、新 endDate（e）
// 衝突條件：現有預約的時間區間與 [s, e) 有交集
lock (_lock)
{
    return _store.Values.Any(r =>
        r.VehicleId == vehicleId &&
        r.StartDate < endDate &&
        r.EndDate > startDate);
}
```

## Repository 介面

### IAccountRepository（`Application/Accounts/`）

```csharp
public interface IAccountRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<Customer?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task AddAsync(Customer customer, CancellationToken ct = default);
}
```

### IVehicleRepository（`Application/Rentals/`）

```csharp
public interface IVehicleRepository
{
    Task<IReadOnlyList<Vehicle>> GetAllAsync(CancellationToken ct = default);
    Task<Vehicle?> GetByIdAsync(int id, CancellationToken ct = default);
}
```

### IReservationRepository（`Application/Rentals/`）

```csharp
public interface IReservationRepository
{
    Task<bool> HasConflictAsync(int vehicleId, DateOnly startDate, DateOnly endDate, CancellationToken ct = default);
    Task AddAsync(Reservation reservation, CancellationToken ct = default);
    Task<IReadOnlyList<Reservation>> GetByCustomerIdAsync(int customerId, CancellationToken ct = default);
}
```

## InMemory 實作要點

| 實作類別 | 資料結構 | 執行緒安全策略 |
|----------|----------|----------------|
| `InMemoryAccountRepository` | `ConcurrentDictionary<int, Customer>` | Email 唯一性以 `lock` 保護 Add 操作 |
| `InMemoryVehicleRepository` | `IReadOnlyList<Vehicle>`（建構子初始化） | 唯讀，天生執行緒安全 |
| `InMemoryReservationRepository` | `ConcurrentDictionary<int, Reservation>` | `HasConflict` + `Add` 以 `lock` 包覆，防止競爭條件 |

**DI 註冊方式**（`Program.cs`）：

```csharp
builder.Services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
builder.Services.AddSingleton<IVehicleRepository, InMemoryVehicleRepository>();
builder.Services.AddSingleton<IReservationRepository, InMemoryReservationRepository>();
```

> Singleton 生命週期確保應用程式執行期間所有請求共享同一份記憶體資料。
