# Post 3 Draft — Contract Testing in .NET with Pact #3: Open-Source Pact Broker and CI

> **Status:** Draft for NashTech Blog  
> **Series:** Contract testing with Pact — Post 3 of 3 *(standalone series)*  
> **Demo project:** [trainer1234/eShop-test](https://github.com/trainer1234/eShop-test) — `tests/Catalog.ContractTests`  
> **Related:** `docs/post-pact-1-contract-testing-first-loop.md`, `docs/post-pact-2-matchers-helpers-messaging.md`

---

## Metadata (for publication)

**Suggested title:** Contract Testing in .NET with Pact #3: Open-Source Pact Broker and CI

**Subtitle (optional):** Stop sharing pacts via git — publish, verify, and run the broker where your pipeline already is

**Meta description:** Share Pact contracts with an open-source Pact Broker in .NET: consumer publish, provider verification, can-i-deploy, and CI that starts the broker.

**Tags:** Application Engineering, Quality Solutions, .NET, Contract Testing, Pact, CI/CD, Pact Broker

**Author:** Minh Kha Giai

**Estimated read time:** 12–15 minutes

**URL slug suggestion:** `contract-testing-in-net-with-pact-3-open-source-pact-broker-and-ci`

---

## Table of Contents

- [Post 3 Draft — Contract Testing in .NET with Pact #3: Open-Source Pact Broker and CI](#post-3-draft--contract-testing-in-net-with-pact-3-open-source-pact-broker-and-ci)
  - [Metadata (for publication)](#metadata-for-publication)
  - [Table of Contents](#table-of-contents)
  - [1. When a pact file is not enough](#1-when-a-pact-file-is-not-enough)
  - [2. What you will learn](#2-what-you-will-learn)
    - [Primer for this post](#primer-for-this-post)
  - [3. Contracts trapped in one repo](#3-contracts-trapped-in-one-repo)
  - [4. What is a Pact Broker?](#4-what-is-a-pact-broker)
    - [How the share path works](#how-the-share-path-works)
  - [5. Prefer an open-source broker over starting with PactFlow](#5-prefer-an-open-source-broker-over-starting-with-pactflow)
    - [Consumer-driven (OSS broker) vs bi-directional (PactFlow)](#consumer-driven-oss-broker-vs-bi-directional-pactflow)
    - [When to move to PactFlow](#when-to-move-to-pactflow)
  - [6. In Action: a local open-source broker](#6-in-action-a-local-open-source-broker)
    - [What the broker UI shows (local walkthrough)](#what-the-broker-ui-shows-local-walkthrough)
    - [Pact detail](#pact-detail)
    - [The Matrix](#the-matrix)
    - [Switching consumer versions](#switching-consumer-versions)
    - [Consumer version in the HAL Browser](#consumer-version-in-the-hal-browser)
    - [Provider version in the HAL Browser](#provider-version-in-the-hal-browser)
    - [When verification fails](#when-verification-fails)
  - [7. In Action: consumer publishes](#7-in-action-consumer-publishes)
  - [8. In Action: provider verifies from the broker](#8-in-action-provider-verifies-from-the-broker)
  - [9. CI: start the broker in the pipeline](#9-ci-start-the-broker-in-the-pipeline)
    - [Docker Compose (demo)](#docker-compose-demo)
    - [Pipeline example (GitHub Actions)](#pipeline-example-github-actions)
  - [10. What still sits on the roadmap](#10-what-still-sits-on-the-roadmap)
    - [Beyond the local compose stack](#beyond-the-local-compose-stack)
  - [11. Series wrap-up](#11-series-wrap-up)
  - [12. References](#12-references)

---

## 1. When a pact file is not enough

What if consumer and provider no longer live in the same repository — or even the same release train?

[Part 1](post-pact-1-contract-testing-first-loop.md) and [Part 2](post-pact-2-matchers-helpers-messaging.md) built contract testing on both sides: consumers record expectations, providers verify them, and you can harden contracts with matchers, helpers, and messages. A local `{consumer}-{provider}.json` file is enough to **learn**. It is a weak long-term way for independent teams to **share** truth.

This article is about the usual real-world share path: a **Pact Broker** — preferably the **open-source** one — plus CI that actually runs it.

**Quick recap if you are jumping in:**

1. Contract testing needs **both** consumer and provider.  
2. Pact is one popular tool; the pact JSON is normally a **CI artifact**, not forever-git source of truth.  
3. Examples use **[eShop-test](https://github.com/trainer1234/eShop-test)** (fork of Microsoft’s eShop). The broker pattern is the same elsewhere.

---

## 2. What you will learn

1. Why git-committed pact JSON does not scale.  
2. What a Pact Broker does (including `can-i-deploy`).  
3. How consumer **publish** and provider **verify** work through a broker.  
4. Why CI should start the broker instead of skipping those tests.

### Primer for this post

| Term | Plain meaning |
|------|----------------|
| **Pact Broker** | A server that stores pacts and verification results |
| **Publish** | Consumer CI uploads a pact after consumer tests pass |
| **Fetch / verify** | Provider CI downloads pacts and replays them against the real API |
| **`can-i-deploy`** | “Given who already verified whom, is it safe to ship this version?” |
| **Open-source Pact Broker** | Self-hosted broker (`pactfoundation/pact-broker` + Postgres). Free; you operate it. |
| **PactFlow** | Optional commercial/managed broker — not required for the core workflow |

---

## 3. Contracts trapped in one repo

A committed pact file works when:

- Consumer and provider live in one repository  
- Someone always runs consumer tests before provider verify  
- You accept **merge noise** on generated JSON — every small matcher, field, or interaction tweak rewrites `pacts/*.json`, so PRs fill up with machine-generated diffs that reviewers rarely understand and that often collide when two branches regenerate the same file  

It breaks down when:

- Services sit in separate repos or release on different clocks  
- You need history, branches, and verification results  
- You want a release gate based on “who verified whom”

Contract testing still has **two sides**. The broker is how those sides meet without emailing JSON around.

---

## 4. What is a Pact Broker?

A **Pact Broker** is collaboration infrastructure for contracts:

| Capability | Why it matters |
|------------|----------------|
| **Publish** consumer pacts | Consumer CI uploads after green consumer tests |
| **Fetch** for provider verify | Provider CI pulls the pacts it must honour |
| **Store verification results** | See which provider version satisfied which consumer version |
| **Branch / tag selectors** | Verify the right contract for `main` vs a feature branch |
| **`can-i-deploy`** | Gate releases on the known verification matrix |

### How the share path works

Desktop readers can use the flowchart. On mobile, many themes render Mermaid poorly — use the vertical image underneath.

```mermaid
flowchart LR
    subgraph Consumer pipeline
      CT[Consumer contract tests]
      PUB[Publish pact]
      CT --> PUB
    end
    subgraph Broker
      PB[(Pact Broker)]
    end
    subgraph Provider pipeline
      FET[Fetch pacts]
      PV[Provider verification]
      FET --> PV
    end
    PUB -->|publish| PB
    FET -->|fetch| PB
    PV -->|verification results| PB
```

![Sharing contracts via a Pact Broker — vertical diagram for mobile](images/pact-broker-flow-mobile.svg)

How to read the flow:

1. On the **consumer** side, contract tests record what the caller needs, then the pipeline **publishes** that pact to the broker (with a consumer version and branch).  
2. The **broker** stores the pact — it does not run the API; it is the shared shelf both teams use.  
3. On the **provider** side, CI **fetches** the relevant pacts from the broker (by latest, branch, or consumer selectors), runs **provider verification** against the real service, and **publishes verification results** back to the broker.  

Both pipelines point at the broker: publish in, fetch out, results back. That matrix is what later steps like `can-i-deploy` ask.

Local files remain useful for tutorials. The broker is the real **share path**.

---

## 5. Prefer an open-source broker over starting with PactFlow

| Option | Role |
|--------|------|
| **[Open-source Pact Broker](https://github.com/pact-foundation/pact_broker)** | Self-host (`pactfoundation/pact-broker` + PostgreSQL). Free; you own ops. **Consumer-driven** publish / verify / `can-i-deploy`. |
| **[PactFlow](https://pactflow.io/)** | Commercial/managed fork — stronger UI, SSO, teams, and **bi-directional** contract checks (consumer pacts + provider specs). Optional later; not required for the core workflow. |

Start with the **open-source** broker unless your organisation already wants a managed product. Contract testing does not require PactFlow.

### Consumer-driven (OSS broker) vs bi-directional (PactFlow)

Post 1 listed three flavours: provider-driven, consumer-driven, and bi-directional. The **broker product** you choose sits on top of that choice.

| | **Open-source Pact Broker** (this post) | **PactFlow** |
|--|------------------------------------------|--------------|
| **Contract style** | **Consumer-driven** | **Bi-directional** (and still supports consumer-driven) |
| **What is published** | Consumer pacts (what callers need) + provider verification results | Consumer pacts **and** a provider contract (for example an OpenAPI / provider spec) |
| **How compatibility is judged** | Provider **replays** each consumer pact against the real API | Consumer expectations are also **cross-checked** against the provider’s own published shape — both directions must agree |
| **Who leads day to day** | Callers author; providers prove | Both sides bring an artefact; the platform compares them |
| **Ops** | You host Postgres + the broker image | Managed product (SSO, teams, richer UI, extras) |

In plain terms:

- With the **OSS broker**, WebApp still writes the pact and Catalog still verifies it. The broker’s job is to **store and share** that consumer-driven loop across pipelines (`can-i-deploy` reads the verification matrix). That is the same CDC idea as Posts 1–2 — only the share path changed from a local JSON file to a server.  
- With **PactFlow bi-directional**, you keep consumer pacts, but you can also publish a **provider-owned** contract (often from OpenAPI). The platform checks “does this consumer expect something the provider never promised?” and “does the provider still cover what consumers need?” without only relying on a live replay for that comparison. Useful when many teams already live on schemas *and* pacts.

This demo stays on the **OSS consumer-driven** path on purpose: publish → verify → results on a self-hosted broker. You learn the shared shelf without buying a product. Bi-directional is an upgrade path when your org already owns provider specs and wants that second check — not a prerequisite for the loops in this series.

### When to move to PactFlow

Stay on OSS while publish / verify / `can-i-deploy` work and your team can run Postgres + the broker image. Consider **PactFlow** when the pain is no longer “we need a broker,” but “we need to operate contracts at org scale” — including when you want **bi-directional** checks against a provider spec, not only consumer-driven verify:

| Signal | Why PactFlow may help |
|--------|------------------------|
| **No one wants to own broker ops** | Backups, upgrades, TLS, multi-env high availability (HA) become someone’s day job |
| **Many teams, shared auth** | SSO, roles, and audit trails matter more than a single compose stack |
| **You need a clearer product UI** | Non-specialists need to browse pacts, failures, and deployment status without learning the OSS UI |
| **You want managed extras** | Features and support that sit on top of the broker (check current PactFlow docs — they change over time) |
| **You need bi-directional checks** | Consumer pacts alone are not enough — you also want provider OpenAPI (or similar) compared in the platform |

Moving later is fine: consumer publish and provider verify still talk to a broker URL; you mainly change hosting, auth, how people explore results, and whether you add bi-directional artefacts. Do not wait for PactFlow before learning the consumer-driven loop in this post.

---

## 6. In Action: a local open-source broker

Illustration from [eShop-test](https://github.com/trainer1234/eShop-test):

| Asset | Purpose |
|-------|---------|
| `tests/Catalog.ContractTests/broker/docker-compose.yml` | Postgres + open-source Pact Broker on `:9292` |
| `broker/README.md` | Start / stop / env vars |
| `CatalogServiceConsumerBrokerTests` | Generate a small pact **and publish** |
| `VerifyCatalogApiProviderBrokerTests` | **Provider** verify via `WithPactBrokerSource` |
| `PactBrokerSettings` | URI, versions, branch, auth hooks, publish helper |

```bash
docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml up -d
# UI: http://localhost:9292
# Heartbeat: /diagnostic/status/heartbeat
```

<!-- TODO: replace with your local Docker Desktop / compose screenshot -->
![Docker Compose: Postgres + open-source Pact Broker](images/pact-broker/00-docker-compose-up.png)

Compose brings up two containers: **Postgres** (broker database) and **`pactfoundation/pact-broker`** on port `9292`. Broker-specific tests **skip** when the heartbeat is down, so file-based demos still run without Docker. CI should do the opposite: **start** the broker so publish/verify execute for real.

### What the broker UI shows (local walkthrough)

Open `http://localhost:9292`. The home page lists **integrations** (consumer ↔ provider pairs). After our broker tests run you should see **WebApp → Catalog.API** alongside any sample data the broker image may ship with.

![Pact Broker home — published integrations](images/pact-broker/01-pacts-index.png)

Then run the broker tests:

```bash
dotnet test tests/Catalog.ContractTests/Catalog.ContractTests.csproj -- --filter-class "*BrokerTests"
```

That runs two tests: consumer **generate + publish**, then provider **verify from the broker** and publish results. Refresh the UI and walk the screens below.

### Pact detail

Open the document icon for WebApp / Catalog.API. You see the interaction description, provider state, and a green **verified** badge once provider verify has run. Version labels come from `PACT_BROKER_CONSUMER_VERSION` / `PACT_BROKER_PROVIDER_VERSION` (defaults: `demo`).

![Pact detail for WebApp version demo — verified](images/pact-broker/03b-pact-detail-demo.png)

### The Matrix

Open the grid icon. Rows show which **consumer version** was verified against which **provider version**, with branches (for example `main` vs `feature/demo`). Green **Pact verified** cells mean that pair succeeded.

![Matrix — consumer/provider versions and branches](images/pact-broker/02-matrix-versions.png)

### Switching consumer versions

On The Matrix, change the consumer selector from **All versions** to **Version number…**, enter `demo`, and submit. The table narrows to that consumer version only (still showing which provider versions verified it). Publish again with another version (for example `PACT_BROKER_CONSUMER_VERSION=demo-v2`) and you get a second pact page / more matrix rows — same contract shape, different version labels.

![Matrix filtered to consumer version demo](images/pact-broker/05-matrix-filtered-demo.png)

![Same pact for WebApp version demo-v2](images/pact-broker/03-pact-detail-demo-v2.png)

### Consumer version in the HAL Browser

Click a **Consumer Version** cell (for example `demo-v2`). The OSS UI opens the **HAL Browser** on `/pacticipants/WebApp/versions/demo-v2`. That is the machine-readable resource for that consumer build, not the pretty pact HTML page.

What you typically see:

| Area | Content |
|------|---------|
| **Properties** | `number` (version label), `createdAt` / `updatedAt` |
| **Embedded** | `branchVersions` (here `feature/demo`), tags if any |
| **Links** | `pb:pacticipant` → WebApp; `pb:pact-versions` → the published pact(s) for this version; latest verification results; tag / record-deployment / record-release hooks |

Follow `pb:pact-versions` to jump to the pact JSON (or the HTML pact page from there).

![HAL Browser — consumer version WebApp / demo-v2](images/pact-broker/06-hal-consumer-version.png)

### Provider version in the HAL Browser

Click a **Provider Version** cell (for example Catalog.API `demo-v2`). Same HAL Browser shape on `/pacticipants/Catalog.API/versions/demo-v2`: properties, branch, tags, deployment links.

Difference that matters: a **provider** version usually has **empty** `pb:pact-versions` — consumers publish pacts; providers publish **verification results**. From here you still see which branch this provider build belongs to and can record deployments when you use environments.

![HAL Browser — provider version Catalog.API / demo-v2](images/pact-broker/07-hal-provider-version.png)

### When verification fails

If the provider cannot honour a published pact, verify fails and the broker records that result. The UI marks the pact and the matching Matrix row as failed (you can drill into the verification result for the mismatch). That is the point: incompatible versions show up before you promote a build.

![Pact detail after a failed verification](images/pact-broker/09-pact-detail-failed.png)

![Matrix after a failed verification](images/pact-broker/10-matrix-failed-verification.png)

---

## 7. In Action: consumer publishes

After consumer contract tests pass, **upload** the pact so providers can find it.

Typical steps (as in the demo):

1. Write interactions (often to an isolated folder so local file demos do not collide).  
2. Run the real client against the Pact mock as usual.  
3. **Publish** the pact JSON to the broker (demo uses an HTTP helper; many teams use `pact-broker publish`).  
4. Record consumer **version** and **branch** (for example commit SHA + `main` / `ci`).

Common env vars:

| Variable | Role |
|----------|------|
| `PACT_BROKER_BASE_URI` | Broker URL |
| `PACT_BROKER_CONSUMER_VERSION` | Version label for the published pact |
| `PACT_BROKER_BRANCH` | Branch used in selectors |
| Token / basic auth | Optional; use them outside throwaway local compose |

Publishing is only the **consumer half**. Without provider verification against that pact, you have unread expectations. In the UI that is the moment the home page gains (or refreshes) the WebApp → Catalog.API row and **Latest pact published** updates.

---

## 8. In Action: provider verifies from the broker

The provider **fetches** pacts from the broker (not from a committed file), replays them against the real API, and **publishes results** back.

In PactNet terms that means `WithPactBrokerSource` instead of `WithFileSource`, plus:

- Consumer version selectors (for example latest on a branch, filtered by consumer name)  
- `PublishResults` with a provider version / branch  

Provider states and the real API host stay the same as in file-based verify — only the **source of the contract** changes.

That is the full loop across machines: **consumer published**, **provider verified**, results visible in the broker (green **verified** on the pact page and in The Matrix).

---

## 9. CI: start the broker in the pipeline

Locally, broker tests skip when Docker is down so file-based demos still run. In CI, start the broker instead — publish and verify should pass or fail against a real instance.

### Docker Compose (demo)

The repo compose file is Postgres + the open-source broker image (no auth — demo only):

```yaml
# tests/Catalog.ContractTests/broker/docker-compose.yml (trimmed)
services:
  postgres:
    image: postgres:16-alpine
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      # …
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: password
      POSTGRES_DB: postgres

  pact-broker:
    image: pactfoundation/pact-broker:latest
    depends_on:
      postgres:
        condition: service_healthy
    ports:
      - "9292:9292"
    environment:
      PACT_BROKER_DATABASE_URL: postgres://postgres:password@postgres/postgres
      PACT_BROKER_PUBLIC_HEARTBEAT: "true"
      PACT_BROKER_BASE_URL: http://localhost:9292 http://pact-broker:9292
```

```bash
docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml up -d
# Heartbeat: http://localhost:9292/diagnostic/status/heartbeat
```

### Pipeline example (GitHub Actions)

eShop-test `pr-validation.yml` follows this shape:

1. Start compose  
2. Wait for the heartbeat  
3. Set `PACT_BROKER_*` (URI, versions from commit SHA, branch)  
4. Build and test  
5. Tear down compose (`if: always()`)

```yaml
# .github/workflows/pr-validation.yml (broker-related steps)
env:
  PACT_BROKER_BASE_URI: http://localhost:9292/
  PACT_BROKER_CONSUMER_VERSION: ${{ github.sha }}
  PACT_BROKER_PROVIDER_VERSION: ${{ github.sha }}
  PACT_BROKER_BRANCH: ci
steps:
  - name: Start OSS Pact Broker
    run: docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml up -d
  - name: Wait for Pact Broker heartbeat
    run: |
      for i in $(seq 1 60); do
        if curl -fsS http://localhost:9292/diagnostic/status/heartbeat >/dev/null; then
          echo "Pact Broker is ready"
          exit 0
        fi
        sleep 2
      done
      exit 1
  - name: Build
    run: dotnet build eShop.Web.slnf
  - name: Test
    run: dotnet test --solution eShop.Web.slnf --no-build --no-progress --output detailed
  - name: Stop OSS Pact Broker
    if: always()
    run: docker compose -f tests/Catalog.ContractTests/broker/docker-compose.yml down -v
```

File-based consumer/provider tests still run in the same suite. Broker publish/verify now hit a live broker on the runner.

---

## 10. What still sits on the roadmap

This demo is enough to learn publish, verify, and “start the broker in CI.”

### Beyond the local compose stack

A shared environment for many teams usually needs a few more steps:

- Publish with the official **`pact-broker` CLI** instead of an ad-hoc HTTP helper  
- Put **auth and secrets** on any broker that is not a throwaway compose stack  
- Gate releases with **`can-i-deploy`** so you ship only when the verification matrix says it is safe  
- Once consumer and provider live in separate repos, **split their pipelines** — each side publishes or verifies on its own schedule, still through the same broker

---

## 11. Series wrap-up

Across three posts, the knowledge path was:

| Post | Focus |
|------|--------|
| **1** | Why contract testing exists; consumer + provider loop; first HTTP pact |
| **2** | Matchers, states, helpers, DTO hybrids; message contracts when HTTP is not enough |
| **3** | Share contracts via an open-source broker; publish/verify; run the broker in CI |

Remember:

1. **Contract testing** always implies **both** parties.  
2. **Consumer-driven** means consumers author; providers still must verify.  
3. **Matchers and messaging** keep contracts honest as suites grow.  
4. An **open-source Pact Broker** is the practical share path — PactFlow is optional productization.  
5. **CI should run the broker**, not hope someone committed JSON.

If you take one idea from the series: compatibility is a **shared responsibility**, proven in automation before drift reaches a shared environment.

---

## 12. References

**This series**

- [Part 1 — Catch breaking API changes before staging](post-pact-1-contract-testing-first-loop.md)  
- [Part 2 — Matchers, helpers, and message contracts](post-pact-2-matchers-helpers-messaging.md)  
- Part 3 — Open-Source Pact Broker and CI — this article  

**Demo (illustration)**

- [trainer1234/eShop-test](https://github.com/trainer1234/eShop-test)  
- `tests/Catalog.ContractTests/broker/`  
- `CatalogServiceConsumerBrokerTests`, `VerifyCatalogApiProviderBrokerTests`  
- `PactBrokerSettings`, `.github/workflows/pr-validation.yml`  

**Pact**

- [Open-source Pact Broker](https://github.com/pact-foundation/pact_broker)  
- [Docker image docs](https://docs.pact.io/pact_broker/docker_images/pactfoundation)  
- [Publishing and retrieving pacts](https://docs.pact.io/pact_broker/publishing_and_retrieving_pacts)  
- [can-i-deploy](https://docs.pact.io/pact_broker/can_i_deploy)  
- [PactFlow](https://pactflow.io/) — optional commercial broker  
