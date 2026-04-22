# ADR-0011: Build-time environment configuration for the React UI

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [UI Plan](../UI_PLAN.md) · [Deployment](../DEPLOYMENT.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Frontend team

---

## Context

The React/Vite SPA needs several environment-specific values at runtime:

- Keycloak OIDC authority, client ID, redirect URIs, and scope
- API base URL

Two broad strategies exist:

1. **Runtime injection** — generate a `env.js` file at container start (e.g. via `docker-entrypoint.sh`) and load it as a `<script>` tag before the app bundle. Values land in `window.__env__`.
2. **Build-time baking** — pass values to `vite build` as `VITE_*` environment variables; Vite replaces `import.meta.env.VITE_*` references with their literal values at compile time.

The project originally used runtime injection. This caused two recurring problems:
- A `404 /env.js` error in the dev server (`npm run dev`) because the file is only generated at container start, never in the local Vite dev flow.
- A gap between the local dev experience and the Docker production build — developers had to understand two separate mechanisms.

---

## Decision

**Use build-time configuration only.** `src/env.ts` reads `import.meta.env` directly. No `window.__env__` object; no runtime `env.js`.

- **Local dev**: create `rpssl-ui/.env.local` (gitignored via `*.local`) from the committed template `rpssl-ui/.env.local.example`. Vite automatically reads `.env.local` when running `npm run dev` or `npm run build`.
- **Docker**: the `ui` service in `docker-compose.yml` declares the same `VITE_*` variables under `build.args`. The `Dockerfile` declares matching `ARG` lines immediately before `COPY . .` and `RUN npm run build`, making them available to Vite during the image build step.
- **No entrypoint script for env injection**: `docker-entrypoint.sh` is no longer copied into the image; the runtime stage uses a plain `CMD ["nginx", "-g", "daemon off;"]`.

---

## Alternatives Considered

### Keep runtime injection (`window.__env__` + `env.js`)

*Rejected.* Requires the entrypoint script to run at every container start, adds a `<script>` tag that 404s in dev, and forces developers to understand two separate env-loading paths. Also incompatible with Vite's native `.env.local` support.

### Use `import.meta.env` in dev, keep `window.__env__` for Docker

*Rejected.* Two code paths for reading the same values is complexity with no benefit. Vite's build-time replacement works identically for `npm run dev` and `npm run build`, so a single approach covers both environments.

---

## Consequences

**Positive**
- Zero 404 errors from missing `env.js` — the file does not exist and nothing tries to load it.
- Local dev and Docker use identical config-loading logic.
- New developers copy one file (`.env.local.example → .env.local`) and run `npm run dev` — no extra setup.
- TypeScript sees the exact shape of `ENV` from `src/env.ts`; no `window` casting.

**Negative**
- Values are baked into the bundle at build time. Changing a URL (e.g. Keycloak authority) for an already-built image requires a rebuild — there is no way to inject values at container start without a rebuild.
- Docker image is environment-specific. For multi-environment deployments (staging, production) you must build separate images or adopt a different strategy (e.g. server-side config endpoint).

> If multi-environment Docker images become a requirement in the future, revisit this decision and write a superseding ADR. The most likely solution would be a lightweight `/config` API endpoint served by nginx that returns env-specific JSON, keeping the Vite bundle environment-neutral.
