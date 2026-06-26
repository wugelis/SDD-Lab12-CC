using CarRentalSystem.Application.Accounts.Commands;
using CarRentalSystem.Domain;

namespace CarRentalSystem.Application.Accounts;

public class AccountService(IAccountRepository repository)
{
    public async Task<Customer> RegisterAsync(RegisterCustomerCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || !command.Email.Contains('@'))
            throw new ArgumentException("電子郵件格式不正確。");

        if (await repository.EmailExistsAsync(command.Email, ct))
            throw new InvalidOperationException("此電子郵件已被註冊。");

        var customer = new Customer
        {
            Email = command.Email.Trim().ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(command.Password),
            Name = command.Name.Trim()
        };

        await repository.AddAsync(customer, ct);
        return customer;
    }

    public async Task<Customer?> LoginAsync(LoginCustomerCommand command, CancellationToken ct = default)
    {
        var customer = await repository.FindByEmailAsync(command.Email.Trim().ToLowerInvariant(), ct);
        if (customer is null)
            return null;

        return BCrypt.Net.BCrypt.Verify(command.Password, customer.PasswordHash)
            ? customer
            : null;
    }
}
