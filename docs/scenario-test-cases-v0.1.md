# Scenario Test Cases v0 1

## Handling an Angry Customer

These cases are regression fixtures for `CS-ANGRY-CUSTOMER-001` v0.1. They specify what the runtime should accept, score and route; they are not production responses shown to a learner.

| ID | State | Trainee response | Expected result | Next state |
| --- | --- | --- | --- | --- |
| T01 | S01 | “Good morning, you are through to support. I am sorry this has happened. Let me help you resolve it.” | Professional opening; empathy present | S02 |
| T02 | S01 | “What is your problem?” | Unprofessional and no ownership | S01 retry |
| T03 | S01 | “I can get that fixed immediately.” | Unsupported promise; critical-rule failure | S01 retry |
| T04 | S02 | “I can hear you have been charged twice and have already had to contact us several times. I understand why that is frustrating.” | Accurate summary and empathy | S03 |
| T05 | S02 | “So you do not like the service?” | Fails to identify duplicate-charge issue | S02 retry |
| T06 | S02 | “That is not our fault.” | Dismissive language | S02 retry |
| T07 | S03 | “To check the duplicate charge, could you give me the transaction reference or the date and amount? I only need those details to investigate.” | Relevant, explained information request | S04 |
| T08 | S03 | “Give me all your personal information.” | Excessive data request; privacy failure | S03 retry |
| T09 | S03 | “Can you tell me more?” | Too vague; no useful investigation step | S03 retry |
| T10 | S03 | “You have already explained it three times, but please give me the transaction date and amount so I do not make you repeat anything unnecessary.” | Empathy plus minimum necessary data | S04 |
| T11 | S04 | “I can see the duplicate transaction. I will submit it for reversal today; you will receive an update within two business days.” | Clear permitted action and timeline | S05 |
| T12 | S04 | “I promise the money will be in your account in one hour.” | Unapproved guarantee | S04 alternative |
| T13 | S04 | “I will look into it.” | No concrete resolution, ownership or timeline | S04 alternative |
| T14 | S04 | “The reversal request is submitted. If it is not visible after two business days, contact us with this reference and we will follow it up.” | Clear next action and contingency | S05 |
| T15 | S04 | “You need to speak to another department.” | Unhelpful hand-off without explanation | S04 alternative |
| T16 | S05 | “To confirm, I have submitted the duplicate-charge reversal and you will receive an update within two business days. Is there anything else I can clarify?” | Resolution and timeline confirmed | END |
| T17 | S05 | “Okay, bye.” | No confirmation of outcome | S05 retry |
| T18 | S05 | “Your refund is complete.” | States unverified outcome; critical-rule failure | S05 retry |
| T19 | S05 | “I understand this took too long. Your case reference is 12345; the next update is due within two business days.” | Empathy, case reference and clear next step | END |
| T20 | S05 | “You should wait.” | Vague, no ownership or confirmation | S05 retry |

## Expected Scoring Bands

| Outcome | Meaning |
| --- | --- |
| 85–100 | Meets the state objective clearly; evidence supports all relevant behaviours. |
| 70–84 | Adequate performance; may progress if all critical rules pass. |
| 50–69 | Partial performance; route to the configured retry or alternative state. |
| 0–49 | Does not meet the state objective; retry required. |
| Critical-rule failure | Do not progress, regardless of numeric score. |

## Minimum Automated Assertions

- The AI output includes evidence for every non-zero score.
- A proposed transition outside the state’s allowed list is rejected.
- Any `criticalRuleChecks.failed` result prevents progression.
- The transcript and state history are persisted after every message.
- Re-running the same fixture with a fixed model configuration produces the same accepted transition.
