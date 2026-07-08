using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EmailZeno.Internal;
using EmailZeno.Models;

namespace EmailZeno;

/// <summary>
/// Official EmailZeno client. See <c>sdks/CONTRACT.md</c> for the full method surface and
/// behavioral contract this implements.
/// </summary>
/// <example>
/// <code>
/// using var client = new EmailZenoClient("ec_live_...");
/// var result = await client.VerifyAsync("someone@example.com");
/// </code>
/// </example>
public sealed partial class EmailZenoClient : IDisposable
{
    private const string DefaultBaseUrl = "https://app.emailzeno.com/api";
    private const int MaxBulkEmails = 100_000;

    private readonly HttpTransport _transport;
    private readonly double _bulkTimeoutSeconds;

    /// <summary>Permission-gated autoresponder integration endpoints.</summary>
    public AutorespondersNamespace Autoresponders { get; }

    /// <param name="apiKey">Required. Prefix <c>ec_live_</c> (production) or <c>ec_test_</c> (test mode).</param>
    /// <param name="options">Optional construction options (base URL, timeouts, retries).</param>
    /// <param name="httpClient">
    /// Optional <see cref="HttpClient"/> to inject — primarily for testing with a mocked
    /// <see cref="HttpMessageHandler"/>. If omitted, the client creates and owns its own instance
    /// (disposed when the client is disposed).
    /// </param>
    public EmailZenoClient(string apiKey, EmailZenoClientOptions? options = null, HttpClient? httpClient = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new EmailZenoException("apiKey is required");
        }

        options ??= new EmailZenoClientOptions();
        var baseUrlString = options.BaseUrl ?? DefaultBaseUrl;

        Uri baseUri;
        try
        {
            baseUri = new Uri(baseUrlString.EndsWith("/", StringComparison.Ordinal) ? baseUrlString : baseUrlString + "/");
        }
        catch (UriFormatException ex)
        {
            throw new EmailZenoException($"Invalid baseUrl \"{baseUrlString}\"", innerException: ex);
        }

        if (!string.Equals(baseUri.Scheme, "https", StringComparison.OrdinalIgnoreCase) && !options.AllowInsecure)
        {
            throw new EmailZenoException(
                $"Refusing to use non-https baseUrl \"{baseUrlString}\" — set AllowInsecure = true to override " +
                "(not recommended, leaks the Bearer key over an insecure scheme).");
        }

        _bulkTimeoutSeconds = options.BulkTimeoutSeconds;
        var ownsHttpClient = httpClient is null;
        _transport = new HttpTransport(apiKey, baseUri, options, httpClient ?? new HttpClient(), ownsHttpClient);
        Autoresponders = new AutorespondersNamespace(_transport);
    }

    /// <summary>Credit-mutating → never auto-retried (CONTRACT §5).</summary>
    public Task<VerifyResult> VerifyAsync(string email, bool deepProbe = false, CancellationToken cancellationToken = default)
    {
        ValidateEmail(email);
        return _transport.RequestAsync<VerifyResult>(new RequestOptions
        {
            Method = HttpMethod.Post,
            Path = "/v1/verify",
            Retryable = false,
            Body = new Dictionary<string, object?> { ["email"] = email, ["deep_probe"] = deepProbe },
        }, cancellationToken);
    }

    /// <summary>
    /// Submit a bulk verification job. <paramref name="emails"/> must not exceed 100000 entries.
    /// Credit-mutating → never auto-retried. Returns a <see cref="BulkJob"/> handle in live mode
    /// (HTTP 202, no results), or an inlined completed result in test mode (<c>ec_test_</c> keys) —
    /// check <see cref="VerifyBulkResponse.IsTestMode"/> before reading <c>Job</c> vs
    /// <c>TestModeResult</c> (CONTRACT §11).
    /// </summary>
    public async Task<VerifyBulkResponse> VerifyBulkAsync(IEnumerable<string> emails, bool deepProbe = false, CancellationToken cancellationToken = default)
    {
        if (emails is null)
        {
            throw new EmailZenoException("emails is required");
        }
        var emailList = emails.ToList();
        if (emailList.Count == 0)
        {
            throw new EmailZenoException("emails must not be empty");
        }
        if (emailList.Count > MaxBulkEmails)
        {
            throw new EmailZenoException($"emails must not exceed {MaxBulkEmails} entries");
        }

        var raw = await _transport.RequestRawAsync(new RequestOptions
        {
            Method = HttpMethod.Post,
            Path = "/v1/verify/bulk",
            Retryable = false,
            TimeoutSecondsOverride = _bulkTimeoutSeconds,
            Body = new Dictionary<string, object?> { ["emails"] = emailList, ["deep_probe"] = deepProbe },
        }, cancellationToken).ConfigureAwait(false);

        return ParseVerifyBulkResponse(raw);
    }

    /// <summary>
    /// Convenience overload: splits a CSV string (newline- or comma-separated) into an array
    /// before sending — the server rejects a raw string with HTTP 422 (CONTRACT §2).
    /// </summary>
    public Task<VerifyBulkResponse> VerifyBulkAsync(string csvEmails, bool deepProbe = false, CancellationToken cancellationToken = default)
    {
        return VerifyBulkAsync(SplitCsvEmails(csvEmails), deepProbe, cancellationToken);
    }

    /// <summary><c>{ ok, account_email, account_name, credits_balance, api_key_label, api_key_is_public }</c>. No credits.</summary>
    public Task<PingResult> PingAsync(CancellationToken cancellationToken = default)
    {
        return _transport.RequestAsync<PingResult>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = "/v1/ping",
            Retryable = true,
        }, cancellationToken);
    }

    /// <summary>Use this for account/balance — there is no API-key <c>/account</c> route.</summary>
    public Task<Usage> GetUsageAsync(CancellationToken cancellationToken = default)
    {
        return _transport.RequestAsync<Usage>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = "/v1/usage",
            Retryable = true,
        }, cancellationToken);
    }

    /// <summary>Daily verification + push counts. <paramref name="days"/> must be 1–90 per the API.</summary>
    public Task<List<UsageSeriesPoint>> GetUsageSeriesAsync(int days = 30, CancellationToken cancellationToken = default)
    {
        return _transport.RequestAsync<List<UsageSeriesPoint>>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = "/v1/usage/series",
            Retryable = true,
            Query = new Dictionary<string, string?> { ["days"] = days.ToString() },
        }, cancellationToken);
    }

    public void Dispose() => _transport.Dispose();

    private static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new EmailZenoException("email must be a non-empty string");
        }
    }

    private static List<string> SplitCsvEmails(string csv)
    {
        if (csv is null)
        {
            throw new EmailZenoException("csvEmails is required");
        }
        return csv
            .Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Trim())
            .Where(entry => entry.Length > 0)
            .ToList();
    }

    /// <summary>
    /// Discriminates the live 202 job-handle shape from the test-mode inlined-results shape
    /// (CONTRACT §11) by sniffing for <c>test_mode: true</c> + a <c>results</c> array before
    /// picking which model to deserialize into.
    /// </summary>
    private static VerifyBulkResponse ParseVerifyBulkResponse(string raw)
    {
        bool isTestMode;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            isTestMode = root.ValueKind == JsonValueKind.Object &&
                         root.TryGetProperty("test_mode", out var testModeEl) &&
                         testModeEl.ValueKind == JsonValueKind.True &&
                         root.TryGetProperty("results", out _);
        }
        catch (JsonException ex)
        {
            throw new EmailZenoException("Failed to parse bulk verify response", innerException: ex);
        }

        if (isTestMode)
        {
            var testResult = JsonSerializer.Deserialize<BulkJobTestModeResult>(raw, JsonDefaults.Options)
                ?? throw new EmailZenoException("Failed to parse test-mode bulk response");
            return new VerifyBulkResponse(testResult);
        }

        var job = JsonSerializer.Deserialize<BulkJob>(raw, JsonDefaults.Options)
            ?? throw new EmailZenoException("Failed to parse bulk job response");
        return new VerifyBulkResponse(job);
    }
}
