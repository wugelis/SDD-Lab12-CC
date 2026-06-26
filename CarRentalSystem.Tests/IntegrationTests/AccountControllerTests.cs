using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CarRentalSystem.Tests.IntegrationTests;

public class AccountControllerTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Get_RegisterPage_ReturnsOk()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/Account/Register");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_LoginPage_ReturnsOk()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Post_Register_ValidData_RedirectsToLogin()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            { AllowAutoRedirect = false });

        var token = await GetAntiForgeryToken(client, "/Account/Register");
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Name"] = "整合測試用戶",
            ["Email"] = "integration@test.com",
            ["Password"] = "testpass123",
            ["__RequestVerificationToken"] = token
        });

        var response = await client.PostAsync("/Account/Register", content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Post_Login_ValidCredentials_RedirectsToRental()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            { AllowAutoRedirect = false });

        // First register
        var regToken = await GetAntiForgeryToken(client, "/Account/Register");
        await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Name"] = "用戶A", ["Email"] = "usera@test.com",
            ["Password"] = "pass123", ["__RequestVerificationToken"] = regToken
        }));

        // Then login
        var loginToken = await GetAntiForgeryToken(client, "/Account/Login");
        var loginResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "usera@test.com",
            ["Password"] = "pass123",
            ["__RequestVerificationToken"] = loginToken
        }));

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        // "/" maps to Rental/Index via the default route {controller=Rental}/{action=Index}
        var location = loginResponse.Headers.Location?.ToString() ?? string.Empty;
        Assert.True(location == "/" || location.Contains("Rental"),
            $"Expected redirect to / or Rental but got: {location}");
    }

    [Fact]
    public async Task Post_Login_WrongPassword_ReturnsLoginPageWithValidationError()
    {
        var client = factory.CreateClient();

        var token = await GetAntiForgeryToken(client, "/Account/Login");
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "nobody@test.com",
            ["Password"] = "wrong",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        // validation-summary-errors class is added when server-side model errors exist
        Assert.Contains("validation-summary-errors", body);
    }

    private static async Task<string> GetAntiForgeryToken(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();
        var start = html.IndexOf("__RequestVerificationToken", StringComparison.Ordinal);
        if (start < 0) return string.Empty;
        var valueStart = html.IndexOf("value=\"", start, StringComparison.Ordinal) + 7;
        var valueEnd = html.IndexOf('"', valueStart);
        return html[valueStart..valueEnd];
    }
}
