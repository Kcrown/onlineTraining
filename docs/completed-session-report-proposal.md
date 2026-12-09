# Completed Session Report Proposal

This note records the agreed design for a per-session training report and the related Trainer session-detail layout.

## Session Detail Layout

The Session detail view uses compact metadata at the top: current state, attempt, latest score, start time, and finish time. The lower area uses a narrow left-side review panel and a wider right-side interaction-history panel.

The review panel contains the trainer decision, coaching notes, review status, and completed review outcome. The interaction-history panel records customer message, trainee response, state, attempt, outcome, score, and feedback for each exchange.

## Report Rules

- A Session report is available only when the session status is Completed.
- Every completed session receives its own independent report.
- If the same trainee completes the same scenario twice, the two sessions have two separate reports. They are distinguished by session ID, timestamps, interaction history, attempts, and final score.
- Active, needs-review, returned, and otherwise incomplete sessions do not have a report. The interface should state that the report becomes available after the session is completed.
- A trainer-reviewed session that has not completed the scenario does not receive a completion report. Its review evidence remains available in Session detail.

## Entry Points

In the Trainer session table:

| Session status | Available action |
| --- | --- |
| Active | View |
| Needs review | Review |
| Completed | View report and View history |
| Reviewed but incomplete | View |

Completed sessions open the Session report by default. The same detail page also provides an Interaction history view.

## Session Report Contents

1. Outcome summary: trainee, session ID, completion time, final score, attempts, and number of interactions.
2. Performance summary: final feedback and final session result.
3. Measure and evidence breakdown: each assessment measure, whether it was met, and its evidence from the final assessment.
4. Trainer outcome: reviewer, decision, time, and coaching notes when a trainer review exists.

The final assessment is the main reported result. Earlier unsuccessful attempts remain visible in Interaction history for audit and coaching context.

## Automatic Assessment Narrative

The system generates the initial report automatically when a session becomes Completed. Trainers do not need to write the report from scratch.

The report includes a short assessment narrative for every interaction. Each summary explains the recorded score, the number of measures met, and the assessment feedback. It then provides an overall performance summary, strengths, development areas, and recommended next steps.

The first implementation derives this narrative from the recorded structured assessment and evidence. A future AI report writer may improve the language, but it must use only the stored customer messages, trainee responses, assessment results, evidence, and critical-rule checks. It must not invent feedback or facts. Trainers can add their own coaching notes while the system-generated assessment remains visible for audit.

## AI Assessment and Report Design

The platform should use AI at two levels. A score on its own is not sufficient.

### Interaction and state level assessment

After each trainee response, the AI assesses the response against the current state objective, scenario measures, customer message, and trainee response. It should return structured information that explains:

- Whether the trainee addressed the customer question or concern.
- What the trainee did well.
- What was missing, unclear, or could improve.
- Why each scenario measure was met or not met.
- The specific recorded response evidence supporting the conclusion.
- A coaching suggestion for a future response in a similar situation.
- A score as one field of the assessment, not as the complete assessment.

The Trainer interaction-history view should show the customer message, trainee response, AI assessment, evidence, score, feedback, and coaching context together.

### Completed session level report

When and only when a session reaches Completed status, the system should call an AI session-report generator using the complete recorded interaction history and structured assessments. The generated report should include:

- Overall outcome summary.
- Performance summary written for the trainer.
- A per-interaction narrative for every completed interaction.
- Strengths demonstrated consistently through the session.
- Development areas and repeated gaps.
- A measure and evidence explanation linked to the relevant interaction rather than only a met or not-met value.
- Recommended next practice for the trainee.
- Final score and completion outcome.
- Trainer notes and review outcome when present.

This creates two separate but related layers:

```text
Each trainee response
    -> AI interaction assessment
    -> score, evidence, strengths, gaps, and coaching

Completed session
    -> AI session report generator
    -> complete trainer-readable report based on all recorded assessments
```

## AI Guardrails and Configuration

The AI report generator must be grounded. It may use only the stored customer messages, trainee responses, state information, assessment results, evidence, and critical-rule checks from that session. It must not invent policies, customer statements, trainee behaviour, or assessment findings.

Trainer notes may supplement the generated report, but the original system-generated assessment must remain visible for audit. A deterministic report remains the fallback if an AI report cannot be generated.

OpenAI configuration is supplied outside the repository. Do not put an API key in `appsettings.json` or source control. For local use, set `OPENAI_API_KEY` and enable `OpenAI__Enabled=true` in the API process environment before starting the application.

## Completion With Learning Gaps Model

The recommended default learning model allows a trainee to complete the full scenario without hiding the states where they have not yet demonstrated the required behaviour. It replaces a strict pass-or-stop outcome for ordinary capability measures with a completion record that retains the learning gap.

### State Flow

| Situation | Training flow | Assessment record |
| --- | --- | --- |
| First unsuccessful response | Stay in the current state and present a varied customer follow-up. | Record the state attempt, score, unmet measures, evidence, and AI coaching. |
| Second unsuccessful response for an ordinary measure | Continue to the configured next state so the trainee can complete the conversation. | Mark the state as `completed_with_gap`; retain the two state attempts and the unmet measures. |
| Later states | Continue normally and assess each state independently. | Preserve every score, evidence item, and coaching outcome. |
| Scenario end | Complete the session. | Mark the overall outcome as `completed_with_gaps` when one or more states have a recorded gap. |
| Follow-up learning | Allow a further practice session. | Offer a targeted retry of gap states or a full scenario retry, with a new session record. |

The term state attempt should mean an answer made within one state. It resets when the trainee moves to a new state. A trainee who leaves State 2 after two unsuccessful answers and then answers State 3 is not on attempt three of State 2.

### Learning Gap Record

For every `completed_with_gap` state, retain a structured learning-gap record containing the state ID, number of state attempts, score for each attempt, unmet measures, evidence excerpts, AI assessment explanation, customer and trainee messages, and a coaching recommendation. This allows a trainer to see the gap in the report without treating the trainee as if they had passed the measure.

The completed-session report should show both successful performance and gaps. For example, it can state that the trainee completed all six states, demonstrated effective acknowledgement and resolution planning, but did not meet the clarification measure in State 2 after two attempts. It should then recommend targeted practice before the next attempt.

### Critical Rules

Critical rules remain separate from ordinary learning measures. Examples include privacy disclosure, unsafe advice, a prohibited promise, or another policy breach. A critical-rule failure must not automatically continue to the next state. The designer should configure its outcome explicitly, such as retry, needs review, or stop the session.

### Critical Rules Authoring

The State editor Assessment tab must expose Critical rules as a first-class authoring area, rather than requiring raw JSON edits. Each rule contains a stable ID, a clear description of the prohibited behaviour, and the displayed fixed outcome `Retry then needs review after maximum attempts`. The first release uses this fixed outcome consistently; policy-specific alternatives can be added later without changing the stored rule meaning.

The Assessment tab should be organised in this order:

1. State assessment summary, including assigned measure count and total weight.
2. An add-measure control.
3. One plain measure section per assigned scenario measure, headed by its name. The section contains only Weight and Criteria or evidence, plus Remove assignment. Measures are not hidden behind a selected-measure control or nested cards.
4. A Critical rules section below the measure sections. It provides Add critical rule and an editable row for each rule with ID, prohibited behaviour, and Remove rule.
5. The total-weight validation message.

Critical rules are assessed separately from the 100 percent measure weighting. Adding a critical rule must not change the scenario-measure total.

### AI and Rule Boundaries

AI may assess the trainee response, explain the learning gap, produce coaching, and vary the customer response after an unsuccessful attempt. The configured scenario rules remain responsible for maximum state attempts, timeout handling, whether an ordinary gap can progress, and the allowed next state. AI must not choose an arbitrary state transition or silently treat a critical-rule failure as a pass.

### AI Customer Message and Assessment Inputs

The platform separates customer dialogue generation, response assessment, and state progression. Each layer has a distinct purpose and must not make the decisions assigned to another layer.

#### AI customer message generation

The AI customer message is generated from the current state only. Its inputs are:

- AI persona role, emotion, and context. Role defines who is speaking, emotion defines tone and intensity, and context defines the concrete customer situation.
- State objective, which keeps the conversation within the intended learning task.
- State attempt number.
- Retry reason, such as low score, critical-rule failure, or progression after a recorded learning gap.
- Retry variation instruction configured for the state.
- The prior trainee response when one exists.

The generator may vary wording and emotional intensity, but it must remain grounded in this supplied state context. It must not use measures, weights, criteria, evidence, critical rules, scores, trainer review, report content, or transition details. It must not reveal the rubric, attempt number, instructions, policy text, or state identifiers to the trainee.

To train a particular topic, such as privacy, the state persona context should contain an appropriate customer situation or question. For example, the customer might ask whether to send a full card number or identity document. A critical rule then defines what the trainee must not request, expose, promise, or claim. The customer generator does not infer a privacy scenario merely because a privacy critical rule exists.

#### AI response assessment

After the trainee responds, the assessment AI uses the current state objective, assessment measures, measure weights and criteria, critical-rule definitions, and the trainee response. It returns a structured score, feedback, measure evidence, and critical-rule checks. It does not select the next state or override training policy.

#### Configured transitions and runtime policy

The runtime uses the structured assessment result together with the scenario configuration. Score-threshold transitions choose the permitted path after a passing result. The retry policy controls maximum state attempts and customer-message variation. Ordinary capability gaps may progress after the maximum attempts and are stored as learning gaps. Critical-rule failures remain subject to retry and then needs-review policy. Timeout behaviour is deferred until a separate timeout policy is defined.

```text
State persona and retry context
    -> AI customer message

Measures, criteria, critical rules, and trainee response
    -> AI assessment: score, evidence, feedback, critical checks

Configured transitions and runtime policy
    -> retry, progress, completed with gaps, or needs review
```

### AI Call Lifecycle and Saved Session Results

A training session does not make only one AI call. It makes a bounded set of calls as the trainee progresses through the scenario:

| Event | AI behaviour | Saved result |
| --- | --- | --- |
| Session start | Generate the first customer message. | Current customer message is saved with the session. |
| Each trainee response | Assess the response against the state measures and critical rules. | Score, feedback, evidence, critical-rule checks, and interaction history are saved. |
| Retry within a state | Generate a varied customer follow-up. | The new customer message and the prior interaction remain in history. |
| Progress to a new state | Generate the next state customer message. | The current customer message is saved for the next trainee response. |
| First completed-report view | Generate the completed-session report. | The report and its generation time are saved. |
| Refresh or later view | Do not call AI again when a saved result exists. | Existing customer messages, assessments, interactions, and report are returned. |

The platform permits one session start per trainee and Scenario ID under the current start policy. An active session is resumed rather than replaced, and a completed session cannot be started again as a new attempt. This avoids a second full run producing a different set of random customer wording or assessment language for the same training record.

The intentional exception is a retry inside the existing session. The customer message may use different wording or emotional intensity while remaining in the same configured context. This gives the trainee a natural second attempt without changing the stored first interaction. The trainer may also explicitly regenerate a completed-session report; that is the only report action that deliberately calls AI again and replaces the saved report with a new generation time.

### Proposed Statuses

- State outcome: `passed`, `completed_with_gap`, `needs_review`, or `critical_failure`.
- Session outcome: `completed`, `completed_with_gaps`, `needs_review`, or `stopped`.
- A completion report remains available for both `completed` and `completed_with_gaps`; it must clearly display the learning gaps.

## Deferred Work

The initial release displays reports in the application. Downloadable PDF, sharing, signed completion records, targeted gap-state retry, and timeout policy configuration can be added later if needed.

## Quantified Interaction Assessment and Report Visuals

The completed-session report must combine trainer-readable narrative with auditable quantitative evidence. A met or not-met value alone is insufficient for a trainer to understand relative capability across the session.

### Measure Scores

Each assessment measure assigned to a state returns a score from 0 to 10 in addition to its existing met value, evidence excerpt, and feedback. For example, Communication may be 8/10, Empathy 10/10, Investigation 6/10, and Policy explanation 9/10. The existing state score remains 0 to 100 and is calculated from the configured measure weights; the 0 to 10 values are the comparable measure-level scores shown to trainers.

The assessment contract must record, for every measure:

```text
measurementId
scoreOutOfTen (0 to 10)
met
evidence excerpt
assessment explanation
```

The deterministic assessor must produce the same fields so reports remain structurally consistent when AI is unavailable.

### Partial Credit and Scoring Anchors

Assessment must distinguish a response that shows no evidence from one that shows some, but incomplete, evidence. A binary `met` value alone cannot express this difference. The AI assessor should therefore give each configured measure a score from 0 to 10, a concise explanation, and evidence from the trainee response.

For example, a Communication measure may contain five observable criteria:

1. Uses a professional and polite opening.
2. Explains the issue clearly.
3. Uses concise, customer-friendly language.
4. Takes ownership of progressing the matter.
5. States the next step clearly.

If the trainee completes the first two, partly meets the third, and omits the final two, the assessment may be:

```text
Communication  4/10
Met: professional opening; clear issue explanation
Partly met: language is still somewhat vague
Missing: ownership and a clear next step
```

The state score uses the configured measure weights. For example, Communication at 50% with a score of 4/10, and Empathy at 50% with a score of 8/10, produces a state score of 60/100. This makes partial capability visible instead of classifying the entire measure as simply met or not met.

To make AI scoring consistent, the Designer should support score anchors for important measures:

```text
0/10   No observable evidence
4/10   Partial evidence, but key content is missing
7/10   Most requirements met, with minor gaps
10/10  All requirements met clearly and appropriately
```

The deterministic fallback cannot make this qualitative distinction reliably. It should identify its outcome as a fallback result; OpenAI assessment can use the current state objective, configured criteria, measure weights, and trainee response to return the partial score and explanation.

### Interaction Assessment Display

Each interaction in Session detail and the completed report should display a compact horizontal measure-score graphic, followed by the existing evidence and explanation. For example:

```text
Interaction 3  Investigate
Communication      8/10
Investigation      6/10
Empathy            9/10
Overall score      76/100
```

The graphic uses one horizontal bar per measure. It must retain the numeric value and text label so it is readable without colour and remains useful for export or accessibility. Critical-rule results remain separate warning or success badges and must not be disguised as ordinary measure scores.

### Session Performance Summary

The report summary aggregates the measure scores over all assessed interactions and shows the average out of 10 for each scenario measure. Horizontal bars are preferred to a radar chart because measure names, values, and differences are easier to scan in a trainer workflow.

Strengths are measures with an average score of at least 8/10. Development focus measures are below 7/10, or are unmet in two or more interactions. The report should state both the metric and the supporting interaction count, for example:

```text
Strength  Empathy  9.0/10 across 5 interactions
Strength  Communication  8.4/10 across 5 interactions
Next practice  Investigation  6.2/10  incomplete evidence in 2 interactions
```

The AI performance summary remains a narrative explanation, but it must be grounded in these stored scores, evidence, critical-rule checks, and interaction history. It should appear together with, not instead of, the visual summaries.

### Delivery Sequence

1. Extend the assessment result and OpenAI structured-output schema with `scoreOutOfTen` for each measure.
2. Update deterministic assessment to return the same measure-score structure.
3. Persist the scores in interaction history and calculate session measure averages.
4. Add accessible horizontal bars to each interaction assessment, the completed-session report summary, strengths, and next-practice areas.

## AI Scenario Generation Eligibility and Plans

AI scenario generation is an authoring accelerator for creating the first version of a training flow. It is not a tool for replacing an existing designer's work.

### Empty Flow Rule

AI generation is available only when a draft has completed scenario metadata, at least one scenario measure, and no states or transitions. The author may choose the desired number of states, such as seven. The generator uses the scenario name, ID, description, measures, requested state count, and any optional training outcome to produce a proposed first draft.

The proposed draft may include state names and objectives, trainee prompts, customer personas, assessment assignments, weights and criteria, critical rules, retry policies, and score-threshold transitions. It must be presented for review and pass the existing scenario validation before the author saves or publishes it.

Once a draft contains any state or transition, AI generation must be unavailable. The system must never overwrite existing states, transitions, assessments, or manually authored content. Authors continue with the normal Visual Designer actions such as Add state, edit, delete, or clone.

| Draft condition | AI state generation |
| --- | --- |
| Metadata complete, at least one measure, and no states or transitions | Available, subject to plan entitlement |
| Metadata incomplete | Disabled with guidance to complete metadata |
| No scenario measures | Disabled with guidance to add at least one measure |
| One or more states or transitions exist | Unavailable; existing design is never replaced |

### Basic and Pro Product Boundary

Basic includes the complete manual authoring experience: scenario setup, measures, states, assessments, critical rules, retry policy, transitions, validation, and publishing. It does not include AI scenario generation.

Pro adds AI scenario generation for eligible empty-flow drafts. It is intended to reduce the time and authoring effort required to produce the first editable scenario flow. AI-generated content remains a draft and requires normal designer review, validation, save, and publishing.

Future higher tiers may add enhanced AI capabilities such as organisation template libraries, batch generation, richer customer simulation, or expanded usage allowances. These should remain separate from the Basic manual-authoring capability.

### Organisation Plans and AI Capabilities

Organisation plan is the primary product control for AI capability. The platform calculates capabilities from the assigned `Basic`, `Pro`, or `Enterprise` plan rather than relying on scattered user-interface checks. Internal feature overrides may exist for support or rollout purposes, but they do not replace the plan as the normal product rule.

| Capability | Basic | Pro | Enterprise |
| --- | --- | --- | --- |
| Manual scenario design, assessment, validation, and publishing | Included | Included | Included |
| AI generation of states for an eligible empty-flow draft | Not included | Included | Included |
| AI customer message simulation | Deterministic fallback | Included | Included |
| AI interaction assessment | Deterministic fallback | Included | Included |
| AI completed-session report narrative | Deterministic fallback | Included | Included |
| AI report regeneration | Not included | Included within plan allowance | Organisation-configured allowance |
| AI usage allowance | Not applicable | Standard monthly allowance | Configurable organisation allowance |
| Model selection | Not applicable | Platform default | Approved model policy and optional customer-managed key |
| AI audit and usage reporting | Basic audit | Standard audit | Detailed governance reporting |
| Bulk generation and organisation template library | Not included | Future add-on | Available or configurable |

Basic remains a fully capable manual authoring and training plan. It deliberately has no generative AI dependency. Pro provides the normal AI-assisted authoring, customer simulation, assessment, and report experience. Enterprise adds governance, scale, configurable limits, and model-policy controls rather than creating a wholly different training workflow.

### Entitlement Enforcement

The feature must be controlled by an organisation-level entitlement, not only by hiding a front-end button. The effective permission requires both conditions below:

```text
OpenAI enabled for the platform
    AND
Organisation plan or feature entitlement permits the requested AI capability
    AND
The organisation remains within the relevant AI usage allowance
```

For example, the organisation configuration can express its plan and a calculated capability set such as `aiScenarioGeneration`, `aiCustomerSimulation`, `aiInteractionAssessment`, `aiCompletedSessionReports`, and associated monthly limits. The server must verify the requested capability and allowance before invoking the model. A Basic organisation receives a 403 response if it calls a restricted AI endpoint directly. An entitled organisation that has exhausted its allowance receives a clear quota response, such as 429. The user interface presents an upgrade or availability message. This prevents bypassing the product boundary and supports future generation quotas, model choices, and monthly usage limits.
