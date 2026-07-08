using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace EmailZeno.Models;

/// <summary>
/// <c>GetJobAsync(id)</c> result — the server envelopes this as <c>{ "job": {...} }</c>; the
/// client unwraps it, so callers receive this object directly. Aggregate counts, if present,
/// live inside <see cref="Summary"/>. See <c>sdks/CONTRACT.md</c> §3.
/// </summary>
public sealed class JobStatus
{
    /// <summary>Numeric job id, boxed as returned by the API (typically a JSON number).</summary>
    [JsonPropertyName("id")]
    public object? Id { get; set; }

    /// <summary>See <see cref="JobStatusValues"/> for the canonical vocabulary.</summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("total_emails")]
    public int? TotalEmails { get; set; }

    [JsonPropertyName("processed_emails")]
    public int? ProcessedEmails { get; set; }

    [JsonPropertyName("progress_pct")]
    public double? ProgressPct { get; set; }

    [JsonPropertyName("summary")]
    public Dictionary<string, object?>? Summary { get; set; }

    [JsonPropertyName("queued_at")]
    public string? QueuedAt { get; set; }

    [JsonPropertyName("started_at")]
    public string? StartedAt { get; set; }

    [JsonPropertyName("completed_at")]
    public string? CompletedAt { get; set; }

    [JsonPropertyName("duration_seconds")]
    public double? DurationSeconds { get; set; }

    [JsonPropertyName("credits_consumed")]
    public double? CreditsConsumed { get; set; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; set; }

    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("file_upload")]
    public object? FileUpload { get; set; }
}

/// <summary>Raw envelope shape returned by <c>GET /v1/jobs/{id}</c> before the client unwraps it.</summary>
internal sealed class JobStatusEnvelope
{
    [JsonPropertyName("job")]
    public JobStatus Job { get; set; } = new();
}
