# Technical Schema v0 1

The Visual Designer creates and edits a `Scenario Definition` JSON document. The backend validates it against `scenario-definition.schema.json`, stores immutable published versions, and passes the same definition to the runtime.

## Ownership

| Component | Reads | Writes |
| --- | --- | --- |
| Visual Designer | Schema and draft scenario JSON | Draft scenario JSON |
| Validation API | Schema and scenario JSON | Validation result only |
| Publishing API | Validated draft | Immutable scenario version |
| Runtime | Immutable scenario version and session state | Session state, transcript and assessment evidence |
| AI service | Constrained current-state context | Suggested score, evidence and next state only |

## Version Rules

- `schemaVersion` identifies the contract shape and is currently `0.1.0`.
- `scenario.version` identifies a business version of one scenario, such as `0.1.0`.
- A published scenario version is immutable.
- A learner session stores the exact scenario version used for that run.
- The runtime rejects unknown schema versions and any AI-proposed transition not declared in the scenario JSON.

## Files

- `schemas/scenario-definition.schema.json` is the reusable contract.
- `scenarios/handling-angry-customer.v0.1.json` is the first implementation example.

## Next Implementation Step

Create a validation endpoint that loads the schema, validates the scenario JSON, verifies transition references, confirms that each state has valid measurement IDs, and rejects draft definitions with unreachable states or unsupported interaction modes.
