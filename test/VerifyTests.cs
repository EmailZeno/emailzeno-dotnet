using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace EmailZeno.Tests;

public class VerifyTests
{
    private static EmailZenoClient MakeClient(FakeHttpMessageHandler handler, EmailZenoClientOptions? options = null)
    {
        var httpClient = new HttpClient(handler);
        return new EmailZenoClient("ec_test_EXAMPLE", options, httpClient);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsResult_OnHappyPath()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
            "{\"email\":\"someone@example.com\",\"status\":\"valid\",\"state\":\"deliverable\",\"flags\":[],\"credit_charged\":1}"));
        using var client = MakeClient(handler);

        var result = await client.VerifyAsync("someone@example.com");

        Assert.Equal("valid", result.Status);
        Assert.True(result.IsValid());
        Assert.True(result.IsDeliverable());
        Assert.False(result.IsRisky());
        Assert.Equal(1, handler.CallCount);
        Assert.Equal(HttpMethod.Post, handler.LastRequest?.Method);
        Assert.Contains("/v1/verify", handler.LastRequest?.RequestUri?.ToString());
        Assert.Equal("Bearer ec_test_EXAMPLE", handler.LastRequest?.Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task VerifyAsync_ParsesReducedTestModeFields_WithoutError()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
            """
            {
              "email": "someone@example.com",
              "status": "valid",
              "flags": [],
              "smtp_code": 250,
              "smtp_message": "OK",
              "mx_host": "mx.example.com",
              "duration_ms": 120,
              "test_mode": true,
              "credit_charged": 0,
              "credit_skip_reason": "test_mode"
            }
            """));
        using var client = MakeClient(handler);

        var result = await client.VerifyAsync("someone@example.com");

        Assert.True(result.TestMode);
        Assert.Null(result.QualityScore);
        Assert.Null(result.Signals);
        Assert.Null(result.State);
        Assert.True(result.IsValid());
    }

    [Fact]
    public async Task VerifyAsync_RejectsEmptyEmail_BeforeMakingARequest()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{}"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAsync<EmailZenoException>(() => client.VerifyAsync(""));

        Assert.Contains("non-empty", ex.Message);
        Assert.Equal(0, handler.CallCount);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, typeof(AuthenticationException))]
    [InlineData(HttpStatusCode.Forbidden, typeof(PermissionException))]
    [InlineData(HttpStatusCode.ServiceUnavailable, typeof(ServiceUnavailableException))]
    public async Task VerifyAsync_MapsErrorStatuses(HttpStatusCode status, System.Type expectedExceptionType)
    {
        var handler = new FakeHttpMessageHandler(() =>
            FakeHttpMessageHandler.JsonResponse(status, "{\"message\":\"boom\"}"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAnyAsync<EmailZenoException>(() => client.VerifyAsync("someone@example.com"));

        Assert.IsType(expectedExceptionType, ex);
    }

    [Fact]
    public async Task VerifyAsync_MapsInsufficientCredits_WithRequiredAndBalance()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            HttpStatusCode.PaymentRequired, "{\"message\":\"no credits\",\"required\":5,\"balance\":0}"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAsync<InsufficientCreditsException>(() => client.VerifyAsync("someone@example.com"));

        Assert.Equal(5, ex.Required);
        Assert.Equal(0, ex.Balance);
    }

    [Fact]
    public async Task VerifyAsync_MapsValidationErrors_WithFieldMessages()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            (HttpStatusCode)422, "{\"message\":\"invalid\",\"errors\":{\"email\":[\"not a valid email\"]}}"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => client.VerifyAsync("someone@example.com"));

        Assert.Equal(new[] { "not a valid email" }, ex.Errors["email"]);
    }

    [Fact]
    public async Task VerifyAsync_MapsRateLimit_WithRetryAfter()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            (HttpStatusCode)429, "{\"message\":\"slow down\"}", retryAfterHeader: "3"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAsync<RateLimitException>(() => client.VerifyAsync("someone@example.com"));

        Assert.Equal(3, ex.RetryAfter);
    }

    [Fact]
    public async Task VerifyAsync_DoesNotRetry_On503_CreditMutatingPost()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.ServiceUnavailable, "{\"message\":\"engine down\"}"));
        using var client = MakeClient(handler, new EmailZenoClientOptions { MaxRetries = 3 });

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => client.VerifyAsync("someone@example.com"));

        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task VerifyAsync_DoesNotRetry_OnTransportTimeout_CreditMutatingPost()
    {
        var handler = new FakeHttpMessageHandler(async (_, ct) =>
        {
            await Task.Delay(500, ct);
            return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{}");
        });
        using var client = MakeClient(handler, new EmailZenoClientOptions { MaxRetries = 3, TimeoutSeconds = 0.05 });

        await Assert.ThrowsAsync<EmailZenoTimeoutException>(() => client.VerifyAsync("someone@example.com"));

        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task VerifyAsync_MapsConnectionFailure()
    {
        var handler = new FakeHttpMessageHandler((_, _) => throw new HttpRequestException("connection refused"));
        using var client = MakeClient(handler);

        await Assert.ThrowsAsync<ConnectionException>(() => client.VerifyAsync("someone@example.com"));
    }
}
