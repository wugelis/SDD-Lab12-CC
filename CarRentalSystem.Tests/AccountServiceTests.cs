using CarRentalSystem.Application.Accounts;
using CarRentalSystem.Application.Accounts.Commands;
using CarRentalSystem.Infrastructure.Repositories;

namespace CarRentalSystem.Tests;

public class AccountServiceTests
{
    private static AccountService CreateService() =>
        new(new InMemoryAccountRepository());

    [Fact]
    public async Task Register_ValidEmail_CreatesCustomer()
    {
        var service = CreateService();
        var cmd = new RegisterCustomerCommand { Email = "test@example.com", Password = "pass123", Name = "測試用戶" };

        var customer = await service.RegisterAsync(cmd);

        Assert.NotNull(customer);
        Assert.Equal("test@example.com", customer.Email);
        Assert.Equal("測試用戶", customer.Name);
        Assert.True(customer.Id > 0);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsInvalidOperation()
    {
        var service = CreateService();
        var cmd = new RegisterCustomerCommand { Email = "dup@example.com", Password = "pass123", Name = "用戶A" };
        await service.RegisterAsync(cmd);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RegisterAsync(new RegisterCustomerCommand { Email = "dup@example.com", Password = "pass456", Name = "用戶B" }));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Register_InvalidEmail_ThrowsArgumentException(string email)
    {
        var service = CreateService();
        var cmd = new RegisterCustomerCommand { Email = email, Password = "pass123", Name = "用戶" };

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterAsync(cmd));
    }

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsCustomer()
    {
        var service = CreateService();
        await service.RegisterAsync(new RegisterCustomerCommand
            { Email = "user@example.com", Password = "secret", Name = "用戶" });

        var result = await service.LoginAsync(new LoginCustomerCommand
            { Email = "user@example.com", Password = "secret" });

        Assert.NotNull(result);
        Assert.Equal("user@example.com", result.Email);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsNull()
    {
        var service = CreateService();
        await service.RegisterAsync(new RegisterCustomerCommand
            { Email = "user@example.com", Password = "correct", Name = "用戶" });

        var result = await service.LoginAsync(new LoginCustomerCommand
            { Email = "user@example.com", Password = "wrong" });

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_NonExistentEmail_ReturnsNull()
    {
        var service = CreateService();

        var result = await service.LoginAsync(new LoginCustomerCommand
            { Email = "nobody@example.com", Password = "any" });

        Assert.Null(result);
    }
}
