# VolumePilot HQ web client

HQ-001 naming: `/` is the **VolumePilot studio workspace**. `/platform` is a separate,
read-only **Volume HQ** access surface. Its API enforces explicit platform grants; studio
owners cannot access it automatically. Production host/session separation and owner
provisioning are unfinished. This path split is for development and staging review.

The application version is derived from `package.json`; Vite injects the current Git commit
and marks modified worktrees. Build from a Git checkout. The studio footer (top bar on mobile)
and platform access surface display the version. See [release requirements](../../AGENTS.md).

The first HQ interface connects to the existing cookie-authenticated API. It supports local first-owner setup, sign-in, company selection, organizations, Jobs, Events, and staff invitations. Subjects, devices, and synchronization are future modules.

## Run locally

From the repository root, start the API in one terminal:

```sh
dotnet run --project apps/VolumePilot.HQ.Api/VolumePilot.HQ.Api.csproj
```

Then start the web client in another:

```sh
cd apps/VolumePilot.HQ.Web
npm ci
npm run dev
```

Open the URL printed by Vite. Its `/api` proxy targets `http://localhost:5080` by default; set `HQ_API_ORIGIN` before running Vite if the API uses another origin. Vite serves the browser client and proxies API requests on one origin, allowing the API's HTTP-only cookies and CSRF protection to work normally. The Development API can create the first company through the setup screen.

An Owner or Admin can create a staff invitation. In Development, the Staff screen exposes a local test link; open it in a separate browser session to accept as a new user. Existing users sign in with their invited email first. Production invitation email delivery is still a separate deployment requirement, and the local inbox is unavailable there.

Owners and Admins can edit organization details, Job names/references, and Event names/times/locations. Parent organization and Job associations remain fixed in this increment. Staff can view planning records and their correction history. Each successful correction records the actor, timestamp, and before/after values in the same transaction as the edit. Competing edits return a conflict; the form preserves your draft while the list refreshes. Cancel and reopen the edit to start from the latest revision.

## Build

```sh
cd apps/VolumePilot.HQ.Web
npm ci
npm run build
```

The output is `dist/`. Production hosting of this bundle with the API on one origin is not yet wired into the deployment pipeline. Do not deploy the browser bundle at a separate origin without reviewing cookie, CSRF, and routing behavior.
