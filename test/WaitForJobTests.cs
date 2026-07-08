using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace EmailZeno.Tests;

public class WaitForJobTests
{
    private static EmailZenoClient MakeClient(FakeHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler);
        return new EmailZenoClient("ec_test_EXAMPLE", null, httpClient);
    }

    [Fact]
    public async Task WaitForJobAsync_ResolvesWhenJobReachesCompleted()
    {
        var calls = 0;
        var handler = new FakeHttpMessageHandler((_, _) =>
        {
            calls++;
            var status = calls < 3 ? "processing" : "completed";
            return Task.FromResult(FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, $"{{\"job\":{{\"id\":1,\"status\":\"{status}\"}}}}"));
        });
        using var client = MakeClient(handler);

        var job = await client.WaitForJobAsync("1", new WaitForJobOptions { PollIntervalMs = 5, TimeoutMs = 5000 });

        Assert.Equal("completed", job.Status);
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task WaitForJobAsync_ThrowsWhenJobReachesFailed()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            HttpStatusCode.OK, "{\"job\":{\"id\":1,\"status\":\"failed\",\"error_message\":\"boom\"}}"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAsync<EmailZenoException>(() =>
            client.WaitForJobAsync("1", new WaitForJobOptions { PollIntervalMs = 5, TimeoutMs = 5000 }));

        Assert.Contains("failed", ex.Message);
    }

    [Fact]
    public async Task WaitForJobAsync_ThrowsWhenJobReachesCancelled()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            HttpStatusCode.OK, "{\"job\":{\"id\":1,\"status\":\"cancelled\"}}"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAsync<EmailZenoException>(() =>
            client.WaitForJobAsync("1", new WaitForJobOptions { PollIntervalMs = 5, TimeoutMs = 5000 }));

        Assert.Contains("cancelled", ex.Message);
    }

    [Fact]
    public async Task WaitForJobAsync_HonorsMandatoryTimeout_InsteadOfPollingForever()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            HttpStatusCode.OK, "{\"job\":{\"id\":1,\"status\":\"processing\"}}"));
        using var client = MakeClient(handler);

        await Assert.ThrowsAsync<EmailZenoTimeoutException>(() =>
            client.WaitForJobAsync("1", new WaitForJobOptions { PollIntervalMs = 10, TimeoutMs = 35 }));

        // Bounded poll count: never an infinite loop for a job stuck non-terminal.
        Assert.True(handler.CallCount < 10);
    }
}
