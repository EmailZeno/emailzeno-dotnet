using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace EmailZeno.Tests;

public class ClientConstructionTests
{
    [Fact]
    public void Ctor_Throws_WhenApiKeyMissing()
    {
        Assert.Throws<EmailZenoException>(() => new EmailZenoClient(""));
    }

    [Fact]
    public void Ctor_Throws_WhenApiKeyWhitespace()
    {
        Assert.Throws<EmailZenoException>(() => new EmailZenoClient("   "));
    }

    [Fact]
    public void Ctor_RejectsNonHttpsBaseUrl_ByDefault()
    {
        var ex = Assert.Throws<EmailZenoException>(() =>
            new EmailZenoClient("ec_test_EXAMPLE", new EmailZenoClientOptions { BaseUrl = "http://app.emailzeno.com/api" }));
        Assert.Contains("https", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Ctor_AllowsNonHttpsBaseUrl_WhenAllowInsecureSet()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{\"ok\":true}"));
        using var httpClient = new HttpClient(handler);
        using var client = new EmailZenoClient("ec_test_EXAMPLE", new EmailZenoClientOptions
        {
            BaseUrl = "http://localhost:8000/api",
            AllowInsecure = true,
        }, httpClient);

        var result = await client.PingAsync();

        Assert.True(result.Ok);
    }

    [Fact]
    public async Task SendsBearerAuthHeader_OnEveryRequest()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{\"credits_balance\":100}"));
        using var httpClient = new HttpClient(handler);
        using var client = new EmailZenoClient("ec_test_EXAMPLE", null, httpClient);

        await client.GetUsageAsync();

        Assert.Equal("Bearer ec_test_EXAMPLE", handler.LastRequest?.Headers.Authorization?.ToString());
    }
}
