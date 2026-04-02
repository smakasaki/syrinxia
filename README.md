# Syrinxia

Audio processing platform. Upload audio files, create processing jobs (transcode, normalize, waveform, spectrogram, analysis), and download results.

See `[docs/architecture.md](docs/architecture.md)` for system architecture, components, and event-driven flow.

---

## Prerequisites

- [Docker](https://docs.docker.com/get-docker/) + Docker Compose
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (backend local dev)
- [Node.js 22](https://nodejs.org/) + [pnpm 9](https://pnpm.io/) (frontend local dev)

---

## Running Locally

### 1. Start infrastructure + backend

```bash
cp .env.example .env
# Edit .env — set passwords and secrets
docker compose up -d
sh infra/garage/init.sh   # one-time: creates S3 bucket and prints credentials
```

API: `http://localhost:8080`  
Scalar docs: `http://localhost:8080/scalar/v1`  
RabbitMQ management: `http://localhost:15672`

### 2. Frontend dev server

```bash
cd web
pnpm install
pnpm dev
```

Runs at `http://localhost:5173`.

> `VITE_API_URL` defaults to `http://localhost:8080` in Vite dev mode. Override in `web/.env.local` if needed.

---

## Running Tests

```bash
cd server

# Unit tests — Workers (no external deps)
dotnet test tests/Syrinxia.Workers.Tests -c Release

# Integration & E2E tests — API (Testcontainers spins up Postgres automatically; requires Docker)
dotnet test tests/Syrinxia.Api.Tests -c Release
```

RabbitMQ and S3 are stubbed in the `Testing` environment — only Docker is required for integration tests.

---

## CI/CD Pipeline

Defined in `.github/workflows/ci.yml` and `.github/workflows/cd.yml`.

**CI** — runs on every push:

1. Path detection: skip unchanged halves (`server/`** / `web/`**).
2. .NET: `restore` → `build` → unit tests → integration tests (Testcontainers Postgres).
3. Web: `pnpm install` → `typecheck` → `lint` → `build`.

**CD** — runs on push to `main` after CI passes:

1. Build and push `syrinxia-api` and `syrinxia-workers` Docker images to GHCR (tagged `sha-<commit>` + `latest`).
2. Deploy web to Cloudflare Pages (`VITE_API_URL` injected from repo variable).
3. SSH into VPS → pull new images → restart `api` and `workers` (infra containers untouched).

Required secrets: `GHCR_TOKEN`, `CLOUDFLARE_API_TOKEN`, `CLOUDFLARE_ACCOUNT_ID`, `SSH_PRIVATE_KEY`, `DEPLOY_HOST`, `DEPLOY_PORT`, `DEPLOY_USER`.

---

## Cloud Deployment


| Service        | URL                                                          |
| -------------- | ------------------------------------------------------------ |
| Frontend       | [https://syrinxia.smakasaki.uk](https://syrinxia.smakasaki.uk)     |
| API            | [https://api.smakasaki.uk](https://api.smakasaki.uk/scalar/)         |



