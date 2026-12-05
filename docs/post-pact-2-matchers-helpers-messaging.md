# Post 2 Draft — Contract Testing in .NET with Pact #2: Matchers, Shared Helpers, and Message Contracts

> **Status:** Draft for NashTech Blog  
> **Series:** Contract testing with Pact — Post 2 of 3 *(standalone series)*  
> **Demo project:** [trainer1234/eShop-test](https://github.com/trainer1234/eShop-test) — `tests/Catalog.ContractTests`  
> **Related:** `docs/post-pact-1-contract-testing-first-loop.md`, `docs/post-pact-3-oss-broker-and-ci.md`

---

## Metadata (for publication)

**Suggested title:** Contract Testing in .NET with Pact #2: Matchers, Shared Helpers, and Message Contracts

**Subtitle (optional):** From brittle JSON snapshots to flexible HTTP contracts — then beyond HTTP into events

**Meta description:** Scale Pact contract tests in .NET with matchers, parameterized provider states, shared helpers, DTO hybrids, and message contracts for async boundaries.

**Tags:** Application Engineering, Quality Solutions, .NET, Contract Testing, Pact, Messaging

**Author:** Minh Kha Giai

**Estimated read time:** 14–17 minutes

**URL slug suggestion:** `contract-testing-in-net-with-pact-2-matchers-shared-helpers-and-message-contracts`

---

## Table of Contents

- [Post 2 Draft — Contract Testing in .NET with Pact #2: Matchers, Shared Helpers, and Message Contracts](#post-2-draft--contract-testing-in-net-with-pact-2-matchers-shared-helpers-and-message-contracts)
  - [Metadata (for publication)](#metadata-for-publication)
  - [Table of Contents](#table-of-contents)
  - [1. When the first pact is not enough](#1-when-the-first-pact-is-not-enough)
  - [2. What you will learn](#2-what-you-will-learn)
    - [Primer for this post](#primer-for-this-post)
  - [3. Brittle contracts](#3-brittle-contracts)
    - [Over-specify](#over-specify)
    - [Under-specify](#under-specify)
    - [Copy-paste drift](#copy-paste-drift)
    - [HTTP-only thinking](#http-only-thinking)
  - [4. Part A — Better HTTP contracts](#4-part-a--better-http-contracts)
  - [5. Matchers — flexible expectations](#5-matchers--flexible-expectations)
  - [6. Provider states that take parameters](#6-provider-states-that-take-parameters)
  - [7. Ways to write HTTP interactions](#7-ways-to-write-http-interactions)
  - [8. In Action: shared helpers and glossary](#8-in-action-shared-helpers-and-glossary)
    - [Why a glossary?](#why-a-glossary)
    - [Why request helpers?](#why-request-helpers)
  - [9. In Action: DTO + matcher hybrid](#9-in-action-dto--matcher-hybrid)
  - [10. Part B — Message contracts (advanced)](#10-part-b--message-contracts-advanced)
  - [11. In Action: a message pact](#11-in-action-a-message-pact)
  - [12. Choosing an approach](#12-choosing-an-approach)
  - [13. Conclusion](#13-conclusion)
  - [14. References](#14-references)

---

## 1. When the first pact is not enough

What happens after the first happy-path GET is green?

You add paging, 404s, filters, a second consumer, maybe an event. Suddenly contracts fail on harmless string changes — or they never fail when a field a caller needs disappears. Provider and consumer disagree on state names. HTTP stays green while a message payload silently breaks a subscriber.

[Part 1](post-pact-1-contract-testing-first-loop.md) covered the core loop: consumers record expectations, providers verify them, and a tool like **Pact** is one popular way to do that. A hard-coded HTTP example is the right place to **learn**. This article is about **scaling** that idea without brittle copy-paste.

**Quick recap if you are jumping in:**

1. **Contract testing** needs **both** sides — consumer expectations and provider proof.  
2. **Pact** (via **PactNet** in .NET) is one common tool among others.  
3. Code samples use **[eShop-test](https://github.com/trainer1234/eShop-test)** (a fork of Microsoft’s eShop with contract tests). The ideas apply beyond that repo.

---

## 2. What you will learn

| Half of this post | Focus |
|-------------------|--------|
| **Part A** | Matchers, parameterized provider states, shared helpers, DTO hybrids |
| **Part B** | Message contracts (optional advanced path) |

### Primer for this post

| Term | Plain meaning |
|------|----------------|
| **Matcher** | Compare by shape/type, not only exact text |
| **Provider state params** | Extra setup data, e.g. `id=1` in `Given(...)` |
| **Glossary** | Shared constants for state/interaction names (consumer + provider) |
| **Message pact** | A contract for an event payload, not an HTTP call |

---

## 3. Brittle contracts

Once teams write more than one interaction, four failure modes show up. Here is each mistake as a short **problem → solution** pair.

### Over-specify

**Problem:** The consumer freezes every field to exact values — even ones it only displays:

```csharp
.WithJsonBody(new
{
    id = 1,
    name = ".NET Bot Black Hoodie",   // marketing copy tomorrow
    price = 19.5m
})
```

Provider verify fails when Catalog renames the product or adjusts seed data. The consumer still deserializes fine; the pact was too strict.

**Solution:** Match on **shape** for fields you only read; keep exact values only when the client *branches* on them (section 5):

```csharp
.WithJsonBody(new
{
    id = Match.Integer(1),
    name = Match.Type("Example product name"),
    price = Match.Decimal(19.5m)
})
```

### Under-specify

**Problem:** The body is empty or so loose that almost anything “matches”:

```csharp
.WillRespond()
    .WithStatus(HttpStatusCode.OK);
// no WithJsonBody — or a body with zero required fields
```

Catalog can drop `price` or rename `catalogBrand`. Consumer tests still pass against the mock; provider verify never fails either. Staging still breaks.

**Solution:** Contract the fields the consumer **actually uses**. Prefer projecting a DTO through matchers (section 9) over an empty body or a full dump of unused properties.

### Copy-paste drift

**Problem:** Consumer and provider disagree on ceremony strings:

| Side | String used |
|------|-------------|
| Consumer | `.Given("catalog item exists", …)` |
| Provider states handler | `case "item exists":` |

Verify fails with a missing/unknown provider state — not because the API broke, but because the names drifted.

**Solution:** One shared glossary for state names, parameter keys, and `UponReceiving` descriptions (section 8). Both sides read the same constants.

### HTTP-only thinking

**Problem:** HTTP pacts for `GET /api/catalog/items/{id}` are green. Separately, Catalog publishes `ProductPriceChanged` and renames `newPrice` → `price`. Webhooks (or any subscriber) fail in staging; no HTTP contract caught it.

**Solution:** When events are part of the boundary, add a **message** pact with its own consumer/provider names (sections 10–11). Same rule as HTTP: consumer expectation + provider proof.

---

## 4. Part A — Better HTTP contracts

Sections 5–9 stay on **HTTP**: same consumer/provider loop as Part 1, better ways to write the contract. Examples below draw from eShop-test; the techniques are general.

---

## 5. Matchers — flexible expectations

Pact **matchers** tell the verifier *how* to compare, not only *which example* to show.

| Matcher | Use when |
|---------|----------|
| `Match.Type(example)` | Same JSON type (string/bool/…) as the example |
| `Match.Integer(example)` | Integer values |
| `Match.Decimal(example)` | Non-integer decimals |
| `Match.MinType(example, min)` | Arrays with at least `min` elements of a shape |
| `Match.Regex(example, pattern)` | Tokens, GUIDs, constrained strings |

```csharp
id = Match.Integer(1),
name = Match.Type("Example product name"),
price = Match.Decimal(19.5m),
```

**Rule of thumb:** match on shape for fields the consumer only deserializes; use exact values only when the consumer *branches* on them.

Prefer **projecting contracted fields** over matching an entire DTO graph — extra properties the caller never reads should not become provider obligations.

> **Demo detail:** In eShop-test, catalog seed prices are non-integers so `Match.Decimal` lines up with JSON numbers. That is a fixture concern, not core Pact theory.

---

## 6. Provider states that take parameters

`Given("resource exists")` is fine once. Real APIs need **parameterized states**:

```csharp
.Given("catalog item exists", new Dictionary<string, string> { ["id"] = "1" })
.Given("catalog items exist for brand", new Dictionary<string, string> { ["brandId"] = "1" })
.Given("catalog items exist for ids", new Dictionary<string, string> { ["ids"] = "1,2" })
```

On the provider, a `/provider-states` (or equivalent) endpoint reads those parameters and sets up data. Think of it as: “before this request, configure the API like this.”

That unlocks contracts for **404**, **empty lists**, **filters**, and **batch ids** without one global dataset.

---

## 7. Ways to write HTTP interactions

As suites grow, teams usually move through a few styles. eShop-test keeps them in **separate test classes** so you can compare:

| Approach | Idea | Example in the demo |
|----------|------|---------------------|
| **Verbose inline** | Hard-coded paths, headers, bodies — easiest to read | `CatalogServiceConsumerTests` |
| **Shared helpers + glossary** | Cut repeated headers/queries; align `Given` / `UponReceiving` names | `CatalogServiceConsumerSharedHelpersTests` |
| **DTO + matcher hybrid** | Example values from consumer DTOs; project only contracted fields | `CatalogServiceConsumerDtoMatcherTests` + `CatalogPactBodies` |

All still end in provider verification. Prefer clarity over cleverness: start verbose; add helpers when repetition hurts.

---

## 8. In Action: shared helpers and glossary

### Why a glossary?

`UponReceiving` and `Given` strings are shared ceremony between consumer and provider. Typos become runtime verify failures. A shared glossary (in eShop-test: `CatalogPactGlossary`) centralises state names, parameter keys, and interaction descriptions so both sides use the same vocabulary.

### Why request helpers?

Many APIs repeat the same version query and JSON headers on every call. Helpers encode that once:

```csharp
_pact
    .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogItem1SharedHelpers)
    .Given(
        CatalogPactGlossary.States.CatalogItemExists,
        new Dictionary<string, string> { [CatalogPactGlossary.StateParams.Id] = "1" })
    .WithCatalogJsonGet(CatalogApiRoutes.ItemByIdAbsolute(1))
    .WillRespond()
    .WithCatalogJsonResponse()
    .WithJsonBody(expected);
```

`WithCatalogJsonGet` is just the repeated request bits from Part 1 pulled into one method:

```csharp
// Before (every interaction)
.WithRequest(HttpMethod.Get, path)
.WithQuery("api-version", "1.0")
.WithHeader("Accept", "application/json")

// After
public static IRequestBuilderV4 WithCatalogJsonGet(
    this IRequestBuilderV4 builder, string absolutePath) =>
    builder
        .WithRequest(HttpMethod.Get, absolutePath)
        .WithQuery("api-version", "1.0")
        .WithHeader("Accept", "application/json");
```

Same idea for `WithCatalogJsonResponse` (status + `Content-Type`). Route strings stay in production client code (`CatalogApiRoutes`); the test helpers only wrap Pact fluent calls.

---

## 9. In Action: DTO + matcher hybrid

Hand-writing anonymous matcher objects duplicates your consumer model. A hybrid approach:

1. Build a realistic DTO example.  
2. Project **only contracted fields** through matchers (`Like(item)` → `Match.*`).  
3. Use that object as `WithJsonBody`.

`ExampleItem` and `Like` are two small helpers: one builds a consumer DTO, the other projects it to matchers.

```csharp
// ExampleItem — realistic CatalogItem (values the mock will return as examples)
CatalogItem ExampleItem() => new(
    Id: 1,
    Name: ".NET Bot Black Hoodie",
    Price: 19.5m,
    /* …description, brand, type… */);

// Like — same fields, wrapped in Match.* (skip PictureUrl if the consumer never reads it)
object Like(CatalogItem item) => new
{
    id = Match.Integer(item.Id),
    name = Match.Type(item.Name),
    price = Match.Decimal(item.Price),
    // …same projection for the other contracted fields…
};

// Usage
var example = CatalogPactBodies.ExampleItem();
var expected = CatalogPactBodies.Like(example);
.WithJsonBody(expected);
```

Without that, every interaction retypes the anonymous `Match.*` object by hand.

In the interaction:

```csharp
_pact
    .UponReceiving(CatalogPactGlossary.Interactions.GetCatalogItem1SharedHelpersAndDtoMatchers)
    .Given(
        CatalogPactGlossary.States.CatalogItemExists,
        new Dictionary<string, string> { [CatalogPactGlossary.StateParams.Id] = example.Id.ToString() })
    .WithCatalogJsonGet(CatalogApiRoutes.ItemByIdAbsolute(example.Id))
    .WillRespond()
    .WithCatalogJsonResponse()
    .WithJsonBody(expected);
```

Combining helpers + DTO matchers is often the sweet spot for day-to-day additions once the team knows Pact basics.

If you only needed better HTTP contracts, you can stop here and skim Part B later.

---

## 10. Part B — Message contracts (advanced)

HTTP is not the only boundary. Services often **publish events** that subscribers deserialize. Rename a field on that payload and every HTTP pact can stay green while the subscriber breaks in staging — the same “green for us, broken for them” problem, just async.

The general fix is the same loop as HTTP: the **subscriber** states the message shape it needs; the **publisher** verifies it still produces it. Pact calls these **message interactions**. Use a **separate** consumer/provider name pair from your HTTP pacts so the contracts stay distinct — for example in eShop-test: `Webhooks.API` → `Catalog.API.Messaging` vs `WebApp` → `Catalog.API`.

---

## 11. In Action: a message pact

```csharp
_messagePact
    // Description label — same role as UponReceiving for HTTP.
    // Glossary value is just the string "a product price changed event".
    .ExpectsToReceive(CatalogPactGlossary.Messages.ProductPriceChanged)
    .WithMetadata("contentType", "application/json")
    .WithJsonContent(new
    {
        productId = Match.Integer(1),
        newPrice = Match.Decimal(24.99m),
        oldPrice = Match.Decimal(19.50m),
        id = Match.Regex(
            "11111111-1111-1111-1111-111111111111",
            "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$"),
        creationDate = Match.Type("2026-01-15T10:00:00Z")
    })
    .Verify<ProductPriceChangedIntegrationEvent>(message =>
    {
        Assert.Equal(1, message.ProductId);
    });
```

The provider must register a scenario under **that same description** and return a real event instance. If the strings drift, verification fails the same way mismatched `Given` / `UponReceiving` names fail for HTTP.

> **Demo detail:** PactNet 5.0.1 currently needs a dummy HTTP endpoint before message verification ([pact-net#530](https://github.com/pact-foundation/pact-net/issues/530)). That is a library workaround, not part of the messaging *concept*.

---

## 12. Choosing an approach

| Goal | Start here |
|------|------------|
| Learn or teach the basics | Verbose, hard-coded interactions |
| Cut repetition across many HTTP calls | Shared helpers + glossary |
| Keep bodies aligned with client DTOs | DTO example → matcher projection |
| Protect event subscribers | Message interactions with separate pacticipant names |

Do not force every interaction through the most abstract helper on day one. Grow ceremony with team size and interaction count.

---

## 13. Conclusion

After the first pact, the work is **designing contracts that fail for the right reasons**:

- **Matchers** express shape without freezing every string.  
- **Parameterized states** cover missing resources, filters, and batches.  
- **Shared vocabulary and helpers** keep consumer and provider aligned as suites grow.  
- **DTO hybrids** reduce drift between client models and pact bodies.  
- **Message pacts** (when you need them) protect async boundaries HTTP tests never see.

None of that replaces domain or integration tests. It sharpens the compatibility signal between callers and providers.

If you take one idea from this post, make it this: start simple, then tighten only where the suite hurts. Use matchers when exact values shout false alarms, share names and helpers when copy-paste drifts, and apply the same consumer/provider loop to events when HTTP alone cannot protect a subscriber.

Next, we leave repo-local pact files as the long-term share path and look at an **open-source Pact Broker**, publish/verify across pipelines, and CI that actually runs the broker.

---

## 14. References

**This series**

- [Part 1 — Catch breaking API changes before staging](post-pact-1-contract-testing-first-loop.md)  
- Part 2 — Matchers, Shared Helpers, and Message Contracts — this article  
- [Part 3 — Open-Source Pact Broker and CI](post-pact-3-oss-broker-and-ci.md)  

**Demo (illustration)**

- [trainer1234/eShop-test](https://github.com/trainer1234/eShop-test)  
- `CatalogServiceConsumerSharedHelpersTests`, `CatalogServiceConsumerDtoMatcherTests`, `CatalogPactBodies`  
- `ProductPriceChangedMessageConsumerTests`, `VerifyCatalogMessagingProviderTests`  
- `tests/Catalog.ContractTests.Common`  

**Pact**

- [Matchers](https://docs.pact.io/getting_started/matching)  
- [Message pact](https://docs.pact.io/getting_started/messaging)  
- [pact-net#530](https://github.com/pact-foundation/pact-net/issues/530)  
