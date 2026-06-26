using System.Collections.Concurrent;
using CarRentalSystem.Application.Accounts;
using CarRentalSystem.Domain;

namespace CarRentalSystem.Infrastructure.Repositories;

public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly ConcurrentDictionary<int, Customer> _store = new();
    private readonly object _lock = new();
    private int _nextId = 1;

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        var exists = _store.Values.Any(
            c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(exists);
    }

    public Task<Customer?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var customer = _store.Values.FirstOrDefault(
            c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(customer);
    }

    public Task AddAsync(Customer customer, CancellationToken ct = default)
    {
        lock (_lock)
        {
            customer.Id = _nextId++;
            customer.CreatedAt = DateTime.UtcNow;
            _store[customer.Id] = customer;
        }
        return Task.CompletedTask;
    }
}
