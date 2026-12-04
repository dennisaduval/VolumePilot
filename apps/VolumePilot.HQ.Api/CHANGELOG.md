# Shared HQ API changelog

## 0.2.0 — HQ-001 platform foundation

- Introduce explicit, persisted platform owner/administrator authorization, checked on every request.
- Permit platform-only accounts to authenticate without creating studio membership.
- Add read-only platform session and protected build diagnostics; add version/build log context.
- Keep studio authorization, tenant persistence, existing routes and field applications intact.
- No schema migration, owner grant API, provisioning, support impersonation or deployment.

## 0.1.0 — Existing studio foundation

- Identity cookie/CSRF authentication, multi-company selection, tenant-scoped persistence.
- Organizations, jobs, events, staff invitations and audited planning corrections.
- PostgreSQL baseline and follow-up migrations with SQLite development/test support.
