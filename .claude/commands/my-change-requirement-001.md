這是 MVP 的範例，請將原先規劃中的 ER Core 改為 InMemory 方式取代

**範例：Repository 實作（Infrastructure）**

```csharp
public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly ConcurrentDictionary<Guid, Account> _store = new();

    public Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(id, out var account);
        return Task.FromResult(account);
    }

    public Task<Account?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        var account = _store.Values.FirstOrDefault(
            a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(account);
    }

    public Task<bool> ExistsAsync(string username, CancellationToken cancellationToken = default)
    {
        var exists = _store.Values.Any(
            a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(exists);
    }

    public Task AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        _store.TryAdd(account.Id, account);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Account account, CancellationToken cancellationToken = default)
    {
        _store[account.Id] = account;
        return Task.CompletedTask;
    }
}
```