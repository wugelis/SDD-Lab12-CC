using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CarRentalSystem.Tests.IntegrationTests;

public class RentalControllerTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Get_Index_ReturnsVehicleList()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/Rental/Index");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Toyota Corolla", body);
        Assert.Contains("Toyota RAV4", body);
        Assert.Contains("Ford Transit", body);
    }

    [Fact]
    public async Task Get_Book_Unauthenticated_RedirectsToLogin()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            { AllowAutoRedirect = false });

        var response = await client.GetAsync("/Rental/Book?vehicleId=1");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Get_History_Unauthenticated_RedirectsToLogin()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            { AllowAutoRedirect = false });

        var response = await client.GetAsync("/Rental/History");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Get_Book_Authenticated_ReturnsBookingForm()
    {
        var client = await CreateAuthenticatedClient("book-user@test.com");
        var response = await client.GetAsync("/Rental/Book?vehicleId=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Toyota Corolla", body);
        Assert.Contains("開始日期", body);
    }

    [Fact]
    public async Task Post_Book_ValidReservation_RedirectsToHistory()
    {
        var client = await CreateAuthenticatedClient("booker@test.com",
            allowRedirect: false);

        var token = await GetAntiForgeryToken(client, "/Rental/Book?vehicleId=2");
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["VehicleId"] = "2",
            ["StartDate"] = "2027-01-10",
            ["EndDate"] = "2027-01-13",
            ["__RequestVerificationToken"] = token
        });

        var response = await client.PostAsync("/Rental/Book", content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Rental/History", response.Headers.Location?.ToString());
    }

    private async Task<HttpClient> CreateAuthenticatedClient(
        string email, bool allowRedirect = true)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            { AllowAutoRedirect = allowRedirect });

        // Register
        var regToken = await GetAntiForgeryToken(client, "/Account/Register");
        await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Name"] = "整合用戶", ["Email"] = email,
            ["Password"] = "pass123", ["__RequestVerificationToken"] = regToken
        }));

        // Login
        var loginClient = factory.CreateClient(new WebApplicationFactoryClientOptions
            { AllowAutoRedirect = false });
        var cookies = GetCookies(await factory.CreateClient().GetAsync("/Account/Login"));
        var loginToken = await GetAntiForgeryToken(loginClient, "/Account/Login");
        var loginResponse = await loginClient.PostAsync("/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = email, ["Password"] = "pass123",
                ["__RequestVerificationToken"] = loginToken
            }));

        // Build authenticated client
        var authClient = factory.CreateClient(new WebApplicationFactoryClientOptions
            { AllowAutoRedirect = allowRedirect });
        if (loginResponse.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            authClient.DefaultRequestHeaders.Add("Cookie",
                string.Join("; ", setCookies.Select(c => c.Split(';')[0])));
        }

        return authClient;
    }

    private static IEnumerable<string> GetCookies(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("Set-Cookie", out var values))
            return values;
        return [];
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
