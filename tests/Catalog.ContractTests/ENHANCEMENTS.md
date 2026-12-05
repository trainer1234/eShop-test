# Catalog.ContractTests — demo enhancements

Tracked follow-ups beyond the local file-based Pact demo.

## Apply Pact Broker (prefer OSS over PactFlow)

**Status:** local demo available  
**Why:** In multi-team / multi-repo setups, contracts are shared via a broker, not a repo-local `pacts/` folder (`PactPaths.PactDirectory`). History, tags/branches, verification results, and `can-i-deploy` live on the broker.

**Prefer for this demo:** open-source **[Pact Broker](https://github.com/pact-foundation/pact_broker)** (self-host via [`pactfoundation/pact-broker`](https://docs.pact.io/pact_broker/docker_images/pactfoundation) + PostgreSQL). Free; you own ops.

**Optional later:** [PactFlow](https://pactflow.io/) (commercial/managed fork — nicer UI, SSO, teams; Starter plan is limited). Not required for the core publish/verify/`can-i-deploy` workflow.

### What is in this repo

- Docker Compose: `broker/docker-compose.yml` (+ `broker/README.md`)
- Consumer publish: `CatalogServiceConsumerBrokerTests`
- Provider verify from broker: `VerifyCatalogApiProviderBrokerTests`
- Shared helpers: `PactBrokerSettings` (`IsBrokerAvailableAsync`, `PublishPactAsync`, `ConfigureBrokerSource`)

CI: `pr-validation.yml` starts the compose stack and runs broker publish/verify (branch `ci`).

Still open:

- Wire `can-i-deploy` into Catalog / WebApp / Webhooks release checks
- Prefer `pact-broker publish` CLI in real CI (HTTP publish is demo-only)
- Auth-enabled compose / secrets handling for non-local brokers

## Demo coverage already in this project

HTTP (`WebApp` → `Catalog.API`):

- Matchers: `Match.Type`, `Match.Integer`, `Match.Decimal`, `Match.MinType`, `Match.Regex` (inline in consumer tests for readability)
- Shared paths/queries via `CatalogApiRoutes` (used by `CatalogService` + tests)
- Parameterized `Given(..., params)`
- Query filters / paging / batch `ids`
- 404 and empty-list responses
- Optional `Authorization` header matcher

DTO + matcher hybrid (separate demo): `CatalogServiceConsumerDtoMatcherTests` + `CatalogPactBodies.Like(...)`.
Shared-library helpers (separate demo): `CatalogServiceConsumerSharedHelpersTests`.
OSS broker publish/verify (separate demo): `CatalogServiceConsumerBrokerTests` + `VerifyCatalogApiProviderBrokerTests`.
Keep `CatalogServiceConsumerTests` as the simple inline-matcher example.

Shared library: `Catalog.ContractTests.Common` centralises glossary, pact paths, broker settings,
HTTP defaults, and request/response helpers (`WithCatalogJsonGet` / `WithCatalogJsonResponse`).
Routes stay in production `CatalogApiRoutes` (WebAppComponents); helpers compose on top of them.
`CatalogServiceConsumerSharedHelpersTests` demos the library; `CatalogServiceConsumerTests` stays the verbose inline example.

Messaging (`Webhooks.API` → `Catalog.API.Messaging`):

- `ProductPriceChangedIntegrationEvent` via `WithMessageInteractions` / `WithMessages`
- Note: provider verify uses a dummy `WithHttpEndpoint` first (PactNet 5.0.1 workaround for [pact-net#530](https://github.com/pact-foundation/pact-net/issues/530))
