# 在线培训平台构想 / AI Scenario Training Platform

> Migrated from the shared ChatGPT conversation: https://chatgpt.com/share/6b094f1f-ea20-83ec-a9b0-54d702e37e82

## Original concept

Build an **AI-powered scenario-based training and assessment platform**, rather than a conventional online learning management system. Domain experts design executable training scenarios; trainees practise in realistic AI simulations; the system evaluates observable behaviours and tracks competency development over time.

The first proposed domain is call-centre/customer-service training. A trainer could design a ten-step scenario such as greeting a customer, understanding the issue, recognising emotion, investigation, explanation, objection handling, resolution and call close. At every state, the trainee responds; the platform evaluates multiple measurements (for example customer satisfaction, communication, product knowledge, problem solving, compliance and speed) and chooses the next state.

## Confirmed design choices

| Decision | Chosen approach |
| --- | --- |
| Expert designer | Visual workflow designer |
| Trainee interaction | Dynamic AI conversation within the current scenario state |
| Assessment | Combined: score each state and continuously update a long-term competency profile |
| Scenario freedom | Hybrid: experts define the principal states and rules; AI dynamically handles dialogue and limited, permitted branching within each state |

## Product definition

**Working name:** AI Scenario Training Platform  
**Working proposition:** Expert-designed scenarios, AI-powered interaction, competency-based assessment.

> A platform that enables domain experts to design, simulate, evaluate and continuously improve human competencies through AI-powered scenarios.

The product has three responsibilities that must remain separate:

- Experts define training objectives, scenarios, rules and scoring criteria.
- AI simulates the role, conducts interaction, analyses responses and provides feedback.
- The platform controls workflow, persists data, applies deterministic rules and tracks competency changes.

AI must never directly own the training state or be the sole authority for a high-stakes score. The workflow engine controls state transitions; assessments need observable evidence and, where appropriate, human review.

## Core product model

### Roles

| Role | Responsibilities |
| --- | --- |
| Expert / trainer | Create scenarios, personas, states, transition rules, rubrics and measurements |
| Trainee | Complete simulated work scenarios by text initially, then voice/interactive channels |
| Administrator / manager | Review outcomes, evidence, competency profiles and team performance |

### Core engines

1. **Scenario Engine** — versioned state machine/workflow that executes the expert-defined scenario.
2. **AI Interaction Engine** — generates grounded, persona-consistent responses using the current state and conversation context.
3. **Competency Assessment Engine** — produces state-level scores, evidence and feedback against configured rubrics.
4. **Learning Engine** — identifies gaps and recommends or generates targeted follow-up practice.

## Scenario model

### State model

Each state should contain:

- entry and exit conditions;
- scenario context and objective;
- AI persona and current emotional state;
- expected trainee behaviours;
- selected measurements and rubric criteria;
- critical rules (for example identity verification);
- transition rules and permitted next states.

Example call-centre flow:

```text
START
  |
S01: Greeting Customer
  |
S02: Identify Customer Issue
  |
S03: Investigate Problem
  |-- insufficient information --> S03-RETRY
  |
S04: Propose Solution
  |-- customer not satisfied --> S04-ALTERNATIVE
  |
S05: Confirm Resolution
  |
END
```

The system must support branches, loops and multiple terminal outcomes. A learner with a sufficient total score may still be prevented from progressing if a critical behaviour was missed.

### Example state definition

```json
{
  "stateId": "S03",
  "name": "Customer Investigation",
  "aiPersona": {
    "role": "Angry Customer",
    "emotion": "Frustrated"
  },
  "objectives": [
    "Show empathy",
    "Ask relevant questions",
    "Identify the underlying problem"
  ],
  "evaluation": {
    "communication": 25,
    "productKnowledge": 35,
    "empathy": 25,
    "compliance": 15
  },
  "transitions": [
    { "condition": "successful_resolution", "nextState": "S04" },
    { "condition": "insufficient_information", "nextState": "S03_RETRY" }
  ]
}
```

### Dynamic interaction, controlled workflow

The AI receives tightly scoped context including the current state, objective, persona, emotion, expected behaviours, conversation history and allowed next states. It can make a customer calmer after an effective response, or sustain/increase difficulty after a weak response. The assessment engine evaluates the trainee response; only then does the workflow engine apply the configured transition rule.

This separation prevents model-induced state skipping, repeated states and ignored critical rules.

## Assessment and competency model

Assessment has three levels:

1. **State-level assessment** — score the measures relevant to the state and save supporting evidence.
2. **Scenario-level assessment** — calculate an overall result and report strengths, gaps and specific improvement actions.
3. **Competency profile** — aggregate results across multiple sessions and scenarios to estimate durable capability rather than treating one training score as a permanent judgment.

Measurements must be expert-configurable. A bank may weight compliance most heavily; a hotel may prioritise customer experience. Not every state needs every measure.

Potential measurements:

- communication;
- empathy;
- product knowledge;
- problem understanding and problem solving;
- professionalism;
- compliance;
- customer satisfaction;
- response efficiency.

The platform should retain assessment evidence, not only numeric scores: relevant trainee statements, matched rubric criteria, critical-rule checks and human-review status. This is essential for transparency, consistency and regulated use cases.

## Adaptive training loop

```text
Training Scenario → AI Interaction → Competency Assessment
        → identify gaps → targeted/adaptive training → continuous improvement
```

For example, if a trainee has strong communication and empathy but low product knowledge, subsequent scenarios increase product-information questions, progressively raise difficulty, reevaluate the weak measure and compare progress across sessions.

## Product architecture

| Subsystem | Responsibilities |
| --- | --- |
| Expert Portal | Visual designer, state/configuration editing, persona setup, rubric and measurement design, validation and publishing |
| Training Runtime Engine | Session management, state machine execution, conversation context and transition evaluation |
| Assessment Engine | Rubric scoring, critical-rule checks, evidence, feedback and final assessment |
| Learning Engine | Gap detection, recommendations, progress tracking and competency profiles |
| Shared data platform | Users, organisations, scenarios, versions, states, transitions, sessions, interactions, assessments and competencies |

The visual designer produces a **versioned Scenario Definition**. The runtime executes it. This lets one dependable runtime serve scenarios created by different experts and industries.

### Visual Expert Designer

The proposed interface has three areas:

| Area | Function |
| --- | --- |
| Left | State-node toolbox |
| Centre | Visual workflow canvas |
| Right | Selected state properties |

Initial node types: Start, Interaction, Assessment, Decision and End. An interaction node may include AI dialogue and state-level assessment; an assessment node supports additional checks, aggregation or qualification decisions.

## MVP scope

### First demonstration scenario

**Handling an Angry Customer — Call Centre Training**

The demo validates five core capabilities:

1. Visual Designer saves and reloads state flows.
2. Workflow Engine handles branches and loops.
3. AI remains consistent with the current state and customer persona.
4. Assessment scores individual measurements independently.
5. The final report accurately represents the complete training session.

### In scope

| Module | MVP capability |
| --- | --- |
| Authentication | Expert, trainee and administrator roles |
| Scenario Designer | Visual state designer |
| State management | Create, edit and delete states |
| Transition management | Connect and branch states |
| AI persona | Configure one AI customer persona |
| AI interaction | Dynamic text conversation |
| Assessment | Per-state scoring with evidence |
| Reporting | Final result and feedback |
| Versioning | Immutable published scenario version |

### Explicitly deferred

- Voice conversation and video avatars.
- Multi-person collaborative design.
- Expert marketplace.
- Full learning-management-system features.
- Complex employee-management features.
- Fully automatic cross-industry course generation.
- Sophisticated adaptive learning beyond targeted recommendations.

## Data model

Suggested core entities:

| Entity | Purpose |
| --- | --- |
| Users, Organisations | Identity and tenancy |
| Scenarios, ScenarioVersions | Training definition and immutable releases |
| ScenarioStates, StateTransitions | Executable workflow |
| AI Personas | Role and behavioural configuration |
| Measurements, StateMeasurements | Competency framework and state-specific weights/rubrics |
| TrainingSessions, SessionStates | Training execution record |
| Interactions | Speaker, message and timestamp records |
| Assessments, AssessmentEvidence | Scores, feedback and supporting evidence |
| CompetencyProfiles | Long-term competency history |

Non-negotiable data rules:

1. Published scenarios require versioning; edits never mutate a published training run.
2. Every training session stores the exact `ScenarioVersion` it used.
3. Assessments store evidence and rubric rationale, not only a score.

## Proposed technology stack

| Layer | Proposed technology | Role |
| --- | --- | --- |
| Frontend | Next.js + TypeScript | Expert, trainee and admin portals |
| UI | Material UI | Application components |
| Workflow canvas | React Flow | Nodes, connections, branches, zoom/pan and custom state types |
| Backend | ASP.NET Core Web API | Business, session, scenario and assessment logic |
| Database | Azure SQL | Operational and training data |
| AI | Azure OpenAI / OpenAI API | Role-play dialogue and rubric analysis |
| Real-time | SignalR | Session updates and interactive delivery |
| Voice (later) | Speech-to-Text / Text-to-Speech | Voice training |
| Hosting | Azure App Service | Application hosting |
| File storage | Azure Blob Storage | Audio and related files |

## Initial API outline

```text
POST /api/scenarios
GET  /api/scenarios/{id}
PUT  /api/scenarios/{id}
POST /api/scenarios/{id}/publish
GET  /api/scenarios/{id}/definition

POST /api/training-sessions
POST /api/training-sessions/{id}/messages
GET  /api/training-sessions/{id}/state
GET  /api/training-sessions/{id}/assessment
GET  /api/users/{id}/competencies
```

## Market and positioning notes

The concept sits in an existing AI roleplay/training market; examples discussed include Zenarate, Second Nature, SymTrain, Yoodli, Mursion, Virti, VirtualSpeech and Mindtickle. A basic AI customer simulator is therefore not sufficient differentiation.

The differentiating product thesis is:

- expert-defined, visual, reusable scenario models;
- a domain-neutral state/workflow engine;
- configurable multi-dimensional competency framework;
- evidence-based and explainable assessments;
- eventually, reusable expert-created training models and a marketplace.

Potential verticals, ordered for exploration:

1. Call centre/customer service — best MVP market: clear scenarios and standardisable measures.
2. Aged care/healthcare — strong communication-training need, but requires more expert validation, safety boundaries and privacy controls.
3. Sales/business development.
4. Leadership/management.
5. Education, vocational training, TAFE/RTO.

The commercial model is proposed as B2B SaaS. Early, unvalidated pricing hypotheses were AUD $199–399/month for small business, $499–999/month for professional customers and $2,000+/month for enterprise. A revenue-sharing Expert Scenario Marketplace is a later-stage opportunity, not an MVP dependency.

## Key risks to validate

1. Will domain experts invest time in authoring scenarios? The portal must be simple; natural-language generation may create an editable first draft later.
2. Will organisations pay? Validate reductions in onboarding cost, trainer effort, time-to-productivity, customer complaints and avoidable mistakes.
3. Will stakeholders trust assessment? Make scores explainable, consistent, evidence-backed and aligned to the organisation's own criteria.
4. For regulated settings, do not use a model's subjective score as a standalone qualification decision. Include review paths, test cases, version records, access control and data-retention/privacy practices.

## Suggested delivery sequence

1. Product design: user roles, workflows, scenario schema and MVP UX.
2. Technical design: database schema, versioned Scenario JSON, APIs, workflow/state engine and AI integration boundaries.
3. Implementation: establish the Next.js + .NET solution, then build the end-to-end angry-customer demo.

The original discussion estimated a focused text-only, single-industry MVP at roughly 7–10 weeks for one developer using AI programming support. Treat this as an early planning estimate, not a delivery commitment.

## AI assessor configuration

The API uses the deterministic assessor by default, so it runs locally without an API key. To enable the OpenAI assessor for a development session, set the key outside the repository and enable the feature flag:

```powershell
$env:OPENAI_API_KEY = "your_api_key"
$env:OpenAI__Enabled = "true"
dotnet run --project .\src\ScenarioValidation.Api\ScenarioValidation.Api.csproj
```

The default model and endpoint are in `src/ScenarioValidation.Api/appsettings.json`. Do not add API keys to that file or commit them. The AI returns a strictly structured assessment and a constrained customer message; the training runtime validates the assessment and remains the sole authority for retry, review and state-transition decisions.

## Development identity and role access

The local prototype requires the `X-Training-User` header for API requests. The included portals provide their matching demo identity automatically: `trainee-demo`, `expert-demo`, or `trainer-demo`. The roles are Trainee, Expert, Trainer and Admin; every authenticated user carries an organisation ID, and training-session and reporting access is limited to that organisation. This header-based identity is for local development only. Production authentication should use an external identity provider such as OpenID Connect, with real user provisioning and MFA.

## Next.js and Material UI frontend

The original static HTML portals under `src/ScenarioValidation.Api/wwwroot` remain available as the working prototype. A separate Next.js and TypeScript frontend lives at `src/scenario-training-web`; it uses Material UI and keeps the existing ASP.NET API as the source of authentication, organisation access, workflow execution and data.

Start the API and the frontend in separate terminals:

```powershell
dotnet run --project .\src\ScenarioValidation.Api\ScenarioValidation.Api.csproj

Set-Location .\src\scenario-training-web
Copy-Item .env.example .env.local
npm run dev
```

Open the HTTPS URL printed by Next.js, normally `https://localhost:3000`. The frontend proxies `/api/*` to the API HTTP development port configured by `API_ORIGIN` in `.env.local`; the browser therefore keeps a same-origin secure session cookie. In Hybrid mode, sign in through `/login`, then role-aware navigation uses `/api/auth/me`. The first implemented frontend portal is Trainee: it derives the trainee ID from the signed-in user instead of submitting the obsolete `trainee-demo` value. Other portal routes currently provide the authenticated Material UI shell while their static prototypes remain active during the staged migration.

## Production sign in and organisation memberships

## Hybrid authentication: local password now, Keycloak or Entra later

Set `Authentication__Mode=Hybrid` to use the included generic sign-in page at `/login.html`. In this mode a user can sign in with a platform-managed local username/password, and the platform creates an HTTPS-only cookie session. The same stable platform user, organisation membership and roles are then used to choose the available trainee, designer, trainer and audit portals.

For SQL Server/Azure SQL, set `IdentityBootstrap__LocalUsername` and `IdentityBootstrap__LocalPassword` together with the other bootstrap values before the very first start. The password is hashed server-side and never stored in configuration or the database in clear text. Remove the password from `.env` and set `IdentityBootstrap__Enabled=false` after the initial administrator has been created. An Admin can then add local members from `/organization.html`; enter a local username and a 12+ character initial password, and leave external subject blank. The initial local password is only a setup mechanism: password reset, MFA/TOTP, lockout/rate limiting and recovery codes remain the next production-hardening increment.

The SQL migration `202612010004_AddHybridAuthentication` adds `UserIdentities` and `LocalCredentials`. This deliberately keeps credentials separate from `Users`: an existing platform user can later be linked to Keycloak or Microsoft Entra ID without changing their memberships, roles, training records or audit history. For an external provider, set `Authentication__Authority`, `Authentication__ClientId` and `Authentication__ClientSecret`; the sign-in screen will show the provider option as well. The application continues to derive access roles from its own memberships, not from external role claims.

`Authentication:Mode` is `Hybrid` by default so the Next.js login screen works in a fresh local checkout. The seeded demonstration accounts use their existing IDs as usernames (`trainer-demo`, for example) and the shared development-only password `TrainingDemo123!`; the trainer belongs to `ORG_DEMO`, so the organisation field can be left blank. To use the legacy header-based static prototype instead, set `Authentication__Mode=DevelopmentHeader`. For a production deployment set it to `Oidc`, configure `Authentication:Authority` and `Authentication:ClientId` outside the repository, and register `/signin-oidc` as the provider callback. The app uses the OpenID Connect authorization-code flow with PKCE and an HTTPS-only server session cookie; it does not store application passwords or browser access tokens.

After sign-in, the platform discards external role claims and resolves the verified OIDC subject against its own active `Users`, `Organizations`, `OrganizationMemberships`, and `MembershipRoles` records. A membership may hold multiple roles. The API then emits only platform-derived role and organisation claims, which drive the existing Expert, Trainer, Trainee and Admin policies and the role-aware portal destinations returned by `GET /api/auth/me`.

SQL deployments apply migration `202612010003_AddOrganizationsAndMemberships`. Admins can list memberships, create/list invitations, and update a membership's roles or active/suspended state using `/api/organization/*`; these actions are organisation-scoped and audit logged. Invitation delivery and first-production-tenant provisioning must be wired to the selected email/identity lifecycle service before pilot use; no invitation token is exposed or stored in the browser.

## Local environment file

Copy `.env.example` to `.env` at the repository root and set local-only values there. The application loads `.env` before building its configuration and never overrides an environment variable already supplied by PowerShell, the host, or deployment infrastructure. `.env` is ignored by Git; do not put any real key in `appsettings.json`.

```powershell
Copy-Item .env.example .env
dotnet run --project .\src\ScenarioValidation.Api\ScenarioValidation.Api.csproj
```

When starting a new SQL-backed environment, set the `IdentityBootstrap__*` values in `.env` to create the first organisation and Admin membership. This bootstrap only runs when the database contains no organisations. Set `IdentityBootstrap__Enabled=false` after the initial start. The Admin can then use `/organization.html` to create members and grant multiple platform roles. In development mode, use a member's `ExternalSubjectId` as the `X-Training-User` value; this now resolves the same database membership used by production. For a first local SQL bootstrap, use `ORG_DEMO` and `admin-demo` so the supplied admin portal works. When OIDC is added later, update or provision this value from the provider's verified subject identifier.

## Azure SQL or SQL Server storage

The application keeps file storage as the local-development default. To use Azure SQL or SQL Server, set the provider to `SqlServer` and supply `ConnectionStrings__TrainingPlatform` outside the repository. On startup, the application applies the included migration and uses SQL tables for published scenarios, scenario drafts and training sessions. The reporting service reads the same training-session store, so reports automatically use the SQL data.

```powershell
$env:Storage__Provider = "SqlServer"
$env:ConnectionStrings__TrainingPlatform = "Server=tcp:YOUR_SERVER.database.windows.net,1433;Initial Catalog=training-platform;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;Authentication=Active Directory Default;"
dotnet run --project .\src\ScenarioValidation.Api\ScenarioValidation.Api.csproj
```

For local SQL Server, use an equivalent SQL Server connection string. Keep the connection string and any passwords in user secrets, Key Vault, or deployment configuration rather than `appsettings.json`.

## Audit privacy and security

The API records append-only audit events for scenario publishing, training-session starts, trainee response submissions and trainer reviews. Events include actor, organisation, time, action, resource and outcome, but never store the trainee response text in audit metadata. `GET /api/audit-events` is restricted to the Admin role and always returns only the caller's organisation.

`DataRetention:AutomaticDeletionEnabled` defaults to `false`. Retention periods are configuration only in this prototype: deletion must be implemented as an explicit, reviewed operational job after a retention policy, legal basis and backup/recovery process are approved. Production deployments should use managed identity or Key Vault for secrets, a production identity provider instead of the development header, and a separate deployment migration job rather than granting the web application permanent schema-change privileges.

## AI evaluation calibration

`calibration/angry-customer.v0.1.json` is a versioned, expert-reviewed calibration corpus. Each case fixes a state, learner response, acceptable score range and evidence expected to be met. Experts can retrieve it with `GET /api/evaluation-calibration/corpus` and run the active evaluator with `POST /api/evaluation-calibration/run`. A run returns per-case results and is audit logged, but never changes a learner session or score. Review the corpus whenever the rubric, prompt, scenario version or AI model changes; expert approval is required before a model-backed result is used in a high-stakes decision.
