namespace EmailZeno;

/// <summary>Options for <see cref="EmailZenoClient.WaitForJobAsync"/>. See <c>sdks/CONTRACT.md</c> §6.</summary>
public sealed class WaitForJobOptions
{
    /// <summary>Milliseconds between polls. Default 2000.</summary>
    public int PollIntervalMs { get; set; } = 2000;

    /// <summary>
    /// Mandatory total wait timeout in milliseconds. Default 300000 (5 minutes). A failed job
    /// never reaches <c>completed</c>, so this cap is what prevents an infinite poll loop.
    /// </summary>
    public int TimeoutMs { get; set; } = 300_000;
}
