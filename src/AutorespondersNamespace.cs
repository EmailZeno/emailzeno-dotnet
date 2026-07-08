using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using EmailZeno.Internal;
using EmailZeno.Models;

namespace EmailZeno;

/// <summary>
/// Namespace for permission-gated autoresponder integration endpoints
/// (<c>autoresponders.view</c> / <c>autoresponders.push</c>; needs an OAuth-connected ESP).
/// A key lacking the permission gets HTTP 403 with <c>code: "missing_permission"</c>, mapped
/// to <see cref="PermissionException"/>. See <c>sdks/CONTRACT.md</c> §2.
/// </summary>
public sealed class AutorespondersNamespace
{
    private readonly HttpTransport _transport;

    internal AutorespondersNamespace(HttpTransport transport)
    {
        _transport = transport;
    }

    public Task<List<AutoresponderConnection>> ListConnectionsAsync(CancellationToken cancellationToken = default)
    {
        return _transport.RequestAsync<List<AutoresponderConnection>>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = "/v1/autoresponders/connections",
            Retryable = true,
        }, cancellationToken);
    }

    public Task<List<AutoresponderList>> ListListsAsync(string connectionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(connectionId))
        {
            throw new EmailZenoException("connectionId is required");
        }

        return _transport.RequestAsync<List<AutoresponderList>>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = $"/v1/autoresponders/connections/{Uri.EscapeDataString(connectionId)}/lists",
            Retryable = true,
        }, cancellationToken);
    }

    /// <summary>Never auto-retried — retrying would duplicate ESP writes (CONTRACT §5).</summary>
    public Task<AutoresponderPush> PushJobAsync(string jobId, AutoresponderPushRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(jobId))
        {
            throw new EmailZenoException("jobId is required");
        }
        if (request is null)
        {
            throw new EmailZenoException("request is required");
        }

        return _transport.RequestAsync<AutoresponderPush>(new RequestOptions
        {
            Method = HttpMethod.Post,
            Path = $"/v1/autoresponders/jobs/{Uri.EscapeDataString(jobId)}/push",
            Retryable = false,
            Body = request,
        }, cancellationToken);
    }

    public Task<AutoresponderPush> GetPushAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(id))
        {
            throw new EmailZenoException("id is required");
        }

        return _transport.RequestAsync<AutoresponderPush>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = $"/v1/autoresponders/pushes/{Uri.EscapeDataString(id)}",
            Retryable = true,
        }, cancellationToken);
    }
}
