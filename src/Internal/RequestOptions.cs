using System.Collections.Generic;
using System.Net.Http;

namespace EmailZeno.Internal;

/// <summary>Internal request descriptor consumed by <see cref="HttpTransport"/>.</summary>
internal sealed class RequestOptions
{
    public HttpMethod Method { get; set; } = HttpMethod.Get;

    public string Path { get; set; } = string.Empty;

    public IReadOnlyDictionary<string, string?>? Query { get; set; }

    /// <summary>Serialized as JSON when present. Null for GETs and bodyless POSTs.</summary>
    public object? Body { get; set; }

    /// <summary>Overrides the client's default per-request timeout (used for bulk submit).</summary>
    public double? TimeoutSecondsOverride { get; set; }

    /// <summary>
    /// Whether this request may be auto-retried on 429/503/5xx. MUST be false for
    /// credit-mutating / non-idempotent POSTs (verify, verifyBulk, autoresponders.pushJob) —
    /// see <c>sdks/CONTRACT.md</c> §5.
    /// </summary>
    public bool Retryable { get; set; }
}
