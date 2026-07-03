# Magic 8-Ball on Aspire

```
                    ⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⠿⠿⠿⠿⠿⠿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
                    ⣿⣿⣿⣿⣿⣿⣿⡿⠟⣉⣡⣤⣴⣶⣶⣶⣶⣦⣤⣌⣉⠻⢿⣿⣿⣿⣿⣿⣿⣿
                    ⣿⣿⣿⣿⣿⠟⢁⣴⡿⠿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣦⡈⠻⣿⣿⣿⣿⣿
                    ⣿⣿⣿⡿⢁⣴⡟⠁⠀⢀⣾⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣦⡈⢿⣿⣿⣿
                    ⣿⣿⡟⢡⣿⠏⠀⠀⢠⣿⣿⣿⣿⣿⣿⠟⠋⠁⠀⠀⠉⠙⠻⣿⣿⣿⡌⢻⣿⣿⡇
                    ⣿⣿⠁⣾⠏⠀⠀⣰⣿⣿⣿⣿⣿⡿⠁⠀⠀⢠⡤⠤⣤⠀⠀⠘⢿⣿⣷⠈⣿⣿⡇
                    ⣿⡇⢰⣿⠀⠀⢰⣿⣿⣿⣿⣿⣿⠁⠀⠀⠀⠸⣄⣀⣟⠀⠀⠀⠘⣿⣿⡆⢸⣿⡇
                    ⣿⡇⢸⣿⠀⢠⣿⣿⣿⣿⣿⣿⣿⡀⠀⠀⠀⢠⡏⠀⠈⣷⠀⠀⢠⣿⣿⡇⢸⣿⡇
                    ⣿⡇⠸⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣧⠀⠀⠀⠀⠻⠶⠞⠃⠀⢀⣾⣿⣿⠇⢸⣿⡇
                    ⣿⣿⡀⢿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣷⣤⣀⡀⠀⠀⢀⣠⣴⣿⣿⣿⡿⢀⣿⣿
                    ⣿⣿⣧⡘⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⢃⣼⣿⣿
                    ⣿⣿⣿⣷⡈⠻⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⠟⢁⣾⣿⣿⣿
                    ⣿⣿⣿⣿⣿⣦⡈⠻⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⠟⢁⣴⣿⣿⣿⣿⣿
                    ⣿⣿⣿⣿⣿⣿⣿⣷⣦⣉⡙⠛⠻⠿⠿⠿⠿⠟⠛⢋⣉⣴⣾⣿⣿⣿⣿⣿⣿⣿
                    ⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣶⣶⣶⣶⣶⣶⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
```

A deliberately over-engineered Magic 8-Ball — a pet-project for learning [Aspire](https://aspire.dev)
and practicing Docker end to end. The domain is trivial (ask a question, get one of
the classic 20 answers); the point is everything around it.

## What's in the box

- **API** — ASP.NET Core + FastEndpoints, a single `GET /ask-magic-8-ball`.
- **Web** — React + Vite, served by the Vite dev server under `aspire run` and as a
  static nginx build (Dockerfile) on publish.
- **Edge** — a custom `debian:12-slim` nginx gateway, the *single public entry point*:
  `/` → the SPA, `/api` → the API. It began as a reset-anytime Linux sandbox and still
  works as one.
- **Observability** — an OpenTelemetry Collector fanning telemetry into Prometheus
  (metrics), Tempo (traces), and Loki (logs), all visualized in Grafana.

Everything is declared in C# in the Aspire AppHost and publishes to Docker Compose.

## Run it

```bash
# development (Aspire dashboard + live containers)
aspire run

# publish + deploy to Docker Compose
aspire deploy
```

**Prerequisites:** .NET 10 SDK · Aspire CLI · Docker · PowerShell 7 · Node + pnpm (for the web app).

## Good to know

- **Single source of truth for ports.** All ports live in
  `MagicEightBallApp.Infra/observability/ports.env`. A build-time script renders the
  observability configs from it, and the AppHost reads the same file — one file, both worlds.
- **Telemetry routing.** On publish, the `ConfigureComposeFile` hook repoints the app's
  OTLP endpoint from Aspire's bundled dashboard to our Collector, so the deployed stack
  reports into Grafana.

---

> *"Reply hazy, try again."*
