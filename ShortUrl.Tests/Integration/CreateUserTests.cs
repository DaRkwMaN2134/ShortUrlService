using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShortUrl.Infrastructure;
using System.Net;
using Xunit;

public class CreateUserTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public CreateUserTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateAnonymousUsers_100ConcurrentRequests_Creates100UniqueUsers()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        using var scopeBefore = _factory.Services.CreateScope();
        var dbBefore = scopeBefore.ServiceProvider.GetRequiredService<AppDbContext>();
        var countBefore = await dbBefore.users.CountAsync();

        var tasks = Enumerable.Range(0, 100)
            .Select(_ => client.PostAsync("/s/create", null));

        var responses = await Task.WhenAll(tasks);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        var setCookies = responses
            .Select(r => r.Headers.TryGetValues("Set-Cookie", out var vals)
                ? vals.FirstOrDefault(v => v.StartsWith("DeviceId="))
                : null)
            .ToList();

        Assert.Equal(100, setCookies.Count);
        Assert.Equal(100, setCookies.Distinct().Count());

        using var scopeAfter = _factory.Services.CreateScope();
        var dbAfter = scopeAfter.ServiceProvider.GetRequiredService<AppDbContext>();
        var countAfter = await dbAfter.users.CountAsync();

        Assert.Equal(countBefore + 100, countAfter);
    }
}