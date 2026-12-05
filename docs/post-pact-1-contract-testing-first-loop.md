# Post 1 Draft — Contract Testing in .NET with Pact #1: Catch Breaking API Changes Before Staging

> **Status:** Draft for NashTech Blog  
> **Series:** Contract testing with Pact — Post 1 of 3 *(standalone series; not part of the fidelity-ladder articles)*  
> **Demo project:** [trainer1234/eShop-test](https://github.com/trainer1234/eShop-test) — `tests/Catalog.ContractTests`  
> **Related:** `docs/blog-pact-series-plan.md`, `docs/post-pact-2-matchers-helpers-messaging.md`, `docs/post-pact-3-oss-broker-and-ci.md`

---

## Metadata (for publication)

**Suggested title:** Contract Testing in .NET with Pact #1: Catch Breaking API Changes Before Staging

**Subtitle (optional):** Why Catalog can be “green” while WebApp breaks — and how consumer pacts plus provider verification catch it

**Meta description:** Learn contract testing in .NET with Pact and PactNet: consumer tests, provider verification, and a first HTTP pact on eShop Catalog before staging breaks.

**Tags:** Application Engineering, Quality Solutions, .NET, Contract Testing, Pact, Microservices

**Author:** Minh Kha Giai

**Estimated read time:** 12–15 minutes

**URL slug suggestion:** `contract-testing-in-net-with-pact-1-catch-breaking-api-changes-before-staging`

---

## Table of Contents

- [Post 1 Draft — Contract Testing in .NET with Pact #1: Catch Breaking API Changes Before Staging](#post-1-draft--contract-testing-in-net-with-pact-1-catch-breaking-api-changes-before-staging)
  - [Metadata (for publication)](#metadata-for-publication)
  - [Table of Contents](#table-of-contents)
  - [1. When green tests still break another team’s app](#1-when-green-tests-still-break-another-teams-app)
  - [2. What you will learn](#2-what-you-will-learn)
    - [Before you read — quick primer](#before-you-read--quick-primer)
  - [3. Integration tests vs contract tests](#3-integration-tests-vs-contract-tests)
  - [4. What is contract testing?](#4-what-is-contract-testing)
  - [5. What is Pact?](#5-what-is-pact)
  - [6. The Pact workflow](#6-the-pact-workflow)
    - [What does a pact file look like?](#what-does-a-pact-file-look-like)
  - [7. Pros, cons, and when to use](#7-pros-cons-and-when-to-use)
  - [8. Meet the demo: eShop-test](#8-meet-the-demo-eshop-test)
  - [9. In Action: your first HTTP consumer pact](#9-in-action-your-first-http-consumer-pact)
    - [Setup](#setup)
    - [One interaction](#one-interaction)
    - [Drive the real client](#drive-the-real-client)
  - [10. In Action: provider verification from a local file](#10-in-action-provider-verification-from-a-local-file)
  - [11. How this series will work](#11-how-this-series-will-work)
  - [12. Conclusion](#12-conclusion)
  - [13. References](#13-references)

---

## 1. When green tests still break another team’s app

What if every test in *your* service passes, CI is green, you merge… and two days later someone else’s app fails in staging on *your* JSON?

That is a different kind of bug from “our database query is wrong.” Your service still works — for itself. Another team already coded against a field name, a nested object, or a status code you treated as private detail. You renamed or dropped it because nothing *inside* your codebase used it anymore. Their client still did.

This shows up often between a **product API** and a **storefront** (or any caller). We will walk through it on a real codebase: **[eShop-test](https://github.com/trainer1234/eShop-test)**, a fork of Microsoft’s [eShop](https://github.com/dotnet/eShop) with contract tests added. In that repo, **Catalog.API** is the product API and **WebApp** is the storefront. Imagine Catalog ships a clean change — unit tests and API integration tests all pass — then WebApp breaks because a catalog item field was renamed, or `catalogBrand` disappeared from the payload. Catalog still returned *a* valid product. It no longer returned the shape WebApp deserializes.

The missing piece is not “more tests inside Catalog.” It is a shared agreement at the boundary: what callers depend on, and proof the API still honours it.

**Contract testing** is that agreement. With **Pact**, the caller (consumer) records the interactions it needs; the API (provider) **verifies** it can still satisfy them. Both sides matter — a saved pact file changes nothing until the provider replays it.

Over three posts we will build that loop in .NET with **PactNet**, on the eShop Catalog boundary: first a simple HTTP consumer + provider pair, then richer matchers and messaging, then an open-source Pact Broker in CI.

---

## 2. What you will learn

By the end of this article you will be able to:

1. Explain how contract tests differ from API integration tests.  
2. Describe Pact’s consumer → pact file → provider verify loop.  
3. Run a simple WebApp → Catalog.API HTTP consumer test and provider verification in the demo repo.

### Before you read — quick primer

| Term | Plain meaning |
|------|----------------|
| **Consumer** | The caller of an API or message (here: WebApp) |
| **Provider** | The service that responds (here: Catalog.API) |
| **Contract / pact** | A saved list of expected requests and responses |
| **Provider verification** | Replaying that list against the real Catalog API |
| **Pact / PactNet** | The framework (Pact) and its .NET library (PactNet) |

---

## 3. Integration tests vs contract tests

Before tools, align on the question each test type answers.

| Test type | Question it answers | Typical blind spot |
|-----------|---------------------|--------------------|
| **Unit test** | Does this class behave in isolation? | HTTP shapes, other services |
| **API integration test** | Does this API behave correctly when called over HTTP? | Whether existing callers still understand your responses |
| **Contract test (Pact)** | Do consumer expectations and provider behaviour still agree? | Deep business rules inside either side |
| **End-to-end test** | Does a full user journey work across UI and services? | Slow, brittle, expensive as the only safety net |

Integration tests and contract tests are **complements**, not substitutes:

- Integration tests raise **fidelity inside** a service (database, messaging infrastructure, orchestration).
- Contract tests protect the **boundary between** services — with work on **both** ends of that boundary.

You can have a beautifully tested Catalog and still break WebApp. Pact is how WebApp’s expectations become executable checks that **Catalog must pass** on verify.

---

## 4. What is contract testing?

**Contract testing** checks that two parties still agree on a shared interface — here, HTTP or messages — without running a full end-to-end system.

A **contract** is not a Word document. It is a precise description of interactions:

- HTTP method, path, query, headers  
- Expected status and response body shape  
- Or, for messaging, the payload a subscriber expects to deserialize  

Pact’s flavour is **consumer-driven**: the **caller** authors that description from real client code, then the **provider** runs verification against the real API. Authoring without verification is incomplete; verification without consumer intent invents a contract nobody uses.

| Approach | Who leads? | Both sides? | Risk |
|----------|------------|-------------|------|
| Provider-first OpenAPI | Provider publishes a large surface | Spec ± generated clients | Consumers couple to unused fields; specs drift from reality |
| Consumer-driven (Pact) | Consumers publish what they *use* | Consumer tests **and** provider verify | Provider must satisfy multiple pacts; unused surface can evolve |

OpenAPI remains valuable for documentation and codegen. Pact answers a narrower, sharper question: **compatibility with known consumers**, proven on the provider.

---

## 5. What is Pact?

**Pact** is one **popular** polyglot **contract testing** tool — not the only one. Teams also use options such as [Spring Cloud Contract](https://spring.io/projects/spring-cloud-contract) (JVM-centric), [Specmatic](https://specmatic.io/) / OpenAPI-driven contract checks, or schema-based suites that treat an API spec as the source of truth. The ideas in this series (consumer expectations, provider proof, sharing contracts) transfer; the demos use **Pact** because it is widely adopted for consumer-driven workflows and has a solid .NET client, **[PactNet](https://github.com/pact-foundation/pact-net)** (here: PactNet 5, specification v4).

At a high level with Pact:

1. **Consumer tests** run the real client (`CatalogService`) against a **mock provider** that Pact controls.  
2. When those tests pass, Pact writes (or updates) a **pact file** — JSON listing interactions.  
3. **Provider verification** replays those interactions against the **real** provider.  
4. Optionally a **Pact Broker** stores pacts and verification results across repos and pipelines (Post 3).

Important vocabulary:

| Term | Meaning |
|------|---------|
| **Interaction** | One request/response (or one expected message) |
| **Provider state** | Setup the provider must apply before an interaction (`Given(...)`) — like “seed item id 1” |
| **Matchers** | Flexible body/header matching so contracts are not brittle snapshots (Post 2) |

Pact does **not** prove your domain rules. It proves **the wire still looks like what the consumer coded against**.

---

## 6. The Pact workflow

Desktop readers can follow the sequence diagram. On mobile, many blog themes render Mermaid poorly — use the vertical image underneath as the readable version.

```mermaid
sequenceDiagram
    participant Cons as Consumer tests
    participant Mock as Pact mock provider
    participant File as Pact file / broker
    participant Prov as Provider verifier
    participant API as Real Catalog.API

    Cons->>Mock: HTTP via real CatalogService
    Mock-->>Cons: Stubbed response per interaction
    Cons->>File: Write interactions (on success)
    Prov->>File: Load pact
    Prov->>API: Replay requests
    API-->>Prov: Real responses
    Prov->>Prov: Compare to contract
```

![Pact workflow — vertical diagram for mobile](images/pact-workflow-mobile.svg)

*Same flow as the sequence diagram: consumer tests talk to a mock, write a pact file (or publish to a broker), then the provider verifier replays that contract against real Catalog.API. PNG fallback: [`images/pact-workflow-mobile.jpg`](images/pact-workflow-mobile.jpg).*

**Local loop (this post):**

1. Run consumer tests → write `pacts/WebApp-Catalog.API.json`.  
2. Run provider verification → host Catalog and replay that file.  

**Pact file naming (convention):** Pact writes  
`{consumer-name}-{provider-name}.json`  
using the names you pass to `Pact.V4(...)`. Here that is `WebApp` + `Catalog.API` → `WebApp-Catalog.API.json`. Keep those names stable — they identify the contract in brokers, reports, and `can-i-deploy`. HTTP and messaging pairs often use **different** name pairs (for example `Webhooks.API` / `Catalog.API.Messaging`) so the files (and broker entries) stay separate.

**In the real world:** that JSON is usually a **CI artifact**, not something teams rely on committing forever. Consumer pipelines **publish** it to a Pact Broker; provider pipelines **fetch** it from there. A repo-local `pacts/` folder is fine for learning and demos (as in this post); sharing via git does not scale once consumer and provider live on different repos or release trains (Post 3).

**Team loop (Post 3):**

1. Consumer CI publishes the pact to a broker.  
2. Provider CI fetches relevant pacts and verifies.  
3. Optionally gate deploys with `can-i-deploy`.

### What does a pact file look like?

After a consumer test passes, Pact writes JSON. Here is a **simplified** shape of one HTTP interaction (real files also include matcher metadata and metadata blocks — see `tests/Catalog.ContractTests/pacts/` in the demo):

```json
{
  "consumer": { "name": "WebApp" },
  "provider": { "name": "Catalog.API" },
  "interactions": [
    {
      "description": "a request for catalog item 1",
      "providerStates": [
        {
          "name": "catalog item exists",
          "params": { "id": "1" }
        }
      ],
      "request": {
        "method": "GET",
        "path": "/api/catalog/items/1",
        "query": { "api-version": ["2.0"] },
        "headers": { "Accept": ["application/json"] }
      },
      "response": {
        "status": 200,
        "headers": {
          "Content-Type": ["application/json; charset=utf-8"]
        },
        "body": {
          "id": 1,
          "name": ".NET Bot Black Hoodie",
          "price": 19.5,
          "catalogBrandId": 1,
          "catalogTypeId": 1,
          "catalogBrand": { "id": 1, "brand": ".NET" },
          "catalogType": { "id": 1, "type": "T-Shirt" }
        }
      }
    }
  ]
}
```

Read it as: *WebApp expects this GET; Catalog must be able to answer like this when state `catalog item exists` is set up.* The provider verifier loads that file and checks the real API.

---

## 7. Pros, cons, and when to use

**Pros**

- Catches breaking API or message changes before they hit shared environments  
- Documents what callers *actually* use, not the whole provider surface  
- Works across languages, teams, and repositories  
- Separates “this service works in isolation” from “callers can still talk to it”

**Cons**

- Extra suite to maintain (states, names, versions, pipelines)  
- Weak contracts (too strict or too loose) give false confidence or noisy failures  
- Sharing pact files only through git does not scale well  
- Provider teams must implement and keep provider states honest

**Use when**

- More than one consumer depends on the same HTTP or message API  
- Provider and consumers can deploy on different schedules  
- You need a fast compatibility signal without a full end-to-end stack

**Skip when**

- Caller and API always ship together as one release unit  
- You fully control every consumer and update them in the same change  
- You are looking for a replacement for domain or integration tests rather than a complement

---

## 8. Meet the demo: eShop-test

**[eShop](https://github.com/dotnet/eShop)** is Microsoft’s reference .NET microservices shop. Our code lives in the fork **[trainer1234/eShop-test](https://github.com/trainer1234/eShop-test)**, which adds contract tests for the Catalog boundary.

You do not need the whole solution map — only these pieces:

| Piece | Role in this series |
|-------|---------------------|
| **WebApp / `CatalogService`** | HTTP **consumer** of Catalog.API (the storefront client) |
| **Catalog.API** | HTTP (and later messaging) **provider** |
| **`tests/Catalog.ContractTests`** | Consumer + provider Pact tests |

For this article, focus on one file pair:

- Consumer: `CatalogServiceConsumerTests` (verbose, easy to read)  
- Provider: `VerifyCatalogApiProviderTests`  

The snippets below keep paths and names **hard-coded** so nothing is hidden behind helpers. The repo may already share route constants — treat that as an optional cleanup (Post 2), not a requirement for understanding Pact.

Run the contract project (broker demos skip if Docker broker is down — you do not need them yet):

```bash
dotnet test tests/Catalog.ContractTests/Catalog.ContractTests.csproj
```

---

## 9. In Action: your first HTTP consumer pact

### Setup

Keep the first example **fully explicit** — hard-coded consumer/provider names and pact folder. Shared helpers come in Post 2 once the ideas are clear.

```csharp
var config = new PactConfig
{
    PactDir = @"..\..\..\pacts", // next to the test project in the demo
    LogLevel = PactLogLevel.Information
};

var pact = Pact
    .V4("WebApp", "Catalog.API", config)
    .WithHttpInteractions();
```

### One interaction

This block is the “menu item”: the request WebApp will send, and the response shape it needs. Paths, query strings, and headers are written out on purpose.

```csharp
pact
    .UponReceiving("a request for catalog item 1")
    .Given("catalog item exists", new Dictionary<string, string> { ["id"] = "1" })
    .WithRequest(HttpMethod.Get, "/api/catalog/items/1")
    .WithQuery("api-version", "2.0")
    .WithHeader("Accept", "application/json")
    .WillRespond()
    .WithStatus(HttpStatusCode.OK)
    .WithHeader("Content-Type", "application/json; charset=utf-8")
    .WithJsonBody(new
    {
        id = Match.Integer(1),
        name = Match.Type(".NET Bot Black Hoodie"),
        description = Match.Type("A hoodie featuring the .NET Bot"),
        price = Match.Decimal(19.5m),
        catalogBrandId = Match.Integer(1),
        catalogTypeId = Match.Integer(1),
        catalogBrand = new { id = Match.Integer(1), brand = Match.Type(".NET") },
        catalogType = new { id = Match.Integer(1), type = Match.Type("T-Shirt") }
    });
```

`Given(...)` is the **provider state** — a setup label the provider must understand later (seed item `1`).  
`Match.Type` / `Match.Integer` / `Match.Decimal` are light **matchers**: “same shape,” not “this hoodie name forever.” Post 2 goes deeper; for now, know they keep the first pact from being a fragile screenshot of JSON.

### Drive the real client

`VerifyAsync` starts Pact’s mock server, runs your client, and saves the interaction when assertions pass:

```csharp
await pact.VerifyAsync(async ctx =>
{
    var catalog = CreateCatalogService(ctx.MockServerUri);
    var item = await catalog.GetCatalogItem(1);

    Assert.NotNull(item);
    Assert.Equal(1, item.Id);
    Assert.Equal(".NET Bot Black Hoodie", item.Name);
});
```

`CreateCatalogService` is a small test helper that builds an `HttpClient` pointed at the mock server (same idea as WebApp’s client). The important part for this post: the **pact interaction itself** stays hard-coded and readable.

---

## 10. In Action: provider verification from a local file

Consumer tests alone only prove “WebApp works against a stub.” **Provider verification** closes the loop: replay the saved conversation against the real Catalog API.

The demo hosts Catalog’s HTTP endpoints with an in-memory repository and a `/provider-states` endpoint (the verifier asks Catalog to apply each `Given(...)` before a request — think “run this test setup on the API”).

```csharp
var pactFile = new FileInfo(@"..\..\..\pacts\WebApp-Catalog.API.json");

verifier
    .WithHttpEndpoint(_host.ServerUri)
    .WithFileSource(pactFile)
    .WithProviderStateUrl(new Uri(_host.ServerUri, "/provider-states"))
    .Verify();
```

If Catalog no longer returns `catalogBrand.brand` as a string, verification fails — even if Catalog’s functional tests still pass.

**Ordering tip:** consumer tests write the file; provider tests read it. The demo assembly disables parallelization and prefixes provider classes with `Verify` so they sort after `Consumer*` when run together.

**Demo-only:** committing `pacts/*.json` makes provider verify convenient in a fresh clone. In multi-repo life you will publish to a broker instead (Post 3).

---

## 11. How this series will work

| Post | What you will learn |
|------|---------------------|
| **1 (this article)** | Dilemma, contract testing, Pact workflow, first HTTP **consumer + provider** loop |
| **2** | Matchers, richer states, shared helpers / DTO hybrid, then message contracts |
| **3** | Open-source Pact Broker, publish/verify, GitHub Actions |

You can finish Post 1 without Docker. Posts 2–3 stay on the same Catalog boundary and deepen the same project.

---

## 12. Conclusion

Staging breaks between “green” services are often **contract** failures, not missing unit tests.

- **Integration tests** ask whether a service works with its own stack.  
- **Contract tests** ask whether callers and providers still agree at the boundary.  
- A tool like **Pact** records that agreement from the **consumer** and **verifies** it on the **provider** — both sides are required.

If you take one idea from this post, make it this: compatibility is a shared responsibility. Consumers should state what they depend on; providers should prove they still honour it — before that drift shows up in a shared environment.

Next, we go deeper on writing contracts that fail for the right reasons: **matchers**, **shared helpers**, and **message** interactions — still without needing a broker.

---

## 13. References

**This series**

- Part 1 — Catch breaking API changes before staging — this article  
- [Part 2 — Matchers, Shared Helpers, and Message Contracts](post-pact-2-matchers-helpers-messaging.md)  
- [Part 3 — Open-Source Pact Broker and CI](post-pact-3-oss-broker-and-ci.md)  

**Demo (illustration)**

- [trainer1234/eShop-test](https://github.com/trainer1234/eShop-test)  
- `tests/Catalog.ContractTests/Consumer/CatalogServiceConsumerTests.cs`  
- `tests/Catalog.ContractTests/Provider/VerifyCatalogApiProviderTests.cs`  

**Pact**

- [Pact documentation](https://docs.pact.io/)  
- [How Pact works](https://docs.pact.io/getting_started/how_pact_works)  
- [PactNet](https://github.com/pact-foundation/pact-net)  
- [Spring Cloud Contract](https://spring.io/projects/spring-cloud-contract) — alternative (JVM)  
- [Specmatic](https://specmatic.io/) — OpenAPI-oriented contract testing alternative  

