# Blog Series Plan — Contract Testing with Pact in .NET

> Standalone series (not part of the fidelity-ladder posts).  
> Demo: [trainer1234/eShop-test](https://github.com/trainer1234/eShop-test) → `tests/Catalog.ContractTests`.

---

## Positioning

**Theme:** **Contract testing** on both sides of the boundary — **consumers** record expectations, **providers** verify they still honour them — using **Pact** (PactNet 5). From a first HTTP pact through matchers/messaging to an **open-source Pact Broker** in CI.

**Consumer-driven** describes *who authors* the contract (the caller). The series still covers the full loop: consumer tests **and** provider verification (HTTP + messaging).

**Different from the fidelity-ladder series:** that series asks *how realistic is this API’s dependencies?* This series asks *do consumer and provider still agree on the wire (and on events)?*

---

## House style (match published NashTech posts)

1. Question-led hook / dilemma first (natural, not abrupt)  
2. “You will learn” + short primer for new readers  
3. Concepts / knowledge **before** the demo repo is the star  
4. Workflow diagram + **mobile-friendly** vertical image where Mermaid may fail  
5. eShop-test as **illustration** (fork of Microsoft eShop), not the only possible world  
6. In Action with real code — Post 1 stays **hard-coded**; helpers/matchers later  
7. Pros / cons / when-to-use where they teach a decision  
8. Knowledge-first conclusion (“if you take one idea…”) + forward link  
9. References + meta description for SEO  
10. No stretched analogies; prefer plain API / team language  

---

## The series (3 posts)

| Post | Draft | Focus |
|------|-------|--------|
| **1** | `docs/post-pact-1-contract-testing-first-loop.md` | Problem, contract testing + CDC, Pact workflow, eShop primer, simple HTTP **consumer** + file-based **provider** verify |
| **2** | `docs/post-pact-2-matchers-helpers-messaging.md` | Matchers, provider states, shared helpers/DTO hybrid; messaging as advanced second act |
| **3** | `docs/post-pact-3-oss-broker-and-ci.md` | Local files vs broker, open-source Pact Broker (prefer over PactFlow), publish/verify, GitHub Actions |

Suggested published titles:

1. *Contract Testing in .NET with Pact #1: Catch Breaking API Changes Before Staging*  
2. *Contract Testing in .NET with Pact #2: Matchers, Shared Helpers, and Message Contracts*  
3. *Contract Testing in .NET with Pact #3: Open-Source Pact Broker and CI*

---

## One-line pitch

> *Contract testing with PactNet on eShop — consumers define the pact, providers verify it, then share both sides through an open-source Pact Broker that CI actually runs.*
