using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace EmailZeno.Internal;

/// <summary>
/// Low-level HTTP transport: request building, retry policy, and error mapping.
/// See <c>sdks/CONTRACT.md</c> §4 (error taxonomy) and §5 (retry policy — GET-only,
/// load-bearing, do not relax).
/// </summary>
internal sealed class HttpTransport : IDisposable
{
    private const string SdkVersion = "0.1.0";
    private const int DefaultBackoffBaseMs = 250;

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly string _apiKey;
    private readonly Uri _baseUri;
    private readonly EmailZenoClientOptions _options;

    public HttpTransport(string apiKey, Uri baseUri, EmailZenoClientOptions options, HttpClient httpClient, bool ownsHttpClient)
    {
        _apiKey = apiKey;
        _baseUri = baseUri;
        _options = options;
        _httpClient = httpClient;
        _ownsHttpClient = ownsHttpClient;
    }

    /// <summary>Executes the request and deserializes the JSON response body as <typeparamref name="T"/>.</summary>
    public async Task<T> RequestAsync<T>(RequestOptions options, CancellationToken cancellationToken)
    {
        var raw = await RequestRawAsync(options, cancellationToken).ConfigureAwait(false);
        try
        {
            var deserialized = JsonSerializer.Deserialize<T>(raw, JsonDefaults.Options);
            if (deserialized is null)
            {
                throw new EmailZenoException("Received a null/empty JSON response body where a value was expected");
            }
            return deserialized;
        }
        catch (JsonException ex)
        {
            throw new EmailZenoException("Failed to parse JSON response", innerException: ex);
        }
    }

    /// <summary>Executes the request and returns the raw response body (used for CSV export and shape-sniffing).</summary>
    public async Task<string> RequestRawAsync(RequestOptions options, CancellationToken cancellationToken)
    {
        var attempts = options.Retryable ? _options.MaxRetries + 1 : 1;
        Exception? lastError = null;

        for (var attempt = 0; attempt < attempts; attempt++)
        {
            try
            {
                return await AttemptAsync(options, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception error) when (error is EmailZenoException or OperationCanceledException)
            {
                lastError = error;
                if (!options.Retryable) throw;
                if (!IsRetryable(error) || attempt == attempts - 1) throw;

                var delayMs = ComputeDelayMs(error, attempt);
                await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
            }
        }

        // Unreachable in practice — the loop above always returns or throws.
        throw lastError ?? new EmailZenoException("Request failed");
    }

    private static bool IsRetryable(Exception error) => error switch
    {
        RateLimitException => true,
        ServiceUnavailableException => true,
        EmailZenoException { StatusCode: >= 500 } => true,
        _ => false,
    };

    private static int ComputeDelayMs(Exception error, int attempt)
    {
        if (error is RateLimitException { RetryAfter: not null } rateLimit)
        {
            return Math.Max(0, (int)(rateLimit.RetryAfter!.Value * 1000));
        }
        return DefaultBackoffBaseMs * (int)Math.Pow(2, attempt);
    }

    private async Task<string> AttemptAsync(RequestOptions options, CancellationToken cancellationToken)
    {
        var timeoutSeconds = options.TimeoutSecondsOverride ?? _options.TimeoutSeconds;
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        using var request = new HttpRequestMessage(options.Method, BuildUri(options.Path, options.Query));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.ParseAdd(_options.UserAgent ?? $"emailzeno-dotnet/{SdkVersion}");

        if (options.Body is not null)
        {
            var json = JsonSerializer.Serialize(options.Body, JsonDefaults.Options);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseContentRead, linkedCts.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new EmailZenoTimeoutException($"Request to {options.Path} timed out after {timeoutSeconds}s", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new ConnectionException($"Failed to reach {_baseUri}", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var retryAfter = ParseRetryAfter(response);
                throw ErrorMapper.Map((int)response.StatusCode, body, retryAfter);
            }

            return body;
        }
    }

    private Uri BuildUri(string path, System.Collections.Generic.IReadOnlyDictionary<string, string?>? query)
    {
        var relativePath = path.TrimStart('/');
        var combined = new Uri(_baseUri, relativePath);
        if (query is null || query.Count == 0)
        {
            return combined;
        }

        var pairs = new System.Collections.Generic.List<string>();
        foreach (var kv in query)
        {
            if (kv.Value is null) continue;
            pairs.Add($"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}");
        }
        if (pairs.Count == 0)
        {
            return combined;
        }

        var builder = new UriBuilder(combined) { Query = string.Join("&", pairs) };
        return builder.Uri;
    }

    private static double? ParseRetryAfter(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        if (header is null) return null;
        if (header.Delta.HasValue) return header.Delta.Value.TotalSeconds;
        if (header.Date.HasValue)
        {
            return Math.Max(0, (header.Date.Value - DateTimeOffset.UtcNow).TotalSeconds);
        }
        return null;
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
