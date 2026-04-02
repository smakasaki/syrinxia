# Architecture

## Diagram

![Syrinxia Architecture](syrinxia-arch.png)

---

## Components

| Component | Role |
|-----------|------|
| **Syrinxia.Api** | ASP.NET Core web API. Handles auth (cookie-based Identity), file metadata CRUD, job lifecycle, analytics, presigned S3 URL generation, and dead-letter queue inspection. Publishes domain events via Wolverine transactional outbox. |
| **Syrinxia.Workers** | .NET Worker Service. Consumes RabbitMQ messages and runs all audio processing: transcode, normalize, waveform, spectrogram, spectral analysis. Writes output files to Garage and job status to PostgreSQL. Also runs a scheduled analytics snapshot handler. |
| **Syrinxia.Contracts** | Shared library containing message types (`FileUploadedEvent`, `JobCreatedEvent`) and enums consumed by both Api and Workers. |
| **PostgreSQL** | Primary datastore. Holds users, audio file metadata, jobs, analytics snapshots, and Wolverine outbox/inbox tables. |
| **RabbitMQ** | Message broker. Queues: `files.uploaded` (post-upload processing pipeline), `jobs.transcode` (on-demand job dispatch). |
| **Garage** | Self-hosted S3-compatible object storage. Stores raw uploaded files and processed outputs (waveform JSON, spectrogram image, normalized audio, transcript). Accessed by clients via presigned URLs. |
| **Caddy** | Reverse proxy on the VPS. Terminates TLS (auto Let's Encrypt), routes to API and Garage. Adds CORS headers for Garage presigned URL responses. |
| **React SPA** | Frontend built with Vite, deployed to Cloudflare Pages. Communicates with the API via generated TanStack Query hooks (Orval from OpenAPI spec). Direct file upload/download via Garage presigned URLs. |

---

## Event-Driven Flow

### File upload

```
Client
  → PUT /files/upload         (API returns presigned PUT URL for Garage)
  → PUT <presigned URL>       (client uploads binary directly to Garage)
  → POST /files/{id}/confirm  (API marks file as uploaded)
        → publishes FileUploadedEvent via Wolverine outbox → RabbitMQ
Workers
  ← consume FileUploadedEvent from files.uploaded queue
  → download raw file from Garage
  → run FFmpeg pipeline: normalize → waveform → spectrogram → spectral analysis
  → write output files to Garage
  → update AudioFile record in Postgres (status, durations, paths)
```

### Job creation

```
Client
  → POST /jobs                (API creates Job record in Postgres)
        → publishes JobCreatedEvent via Wolverine outbox → RabbitMQ
Workers
  ← consume JobCreatedEvent from jobs.transcode queue
  → run requested processing task (e.g. transcode to target format)
  → write output to Garage
  → update Job record: status = Completed, output path set
Client
  → GET /jobs/{id}/download   (API returns presigned GET URL for the output file)
```

### Transactional outbox

Wolverine persists outgoing messages to PostgreSQL in the same transaction as the domain write. A background relay then forwards them to RabbitMQ, guaranteeing at-least-once delivery even if the broker is temporarily unavailable.

---

## Technologies

| Area | Stack |
|------|-------|
| **Backend** | .NET (ASP.NET Core), FastEndpoints, EF Core + PostgreSQL, Wolverine (messaging + transactional outbox), ASP.NET Core Identity, Serilog |
| **Workers** | .NET Worker Service, FFmpeg, Wolverine RabbitMQ consumer |
| **Frontend** | React, TypeScript, Vite, TanStack Query, React Router, Tailwind CSS, shadcn/ui, Zustand, Zod, Orval |
| **Infrastructure** | PostgreSQL, RabbitMQ, Garage (S3-compatible storage), Caddy (reverse proxy / TLS) |
| **Deployment** | Docker Compose, GitHub Actions, GHCR (container registry), Cloudflare Pages |
