using System.Collections.Generic;
using System.Text.Json;

namespace EmailZeno.Internal;

/// <summary>Maps an HTTP error response to the appropriate typed <see cref="EmailZenoException"/> subclass.</summary>
internal static class ErrorMapper
{
    public static EmailZenoException Map(int statusCode, string? rawBody, double? retryAfter)
    {
        var message = $"Request failed with status {statusCode}";
        string? code = null;
        JsonElement? parsed = null;

        if (!string.IsNullOrEmpty(rawBody))
        {
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    parsed = doc.RootElement.Clone();
                    if (parsed.Value.TryGetProperty("message", out var messageEl) &&
                        messageEl.ValueKind == JsonValueKind.String)
                    {
                        message = messageEl.GetString() ?? message;
                    }
                    if (parsed.Value.TryGetProperty("code", out var codeEl) &&
                        codeEl.ValueKind == JsonValueKind.String)
                    {
                        code = codeEl.GetString();
                    }
                }
            }
            catch (JsonException)
            {
                // Non-JSON error body — keep the default message; the raw body still rides ResponseBody.
            }
        }

        return statusCode switch
        {
            401 => new AuthenticationException(message, statusCode, code, rawBody),
            402 => new InsufficientCreditsException(
                message, statusCode, code, rawBody,
                TryGetDouble(parsed, "required"), TryGetDouble(parsed, "balance")),
            403 => new PermissionException(message, statusCode, code, rawBody),
            422 => new ValidationException(message, statusCode, code, rawBody, TryGetErrors(parsed)),
            429 => new RateLimitException(message, statusCode, code, rawBody, retryAfter),
            503 => new ServiceUnavailableException(message, statusCode, code, rawBody),
            504 => new ServiceUnavailableException(message, statusCode, code, rawBody),
            _ => new EmailZenoException(message, statusCode, code, rawBody),
        };
    }

    private static double? TryGetDouble(JsonElement? parsed, string propertyName)
    {
        if (parsed is { ValueKind: JsonValueKind.Object } value &&
            value.TryGetProperty(propertyName, out var element) &&
            element.ValueKind == JsonValueKind.Number)
        {
            return element.GetDouble();
        }
        return null;
    }

    private static Dictionary<string, string[]>? TryGetErrors(JsonElement? parsed)
    {
        if (parsed is not { ValueKind: JsonValueKind.Object } value ||
            !value.TryGetProperty("errors", out var errorsEl) ||
            errorsEl.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var result = new Dictionary<string, string[]>();
        foreach (var property in errorsEl.EnumerateObject())
        {
            if (property.Value.ValueKind != JsonValueKind.Array) continue;
            var messages = new List<string>();
            foreach (var item in property.Value.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    messages.Add(item.GetString() ?? string.Empty);
                }
            }
            result[property.Name] = messages.ToArray();
        }
        return result;
    }
}
