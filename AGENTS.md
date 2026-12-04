# VolumePilot development instructions

## Product boundaries

- Volume HQ is platform administration, restricted to explicit platform owners and administrators.
- VolumePilot is each studio's operational workspace. Existing `VolumePilot.HQ.Api` and
  `VolumePilot.HQ.Web` paths are compatibility names, not a grant of platform authority.
- Pilot Portal is a studio's white-label client/customer surface. Pilot Product Builder
  is a separately entitled module with studio and client designers sharing a product definition.
- Read `docs/hq/platform-foundation.md` and ADR 0010 before changing platform boundaries.
- Reuse the modular monolith, PostgreSQL and existing tenant models. Keep field applications
  offline-first; never make capture, local production, or recovery require HQ availability.

## Workflow and approvals

- GitHub is the source of truth. Inspect branches and open PRs before work; branch from
  an explicitly chosen base. Never commit to main, merge PRs automatically, or modify
  unrelated active branches.
- Continue through substantial reversible implementation increments and verify builds.
- Obtain explicit approval for destructive operations, production deployments, production
  DNS changes, additional recurring expenses, significant breaking architecture, irreversible
  database operations, or changes affecting existing production workflows.
- Never commit secrets. Do not read out secret values in diagnostics or task reports.
- Preserve application/executable names, install layouts, settings paths and local data paths
  unless an architectural change is explicitly approved.

## Authorization and privacy

- Authentication identifies a user. Platform grants, studio memberships and portal permissions
  are independent authorizations. Studio ownership never implies platform access.
- Enforce authorization on the server. Derive tenant context from trusted authentication
  and validate current membership/permissions. Never trust body/query/header tenant IDs.
- Tenant-owned queries, writes, foreign keys and asset operations must be scoped. Add real
  cross-studio read/write and manipulated-identifier regression tests for changed surfaces.
- `IgnoreQueryFilters`, raw SQL and bulk writes need an explicit, documented authorization
  purpose. Platform privileges must not disable tenant filtering or enable implicit impersonation.
- Existing development bootstrap is for Development/Testing only. Do not use it to create
  production owners. No hardcoded Dennis Duval Photography identity or automatic privilege grants.
- Privileged writes need durable platform audit records. Support access must have a reason,
  explicit scope, expiry and audit trail before implementation. Never implement unrestricted impersonation.
- Photographs and logos are private by default. Object keys resolve through studio-owned
  metadata; authorized, bounded signed URLs are temporary capabilities. Do not log URLs/tokens.
- Review migrations for existing-data compatibility. Suspension never deletes data. No permanent
  studio deletion endpoint is authorized for the initial release.

## Versions and releases (all Pilot applications, including external repositories)

- Independently version each application using MAJOR.MINOR.PATCH; optional SemVer prerelease
  and build identifiers are allowed. A shared repository does not require matching app versions.
- Keep one authoritative version configuration per app. HQ API: its `.csproj` `Version`;
  HQ web: its `package.json` `version`. Derive UI, assembly and packaging metadata from that source.
  Lockfiles are generated mirrors and must match. Do not hardcode another version in UI or release scripts.
- Display the application version persistently in the main UI. Provide full commit/build ID,
  runtime/platform and version in diagnostics, and include version/build identifiers in diagnostic logs.
  Portal diagnostics belong to authorized studio administrators, preserving white-label customer presentation.
- Maintain a per-application `CHANGELOG.md`. CI must validate version consistency, current
  changelog entries, build and applicable regression tests before acceptance.
- Use immutable, per-application Git release tags, e.g. `hq-api/v0.2.0`, `hq-web/v0.2.0`,
  `pilot-capture/v0.2.0`. Never move/reuse a published tag or ship different binaries with an
  identical release identifier. Build distributable artifacts only from clean committed source.
  Identify rebuilds with a distinct prerelease/build ID or version; retain checksum and commit provenance.
- Download filename: `Pilot-TeamBuilder-0.13.0-macOS-arm64-preview.zip`; stable:
  `Pilot-TeamBuilder-1.0.0-macOS-arm64.zip`. Keep internal names and data locations unchanged.
- Preserve published releases/artifacts and matching deployment configuration for rollback.
  Ephemeral CI previews are not the durable release archive. Document migration rollback/forward recovery.
- Legacy applications must adopt these requirements in their next dedicated release increment;
  do not disrupt active field branches merely to retrofit release metadata.

## Milestone handoff

Report functionality, architecture, components changed, migrations, exact test results,
security implications, limitations/blockers, branch/PR links, app versions and the next milestone.
Distinguish verified repository facts, live infrastructure observations, and proposed work.
