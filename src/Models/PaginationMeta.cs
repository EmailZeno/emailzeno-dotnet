using System.Text.Json.Serialization;

namespace EmailZeno.Models;

/// <summary>Pagination metadata attached to list-style responses.</summary>
public sealed class PaginationMeta
{
    [JsonPropertyName("current_page")]
    public int? CurrentPage { get; set; }

    [JsonPropertyName("per_page")]
    public int? PerPage { get; set; }

    [JsonPropertyName("total")]
    public int? Total { get; set; }

    [JsonPropertyName("last_page")]
    public int? LastPage { get; set; }
}

/// <summary>Paginated list of jobs from <c>ListJobsAsync</c>.</summary>
public sealed class JobListResponse
{
    [JsonPropertyName("data")]
    public System.Collections.Generic.List<JobStatus> Data { get; set; } = new();

    [JsonPropertyName("meta")]
    public PaginationMeta? Meta { get; set; }
}

/// <summary>Paginated list of job result rows from <c>GetJobResultsAsync</c> — same shape as <see cref="VerifyResult"/>.</summary>
public sealed class JobResultsResponse
{
    [JsonPropertyName("data")]
    public System.Collections.Generic.List<VerifyResult> Data { get; set; } = new();

    [JsonPropertyName("meta")]
    public PaginationMeta? Meta { get; set; }
}
