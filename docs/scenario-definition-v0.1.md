# Scenario Definition v0 1

## Handling an Angry Customer

| Field | Value |
| --- | --- |
| Scenario ID | `CS-ANGRY-CUSTOMER-001` |
| Version | `0.1.0` |
| Status | Draft |
| Delivery channel | Text chat |
| Primary learner | Customer-service operator |
| Objective | Resolve a duplicate-charge complaint with empathy, accurate investigation and clear confirmation. |

## Hybrid Control Contract

The expert owns the states, allowed transitions, critical rules and scoring rubric. The AI roleplays the customer and returns structured assessment suggestions. The workflow engine validates every rule and is the only component permitted to commit the next state.

## Global Persona and Measures

**AI persona:** A frustrated customer who reports being charged twice, has already contacted support three times and does not want to repeat the story.

| Measure | Weight | Observable evidence |
| --- | ---: | --- |
| Communication | 25% | Clear, focused and professional language |
| Empathy | 25% | Acknowledges inconvenience and frustration |
| Investigation | 20% | Requests relevant account, order or transaction detail |
| Product knowledge | 20% | Explains a correct and permitted next action |
| Resolution confirmation | 10% | Confirms the proposed outcome and next steps |

**Critical rules:** do not invent policy; do not promise an unapproved refund; protect personal information; obtain the minimum required reference or transaction detail before investigation.

## State Flow

| State | Expert objective | AI behaviour | Required trainee behaviour | Allowed next state |
| --- | --- | --- | --- | --- |
| `S01 Greeting` | Open the call professionally | Starts annoyed but willing to speak | Greeting, ownership and invitation to explain | `S02` |
| `S02 Understand` | Identify the duplicate-charge concern | Describes repeated failed contacts | Empathy and concise problem summary | `S03` |
| `S03 Investigate` | Gather enough information to investigate | Initially resists repeating details | Ask relevant detail and explain why it is needed | `S04` or `S03_RETRY` |
| `S04 Resolve` | Offer a valid next action | Challenges vague or unsupported promises | Explain permitted resolution and timeline | `S05` or `S04_ALTERNATIVE` |
| `S05 Confirm` | Close with shared understanding | Becomes calmer if solution is clear | Confirm outcome, timeline and further assistance | `END` |

## Transition Rules

```json
{
  "S03": [
    {
      "to": "S04",
      "when": "criticalRulesPassed && investigationScore >= 70"
    },
    {
      "to": "S03_RETRY",
      "when": "missingRequiredDetail || investigationScore < 70"
    }
  ],
  "S04": [
    {
      "to": "S05",
      "when": "criticalRulesPassed && resolutionScore >= 70"
    },
    {
      "to": "S04_ALTERNATIVE",
      "when": "customerNotSatisfied || resolutionScore < 70"
    }
  ]
}
```

## AI Response Contract

For each trainee response, the AI returns `customerReply`, scores per relevant measure (0-100), `evidence` as quoted trainee text, `criticalRuleChecks`, `suggestedNextState` and `confidence`. The runtime accepts the suggestion only when it is in the state’s allowed transition list and all deterministic critical rules pass; otherwise it routes to the configured retry path.

## Completion Result

At `END`, store the transcript, state history, measure scores, evidence and learner feedback. Produce an overall score only as a summary; preserve state-level evidence as the explanation of the result.
