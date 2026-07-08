using System.Text.Json;

namespace EmailZeno.Internal;

/// <summary>Shared <see cref="JsonSerializerOptions"/> used across the transport and client.</summary>
internal static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };
}
