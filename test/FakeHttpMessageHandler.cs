using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EmailZeno.Tests;

/// <summary>
/// Test double for <see cref="HttpMessageHandler"/>. Records each call and delegates the
/// response to a caller-supplied responder function, so tests can assert on request shape
/// (method, path, body, headers) and script arbitrary status/body sequences.
/// </summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    public int CallCount { get; private set; }
    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }

    public FakeHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responder = responder;
    }

    /// <summary>Convenience constructor for handlers that always return the same response.</summary>
    public FakeHttpMessageHandler(Func<HttpResponseMessage> constantResponder)
        : this((_, _) => Task.FromResult(constantResponder()))
    {
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        CallCount++;
        LastRequest = request;
        LastRequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync().ConfigureAwait(false);
        return await _responder(request, cancellationToken).ConfigureAwait(false);
    }

    public static HttpResponseMessage JsonResponse(HttpStatusCode status, string json, string? retryAfterHeader = null)
    {
        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        if (retryAfterHeader is not null)
        {
            response.Headers.TryAddWithoutValidation("Retry-After", retryAfterHeader);
        }
        return response;
    }

    public static HttpResponseMessage TextResponse(HttpStatusCode status, string body, string contentType = "text/csv")
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, contentType),
        };
    }
}
