# OSS Pact Broker demo

Local open-source [Pact Broker](https://github.com/pact-foundation/pact_broker) used by:

- `Broker/CatalogOssBrokerEndToEndTests` — generate + publish a pact, then verify Catalog.API from the broker (one sequential test so CI cannot race the two halves)

File-based demos (`CatalogServiceConsumerTests`, `VerifyCatalogApiProviderTests`, …) stay independent.

## Start

```bash
docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml up -d
```

UI / API: http://localhost:9292  
Heartbeat: http://localhost:9292/diagnostic/status/heartbeat

## Run broker contract tests

```bash
dotnet test tests/Catalog.ContractTests/Catalog.ContractTests.csproj -- --filter-class "*CatalogOssBrokerEndToEndTests"
```

Or run the full contract suite — broker tests **skip** when the broker is down.

## CI

`.github/workflows/pr-validation.yml` starts this compose, waits for the heartbeat, sets
`PACT_BROKER_*` env vars (`BASE_URI`, versions from `github.sha`, branch `ci`), then runs
`dotnet test` on `eShop.Web.slnf`. Broker tests therefore execute on GitHub Actions, not skip.

## Stop

```bash
docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml down -v
```

## Env vars (optional)

| Variable | Default | Purpose |
|---|---|---|
| `PACT_BROKER_BASE_URI` | `http://localhost:9292/` | Broker URL |
| `PACT_BROKER_CONSUMER_VERSION` | `demo` | Published consumer version |
| `PACT_BROKER_PROVIDER_VERSION` | `demo` | Verification result version |
| `PACT_BROKER_BRANCH` | `main` | Consumer/provider branch |
| `PACT_BROKER_TOKEN` / `PACT_BROKER_USERNAME` + `PASSWORD` | _(none)_ | Auth (not used by this compose) |

This compose has **no auth** and is for local demos only.
