using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace EmailZeno.Models;

/// <summary>
/// Mirrors the single-verify live-mode response — both the v1 core field set and the
/// Emailable-compat aliases. Test mode (<c>ec_test_</c> keys) returns only the reduced
/// core set (<c>email, status, flags, smtp_code, smtp_message, mx_host, duration_ms,
/// test_mode, credit_charged, credit_skip_reason</c>) — every field beyond that core is
/// nullable here so a test-mode response deserializes cleanly. See <c>sdks/CONTRACT.md</c> §3, §11.
/// Also the row shape returned by <see cref="JobResultsResponse"/> (<c>getJobResults</c>).
/// </summary>
public sealed class VerifyResult
{
    // --- v1 core ---

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    /// <summary>valid | catch_all | role_based | disposable | invalid | no_mx | bad_syntax | unknown | greylisted | deferred</summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("flags")]
    public List<string> Flags { get; set; } = new();

    [JsonPropertyName("smtp_code")]
    public int? SmtpCode { get; set; }

    [JsonPropertyName("smtp_message")]
    public string? SmtpMessage { get; set; }

    [JsonPropertyName("mx_host")]
    public string? MxHost { get; set; }

    [JsonPropertyName("duration_ms")]
    public double? DurationMs { get; set; }

    [JsonPropertyName("quality_score")]
    public double? QualityScore { get; set; }

    /// <summary>excellent | good | risky | poor</summary>
    [JsonPropertyName("quality_band")]
    public string? QualityBand { get; set; }

    [JsonPropertyName("mx_provider")]
    public string? MxProvider { get; set; }

    [JsonPropertyName("is_free_mailbox")]
    public bool? IsFreeMailbox { get; set; }

    [JsonPropertyName("signals")]
    public List<VerifySignal>? Signals { get; set; }

    [JsonPropertyName("credit_charged")]
    public double? CreditCharged { get; set; }

    [JsonPropertyName("credit_skip_reason")]
    public string? CreditSkipReason { get; set; }

    // --- Emailable-compat aliases (additive) ---

    /// <summary>deliverable | undeliverable | risky | unknown</summary>
    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("score")]
    public double? Score { get; set; }

    [JsonPropertyName("free")]
    public bool? Free { get; set; }

    [JsonPropertyName("role")]
    public bool? Role { get; set; }

    [JsonPropertyName("disposable")]
    public bool? Disposable { get; set; }

    [JsonPropertyName("accept_all")]
    public bool? AcceptAll { get; set; }

    [JsonPropertyName("mailbox_full")]
    public bool? MailboxFull { get; set; }

    [JsonPropertyName("smtp_provider")]
    public string? SmtpProvider { get; set; }

    [JsonPropertyName("did_you_mean")]
    public string? DidYouMean { get; set; }

    [JsonPropertyName("domain")]
    public string? Domain { get; set; }

    [JsonPropertyName("user")]
    public string? User { get; set; }

    [JsonPropertyName("mx_record")]
    public string? MxRecord { get; set; }

    [JsonPropertyName("duration")]
    public double? Duration { get; set; }

    // --- test-mode discriminator ---

    [JsonPropertyName("test_mode")]
    public bool? TestMode { get; set; }

    /// <summary>Helper (CONTRACT §6): true when <see cref="State"/> == "deliverable".</summary>
    public bool IsDeliverable() => State == "deliverable";

    /// <summary>Helper (CONTRACT §6): true when <see cref="State"/> == "risky".</summary>
    public bool IsRisky() => State == "risky";

    /// <summary>Helper (CONTRACT §6): true when <see cref="Status"/> == "valid".</summary>
    public bool IsValid() => Status == "valid";
}
