using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace EmailZeno.Models;

public sealed class UsagePlan
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("billing_period")]
    public string? BillingPeriod { get; set; }
}

public sealed class UsageDailyQuota
{
    [JsonPropertyName("limit")]
    public int? Limit { get; set; }

    [JsonPropertyName("used")]
    public int Used { get; set; }

    [JsonPropertyName("remaining")]
    public int? Remaining { get; set; }
}

/// <summary><c>GetUsageAsync()</c> response — credits + plan + daily quota.</summary>
public sealed class Usage
{
    [JsonPropertyName("credits_balance")]
    public double CreditsBalance { get; set; }

    [JsonPropertyName("plan")]
    public UsagePlan? Plan { get; set; }

    [JsonPropertyName("daily_quota")]
    public UsageDailyQuota? DailyQuota { get; set; }
}

/// <summary>One daily point from <c>GetUsageSeriesAsync()</c>.</summary>
public sealed class UsageSeriesPoint
{
    [JsonPropertyName("date")]
    public string Date { get; set; } = string.Empty;

    [JsonPropertyName("verifications")]
    public int? Verifications { get; set; }

    [JsonPropertyName("pushes")]
    public int? Pushes { get; set; }
}

/// <summary><c>PingAsync()</c> response.</summary>
public sealed class PingResult
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("account_email")]
    public string? AccountEmail { get; set; }

    [JsonPropertyName("account_name")]
    public string? AccountName { get; set; }

    [JsonPropertyName("credits_balance")]
    public double? CreditsBalance { get; set; }

    [JsonPropertyName("api_key_label")]
    public string? ApiKeyLabel { get; set; }

    [JsonPropertyName("api_key_is_public")]
    public bool? ApiKeyIsPublic { get; set; }
}
