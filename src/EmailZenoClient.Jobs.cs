using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using EmailZeno.Internal;
using EmailZeno.Models;

namespace EmailZeno;

/// <summary>Job-status and bulk-results members of <see cref="EmailZenoClient"/>.</summary>
public sealed partial class EmailZenoClient
{
    /// <summary>The only job-status route available to API keys.</summary>
    public async Task<JobStatus> GetJobAsync(string id, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        var envelope = await _transport.RequestAsync<JobStatusEnvelope>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = $"/v1/jobs/{Uri.EscapeDataString(id)}",
            Retryable = true,
        }, cancellationToken).ConfigureAwait(false);
        return envelope.Job;
    }

    public Task<JobListResponse> ListJobsAsync(
        string? status = null,
        string? since = null,
        int page = 1,
        int perPage = 20,
        CancellationToken cancellationToken = default)
    {
        return _transport.RequestAsync<JobListResponse>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = "/v1/jobs",
            Retryable = true,
            Query = new Dictionary<string, string?>
            {
                ["status"] = status,
                ["since"] = since,
                ["page"] = page.ToString(),
                ["per_page"] = perPage.ToString(),
            },
        }, cancellationToken);
    }

    /// <summary>Canonical bulk-results path — paginated <see cref="VerifyResult"/> rows.</summary>
    public Task<JobResultsResponse> GetJobResultsAsync(string id, int page = 1, int perPage = 50, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        return _transport.RequestAsync<JobResultsResponse>(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = $"/v1/jobs/{Uri.EscapeDataString(id)}/results",
            Retryable = true,
            Query = new Dictionary<string, string?>
            {
                ["page"] = page.ToString(),
                ["per_page"] = perPage.ToString(),
            },
        }, cancellationToken);
    }

    /// <summary>Returns the raw CSV export body as a string.</summary>
    public Task<string> ExportJobResultsAsync(string id, CancellationToken cancellationToken = default)
    {
        RequireId(id);
        return _transport.RequestRawAsync(new RequestOptions
        {
            Method = HttpMethod.Get,
            Path = $"/v1/jobs/{Uri.EscapeDataString(id)}/results/export",
            Retryable = true,
        }, cancellationToken);
    }

    /// <summary>
    /// Polls <see cref="GetJobAsync"/> until a terminal state. Exits on ANY terminal state
    /// (<c>completed</c>, <c>failed</c>, <c>cancelled</c>) — returns on <c>completed</c>, throws
    /// on <c>failed</c>/<c>cancelled</c>. Caps total polls via a mandatory timeout — a failed job
    /// never reaches <c>completed</c>, so this never polls forever (CONTRACT §6). In-flight jobs
    /// are also lost on engine restart by design.
    /// </summary>
    /// <exception cref="EmailZenoException">The job ended with status <c>failed</c> or <c>cancelled</c>.</exception>
    /// <exception cref="EmailZenoTimeoutException">The mandatory <see cref="WaitForJobOptions.TimeoutMs"/> elapsed.</exception>
    public async Task<JobStatus> WaitForJobAsync(string jobId, WaitForJobOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new WaitForJobOptions();
        var deadline = DateTime.UtcNow.AddMilliseconds(options.TimeoutMs);

        while (true)
        {
            var job = await GetJobAsync(jobId, cancellationToken).ConfigureAwait(false);
            var status = job.Status;

            if (JobStatusValues.IsTerminal(status))
            {
                if (status is JobStatusValues.Failed or JobStatusValues.Cancelled)
                {
                    var suffix = string.IsNullOrEmpty(job.ErrorMessage) ? string.Empty : $": {job.ErrorMessage}";
                    throw new EmailZenoException($"Job {jobId} ended with status \"{status}\"{suffix}");
                }
                return job;
            }

            if (DateTime.UtcNow.AddMilliseconds(options.PollIntervalMs) > deadline)
            {
                throw new EmailZenoTimeoutException(
                    $"Timed out waiting for job {jobId} after {options.TimeoutMs}ms (last status: {status})");
            }

            await Task.Delay(options.PollIntervalMs, cancellationToken).ConfigureAwait(false);
        }
    }

    private static void RequireId(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            throw new EmailZenoException("id is required");
        }
    }
}
