# EmailZeno .NET SDK

Official .NET client for the [EmailZeno](https://emailzeno.com) real-time SMTP email verification API.
Every probe uses `EHLO → MAIL FROM → RCPT TO → QUIT` — no `DATA` is ever sent, so your sender reputation stays clean.

Targets `net8.0` and `netstandard2.0` (.NET Framework 4.6.1+, .NET Core 2.0+, Xamarin, Unity). Async-first, zero
runtime dependencies beyond `System.Text.Json`.

## Install

```
dotnet add package EmailZeno
```

## Quickstart

```csharp
using EmailZeno;

using var client = new EmailZenoClient("ec_live_your_api_key");

var result = await client.VerifyAsync("someone@example.com");
Console.WriteLine($"{result.Status} {result.QualityScore} {result.IsDeliverable()}");
```

`result` exposes both EmailZeno fields (`Status`, `QualityScore`, `Signals`, …) and Emailable-compatible
aliases (`State`, `Reason`, `Score`, …). Use `result.IsDeliverable()` / `IsRisky()` / `IsValid()` for quick booleans.

## Bulk verification

Bulk is asynchronous: submit returns a **job handle** (not results). Poll for results.

```csharp
var submitted = await client.VerifyBulkAsync(new[] { "a@example.com", "b@example.com" });
// or: await client.VerifyBulkAsync("a@example.com\nb@example.com"); // CSV string, split SDK-side

if (!submitted.IsTestMode)
{
    // live mode: async job handle
    var finished = await client.WaitForJobAsync(submitted.Job!.Id!, new WaitForJobOptions { TimeoutMs = 300_000 });
    var page1 = await client.GetJobResultsAsync(finished.Id!.ToString()!, page: 1, perPage: 50);
    foreach (var row in page1.Data) Console.WriteLine(row.Email + " " + row.Status);
}
else
{
    // test mode (ec_test_ keys): results are inlined, no job_id
    foreach (var row in submitted.TestModeResult!.Results) Console.WriteLine(row.Email + " " + row.Status);
}
```

`emails` accepts any `IEnumerable<string>` (≤100,000 entries) or a CSV string that the SDK splits before
sending — the server rejects a raw CSV string with a 422.

## Error handling

```csharp
try
{
    await client.VerifyAsync("someone@example.com");
}
catch (InsufficientCreditsException ex)
{
    Console.Error.WriteLine($"out of credits: required={ex.Required} balance={ex.Balance}");
}
catch (RateLimitException ex)
{
    Console.Error.WriteLine($"rate limited, retry after {ex.RetryAfter}s");
}
catch (EmailZenoException ex)
{
    Console.Error.WriteLine($"{ex.StatusCode} {ex.ErrorCode} {ex.Message}");
}
```

Exceptions: `AuthenticationException` (401), `InsufficientCreditsException` (402), `PermissionException` (403),
`ValidationException` (422, exposes `Errors`), `RateLimitException` (429, exposes `RetryAfter`),
`ServiceUnavailableException` (503/504), `EmailZenoTimeoutException`, `ConnectionException` — all extend
`EmailZenoException`.

> **Retry note:** the SDK auto-retries only idempotent GETs (`429`/`503`/`5xx`, honoring `Retry-After`,
> up to `MaxRetries`). `VerifyAsync` / `VerifyBulkAsync` / `Autoresponders.PushJobAsync` are **never**
> auto-retried — they charge credits or write to third parties, so a blind retry after a timeout could
> double-charge or duplicate work. Handle their failures yourself.

## Configuration

```csharp
using var client = new EmailZenoClient("ec_live_your_api_key", new EmailZenoClientOptions
{
    BaseUrl = "https://app.emailzeno.com/api", // must be https unless AllowInsecure
    TimeoutSeconds = 15,       // per-request
    BulkTimeoutSeconds = 60,   // for VerifyBulkAsync submit
    MaxRetries = 2,            // GET-only auto-retry attempts
    UserAgent = "my-app/1.0",
    AllowInsecure = false,     // set true only for local http:// testing
});
```

An `HttpClient` can also be injected (third constructor parameter) — primarily useful for tests that need
to substitute a mocked `HttpMessageHandler`. When omitted, the client creates and owns its own `HttpClient`,
disposed when the client is disposed.

## Autoresponders (permission-gated)

Requires an OAuth-connected ESP and the `autoresponders.view` / `autoresponders.push` permissions on the key.

```csharp
var connections = await client.Autoresponders.ListConnectionsAsync();
var lists = await client.Autoresponders.ListListsAsync(connections[0].Id!.ToString()!);
var push = await client.Autoresponders.PushJobAsync(
    submitted.Job!.Id!,
    new AutoresponderPushRequest(connections[0].Id!.ToString()!, lists[0].Id!.ToString()!));
var status = await client.Autoresponders.GetPushAsync(push.Id!.ToString()!);
```

`PushJobAsync` is credit/ESP-write-mutating and is never auto-retried.

## Migrating from Emailable

Change the base URL to `https://app.emailzeno.com/api` and use an `ec_live_` key. The response includes
Emailable-style `State` / `Reason` / `Score` fields, so most code needs no other change.

## Get an API key

Sign up at [emailzeno.com](https://emailzeno.com) → **API & Usage**. Keys are prefixed `ec_live_`
(production) or `ec_test_` (test mode — synthetic results, no credits used, reduced response fields).

## Links

- API docs: https://emailzeno.com/docs
- All SDKs: https://emailzeno.com/docs/sdks
- OpenAPI spec: https://emailzeno.com/openapi.yaml

## License

MIT — see [LICENSE](./LICENSE).
