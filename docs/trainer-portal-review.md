# Trainer Portal Review Proposal

This note captures the proposed Trainer portal experience for review before implementation. The portal should help trainers identify sessions that need attention, inspect the full conversation and assessment context, and record a clear next action for the trainee.

## 1. Trainer Dashboard

The dashboard should begin with summary counts that give trainers an immediate view of their workload:

- All sessions
- Active sessions
- Sessions needing review
- Completed sessions

The **Needs review** count should be visually distinct so urgent work is immediately visible.

Below the summary, display all sessions in a table. The table should include:

| Field | Purpose |
| --- | --- |
| Trainee | Identify the trainee who owns the session. |
| Session status | Show whether the session is active, needs review, completed, or reviewed. |
| Current state | Show the scenario state the trainee is currently working in or ended on. |
| Attempt | Show the current attempt or retry count. |
| Score | Show the latest score when an assessment has been completed. |
| Started | Show the session start date and time. |
| Completed | Show the completion date and time when available. |
| Action | Provide View for all sessions and Review for sessions that need trainer action. |

As the list grows, trainers should be able to filter by session status and search by trainee.

## 2. Session Detail Page

Selecting **View** or **Review** should open a dedicated session detail page. The page should clearly show:

- Trainee name and organisation
- Session status
- Current scenario state
- Current or latest score
- Attempt count
- Started and completed dates

The main content should show a chronological session history. Each interaction should make the conversation easy to follow:

1. Customer question or message
2. Trainee response
3. Scenario state for that exchange
4. Assessment result, score, or feedback when available

This presentation keeps the customer-to-trainee conversation readable while preserving the assessment and state information needed for coaching.

## 3. Trainer Review Area

When a session needs review, the detail page should include a left-side review area. It should show the review context and give the trainer a clear decision workflow:

- Explain why the session requires review.
- Record trainer notes and coaching guidance.
- Select the next action, such as confirming coaching is required or returning the session to the trainee.
- Confirm the resulting trainee experience and next step.

## 4. Decision Needed Before Implementation

The key product decision is what **restart** means. The existing backend supports returning the trainee to the configured scenario start state while retaining the full session history. If the preferred behaviour is instead to retry only the failed state, that is a separate workflow and should be specified before implementation.

## 5. Recommended Layout

- **Dashboard:** summary counts followed by a filterable session table.
- **Detail page:** key session information at the top, chronological conversation and assessment history in the main area, and trainer review controls on the left when required.
- **Navigation:** table actions open the detail page; trainers return to the dashboard without losing their current filters.

No implementation has been started. This proposal is ready for product review and confirmation.
