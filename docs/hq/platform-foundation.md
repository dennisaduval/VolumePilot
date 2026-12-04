# HQ-001: repository audit and platform foundation

Audit date: 2026-12-04. Repository: `dennisaduval/VolumePilot`.
Baseline: `main` at `01891a60e2417a7e72d8cebdd5b9c51770ea2092`.
Implementation branch: `hq/001-platform-foundation`.

## Outcome and scope

Retain the existing ASP.NET Core/React modular monolith and tenant persistence. Treat the
existing operational HQ implementation as **VolumePilot**, the studio workspace. Introduce
**Volume HQ** as an independent authorization and presentation boundary. Prepare **Pilot Portal**
as a future white-label surface. ADR 0010 governs conflicts with earlier “HQ” terminology.

HQ-001 delivers an actual read-only platform access increment plus permanent development
and release standards. It does not claim studio provisioning or production readiness.

## Recovered implementation

| Component | Verified implementation on main | Disposition |
| --- | --- | --- |
| `apps/VolumePilot.HQ.Api` | .NET 10 minimal API, Identity user store, SQLite dev/test and Npgsql production provider | Retain as shared API; add explicit platform namespace/policy |
| `apps/VolumePilot.HQ.Web` | React 19/TypeScript/Vite, official logo, Navy/Royal/Orange brand palette | Existing app becomes studio presentation; separate platform entry |
| Identity | Confirmed-email requirement, 12-character password rules, failed-login lockout, IP rate limiter, HTTP-only same-site session cookie, CSRF header validation | Reuse; complete production account lifecycle/MFA and platform session hardening |
| Company accounts | ULID ID, name and creation time | Reuse as studio tenant root; extend rather than replace IDs |
| Memberships | Independent per-company Owner/Admin/Staff roles; unique tenant/user pair; multi-company selection | Preserve; add fine-grained employee/contractor and portal grants later |
| Tenant enforcement | Authenticated active-tenant claim; membership checks in endpoints; EF query filters; write guards; tenant-composite organization/job references | Preserve and extend regression coverage; do not create platform bypass |
| Operations | Organizations, jobs, events, optimistic revision checks and correction history | Studio-owned functionality |
| Staff invitations | Admin/Staff invitations, hashed tokens, expiry, revocation, atomic acceptance claim, multi-company joining | Studio-owned; owner invitation is a separate protected workflow |
| Delivery | In-memory Development/Testing invitation delivery; unavailable production implementation | Production onboarding blocked until a real delivery provider is configured |
| Schema | `InitialHqSchema`, `StaffInvitations`, `PlanningCorrections`; generated PostgreSQL migration snapshot | Retain all migration history; no HQ-001 model change |
| API tests | Authentication/CSRF/bootstrap, invitations, planning corrections, persistence isolation, health | Extend with platform separation, revocation and manipulated selector tests |
| CI | Windows solution build/tests and Capture packaging; Linux PostgreSQL migration generation/model check/application; web build | Retain; add independent app-version validation |
| Field applications | Pilot Capture projects and offline SQLite foundation in this repository | No changes to capture, output, local data paths or synchronization dependencies |
| Roster/device/sync UI | Subjects/devices are explicitly future placeholders | Planned, not complete |
| Platform registry | No studio number/slug/status, licensing, platform audit, support grants, portal or object-storage service | Implement in ordered milestones |
| Deployment | No checked-in DigitalOcean App Platform spec, Dockerfile, Cloudflare configuration, staging manifest or backup runbook found | Live state remains unverified; recover provider configuration in HQ-007 |

Merged history includes HQ persistence/authentication/migrations/invitations/web/planning
increments through PRs #16–#21. Open PRs #23 (`codex/team-individual-capture`) and #24
(`codex/team-volume`, draft) contain active Capture work. Neither is merged, rebased or modified
by HQ-001. Other remote feature branches remain untouched. This audit does not assert the
state of PanoBuilder/TeamBuilder in their separate repositories.

The supplied VolumePilot Brand Style Guide v2 was reviewed: Navy `#0B1F3A`, Royal Blue
`#175CD3`, Flight Orange `#F97316`, Sky Blue `#38BDF8`, Cloud `#F5F7FA`, Instrument `#111827`.
Retain the existing logo/palette; platform foundation does not invent a new identity.

## Security assessment and first implementation

`PlatformAccess` reads exact persisted Identity claims (`vp:platform_role`) for a confirmed,
currently unlocked user. Only `PlatformOwner` and `PlatformAdministrator` qualify. The policy
rechecks persistence on every platform request, including after an old cookie carries a revoked
claim. Studio roles do not qualify, even if a membership's role string is manipulated to look
like a platform role. Ordinary staff invitation input remains restricted to Admin/Staff.

`GET /api/platform/session` exposes only the caller's platform role and API build diagnostics,
with `Cache-Control: no-store`. It exposes no studio list, photographs or cross-studio records.
`GET /api/diagnostics/build` is authenticated. Existing anonymous health response contracts
remain unchanged. Startup and scoped application request logging carry version/build identifiers.

Login now accepts a legitimately granted platform-only user without inventing studio membership.
Company selection still requires an actual membership. Platform privileges do not provide
automatic studio/support access. Tests exercise live grant removal and account lockout with
an existing cookie, spoofed role/tenant headers/query values, and actual studio records.

The separate development `/platform` UI handles signed-out, forbidden, unavailable and verified
access states. It states explicitly that studio management is unavailable. No fabricated counters,
inactive navigation masquerading as functionality, automatic role grants, public registration,
platform mutation APIs or unrestricted impersonation are introduced.

Platform grants are currently provisionable only by trusted server-side administration/test
setup; **no production owner has been provisioned**. HQ-002 must implement a one-use, operator-
controlled owner provisioning command with atomic first-owner handling and durable audit.
Do not grant platform ownership through the existing development studio bootstrap. Do not
add manual SQL/claim-edit instructions as a substitute for that protected workflow.

Existing gaps remain production gates: persistent/encrypted shared Data Protection keys;
MFA/recovery and delivery; verified forwarding/HTTPS/allowed-host handling; platform session
audiences; studio status enforcement; complete permission policies; privileged auditing; rate
limit behavior behind the actual proxy; and private asset authorization. Existing generic studio
memberships must not be used to represent portal customers: legacy read permissions accept
membership, while administrative writes require Owner/Admin. Introduce explicit portal scopes
and deny unsupported roles before exposing client/customer endpoints.

## Target module and data contracts

| Boundary | Ownership and constraints | First implementation gate |
| --- | --- | --- |
| Platform access | Global Identity, explicit platform grants; platform owner distinct from studio owner | HQ-002: audited bootstrap/grant lifecycle and stronger session requirements |
| Studio registry | Existing company ULID is immutable; immutable human studio number, unique lowercase slug, status, contact/timezone and settings | HQ-003: compatible schema/backfill, unique indexes, transactional service |
| Studio membership | User may join multiple studios; Owner/Admin/Employee/Contractor scopes; owner transfer protected | HQ-004: owner invitations and permissions, tenant regressions |
| Module registry | Stable module codes; independent app versions and studio entitlements | HQ-005: server authorization checks, disable semantics; local field work remains available offline |
| Portal configuration | Versioned template, branding, navigation, content and verified domains scoped to studio | HQ-006: safe host resolution and independent client grants |
| Assets | Private metadata and object namespace per immutable studio ID; type, owner, checksum, lifecycle and derivatives | Before uploads: authorization, validation, quotas and isolated object-access tests |
| Product Builder | Studio-owned versioned product definition, editable zones/limits, template assets, roster-backed fields; client draft references approved version | Separate initiative once studio/client/asset contracts stabilize |
| Support access | Explicit reason, target studio, scope, expiry, actor and immutable activity record | No support access before complete grant and audit lifecycle |
| Field synchronization | Versioned contracts, stable ULIDs, durable local outbox, retry/idempotence, provenance/conflict recovery | Dedicated sync initiative; no cloud requirement on field operations |

Keep studio number separate from internal ULID and from event IDs. Prefer a database-generated
numeric sequence formatted with at least three digits (`001`, eventually `1000`), preserving
uniqueness under concurrent provisioning. Do not implement `count + 1` or fixed three-digit limits.
Slugs use a restricted DNS-safe canonical format, unique database index and reserved names
including `www`, `hq`, `app`, `api`, `auth` and `admin`. IDs never change when names/slugs change.

Extend the existing tenant root with an additive registry/profile migration and explicit backfill
for existing accounts. Verify the real database and existing tenants before assigning numbers.
Studio 001 is a requested provisioning value, not a hardcoded model seed. If occupied, stop
with a conflict rather than overwrite. The initial studio is created by the generic workflow:
Dennis Duval Photography, slug `dennisduvalphotography`, timezone `America/Chicago`, active,
default portal template, studio branding and explicitly selected modules. Its owner is invited
securely; contact, logo, entitlements and owner identity must come from authorized input.

Provision registry, membership invitation, configuration and logical namespace in one transaction
with a unique idempotency key and durable audit/outbox. An object prefix requires no external
folder creation. Email/domain actions are post-commit outbox work with bounded retries and
visible failures, not remote calls inside the database transaction. Activation/suspension must
invalidate applicable online studio/portal access and pending asset issuance without deleting
data. Explain that existing signed URLs remain usable until expiry. No hard-deletion workflow.

For assets, authorize the studio-owned metadata record before accessing a server-generated
key such as `studios/{studioId}/assets/{assetId}/{variant}`. Prefix naming alone is not authorization.
Use private Spaces/S3-compatible storage, validated uploads, short-lived narrowly scoped signed
URLs, no public photograph buckets, and no signed URL/token logging. Saved designs reference
asset IDs and immutable template versions, not arbitrary object URLs or file paths. A shared
product document/rendering contract must produce the same permitted geometry for both designers.

## Proposed origins and deployment evaluation

| Proposed hostname | Proposed responsibility | Conditions before implementation |
| --- | --- | --- |
| `volumepilot.com` | Marketing | Verify current records, serving app and redirects |
| `hq.volumepilot.com` | Volume HQ | Platform policy, dedicated host-only secure session audience, MFA, approved proxy/DNS |
| `app.volumepilot.com` | Studio administration | Current membership/status on applicable requests; same-origin `/api` proxy |
| `api.volumepilot.com` | Optional device/external API | Only if justified; separate credentials/scopes, no broad credentialed CORS |
| `{studio-slug}.volumepilot.com` | Default studio portal | Verified wildcard DNS/TLS plan, reserved slugs, domain registry and safe unknown-host rejection |
| Studio-owned custom host | White-label portal | Ownership proof, unique active binding, certificate lifecycle, removal/takeover protection |

Do not share a parent-domain authentication cookie. Retain cookie/CSRF protection and explicit
origin validation for mutations. A custom hostname or forwarded header is routing input, not
authorization. Trust forwarded headers only from the verified hosting proxy. Keep administrative
sessions out of portal hosts; constrain reverse proxy paths by surface. The development path
split currently uses one shared session and is not a production realm separation.

Cloudflare registration/DNS, DigitalOcean App Platform, PostgreSQL and Spaces are supplied
infrastructure context, not live verified observations. There is no provider connector/configuration
evidence in the audit. No infrastructure, database, bucket, DNS, subscription or deployment has
been changed. HQ-007 must read the actual resources, autoscaling/cost configuration, paused/auto-
deploy state, environment names (without exposing values), domains, health checks and backups.
Production requires approved DNS/deployment actions and explicit approval for any added costs.

## Ordered implementation and acceptance

1. **HQ-002:** secure operator-only first platform owner provisioning with concurrency control;
   durable platform audit and audited grant/revoke; owner-only grant changes; MFA/session audience
   design; no implicit support access. Tests: unauthenticated/studio denial, last-owner protection,
   duplicate bootstrap, revoked sessions, CSRF, production dev-route exclusion, transactional audit.
2. **HQ-003:** additive studio registry and safe provisioning service; functional Studios UI,
   unique slug/number constraints and idempotency; activate/suspend without deletion. Test concurrency,
   retry/partial failure, audit atomicity and actual second-studio isolation. No pretend metrics.
3. **HQ-004:** owner invitations through real delivery/outbox, role policies and secure workspace
   selection; explicit portal identities distinct from administrative memberships. Test every role,
   cross-studio IDs, write guards and invitation replay/expiry/revocation.
4. **HQ-005–006:** module entitlements enforced at the API, portal configuration and approved
   templates, domain validation, private asset contracts. Prepare the shared Product Builder contract.
5. **HQ-007:** recover live hosting configuration, prepare staging with approved resources,
   production secret management, persisted keys, PostgreSQL migration/recovery and restore drills.
   Migration CI only proves test-database compatibility; it does not prove production backups.
6. **HQ-008:** provision Studio 001 through the generic audited workflow, verify owner/entitlements/
   portal, test a second studio, verify support boundaries and offline field continuity.
7. **HQ-009:** readiness review and explicit production deployment/DNS approval, immutable artifacts,
   rollback/recovery, logging and external smoke checks. No earlier milestone implies deployment approval.

## Versions, verification and limitations

The HQ API and web independently move to `0.2.0`. Each app's changelog records changes.
API version is derived from its project configuration and informational assembly metadata;
web version comes from `package.json` and Git commit/dirty state. Permanent release requirements
are in root `AGENTS.md`. Version CI validates source/lockfile/changelog/tag agreement. Other
Pilot applications need adoption in their next dedicated release; existing Capture packaging
still has a hardcoded preview version and 14-day artifacts, so it is not a durable release archive.

No database migration is required: persisted Identity claims already exist in the baseline schema.
No model snapshot or historical migration was edited. Build and test results for this branch are
recorded in `docs/hq/hq-001-validation.md`. Local API integration tests use SQLite/TestServer;
they do not establish PostgreSQL runtime, production origin separation, browser/device hardware,
real email delivery or hosting readiness. The PR's existing PostgreSQL CI gate remains required.
