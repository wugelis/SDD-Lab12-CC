using CarRentalSystem.Domain;

namespace CarRentalSystem.Application.Accounts;

public interface IAccountRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<Customer?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task AddAsync(Customer customer, CancellationToken ct = default);
}
