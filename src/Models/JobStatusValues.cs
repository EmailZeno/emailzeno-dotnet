using System.Collections.Generic;

namespace EmailZeno.Models;

/// <summary>
/// Canonical SDK job status vocabulary (<c>sdks/CONTRACT.md</c> §3). Any value outside this
/// set should be treated as unknown by callers. Non-terminal: queued/pending/processing.
/// Terminal: completed/failed/cancelled.
/// </summary>
public static class JobStatusValues
{
    public const string Queued = "queued";
    public const string Pending = "pending";
    public const string Processing = "processing";
    public const string Completed = "completed";
    public const string Failed = "failed";
    public const string Cancelled = "cancelled";

    private static readonly HashSet<string> TerminalSet = new(new[] { Completed, Failed, Cancelled });

    /// <summary>True when <paramref name="status"/> is one of the terminal job states.</summary>
    public static bool IsTerminal(string? status) => status is not null && TerminalSet.Contains(status);
}
