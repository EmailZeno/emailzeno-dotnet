using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace EmailZeno.Models;

/// <summary>
/// Inlined completed-bulk shape returned by <c>ec_test_</c> keys instead of a
/// <see cref="BulkJob"/> handle: <c>{ status: "completed", email_count, results, test_mode: true }</c>.
/// No <c>job_id</c>, not a 202 — the whole job runs synchronously. See <c>sdks/CONTRACT.md</c> §11.
/// </summary>
public sealed class BulkJobTestModeResult
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("email_count")]
    public int EmailCount { get; set; }

    [JsonPropertyName("results")]
    public List<VerifyResult> Results { get; set; } = new();

    [JsonPropertyName("test_mode")]
    public bool TestMode { get; set; }
}
