using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CinemaxTest;

[TestClass]
public class ProfilePageTests
{
    private CinemaxFactory factory = null!;
    private HttpClient client = null!;

    [TestInitialize]
    public async Task Setup()
    {
        factory = new CinemaxFactory();
        client = factory.CreateClient(new WebApplicationFactoryClientOptions {
            AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost")
        });
        // the profile pages load the signed in user, so "test-user" has to exist
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        await users.CreateAsync(new IdentityUser { Id = "test-user", UserName = "me@example.com", Email = "me@example.com" });
        client.DefaultRequestHeaders.Add("X-Test-Role", "Customer");
    }

    [TestCleanup]
    public void Cleanup() { client.Dispose(); factory.Dispose(); }

    [TestMethod]
    [DataRow("/Review/Mine", "Your reviews")]
    [DataRow("/Identity/Account/Manage/TwoFactorAuthentication", "Authenticator app")]
    [DataRow("/Identity/Account/Manage/PersonalData", "Delete your account")]
    public async Task ProfilePagesShowTheSidebar(string url, string text)
    {
        var response = await client.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, url);
        var page = await response.Content.ReadAsStringAsync();
        StringAssert.Contains(page, "settings-nav");
        StringAssert.Contains(page, text);
    }
}
