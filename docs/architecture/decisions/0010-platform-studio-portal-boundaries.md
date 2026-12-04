# ADR 0010: Volume HQ, VolumePilot and Pilot Portal boundaries

- Status: Accepted for incremental implementation; production routing remains pending verification
- Date: 2026-12-04
- Supersedes: the use of “HQ” to mean studio operations in ADR 0004 and earlier HQ documents
- Retains: modular monolith, shared PostgreSQL schema, tenant isolation, cookie sessions and offline Capture contracts

## Decision

Maintain one shared implementation for all studios. A studio is the existing `CompanyAccount`
tenant root with its existing immutable ULID. Preserve storage names, IDs, routes and application
paths while introducing explicit platform, studio and portal modules. Do not clone deployments
or databases per studio, and do not reorganize field projects in this milestone.

Volume HQ administers the platform registry and licensing. VolumePilot owns studio operations.
Pilot Portal presents studio-approved content and client actions. A global person can hold
multiple independent studio memberships and, separately, an explicit platform grant. Client
and customer authorization will be explicit portal grants, never administrative studio memberships.

The initial platform access policy checks persisted Identity claims of type `vp:platform_role`
with exact values `PlatformOwner` or `PlatformAdministrator`, confirmed account and current
lockout status on every request. It does not trust roles embedded in a cookie alone, studio
membership roles, supplied headers, tenant selectors, or email/domain matching. Reusing
Identity's existing claim persistence avoids a redundant identity store or a schema migration.
This is an authorization foundation, not the owner-provisioning workflow. Only read-only
platform session/build metadata is exposed. No public or development platform grant endpoint exists.
HQ-002 must provide secure owner provisioning, audited grant lifecycle and stronger platform sessions
before platform writes or production acceptance. Studio invitation APIs cannot create these claims.

Platform access does not set an active tenant, ignore tenant filters, or imply support access.
Registry/provisioning services will use narrow explicit persistence operations, separate from
ordinary studio services. Audited, time-limited support grants must precede any support data access.

Prefer same-origin browser API paths on each administration hostname, reverse-proxied to
the shared API process. This preserves current cookie/CSRF behavior and avoids unnecessary
cross-origin browser credentials. A separate `api.volumepilot.com` can later serve devices or
external clients if needed. Production hq/app host separation and session audiences need explicit
deployment configuration and tests; the development `/platform` entry does not establish them.

Do not share cookies using `.volumepilot.com`. Treat tenant subdomains/custom domains as
separate origins. Resolve portal hosts through a validated domain registry, not arbitrary Host
headers or string-derived tenant claims. Reserve platform hostnames from studio slugs. Never
place platform administrative APIs or session credentials behind a tenant-controlled origin.

## Consequences

Existing studio functionality remains usable and can evolve without rebuilding it. No existing
data migrations or field output changes are necessary for HQ-001. Platform authorization is
testable independently from studio memberships. Route/host separation, durable privileged audit,
provisioning and portal authentication are explicitly unfinished rather than implied by new names.

Next schemas must extend the current tenant root with immutable studio number, unique slug,
status/configuration and registry data, using a compatible, reviewed backfill. Refer to
`docs/hq/platform-foundation.md` for contracts, sequence and acceptance gates.
