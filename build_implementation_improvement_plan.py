from pathlib import Path
import sys
from docx import Document
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parent
OUTPUT = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else ROOT / "docs" / "AI Scenario Training Platform Detailed Implementation and Improvement Plan.docx"


def font(run, size=10.5, bold=False, color="172033"):
    run.font.name = "Aptos"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Aptos")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Aptos")
    run._element.rPr.rFonts.set(qn("w:eastAsia"), "Microsoft YaHei")
    run.font.size = Pt(size); run.font.bold = bold; run.font.color.rgb = RGBColor.from_string(color)


def shade(cell, fill):
    props = cell._tc.get_or_add_tcPr(); node = OxmlElement("w:shd"); node.set(qn("w:fill"), fill); props.append(node)


def margins(cell, top=100, start=110, bottom=100, end=110):
    props = cell._tc.get_or_add_tcPr(); node = props.first_child_found_in("w:tcMar")
    if node is None: node = OxmlElement("w:tcMar"); props.append(node)
    for side, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        item = node.find(qn(f"w:{side}"))
        if item is None: item = OxmlElement(f"w:{side}"); node.append(item)
        item.set(qn("w:w"), str(value)); item.set(qn("w:type"), "dxa")


def paragraph(doc, text, size=10.4, lead=None):
    p = doc.add_paragraph(); p.paragraph_format.space_after = Pt(6); p.paragraph_format.line_spacing = 1.12
    if lead and text.startswith(lead):
        r = p.add_run(lead); font(r, size, True); r = p.add_run(text[len(lead):]); font(r, size)
    else:
        r = p.add_run(text); font(r, size)
    return p


def heading(doc, text, level=1):
    p = doc.add_paragraph(style=f"Heading {level}"); p.paragraph_format.space_before = Pt(10 if level == 1 else 7); p.paragraph_format.space_after = Pt(4)
    r = p.add_run(text); font(r, 14 if level == 1 else 11.5, True, "000000")
    return p


def table(doc, headers, rows, widths):
    t = doc.add_table(rows=1, cols=len(headers)); t.style = "Table Grid"; t.autofit = False
    for index, value in enumerate(headers):
        cell = t.rows[0].cells[index]; cell.width = widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; margins(cell); shade(cell, "163B5C")
        p = cell.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER if index == 0 else WD_ALIGN_PARAGRAPH.LEFT; r = p.add_run(value); font(r, 9.2, True, "FFFFFF")
    for row_index, values in enumerate(rows):
        row = t.add_row()
        for index, value in enumerate(values):
            cell = row.cells[index]; cell.width = widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; margins(cell)
            if row_index % 2: shade(cell, "F2F6FA")
            p = cell.paragraphs[0]; p.paragraph_format.space_after = Pt(0); p.paragraph_format.line_spacing = 1.08
            for line_index, line in enumerate(str(value).split("\n")):
                if line_index: p.add_run().add_break()
                r = p.add_run(line); font(r, 8.6, index == 0)
            if index == 0: p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return t


def main():
    doc = Document(); section = doc.sections[0]
    section.page_width = Inches(8.5); section.page_height = Inches(11)
    section.top_margin = Inches(.65); section.bottom_margin = Inches(.65); section.left_margin = Inches(.65); section.right_margin = Inches(.65)
    styles = doc.styles; styles["Normal"].font.name = "Aptos"; styles["Normal"]._element.rPr.rFonts.set(qn("w:eastAsia"), "Microsoft YaHei"); styles["Normal"].font.size = Pt(10.5)
    styles["Title"].font.name = "Aptos"; styles["Title"]._element.rPr.rFonts.set(qn("w:eastAsia"), "Microsoft YaHei"); styles["Title"].font.color.rgb = RGBColor(0, 0, 0)

    title = doc.add_paragraph(style="Title"); title.paragraph_format.space_after = Pt(7); r = title.add_run("AI Scenario Training Platform Detailed Implementation and Improvement Plan"); font(r, 21, True, "000000")
    paragraph(doc, "本文件是平台当前实现、生产化改进和试点执行的单一工作计划。它把已完成的原型能力、真实组织与用户管理、数据模型、Portal 路由、AI 校准、运行方法和后续阶段放到一起，避免只能从聊天记录中重新拼凑设计决定。\nThis is the single working plan for the current implementation, production improvements and pilot. It consolidates the prototype, user and organisation management, data model, portal routing, AI calibration, operation and delivery phases.", 10.6)

    heading(doc, "1 Product decision and current position")
    paragraph(doc, "平台采用 Hybrid Scenario Training 设计：专家定义状态、规则、评分维度、critical rules、重试策略与允许转移；AI 仅在当前 state 内生成角色对话和评估证据；Training Runtime 是唯一可以改变 session 状态的组件。这个分离避免 AI 跳过流程、忽略关键规则或自行给出高风险最终决定。", 10.2)
    table(doc, ["Layer", "Decision", "Current implementation"], [
        ("Expert", "Define executable scenario", "Versioned JSON scenario, validation, drafts, preview and immutable publishing."),
        ("AI", "Dialogue and assessment within scope", "Structured assessment and customer dialogue adapters; deterministic local fallback; AI cannot select transitions."),
        ("Runtime", "Own workflow decision", "Creates sessions, records evidence, applies retry policy, advances states and sends failures to trainer review."),
        ("People", "Review and improve", "Trainer review queue, reporting, audit log and expert calibration corpus."),
    ], [Inches(.9), Inches(2.05), Inches(4.45)])

    heading(doc, "2 What has been implemented")
    table(doc, ["Area", "Concrete behaviour now", "How to verify"], [
        ("Scenario", "Angry Customer scenario has 5 states, weighted measures, critical rules, retry policies and score-threshold transitions.", "Use Expert Scenario Designer to load, validate, preview and publish."),
        ("Training", "Trainee starts a fixed published version, submits text, receives state feedback, retries or advances. Every interaction is retained.", "Open Trainee Portal, start a session and submit a response."),
        ("Trainer", "Dashboard lists organisation sessions, evidence and review queue. A trainer can record approved or coaching-required outcome.", "Open Trainer Dashboard and select a needs_review session."),
        ("Reporting", "Organisation-scoped completion, score and competency metrics aggregate from sessions.", "Open Reports with trainer access."),
        ("Audit", "Publish, training start, response, review and calibration run write append-only events without response text in metadata.", "Open Audit Log as Admin after a new action."),
        ("Storage", "File storage supports local development. SQL Server/Azure SQL provider persists drafts, published scenarios, sessions and audit events through migrations.", "Set Storage__Provider=SqlServer and a connection string."),
        ("Calibration", "Five expert-reviewed examples compare score range and expected evidence; run result is 5/5 with local evaluator.", "Call POST /api/evaluation-calibration/run with Expert role."),
    ], [Inches(.85), Inches(3.45), Inches(3.1)])

    heading(doc, "3 Target identity organisation and user model")
    paragraph(doc, "核心决定：平台只有一个登录入口。组织、成员关系和角色始终由平台保存；认证方式可以按用户身份链接选择 LocalPassword、Keycloak 或 Microsoft Entra ID。系统不应为 Trainee、Trainer、Expert 和 Admin 分别维护密码或独立登录页面。", 10.2, "核心决定：")
    table(doc, ["Table", "Suggested fields", "Rules and purpose"], [
        ("Organizations", "OrganizationId, Name, Status, CreatedAtUtc", "Tenant boundary. Every protected record includes OrganizationId."),
        ("Users", "UserId, DisplayName, Email, Status", "One platform profile per person. Organisation membership and roles never depend on a particular login provider."),
        ("UserIdentities", "IdentityId, UserId, Provider, SubjectOrUsername, Status", "One or more verified sign-in methods linked to the same platform user: LocalPassword, Keycloak or Entra."),
        ("LocalCredentials", "IdentityId, PasswordHash, PasswordChangedAtUtc, MFAState", "Only for LocalPassword identities. Store a strong password hash and security state, never a plaintext password."),
        ("OrganizationMemberships", "MembershipId, OrganizationId, UserId, Status, JoinedAtUtc", "A person belongs to an organisation through an active membership."),
        ("MembershipRoles", "MembershipId, Role", "Many-to-many roles: one member may be both Expert and Trainer."),
        ("Invitations", "InvitationId, OrganizationId, Email, ProposedRoles, ExpiresAtUtc, Status", "Admin-controlled onboarding and auditable approval."),
        ("AuditEvents", "EventId, OrganizationId, ActorUserId, Action, ResourceType, ResourceId, Outcome", "Append-only evidence of access and operational actions."),
    ], [Inches(1.25), Inches(2.65), Inches(3.5)])

    heading(doc, "4 Example organisation and membership records")
    paragraph(doc, "以下是示例资料，不是写死在代码中的账号。它说明角色属于某个组织的 membership，而不是属于独立的 login screen。", 10.1)
    table(doc, ["User", "Organisation", "Roles", "Portal access"], [
        ("Wei", "Chani", "Admin", "Organisation Admin Home, Audit Log, reports and invitation management."),
        ("Alex", "Chani", "Admin, Expert", "Admin functions plus Scenario Designer, publishing and calibration."),
        ("Bob", "Chani", "Trainer, Expert", "Trainer Dashboard and review queue; Scenario Designer and calibration."),
        ("Carol", "Chani", "Trainee", "Trainee Portal and only Carol's assigned or started training sessions."),
        ("Bob", "Another Organisation", "Trainer", "Separate membership; cannot read Chani sessions, reports or audit events."),
    ], [Inches(.85), Inches(1.25), Inches(1.35), Inches(3.95)])

    heading(doc, "5 Single entry and role based portal routing")
    paragraph(doc, "Login flow: User opens one generic sign-in page → selects or is routed to a permitted authentication method → local password verification or external identity provider authenticates the user → API resolves the linked User and active OrganizationMembership → API attaches organisation and roles to claims → navigation and API policies permit only appropriate Portal actions. A multi-role user sees a role-aware home page and may switch function or active organisation; they do not log in again.", 10.1)
    table(doc, ["Role", "Default portal", "Allowed operations"], [
        ("Trainee", "Trainee Portal", "Start assigned training, submit answers and view own results only."),
        ("Trainer", "Trainer Dashboard", "View organisation sessions, evidence and review queue; record coaching and approval outcomes."),
        ("Expert", "Scenario Designer", "Draft scenarios, validate graph, preview, publish immutable versions and run calibration."),
        ("Admin", "Organisation Admin Home", "Manage members and invitations, view audit events, reports and organisation settings."),
    ], [Inches(1.05), Inches(1.85), Inches(4.5)])

    heading(doc, "6 Current prototype limitation and production conversion")
    table(doc, ["Prototype today", "Production replacement", "Acceptance evidence"], [
        ("X-Training-User request header and browser localStorage select demo identity.", "One generic sign-in endpoint resolves a LocalPassword identity or redirects to Keycloak or Entra. Server-side membership lookup derives all role claims.", "No production request can choose a user by header; expired or removed membership is denied."),
        ("Shared browser localStorage caused the observed 403 after Audit Log selected admin-demo while Trainee Portal submitted trainee-demo.", "Role-aware navigation reads /api/auth/me and does not allow the browser to impersonate a different user.", "Trainee, trainer and admin flows work sequentially in the same browser without identity collision."),
        ("Application startup runs SQL migration in prototype mode.", "Deployment pipeline runs a separate migration job; web application uses least-privilege Managed Identity.", "Multiple application instances start safely without concurrent schema changes."),
        ("Development secrets are environment values.", "A local .env file is ignored by Git; production uses Key Vault or a deployment secret store for database, AI and identity-provider credentials.", "No secret is committed, rendered in UI or written to audit metadata."),
    ], [Inches(1.8), Inches(2.8), Inches(2.8)])

    heading(doc, "7 AI calibration and safe assessment use")
    paragraph(doc, "The calibration corpus is the expert-owned benchmark. Each case identifies a scenario state, trainee response, acceptable score range and evidence that must be met. The evaluator result is compared against this benchmark; it does not decide the benchmark. Re-run calibration whenever rubric, prompt, model or scenario version changes. Use human review before relying on model-backed scores for qualification, compliance or employment decisions.", 10.1)
    table(doc, ["Step", "Action", "Output"], [
        ("1", "Expert creates or approves calibration examples.", "Versioned corpus tied to scenario and rubric version."),
        ("2", "Run active evaluator against every case.", "Per-case score, evidence, critical-rule result and failure explanation."),
        ("3", "Review failures and disagreement.", "Prompt, rubric or scenario changes; never silently change expected outcome."),
        ("4", "Approve model/version for pilot scope.", "Audit record and explicit approval boundary."),
    ], [Inches(.55), Inches(3.3), Inches(3.55)])

    heading(doc, "8 Local development and operation")
    paragraph(doc, "Local development uses File storage by default and the deterministic evaluator by default. A root .env file can set local-only OpenAI, SQL Server, bootstrap and future identity values; it is ignored by Git. When SQL Server is enabled, EF Core applies migrations, creates the initial organisation/Admin bootstrap when configured, and writes application data to the configured database. For real AI testing, set OpenAI__Enabled=true and provide OPENAI_API_KEY outside the repository; a calibration run uses five requests in the current corpus.", 10.1)
    table(doc, ["Purpose", "Command or route"], [
        ("Run API", "dotnet run --project .\\src\\ScenarioValidation.Api\\ScenarioValidation.Api.csproj"),
        ("Run automated validation", "dotnet run --project .\\tests\\ScenarioValidation.Tests\\ScenarioValidation.Tests.csproj"),
        ("Enable local SQL Server", "Storage__Provider=SqlServer; ConnectionStrings__TrainingPlatform=Server=localhost\\SQLSERVER2017;Database=training-platform;Integrated Security=True;Encrypt=False;"),
        ("Audit UI", "http://localhost:5074/audit.html (Admin only in the development prototype)"),
        ("Calibration API", "POST /api/evaluation-calibration/run with Expert or Admin access"),
    ], [Inches(1.8), Inches(5.6)])

    heading(doc, "9 Delivery plan before pilot")
    table(doc, ["Phase", "Work", "Exit criteria"], [
        ("A Platform user management", "Create organisation, user, membership, role and invitation schema; bootstrap the first Admin; build Admin member management and role editing.", "Members, roles and organisation boundaries are persisted and an Admin can manage access."),
        ("B Hybrid sign-in", "Add UserIdentities and LocalCredentials; implement secure local username/password sign-in; later attach Keycloak or Entra identities to the same platform user.", "One generic entry point authenticates a user without changing their organisation membership or portal roles."),
        ("C Portal hardening", "Replace demo localStorage identity; introduce role-aware navigation and organisation switcher; add end-to-end access tests.", "No cross-role collision or cross-organisation data access."),
        ("D Expert calibration UI", "Show corpus and run results in Scenario Designer; require expert review status.", "Expert can explain why a model result passes or fails without raw API calls."),
        ("E Production readiness", "Move migration to deployment job; configure Key Vault, Managed Identity, logging, dependency remediation and backup policy.", "Security and deployment checklist signed off."),
        ("F Pilot", "One customer-service team, one expert, 5 to 10 trainees, feedback sessions and measured outcomes.", "Evidence on usability, scoring trust, completion and business training value."),
    ], [Inches(.9), Inches(3.45), Inches(3.05)])

    heading(doc, "10 Pilot measures and decision")
    paragraph(doc, "Collect both numbers and expert judgement: session completion rate, retry rate, trainer-review rate, time to complete, calibration pass rate, trainer agreement with AI evidence, learner usefulness rating and observed training improvement. The pilot decision should be whether to improve this customer-service template, expand the number of scenarios, or validate a second industry. Do not expand to a new vertical until the current scenario is understandable to experts and trusted by trainers.", 10.1)

    heading(doc, "11 Visual expert scenario designer")
    paragraph(doc, "这是技术上可行且建议优先建设的 Expert Portal 能力。当前原型已有 JSON 编辑和状态图预览；下一阶段把它升级为真正的拖放式流程设计器。专家不必直接编写 JSON，但画布操作必须产生并编辑同一份 versioned Scenario Definition。", 10.1)
    table(doc, ["Workspace", "Visual capability", "Purpose"], [
        ("Left component library", "Start, Interaction, Assessment, Decision and End nodes; reusable persona and rubric templates.", "Expert drags approved building blocks onto the canvas rather than starting from raw JSON."),
        ("Centre canvas", "Drag nodes, draw transition lines, create branches and retry loops, zoom, pan and inspect invalid links.", "Makes the executable workflow visible: for example Investigation can pass to Resolution or return to an Investigation Retry path."),
        ("Right property inspector", "State objective, trainee interaction mode, AI persona, measurements, critical rules, retry policy and transition conditions.", "Edits the selected node or line with domain-specific fields and guardrails."),
        ("Calibration workspace", "View expert cases, run the evaluator, compare expected versus actual evidence and record review status.", "Lets an expert calibrate a published or draft scenario without using raw API calls."),
    ], [Inches(1.5), Inches(3.0), Inches(2.9)])
    paragraph(doc, "Required design rule: Visual canvas is the editor; Scenario JSON is the source of truth; API validation is the publication gate; Training Runtime is the execution authority. A visual line represents a transition, but it cannot itself bypass the validator, immutable publishing process or runtime critical-rule enforcement.", 10.1, "Required design rule:")
    table(doc, ["Delivery increment", "Scope", "Acceptance criteria"], [
        ("C1 Visual Scenario Designer", "React and TypeScript canvas using a flow library such as React Flow; load an existing draft, drag nodes, connect permitted transitions and edit inspector fields.", "Canvas round-trips to Scenario JSON without losing states, rules or transitions."),
        ("C2 Validation and preview", "Show invalid node settings, missing start/end, orphan states, invalid score branches and circular retry issues before publish.", "The same backend Scenario Validator result is understandable on the canvas and blocks publishing."),
        ("C3 Calibration UI", "Add Calibration tab or panel to Expert Portal; expose corpus, run result, per-case mismatch and expert review decision.", "Experts can run and interpret calibration without curl or raw JSON API calls."),
        ("C4 Publish workflow", "Version label, review confirmation, immutable publish result and link to the published definition.", "A training session always references an exact immutable scenario version."),
    ], [Inches(.8), Inches(3.35), Inches(3.25)])

    heading(doc, "12 Hybrid authentication and staged rollout")
    paragraph(doc, "The platform will support a staged hybrid model. The platform record is stable; an identity method is replaceable. A person can begin as a LocalPassword user for a controlled local or pilot deployment, then later link a Keycloak or Microsoft Entra identity without losing memberships, roles, sessions, audit history or competency data.", 10.1)
    table(doc, ["Identity method", "How the user signs in", "Platform responsibility and boundary"], [
        ("LocalPassword", "Generic sign-in page accepts username or email plus password. Optional TOTP MFA is added after the password baseline is secure.", "Password hash, lockout, rate limiting, reset flow, secure HTTPS session, audit events and recovery controls are mandatory. Never store plaintext passwords."),
        ("Keycloak", "Generic sign-in page redirects to the organisation Keycloak realm, then returns through OIDC.", "Keycloak owns password, MFA, reset and session controls. The platform matches the verified subject to UserIdentities and applies membership roles."),
        ("Microsoft Entra", "Generic sign-in page redirects to the organisation Entra tenant, then returns through OIDC.", "Entra owns SSO and MFA policy. The platform does not trust external role claims directly; it resolves its own organisation membership roles."),
    ], [Inches(1.25), Inches(2.7), Inches(3.7)])
    paragraph(doc, "Implementation sequence: first complete the platform database, initial Admin bootstrap, member management and role-aware navigation; second add LocalPassword authentication with the safeguards above; third add Keycloak or Entra as additional UserIdentities. This order keeps the organisation and role model understandable while avoiding a throwaway authentication design.", 10.1, "Implementation sequence:")

    heading(doc, "13 Implemented hybrid authentication and local administrator start")
    paragraph(doc, "The hybrid authentication foundation is now implemented. The database migration 202612010004_AddHybridAuthentication adds UserIdentities and LocalCredentials. A platform user remains the stable record for organisation membership, roles, training history, audit events and competency data. A local password credential or a future Keycloak or Microsoft Entra OIDC identity is linked to that same user rather than creating a second user profile.", 10.1)
    table(doc, ["Capability", "Implemented behaviour", "Operator action"], [
        ("Generic sign in", "When Authentication__Mode=Hybrid, protected portals redirect to /login.html. The page supports a local username/password form and shows organisation SSO when an OIDC authority and client ID are configured.", "Use one sign-in entry point. The user is routed to their permitted trainee, designer, trainer or admin portal after platform roles are resolved."),
        ("Local password", "The API validates a local credential and creates a server cookie session. Passwords are hashed server-side using the ASP.NET password hasher; plaintext passwords are not stored in the database.", "Create the first local administrator through bootstrap, then add local members from Organisation Admin with a username and an initial password of at least 12 characters."),
        ("Provider linkage", "UserIdentities separates Provider and Subject from Users. LocalPassword is implemented; Keycloak or Entra can be configured through OIDC without moving memberships or changing role policy.", "Keep platform roles in OrganizationMemberships and MembershipRoles. Do not make external provider role claims the access authority."),
        ("Existing member", "An administrator can supply a local username and password for an existing member through the member creation flow, using their existing external subject ID. The existing membership is retained.", "For an existing SQL environment, start in DevelopmentHeader mode if needed, add a local credential to the Admin user, then change to Hybrid mode and restart."),
    ], [Inches(1.25), Inches(3.6), Inches(2.8)])
    paragraph(doc, "First SQL-backed local administrator setup: copy .env.example to .env, set Storage__Provider=SqlServer and ConnectionStrings__TrainingPlatform, then set Authentication__Mode=Hybrid. Before the first startup set IdentityBootstrap__Enabled=true together with the organisation, administrator and LocalUsername/LocalPassword values. The password must be unique and at least 12 characters. Start the API once; it applies the migration and creates the administrator. Immediately remove IdentityBootstrap__LocalPassword from .env and set IdentityBootstrap__Enabled=false. Sign in at /login.html using the local username.", 10.1, "First SQL-backed local administrator setup:")
    table(doc, ["Configuration", "Required value or rule"], [
        ("Authentication__Mode", "Hybrid"),
        ("IdentityBootstrap__LocalUsername", "Initial administrator local username, for example admin"),
        ("IdentityBootstrap__LocalPassword", "Unique password with at least 12 characters. Keep only for first startup, then remove it from .env."),
        ("IdentityBootstrap__Enabled", "true only for the first successful database start; then false"),
        ("Migration", "202612010004_AddHybridAuthentication is applied automatically by the prototype SQL startup path. Production deployment should run migrations as a separate least-privilege job."),
    ], [Inches(2.25), Inches(5.4)])
    paragraph(doc, "Production boundary and next security increment: the present implementation provides hashed local passwords and HTTPS-only session cookies, but it is not yet sufficient for a public production password service. Before production use, add login rate limiting, account lockout, password-reset verification, TOTP MFA, recovery codes, password-change flow, credential audit events and monitoring. These controls are particularly important when the platform manages its own passwords. Keycloak or Microsoft Entra can instead own password, MFA and recovery controls when an external identity provider becomes practical.", 10.1, "Production boundary and next security increment:")

    heading(doc, "14 Nextjs frontend migration decision")
    paragraph(doc, "Decision: begin a controlled migration from the current static HTML and JavaScript portal pages to a Next.js and TypeScript frontend. Keep the ASP.NET Core application as the API, authentication authority, workflow runtime and SQL data layer. The existing pages have proven the end-to-end product behaviour; Next.js is now justified because the portal needs a shared authenticated shell, reusable components, role-aware navigation, richer member management, automatic trainee identity selection, consistent loading and error handling, and a future visual Scenario Designer.", 10.1, "Decision:")
    table(doc, ["Layer", "Retained or introduced responsibility", "Reason"], [
        ("ASP.NET Core API", "Retain authentication, organisation membership resolution, role policies, scenarios, runtime, reports, audit events and SQL access.", "The backend already owns the security and training business rules. A frontend rewrite must not duplicate them."),
        ("Next.js TypeScript frontend", "Introduce an application shell and routes for login, trainee, designer, trainer, reports, audit and organisation administration.", "React components and route-level state make portal navigation, forms, loading, errors and later canvas features easier to maintain."),
        ("Shared session", "Continue using the existing secure server cookie and /api/auth/me as the source of signed-in user, organisation, roles and allowed destinations.", "A user signs in once. The frontend uses platform-derived roles; it never decides access from browser-only state."),
        ("Production hosting", "Expose Next.js and the API behind the same public domain, with API routes available under /api.", "Same-origin requests keep secure cookies straightforward and avoid unnecessary cross-origin cookie and CORS complexity."),
    ], [Inches(1.45), Inches(3.45), Inches(2.75)])
    paragraph(doc, "Migration rule: do not perform a big-bang rewrite. Keep the static portal pages working while their Next.js equivalents are built and accepted. Each migrated route must use the existing API contracts and reproduce the same server-side authorization result before the corresponding wwwroot page is retired.", 10.1, "Migration rule:")
    table(doc, ["Increment", "Scope", "Acceptance result"], [
        ("N1 Foundation", "Create src/scenario-training-web with Next.js, TypeScript, linting, shared styling, API client, sign-in route and authenticated application shell.", "A signed-in user sees their name, organisation, permitted navigation and sign-out control from /api/auth/me."),
        ("N2 Trainee", "Replace the trainee runtime page. Remove the editable hard-coded trainee-demo field; populate the training request from the signed-in platform UserId.", "A local Hybrid trainee starts a published SQL scenario without receiving a 403 from a stale demo identity."),
        ("N3 Administration", "Replace Organisation Admin and password-management screens with reusable forms and validated feedback.", "Admin can manage membership roles, status and local password credentials with the existing secured API."),
        ("N4 Trainer reporting audit", "Migrate Trainer Dashboard, Reports and Audit Log with organisation-scoped data views.", "Each role sees only its allowed portal and its own organisation data."),
        ("N5 Designer", "Migrate the existing designer, then progressively replace JSON-first editing with a React Flow visual canvas while keeping Scenario JSON as the API source of truth.", "Canvas edits round-trip through validation, draft save, preview and immutable publish without changing runtime authority."),
        ("N6 Retirement", "Run end-to-end acceptance tests and remove equivalent static wwwroot pages only after each Next.js replacement is accepted.", "No production route or role flow is lost during the migration."),
    ], [Inches(.85), Inches(3.65), Inches(3.15)])
    paragraph(doc, "Local development can initially run Next.js and ASP.NET on separate development ports using a Next.js rewrite or proxy for /api requests. Production should avoid making this a permanent cross-origin design: terminate both applications behind one public HTTPS domain, preserve the secure cookie settings, and keep the API under /api. This reduces CORS, cookie and sign-out failure modes.", 10.1, "Local and production routing:")

    OUTPUT.parent.mkdir(parents=True, exist_ok=True); doc.save(OUTPUT); print(OUTPUT)


if __name__ == "__main__":
    main()
