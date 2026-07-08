using System;

namespace EmailZeno.Models;

/// <summary>
/// Either a live 202 job handle (<see cref="Job"/>) or an inlined test-mode completed result
/// (<see cref="TestModeResult"/>) returned by <c>VerifyBulkAsync</c>. Exactly one is non-null;
/// check <see cref="IsTestMode"/> to discriminate before accessing either. See
/// <c>sdks/CONTRACT.md</c> §11.
/// </summary>
public sealed class VerifyBulkResponse
{
    /// <summary>Non-null in live mode. Null when the key returned an inlined test-mode result.</summary>
    public BulkJob? Job { get; }

    /// <summary>Non-null when an <c>ec_test_</c> key returned the inlined completed shape.</summary>
    public BulkJobTestModeResult? TestModeResult { get; }

    /// <summary>True when this response is the inlined test-mode shape rather than a live job handle.</summary>
    public bool IsTestMode => TestModeResult is not null;

    public VerifyBulkResponse(BulkJob job)
    {
        Job = job ?? throw new ArgumentNullException(nameof(job));
    }

    public VerifyBulkResponse(BulkJobTestModeResult testModeResult)
    {
        TestModeResult = testModeResult ?? throw new ArgumentNullException(nameof(testModeResult));
    }
}
