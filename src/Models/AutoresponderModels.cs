using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace EmailZeno.Models;

/// <summary>Permission-gated autoresponder integration models (<c>autoresponders.*</c>). See <c>sdks/CONTRACT.md</c> §2.</summary>
public sealed class AutoresponderConnection
{
    [JsonPropertyName("id")]
    public object? Id { get; set; }

    [JsonPropertyName("provider")]
    public string? Provider { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }
}

public sealed class AutoresponderList
{
    [JsonPropertyName("id")]
    public object? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("subscriber_count")]
    public int? SubscriberCount { get; set; }
}

public sealed class AutoresponderPush
{
    [JsonPropertyName("id")]
    public object? Id { get; set; }

    [JsonPropertyName("job_id")]
    public object? JobId { get; set; }

    [JsonPropertyName("connection_id")]
    public object? ConnectionId { get; set; }

    [JsonPropertyName("list_id")]
    public object? ListId { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }
}

/// <summary>
/// Request body for <c>AutorespondersNamespace.PushJobAsync</c>. Mutating — never
/// auto-retried, since a retry would duplicate ESP writes (CONTRACT §5).
/// </summary>
public sealed class AutoresponderPushRequest
{
    public AutoresponderPushRequest(string connectionId, string listId)
    {
        ConnectionId = connectionId;
        ListId = listId;
    }

    [JsonPropertyName("connection_id")]
    public string ConnectionId { get; set; }

    [JsonPropertyName("list_id")]
    public string ListId { get; set; }

    [JsonPropertyName("filters")]
    public Dictionary<string, object?>? Filters { get; set; }

    [JsonPropertyName("tags")]
    public List<string>? Tags { get; set; }
}
