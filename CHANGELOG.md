# Changelog

All notable changes to this SDK are documented here.
Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versioning: [SemVer](https://semver.org/).

## [Unreleased]

## [0.1.0] - TBD
### Added
- Initial release: single verify, bulk verify (async job), job status + results, usage, ping, autoresponders.
- Typed models (both EmailZeno + Emailable-compatible fields) tolerant of unknown/test-mode-reduced fields.
- Typed error taxonomy (`EmailZenoException` + subclasses) mapped from HTTP status codes.
- GET-only auto-retry with backoff (honors `Retry-After`); credit-mutating POSTs never auto-retried.
- HTTPS-enforced base URL (`AllowInsecure` opt-out); Bearer auth on every request.
- `WaitForJobAsync` helper with mandatory timeout and bounded polling.
- Targets `net8.0` and `netstandard2.0`.
