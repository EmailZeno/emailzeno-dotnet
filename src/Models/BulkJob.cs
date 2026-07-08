using System.Text.Json.Serialization;

namespace EmailZeno.Models;

/// <summary>
/// HTTP 202 submit response for <c>verifyBulk</c> (live mode). No <c>results</c> — poll
/// <see cref="JobStatus"/> / <c>getJobResults</c> instead. The 202 body hardcodes
/// <c>status: "queued"</c>, but the persisted job row is <c>pending</c>, so the first
/// <c>getJob</c> poll may return <c>pending</c> — treat both as non-terminal.
/// See <c>sdks/CONTRACT.md</c> §3.
/// </summary>
public sealed class BulkJob
{
    [JsonPropertyName("job_id")]
    public long JobId { get; set; }

    /// <summary>String alias of <see cref="JobId"/>.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("email_count")]
    public int EmailCount { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("credits_used")]
    public double? CreditsUsed { get; set; }
}
