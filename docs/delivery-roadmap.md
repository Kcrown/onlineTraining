# AI Scenario Training Platform Delivery Roadmap

## Current foundation

| Step | Status | Outcome |
| --- | --- | --- |
| 1. Scenario definition | Complete | Versioned schema and angry-customer scenario JSON |
| 2. Validation | Complete | API checks structural and semantic scenario integrity |
| 3. Publishing | Complete | Immutable published scenario versions |
| 4. Training runtime | Complete | Sessions, retries and state transitions |
| 5. Structured assessment evidence | In progress | Scores, evidence and critical-rule results on each response |

## Next delivery sequence

1. **Structured assessment evidence** - Separate assessment from transition control; preserve evidence for every score.
2. **Persistent data** - Replace in-memory sessions and file publishing with Azure SQL or SQL Server storage.
3. **AI assessor adapter** - Add an OpenAI/Azure OpenAI implementation behind the assessment interface. It returns constrained JSON; the runtime remains responsible for state transitions.
4. **AI customer adapter** - Generate customer dialogue from the current state, attempt, retry reason and permitted scenario context.
5. **Scenario Designer API** - Draft creation, edits, graph validation, preview and publishing lifecycle.
6. **Web application** - First build the trainee text-chat runtime; then build the expert visual designer using React Flow.
7. **Reporting** - State evidence, scenario summary, competency trend and trainer-review queue.
8. **Security and tenancy** - Authentication, roles, organisations, audit log, privacy/retention policy and access control.
9. **Pilot readiness** - Test corpus, evaluator calibration, acceptance criteria and a customer-service pilot with experts.

## Product guardrails

- AI can propose assessment and dialogue, but cannot commit the next state.
- Every score must retain evidence from the learner response.
- Critical rules override numeric score.
- Published scenario versions are immutable.
- One vertical and text-only interaction remain the MVP boundary.
