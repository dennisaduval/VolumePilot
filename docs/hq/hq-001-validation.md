# HQ-001 validation and handoff

Date: 2026-12-04. Baseline `01891a60e2417a7e72d8cebdd5b9c51770ea2092`.
Branch: `hq/001-platform-foundation`. HQ API `0.2.0`; administration web `0.2.0`.

## Completed checks

| Check | Result | Practical limit |
| --- | --- | --- |
| Full `VolumePilot.sln` Release build | Passed; zero errors | One existing Capture AVLN3001 XAML loader warning; not changed here |
| HQ API Release build | Passed; zero warnings/errors | .NET 10.0.404 SDK on Linux |
| HQ API integration/persistence tests | 24 passed, zero failures/skips | SQLite with in-process ASP.NET TestServer, not production PostgreSQL |
| Capture application tests | 9 passed | Existing main-branch behavior |
| Capture infrastructure tests | 7 passed | Existing main-branch behavior |
| Capture desktop test | 1 passed | Headless regression; not physical Windows/camera acceptance |
| Existing Capture SQLite migration checks | 7 passed | Python `unittest`; unchanged SQL schema |
| Web `npm ci` and `npm run build` | Passed, including TypeScript validation | Not interactive browser acceptance |
| App version validation | Passed for API/web source versions, web lockfile and changelogs | Release tag validation also runs on matching tag events |
| EF `has-pending-model-changes` | Passed; no model changes | No new migration required |
| PostgreSQL idempotent migration SQL | Generated successfully | Not applied to a live PostgreSQL server locally; existing PR CI supplies ephemeral PostgreSQL application gate |
| `git diff --check` | Passed | Whitespace/integrity check only |

The 24 API cases include 12 new platform cases: anonymous session/diagnostics denial;
seven studio membership role values never grant platform access; both platform roles can
authenticate independently of studios and immediately lose access after persisted revocation;
unknown claim denial; and lockout revocation for an existing session. The platform-role cases
attempt studio selection and spoof tenant headers/query parameters against a populated studio,
and verify the actual studio owner's access remains intact. Existing invitation, correction,
CSRF and tenant persistence regressions remain green.

## Reproduction

Use the repository's .NET 10 SDK, Node toolchain and Python 3.12+:

```sh
dotnet build VolumePilot.sln --configuration Release -p:UseSharedCompilation=false -maxcpucount:1
dotnet test VolumePilot.sln --configuration Release --no-build
python -m unittest discover -s tests -p 'test_*.py'
python scripts/validate_application_versions.py
npm --prefix apps/VolumePilot.HQ.Web ci
npm --prefix apps/VolumePilot.HQ.Web run build
```

This executor blocks the .NET CLI test runner's named-pipe IPC. Tests were instead executed
using xUnit v3's standalone in-process entry points after a successful build, for example:

```sh
dotnet tests/VolumePilot.HQ.Api.Tests/bin/Release/net10.0/VolumePilot.HQ.Api.Tests.dll
dotnet tests/PilotCapture.Application.Tests/bin/Release/net10.0/PilotCapture.Application.Tests.dll
dotnet tests/PilotCapture.Infrastructure.Tests/bin/Release/net10.0/PilotCapture.Infrastructure.Tests.dll
dotnet tests/PilotCapture.Desktop.Tests/bin/Release/net10.0-windows10.0.19041.0/PilotCapture.Desktop.Tests.dll
```

The repository's normal `dotnet test` command remains unchanged for CI.
EF commands match the existing `.github/workflows/dotnet.yml` migration job, using
`dotnet-ef` 10.0.12, Release and `--no-build`.

## Limitations and acceptance gates

- The installed Chromium launcher has no browser binary. A temporary browser installation
  attempt was blocked by the download endpoint. No successful browser smoke test or screenshot
  acceptance is claimed. Test `/platform` signed-out, denied, verified/diagnostics, logout,
  failed-service/retry, and studio sign-in/version visibility at desktop/mobile widths in staging.
- No schema changes, external infrastructure writes, deployment, DNS changes, costs, studio
  provisioning or platform owner grants were performed. No production data was accessed.
- Live Cloudflare/DigitalOcean settings, paused/auto-deploy state, database backups, Spaces,
  real email delivery, production cookies/session audiences and provider host routing remain unverified.
- `/platform` is a development/staging path boundary sharing the existing session; it is not
  production hostname/session isolation. Platform grant management and privileged mutation audit
  are deliberately absent. No user-facing workflow can grant platform access in this increment.
- Existing Capture branches and PRs #23/#24 remain untouched. Windows hardware and offline
  acceptance of those field changes is independent of this HQ work.
- CI must be green before merging. No PR merge or deployment is authorized automatically.

## Next milestone

HQ-002: secure operator-only platform owner provisioning, audited privilege lifecycle,
last-owner safeguards and platform session/MFA hardening. Then HQ-003 adds transactional studio
registry/provisioning and a functional Studios interface, using the retained tenant IDs.
