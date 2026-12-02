# Catalog.ContractTests — demo enhancements

Tracked follow-ups beyond the local file-based Pact demo.

## Apply PactFlow (broker)

**Status:** enhancement  
**Why:** In multi-team / multi-repo setups, contracts are shared via a broker, not a repo-local `pacts/` folder (`PactPaths.PactDirectory`).

Suggested scope:

- Publish consumer pacts to PactFlow after consumer CI
- Provider verification via `WithPactBrokerSource` (instead of `WithFileSource`)
- Wire `can-i-deploy` (or equivalent) into Catalog / WebApp release checks
- Document env vars / tokens without committing secrets
