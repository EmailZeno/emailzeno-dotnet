using System.Text.Json.Serialization;

namespace EmailZeno.Models;

/// <summary>One entry in <see cref="VerifyResult.Signals"/> — always an array, never a flat object.</summary>
public sealed class VerifySignal
{
    /// <summary>syntax | disposable | role_based | mx | free_mailbox | mailbox | catch_all</summary>
    [JsonPropertyName("key")]
    public string? Key { get; set; }

    [JsonPropertyName("label")]
    public string? Label { get; set; }

    /// <summary>ok | warn | fail</summary>
    [JsonPropertyName("kind")]
    public string? Kind { get; set; }

    [JsonPropertyName("detail")]
    public string? Detail { get; set; }
}
