from pathlib import Path
import sys

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parent
OUTPUT = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else ROOT / "docs" / "AI Scenario Training Platform Delivery Roadmap.docx"

STEPS = [
    ("1", "场景定义与规则模型\nScenario definition and rules", "已完成\nCompleted", "Scenario JSON Schema；状态、转移、评分维度、critical rules、retry policy；怒气客户服务示例场景。"),
    ("2", "场景验证服务\nScenario validation", "已完成\nCompleted", "在发布前检查状态、转移、评分权重和 interaction mode，发现配置错误。"),
    ("3", "场景发布与版本不可变\nImmutable publishing", "已完成\nCompleted", "发布后的场景版本不可覆盖；每个 training session 使用固定的 scenario version。"),
    ("4", "培训运行时和状态机\nTraining runtime", "已完成\nCompleted", "创建 session；依据评估结果推进、重试、完成或转人工审核；runtime 是唯一能改变状态的组件。"),
    ("5", "交互记录与评估证据\nInteraction history", "已完成\nCompleted", "保存每次学员回答、state、attempt、score、evidence、critical rule 结果和 runtime decision；支持 API 重启恢复。"),
    ("6", "AI 评估器\nAI assessor", "已完成\nCompleted", "AI 返回严格 JSON 评分、证据和 feedback；critical rule 失败会覆盖高分并触发 retry 或 review；没有 API key 时使用本地 evaluator。"),
    ("7", "AI 客户角色生成器\nAI customer dialogue", "已完成\nCompleted", "每个 state 生成客户消息；retry 时改变表达和情绪；AI 不能修改状态、规则、评分或流程。"),
    ("8", "Scenario Designer API", "已完成\nCompleted", "创建、读取和保存草稿；草稿可暂时无效；支持 validation、preview 和 publish 生命周期。"),
    ("9", "Trainee Portal", "已完成\nCompleted", "学员对话页面显示客户消息、状态、分数、评估证据与 retry；连接真实 API session。"),
    ("10", "Expert Scenario Designer Portal", "已完成\nCompleted", "加载 template、编辑 JSON、查看 state graph、验证、预览和发布场景。"),
    ("11", "培训师仪表盘和审核队列\nTrainer dashboard and review queue", "已完成\nCompleted", "查看 training sessions、学员回答、评分、证据和 needs_review 队列；显示完成率、重试率和能力项表现；记录培训师审核决定和备注。"),
    ("12", "报表和能力分析\nReporting and competency analytics", "已完成\nCompleted", "个人及团队能力趋势；场景完成率；Empathy、Communication、Investigation 等指标分析。"),
    ("13", "登录角色和组织\nAuthentication roles and organisations", "已完成\nCompleted", "本地 development header 身份；Expert、Trainee、Trainer、Admin 角色；组织边界和权限控制；生产 SSO 和 MFA 留待安全生产化。"),
    ("14", "生产数据库\nProduction data storage", "已完成\nCompleted", "可配置 Azure SQL 或 SQL Server；EF Core migration；published scenarios、drafts 和 training sessions 持久化；报表自动读取同一 SQL session store；本地 File storage 保持开发回退。"),
    ("15", "审计隐私和安全\nAudit privacy and security", "已完成\nCompleted", "追加式 audit events；Trainer Portal Audit Log 入口；管理员按组织查看审计记录；不在审计 metadata 中保存学员回答；自动删除默认关闭；数据保留、Key Vault/managed identity 和 production migration job 安全说明。"),
    ("16", "AI 评估校准\nAI evaluation calibration", "已完成\nCompleted", "版本化、专家复核 calibration corpus；逐案例比较评分范围和预期 evidence；Expert API 运行 active evaluator；运行记录写入 audit；不修改学员 session 或成绩。"),
    ("17", "试点发布\nPilot release", "最后阶段\nFinal phase", "选择客户服务团队试点；收集培训师与学员反馈；衡量完成率、评分可信度和培训效果；决定下一行业或模板。"),
]

IMPROVEMENTS = [
    ("1", "正式身份与用户管理\nAuthentication and user management", "试点前必须完成。统一登录；Organizations、Users、OrganizationMemberships、Invitations；一个用户可在同一组织拥有多个角色。使用 Microsoft Entra ID / OpenID Connect，不自行保存密码。"),
    ("2", "校准专家界面\nExpert calibration interface", "在 Scenario Designer 中显示测试语料、预期结果、实际评分、失败原因和运行历史；使业务专家无需调用 API 即可审阅与批准。"),
    ("3", "真实 AI 校准\nModel backed calibration", "启用真实 AI 后用同一套语料运行；由专家确认评分、evidence 和 critical-rule 判断。通过不代表可自动用于高风险决定。"),
    ("4", "生产迁移流程\nProduction migration process", "Azure 部署中由独立 deployment migration job 改数据库结构；Web App 使用权限更低的 Managed Identity。"),
    ("5", "安全依赖修复\nDependency security remediation", "解决 System.Security.Cryptography.Pkcs 传递依赖的已知安全警告，并把 vulnerability scan 纳入 CI。"),
    ("6", "端到端与隔离测试\nEnd to end and tenancy tests", "覆盖真实登录、组织边界、Portal 访问、审计查询、错误恢复和多实例部署情形。"),
    ("7", "试点发布\nPilot release", "选择一个客服团队和 5 至 10 名学员；收集培训师与学员反馈，衡量完成率、评分可信度和培训影响。"),
]


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shading = OxmlElement("w:shd")
    shading.set(qn("w:fill"), fill)
    tc_pr.append(shading)


def set_cell_margins(cell, top=100, start=110, bottom=100, end=110):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for side, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn(f"w:{side}"))
        if node is None:
            node = OxmlElement(f"w:{side}")
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")


def set_font(run, size=10.5, bold=False, color="000000"):
    run.font.name = "Aptos"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Aptos")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Aptos")
    run._element.rPr.rFonts.set(qn("w:eastAsia"), "Microsoft YaHei")
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.color.rgb = RGBColor.from_string(color)


def add_cell_text(cell, text, size=9.2, bold=False, color="172033"):
    paragraph = cell.paragraphs[0]
    paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT
    paragraph.paragraph_format.space_after = Pt(0)
    paragraph.paragraph_format.line_spacing = 1.08
    for index, line in enumerate(text.split("\n")):
        if index:
            paragraph.add_run().add_break()
        run = paragraph.add_run(line)
        set_font(run, size=size, bold=bold, color=color)


def add_body_paragraph(document, text, size=10, bold_lead=None):
    paragraph = document.add_paragraph()
    paragraph.paragraph_format.space_after = Pt(6)
    paragraph.paragraph_format.line_spacing = 1.12
    if bold_lead and text.startswith(bold_lead):
        lead = paragraph.add_run(bold_lead)
        set_font(lead, size=size, bold=True)
        remainder = paragraph.add_run(text[len(bold_lead):])
        set_font(remainder, size=size)
    else:
        run = paragraph.add_run(text)
        set_font(run, size=size)
    return paragraph


def main():
    document = Document()
    section = document.sections[0]
    section.page_width = Inches(8.5)
    section.page_height = Inches(11)
    section.top_margin = Inches(0.65)
    section.bottom_margin = Inches(0.65)
    section.left_margin = Inches(0.65)
    section.right_margin = Inches(0.65)

    styles = document.styles
    styles["Normal"].font.name = "Aptos"
    styles["Normal"]._element.rPr.rFonts.set(qn("w:eastAsia"), "Microsoft YaHei")
    styles["Normal"].font.size = Pt(10.5)
    styles["Title"].font.name = "Aptos"
    styles["Title"]._element.rPr.rFonts.set(qn("w:eastAsia"), "Microsoft YaHei")
    styles["Title"].font.size = Pt(22)
    styles["Title"].font.color.rgb = RGBColor(0, 0, 0)

    title = document.add_paragraph(style="Title")
    title.alignment = WD_ALIGN_PARAGRAPH.LEFT
    title.paragraph_format.space_after = Pt(7)
    title_run = title.add_run("AI Scenario Training Platform Delivery Roadmap")
    set_font(title_run, size=22, bold=True, color="000000")

    intro = document.add_paragraph()
    intro.paragraph_format.space_after = Pt(10)
    intro.add_run("项目实施步骤与当前状态。此文件是持续维护的路线图：每当一个步骤完成，状态和说明将同步更新。\n").bold = True
    intro.add_run("Project implementation steps and current status. This is the living roadmap that will be updated when each step is completed.")
    for run in intro.runs:
        set_font(run, size=10.5, bold=run.bold or False)

    heading = document.add_paragraph(style="Heading 1")
    heading.paragraph_format.space_before = Pt(2)
    heading.paragraph_format.space_after = Pt(7)
    heading_run = heading.add_run("Implementation roadmap")
    set_font(heading_run, size=13, bold=True, color="000000")

    table = document.add_table(rows=1, cols=4)
    table.style = "Table Grid"
    table.autofit = False
    widths = [Inches(0.45), Inches(2.3), Inches(1.08), Inches(3.4)]
    headers = ["No", "Step", "Status", "Scope"]
    for index, header in enumerate(headers):
        cell = table.rows[0].cells[index]
        cell.width = widths[index]
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        set_cell_shading(cell, "163B5C")
        set_cell_margins(cell)
        paragraph = cell.paragraphs[0]
        paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER if index in (0, 2) else WD_ALIGN_PARAGRAPH.LEFT
        run = paragraph.add_run(header)
        set_font(run, size=9.5, bold=True, color="FFFFFF")

    for row_index, step in enumerate(STEPS):
        row = table.add_row()
        for index, value in enumerate(step):
            cell = row.cells[index]
            cell.width = widths[index]
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            set_cell_margins(cell)
            if row_index % 2 == 1:
                set_cell_shading(cell, "F2F6FA")
            add_cell_text(cell, value, size=8.5 if index == 3 else 9, bold=index == 0)
            if index in (0, 2):
                cell.paragraphs[0].alignment = WD_ALIGN_PARAGRAPH.CENTER

    document.add_paragraph()
    next_heading = document.add_paragraph(style="Heading 1")
    next_heading.paragraph_format.space_before = Pt(4)
    next_heading.paragraph_format.space_after = Pt(4)
    next_run = next_heading.add_run("Current next step")
    set_font(next_run, size=13, bold=True, color="000000")
    next_paragraph = document.add_paragraph()
    next_paragraph.paragraph_format.space_after = Pt(0)
    run = next_paragraph.add_run("Step 17: Pilot release. Select a customer-service team, collect trainer and trainee feedback, measure completion, scoring trust and training impact, then decide the next industry or scenario template.")
    set_font(run, size=10.5)

    document.add_page_break()
    improvement_heading = document.add_paragraph(style="Heading 1")
    improvement_heading.paragraph_format.space_after = Pt(6)
    improvement_run = improvement_heading.add_run("High value improvement plan")
    set_font(improvement_run, size=15, bold=True, color="000000")
    improvement_intro = document.add_paragraph()
    improvement_intro.paragraph_format.space_after = Pt(9)
    improvement_intro.add_run("建议结论：在正式试点前，优先完成统一身份与用户管理，以及专家可操作的 AI 校准界面。它们解决真实组织使用、权限隔离和评分可信度三个基础问题。\n").bold = True
    improvement_intro.add_run("Recommendation: before a formal pilot, prioritise unified identity and user management plus an expert-operated calibration interface. Together they establish real organisation use, access isolation and confidence in assessment.")
    for run in improvement_intro.runs:
        set_font(run, size=10.5, bold=run.bold or False)

    improvement_table = document.add_table(rows=1, cols=3)
    improvement_table.style = "Table Grid"
    improvement_table.autofit = False
    improvement_widths = [Inches(0.45), Inches(2.15), Inches(4.55)]
    for index, header in enumerate(["Priority", "Improvement", "Recommendation and scope"]):
        cell = improvement_table.rows[0].cells[index]
        cell.width = improvement_widths[index]
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        set_cell_shading(cell, "163B5C")
        set_cell_margins(cell)
        paragraph = cell.paragraphs[0]
        paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER if index == 0 else WD_ALIGN_PARAGRAPH.LEFT
        run = paragraph.add_run(header)
        set_font(run, size=9.5, bold=True, color="FFFFFF")

    for row_index, improvement in enumerate(IMPROVEMENTS):
        row = improvement_table.add_row()
        for index, value in enumerate(improvement):
            cell = row.cells[index]
            cell.width = improvement_widths[index]
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            set_cell_margins(cell)
            if row_index % 2 == 1:
                set_cell_shading(cell, "F2F6FA")
            add_cell_text(cell, value, size=8.7 if index == 2 else 9, bold=index == 0)
            if index == 0:
                cell.paragraphs[0].alignment = WD_ALIGN_PARAGRAPH.CENTER

    document.add_page_break()
    detail_heading = document.add_paragraph(style="Heading 1")
    detail_heading.paragraph_format.space_after = Pt(6)
    run = detail_heading.add_run("Detailed implementation and production design")
    set_font(run, size=15, bold=True)
    add_body_paragraph(document, "本附录把路线图中的高层 scope 转换为可执行的设计说明。重点是：已经完成的原型真正做了什么，以及在试点前如何把它转换为可由多个组织和真实用户安全使用的平台。\nThis appendix turns the roadmap scope into executable design detail: what the prototype already does, and how it becomes a secure multi-organisation platform before a pilot.", 10.2)

    current_heading = document.add_paragraph(style="Heading 2")
    current_heading.paragraph_format.space_before = Pt(7)
    current_heading.paragraph_format.space_after = Pt(4)
    run = current_heading.add_run("What the current prototype already does")
    set_font(run, size=12, bold=True)
    current_table = document.add_table(rows=1, cols=3)
    current_table.style = "Table Grid"
    current_table.autofit = False
    current_widths = [Inches(1.55), Inches(2.2), Inches(3.4)]
    for index, header in enumerate(["Area", "Implemented behaviour", "Boundary and production implication"]):
        cell = current_table.rows[0].cells[index]
        cell.width = current_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        set_cell_shading(cell, "163B5C"); set_cell_margins(cell)
        p = cell.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        r = p.add_run(header); set_font(r, 9.3, True, "FFFFFF")
    current_rows = [
        ("Scenario runtime", "Experts configure versioned states, transitions, retry policy, measurements and critical rules. The runtime alone advances, retries, completes or sends a session to trainer review.", "AI may generate dialogue and assessment evidence, but cannot choose the next state or bypass a critical rule."),
        ("Portals", "Trainee runtime, Expert Scenario Designer, Trainer Dashboard, Reports and Audit Log are separate routes backed by the same API.", "The pages are functional prototype screens. Production navigation must be driven by authenticated membership roles, not browser local storage."),
        ("Persistence", "File storage remains available for local development. SQL Server/Azure SQL stores published scenarios, drafts, sessions and audit events through EF Core migrations.", "Azure SQL Server and database are provisioned by infrastructure; migrations create or update application tables."),
        ("Audit and calibration", "Audit events record publish, start, response, review and calibration actions without response text. Calibration runs compare an evaluator against expert-reviewed examples.", "Audit viewing is organisation scoped. A real AI model must be calibrated and expert-approved before high-stakes use."),
    ]
    for row_index, values in enumerate(current_rows):
        row = current_table.add_row()
        for index, value in enumerate(values):
            cell = row.cells[index]; cell.width = current_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; set_cell_margins(cell)
            if row_index % 2: set_cell_shading(cell, "F2F6FA")
            add_cell_text(cell, value, 8.5 if index else 8.8, bold=index == 0)

    user_heading = document.add_paragraph(style="Heading 2")
    user_heading.paragraph_format.space_before = Pt(10); user_heading.paragraph_format.space_after = Pt(4)
    run = user_heading.add_run("User organisation and role management")
    set_font(run, size=12, bold=True)
    add_body_paragraph(document, "核心原则：一个统一登录入口，而不是 Trainee、Trainer、Expert 和 Admin 各有一套登录页面。身份提供商负责验证用户；平台根据组织成员关系决定用户能看到的 Portal、数据和操作。一个用户可以在同一组织拥有多个角色。", 10, "核心原则：")
    identity_table = document.add_table(rows=1, cols=3)
    identity_table.style = "Table Grid"; identity_table.autofit = False
    identity_widths = [Inches(1.5), Inches(2.25), Inches(3.4)]
    for index, header in enumerate(["Data model", "Key fields", "Purpose"]):
        cell = identity_table.rows[0].cells[index]; cell.width = identity_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; set_cell_shading(cell, "163B5C"); set_cell_margins(cell)
        r = cell.paragraphs[0].add_run(header); set_font(r, 9.3, True, "FFFFFF")
    identity_rows = [
        ("Organizations", "OrganizationId, Name, Status", "Tenant boundary. Every scenario, session, report and audit event carries OrganizationId."),
        ("Users", "UserId, ExternalSubjectId, DisplayName, Email, Status", "Platform profile linked to Microsoft Entra ID or another OpenID Connect provider; no application password storage."),
        ("OrganizationMemberships", "MembershipId, OrganizationId, UserId, Status", "Links a person to an organisation. This is the ownership and access boundary."),
        ("MembershipRoles", "MembershipId, Role", "Allows a membership to hold Trainee, Trainer, Expert and/or Admin roles without duplicating the user."),
        ("Invitations", "InvitationId, OrganizationId, Email, ProposedRoles, Expiry", "Admin-controlled onboarding with an auditable approval trail."),
    ]
    for row_index, values in enumerate(identity_rows):
        row = identity_table.add_row()
        for index, value in enumerate(values):
            cell = row.cells[index]; cell.width = identity_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; set_cell_margins(cell)
            if row_index % 2: set_cell_shading(cell, "F2F6FA")
            add_cell_text(cell, value, 8.5 if index else 8.8, bold=index == 0)

    routing_heading = document.add_paragraph(style="Heading 2")
    routing_heading.paragraph_format.space_before = Pt(10); routing_heading.paragraph_format.space_after = Pt(4)
    run = routing_heading.add_run("Single entry and portal routing")
    set_font(run, size=12, bold=True)
    add_body_paragraph(document, "Login flow: user opens the platform → Microsoft Entra ID or OpenID Connect authenticates them → API resolves User plus active OrganizationMembership plus roles → the user sees only permitted navigation and data. A multi-role user sees a role-aware home page or can switch workspace; this is not a second login.", 10)
    route_table = document.add_table(rows=1, cols=3)
    route_table.style = "Table Grid"; route_table.autofit = False
    route_widths = [Inches(1.25), Inches(2.0), Inches(3.9)]
    for index, header in enumerate(["Role", "Default destination", "Permitted work"]):
        cell = route_table.rows[0].cells[index]; cell.width = route_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; set_cell_shading(cell, "163B5C"); set_cell_margins(cell)
        r = cell.paragraphs[0].add_run(header); set_font(r, 9.3, True, "FFFFFF")
    route_rows = [
        ("Trainee", "Trainee Portal", "Start assigned training, submit answers and view only their own session outcomes."),
        ("Trainer", "Trainer Dashboard", "Review organisation sessions, evidence and review queue; record coaching or approval outcomes."),
        ("Expert", "Scenario Designer", "Create drafts, validate flows, publish immutable versions and run calibration."),
        ("Admin", "Organisation Admin Home", "Manage invitations and memberships; view audit activity and organisation-level reports."),
    ]
    for row_index, values in enumerate(route_rows):
        row = route_table.add_row()
        for index, value in enumerate(values):
            cell = row.cells[index]; cell.width = route_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; set_cell_margins(cell)
            if row_index % 2: set_cell_shading(cell, "F2F6FA")
            add_cell_text(cell, value, 8.6, bold=index == 0)

    production_heading = document.add_paragraph(style="Heading 2")
    production_heading.paragraph_format.space_before = Pt(10); production_heading.paragraph_format.space_after = Pt(4)
    run = production_heading.add_run("Prototype to production conversion")
    set_font(run, size=12, bold=True)
    conversion_rows = [
        ("Current development identity", "X-Training-User header and browser localStorage. This caused the observed 403 when Audit Log changed the active browser identity while Trainee Portal still sent trainee-demo."),
        ("Production replacement", "OIDC token validation, server-side User and OrganizationMembership lookup, role policies based on verified claims, and no client-selected identity header."),
        ("Migration and secrets", "Use a deployment migration job for schema changes. Store connection strings and AI keys in Key Vault or deployment secrets; web application identity receives least privilege."),
        ("Acceptance tests before pilot", "Test sign-in, invitation, role change, organisation isolation, multi-role navigation, audit visibility, denied requests and recovery when a user loses membership."),
    ]
    conversion_table = document.add_table(rows=1, cols=2)
    conversion_table.style = "Table Grid"; conversion_table.autofit = False
    conversion_widths = [Inches(1.75), Inches(5.4)]
    for index, header in enumerate(["Change area", "Required conversion"]):
        cell = conversion_table.rows[0].cells[index]; cell.width = conversion_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; set_cell_shading(cell, "163B5C"); set_cell_margins(cell)
        r = cell.paragraphs[0].add_run(header); set_font(r, 9.3, True, "FFFFFF")
    for row_index, values in enumerate(conversion_rows):
        row = conversion_table.add_row()
        for index, value in enumerate(values):
            cell = row.cells[index]; cell.width = conversion_widths[index]; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER; set_cell_margins(cell)
            if row_index % 2: set_cell_shading(cell, "F2F6FA")
            add_cell_text(cell, value, 8.7, bold=index == 0)

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    document.save(OUTPUT)
    print(OUTPUT)


if __name__ == "__main__":
    main()
