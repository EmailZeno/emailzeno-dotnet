namespace EmailZeno;

/// <summary>
/// Construction options for <see cref="EmailZenoClient"/>. See <c>sdks/CONTRACT.md</c> §1.
/// </summary>
public sealed class EmailZenoClientOptions
{
    /// <summary>Default <c>https://app.emailzeno.com/api</c>. MUST be https unless <see cref="AllowInsecure"/> is set.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Per-request timeout in seconds. Default 15.</summary>
    public double TimeoutSeconds { get; set; } = 15;

    /// <summary>Timeout in seconds applied to bulk submit requests. Default 60.</summary>
    public double BulkTimeoutSeconds { get; set; } = 60;

    /// <summary>Max retry attempts for idempotent GETs only. Default 2. Never applies to credit-mutating POSTs.</summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>Overrides the default <c>emailzeno-dotnet/{version}</c> User-Agent header.</summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Allow a non-https <see cref="BaseUrl"/>. Not recommended — the Bearer API key would ride
    /// an insecure scheme. Intended for local development against a plain-HTTP engine only.
    /// </summary>
    public bool AllowInsecure { get; set; }
}
