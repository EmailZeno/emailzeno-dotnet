using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace EmailZeno.Tests;

public class VerifyBulkAndJobsTests
{
    private static EmailZenoClient MakeClient(FakeHttpMessageHandler handler, EmailZenoClientOptions? options = null)
    {
        var httpClient = new HttpClient(handler);
        return new EmailZenoClient("ec_test_EXAMPLE", options, httpClient);
    }

    [Fact]
    public async Task VerifyBulkAsync_SplitsCsvString_IntoArray_BeforeSending()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            HttpStatusCode.Accepted, "{\"job_id\":1,\"id\":\"1\",\"email_count\":3,\"status\":\"queued\"}"));
        using var client = MakeClient(handler);

        await client.VerifyBulkAsync("a@example.com\nb@example.com,c@example.com");

        using var doc = JsonDocument.Parse(handler.LastRequestBody!);
        var emails = doc.RootElement.GetProperty("emails").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Equal(new[] { "a@example.com", "b@example.com", "c@example.com" }, emails);
    }

    [Fact]
    public async Task VerifyBulkAsync_AcceptsArrayDirectly()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(
            HttpStatusCode.Accepted, "{\"job_id\":1,\"id\":\"1\",\"email_count\":2,\"status\":\"queued\"}"));
        using var client = MakeClient(handler);

        var result = await client.VerifyBulkAsync(new List<string> { "a@example.com", "b@example.com" });

        Assert.False(result.IsTestMode);
        Assert.Equal(1L, result.Job?.JobId);
    }

    [Fact]
    public async Task VerifyBulkAsync_RejectsEmptyList_ClientSide()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{}"));
        using var client = MakeClient(handler);

        var ex = await Assert.ThrowsAsync<EmailZenoException>(() => client.VerifyBulkAsync(new List<string>()));

        Assert.Contains("must not be empty", ex.Message);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task VerifyBulkAsync_RejectsMoreThan100000Emails_ClientSide()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{}"));
        using var client = MakeClient(handler);
        var emails = Enumerable.Range(0, 100_001).Select(i => $"user{i}@example.com");

        var ex = await Assert.ThrowsAsync<EmailZenoException>(() => client.VerifyBulkAsync(emails));

        Assert.Contains("100000", ex.Message);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task VerifyBulkAsync_ParsesTestModeInlinedResultShape()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
            """
            {
              "status": "completed",
              "email_count": 1,
              "results": [{"email":"a@example.com","status":"valid","state":"deliverable","flags":[],"test_mode":true}],
              "test_mode": true
            }
            """));
        using var client = MakeClient(handler);

        var result = await client.VerifyBulkAsync(new[] { "a@example.com" });

        Assert.True(result.IsTestMode);
        Assert.True(result.TestModeResult!.Results[0].IsValid());
    }

    [Fact]
    public async Task VerifyBulkAsync_DoesNotRetry_On503_CreditMutatingPost()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.ServiceUnavailable, "{\"message\":\"engine down\"}"));
        using var client = MakeClient(handler, new EmailZenoClientOptions { MaxRetries = 3 });

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => client.VerifyBulkAsync(new[] { "a@example.com" }));

        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetJobAsync_UnwrapsJobEnvelope()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
            "{\"job\":{\"id\":42,\"status\":\"processing\",\"total_emails\":10,\"processed_emails\":3}}"));
        using var client = MakeClient(handler);

        var job = await client.GetJobAsync("42");

        Assert.Equal("processing", job.Status);
        Assert.Equal(10, job.TotalEmails);
    }

    [Fact]
    public async Task GetJobAsync_RetriesOnTransient503_UpToMaxRetries()
    {
        var calls = 0;
        var handler = new FakeHttpMessageHandler((_, _) =>
        {
            calls++;
            var response = calls < 3
                ? FakeHttpMessageHandler.JsonResponse(HttpStatusCode.ServiceUnavailable, "{\"message\":\"engine down\"}")
                : FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, "{\"job\":{\"id\":1,\"status\":\"completed\"}}");
            return Task.FromResult(response);
        });
        using var client = MakeClient(handler, new EmailZenoClientOptions { MaxRetries = 3 });

        var job = await client.GetJobAsync("1");

        Assert.Equal("completed", job.Status);
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task GetJobResultsAsync_ReturnsDecoratedRows()
    {
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
            "{\"data\":[{\"email\":\"a@example.com\",\"status\":\"valid\",\"state\":\"deliverable\",\"flags\":[]}],\"meta\":{\"current_page\":1,\"total\":1}}"));
        using var client = MakeClient(handler);

        var page = await client.GetJobResultsAsync("1");

        Assert.True(page.Data[0].IsDeliverable());
    }

    [Fact]
    public async Task ExportJobResultsAsync_ReturnsRawCsvBody()
    {
        const string csv = "email,status\na@example.com,valid\n";
        var handler = new FakeHttpMessageHandler(() => FakeHttpMessageHandler.TextResponse(HttpStatusCode.OK, csv));
        using var client = MakeClient(handler);

        var body = await client.ExportJobResultsAsync("1");

        Assert.Equal(csv, body);
    }
}
