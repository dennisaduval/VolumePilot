import { useEffect, useState, type FormEvent } from "react";
import { ApiError, get, post } from "./api";
import { Banner } from "./ui";

type PlatformSession = {
  application: string;
  role: string;
  api: { version: string; buildId: string; runtime: string };
};

/** Separate entry surface; authorization is enforced again by the API. */
export function PlatformApp() {
  const [session, setSession] = useState<PlatformSession | null>(null);
  const [state, setState] = useState<
    "loading" | "login" | "denied" | "ready" | "error"
  >("loading");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function load() {
    setError("");
    setState("loading");
    setSession(null);
    try {
      setSession(await get<PlatformSession>("/api/platform/session"));
      setState("ready");
    } catch (cause) {
      if (cause instanceof ApiError && cause.status === 401) setState("login");
      else if (cause instanceof ApiError && cause.status === 403)
        setState("denied");
      else {
        setState("error");
        setError(
          cause instanceof Error ? cause.message : "Volume HQ is unavailable.",
        );
      }
    }
  }

  useEffect(() => {
    void load();
  }, []);

  async function login(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      await post("/api/auth/login", { email, password });
      setPassword("");
      await load();
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Could not sign in.");
    } finally {
      setBusy(false);
    }
  }

  async function logout() {
    setBusy(true);
    setError("");
    try {
      await post("/api/auth/logout", {});
      setSession(null);
      setState("login");
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Could not sign out.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="auth-layout">
      <div className="auth-brand">
        <img
          src="/volumepilot-logo.png"
          alt="VolumePilot. More photos. Less chaos."
        />
        <p>Platform administration</p>
      </div>
      <main className="auth-panel">
        <div className="auth-card">
          <span className="auth-kicker">VOLUME HQ</span>
          <h1>
            {state === "ready"
              ? "Platform access verified"
              : "Platform administration"}
          </h1>
          {error && <Banner tone="error">{error}</Banner>}
          {state === "loading" && (
            <p role="status">Checking platform access…</p>
          )}
          {state === "login" && (
            <form onSubmit={(event) => void login(event)}>
              <label>
                Email
                <input
                  type="email"
                  autoComplete="username"
                  required
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                />
              </label>
              <label>
                Password
                <input
                  type="password"
                  autoComplete="current-password"
                  required
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                />
              </label>
              <button className="primary-button" disabled={busy}>
                Sign in
              </button>
            </form>
          )}
          {state === "denied" && (
            <p role="alert">
              This account does not have platform access. Contact a platform
              owner for assistance.
            </p>
          )}
          {state === "ready" && session && (
            <>
              <p>
                Your platform role:{" "}
                <strong>
                  {session.role === "PlatformOwner"
                    ? "Platform owner"
                    : "Platform administrator"}
                </strong>
              </p>
              <p>
                Studio provisioning and management are not available in this
                release.
              </p>
              <details>
                <summary>Build diagnostics</summary>
                <p>
                  Web {__APP_VERSION__} · {__BUILD_ID__}
                </p>
                <p>
                  API {session.api.version} · {session.api.buildId}
                </p>
                <p>{session.api.runtime}</p>
              </details>
            </>
          )}
          {state === "error" && (
            <button className="text-button" onClick={() => void load()}>
              Retry
            </button>
          )}
          {(state === "ready" || state === "denied") && (
            <button
              className="text-button"
              disabled={busy}
              onClick={() => void logout()}
            >
              Sign out
            </button>
          )}
          <p>
            <a href="/">Open studio workspace</a>
          </p>
          <small>Volume HQ · v{__APP_VERSION__}</small>
        </div>
      </main>
    </div>
  );
}
