using System;
using System.Collections.Generic;

namespace EmailZeno;

/// <summary>
/// Base exception for all EmailZeno SDK errors. Every API error is thrown, never returned.
/// See <c>sdks/CONTRACT.md</c> §4 for the canonical status → exception mapping.
/// </summary>
public class EmailZenoException : Exception
{
    /// <summary>HTTP status code, if the error originated from an API response.</summary>
    public int? StatusCode { get; }

    /// <summary>Server-provided error code, if present (e.g. <c>missing_permission</c>).</summary>
    public string? ErrorCode { get; }

    /// <summary>The raw response body, if present.</summary>
    public string? ResponseBody { get; }

    public EmailZenoException(
        string message,
        int? statusCode = null,
        string? errorCode = null,
        string? responseBody = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        ResponseBody = responseBody;
    }
}

/// <summary>Raised on HTTP 401 — invalid or missing API key.</summary>
public sealed class AuthenticationException : EmailZenoException
{
    public AuthenticationException(string message, int? statusCode, string? errorCode, string? responseBody)
        : base(message, statusCode, errorCode, responseBody)
    {
    }
}

/// <summary>Raised on HTTP 402 — account lacks credits for the request.</summary>
public sealed class InsufficientCreditsException : EmailZenoException
{
    public double? Required { get; }
    public double? Balance { get; }

    public InsufficientCreditsException(
        string message,
        int? statusCode,
        string? errorCode,
        string? responseBody,
        double? required,
        double? balance)
        : base(message, statusCode, errorCode, responseBody)
    {
        Required = required;
        Balance = balance;
    }
}

/// <summary>Raised on HTTP 403 — the API key lacks a required permission.</summary>
public sealed class PermissionException : EmailZenoException
{
    public PermissionException(string message, int? statusCode, string? errorCode, string? responseBody)
        : base(message, statusCode, errorCode, responseBody)
    {
    }
}

/// <summary>Raised on HTTP 422 — request failed server-side validation.</summary>
public sealed class ValidationException : EmailZenoException
{
    /// <summary>Field-level validation messages, e.g. <c>{"email": ["not a valid email"]}</c>.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(
        string message,
        int? statusCode,
        string? errorCode,
        string? responseBody,
        IReadOnlyDictionary<string, string[]>? errors)
        : base(message, statusCode, errorCode, responseBody)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }
}

/// <summary>Raised on HTTP 429 — rate limit exceeded.</summary>
public sealed class RateLimitException : EmailZenoException
{
    /// <summary>Seconds to wait before retrying, parsed from the <c>Retry-After</c> header, if present.</summary>
    public double? RetryAfter { get; }

    public RateLimitException(
        string message,
        int? statusCode,
        string? errorCode,
        string? responseBody,
        double? retryAfter)
        : base(message, statusCode, errorCode, responseBody)
    {
        RetryAfter = retryAfter;
    }
}

/// <summary>Raised on HTTP 503/504 — engine/SMTP unavailable, or an upstream timeout.</summary>
public sealed class ServiceUnavailableException : EmailZenoException
{
    public ServiceUnavailableException(string message, int? statusCode, string? errorCode, string? responseBody)
        : base(message, statusCode, errorCode, responseBody)
    {
    }
}

/// <summary>Raised when a request exceeds the configured client timeout.</summary>
public sealed class EmailZenoTimeoutException : EmailZenoException
{
    public EmailZenoTimeoutException(string message = "Request timed out", Exception? innerException = null)
        : base(message, innerException: innerException)
    {
    }
}

/// <summary>Raised on transport/connection failure (DNS resolution, TCP refused, etc).</summary>
public sealed class ConnectionException : EmailZenoException
{
    public ConnectionException(string message = "Connection failed", Exception? innerException = null)
        : base(message, innerException: innerException)
    {
    }
}
