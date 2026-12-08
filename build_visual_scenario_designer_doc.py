from pathlib import Path
from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor
from PIL import Image, ImageDraw, ImageFont

OUT = Path("docs/AI Scenario Training Platform Visual Scenario Designer Implementation Plan.docx")
ASSETS = Path("docs/_assets")

def font(size, bold=False):
    candidates = [
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
        "C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf",
    ]
    for candidate in candidates:
        if Path(candidate).exists():
            return ImageFont.truetype(candidate, size)
    return ImageFont.load_default()

def centered(draw, box, text, text_font, fill):
    left, top, right, bottom = box
    bbox = draw.multiline_textbbox((0, 0), text, font=text_font, align="center", spacing=4)
    x = left + (right - left - (bbox[2] - bbox[0])) / 2
    y = top + (bottom - top - (bbox[3] - bbox[1])) / 2
    draw.multiline_text((x, y), text, font=text_font, fill=fill, align="center", spacing=4)

def round_box(draw, box, title, detail, color):
    color = "#" + color.lstrip("#")
    draw.rounded_rectangle(box, radius=18, fill="#FFFFFF", outline=color, width=4)
    left, top, right, bottom = box
    draw.rounded_rectangle((left, top, right, top + 42), radius=18, fill=color)
    draw.rectangle((left, top + 22, right, top + 42), fill=color)
    centered(draw, (left + 12, top + 5, right - 12, top + 38), title, font(18, True), "#FFFFFF")
    centered(draw, (left + 18, top + 56, right - 18, bottom - 12), detail, font(14), "#26384E")

def arrow(draw, start, end, color="28775F"):
    color = "#" + color.lstrip("#")
    draw.line((start, end), fill=color, width=5)
    x1, y1 = end; draw.polygon([(x1, y1), (x1 - 16, y1 - 9), (x1 - 16, y1 + 9)], fill=color)

def create_workflow_diagram():
    ASSETS.mkdir(parents=True, exist_ok=True)
    path = ASSETS / "visual-designer-workflow.png"
    image = Image.new("RGB", (1600, 620), "#F7FAFC")
    draw = ImageDraw.Draw(image)
    draw.text((48, 34), "Visual Scenario Authoring Flow", font=font(30, True), fill="#14213D")
    boxes = [
        (55, 180, 305, 430, "Load draft", "Reference template\nor existing draft", "315A7D"),
        (370, 180, 620, 430, "Canvas", "Arrange states and\ninspect transitions", "28775F"),
        (685, 180, 935, 430, "Inspector", "Edit prompt, measures,\nrules and retry policy", "A7651A"),
        (1000, 180, 1250, 430, "Validate", "API checks the\nScenario JSON", "6C4F85"),
        (1315, 180, 1565, 430, "Publish", "Immutable version\nfor trainee runtime", "315A7D"),
    ]
    for left, top, right, bottom, title, detail, color in boxes:
        round_box(draw, (left, top, right, bottom), title, detail, color)
    for index in range(len(boxes) - 1):
        arrow(draw, (boxes[index][2] + 14, 305), (boxes[index + 1][0] - 14, 305))
    draw.text((55, 510), "The visual canvas helps authors design the workflow; the validated JSON definition and Training Runtime remain authoritative.", font=font(17), fill="#36506F")
    image.save(path)
    return path

def create_architecture_diagram():
    ASSETS.mkdir(parents=True, exist_ok=True)
    path = ASSETS / "visual-designer-architecture.png"
    image = Image.new("RGB", (1600, 720), "#F7FAFC")
    draw = ImageDraw.Draw(image)
    draw.text((48, 30), "Visual Scenario Designer Architecture", font=font(30, True), fill="#14213D")
    round_box(draw, (80, 150, 470, 400), "Next.js Expert Portal", "React Flow canvas\nMaterial UI palette and inspector\nAdvanced JSON view", "28775F")
    round_box(draw, (605, 150, 995, 400), "Scenario API", "Draft persistence\nValidation and preview\nVersioned publishing", "315A7D")
    round_box(draw, (1130, 150, 1520, 400), "Training Runtime", "Session state authority\nAssessment and critical rules\nTrainee execution", "6C4F85")
    arrow(draw, (485, 275), (590, 275), "315A7D")
    arrow(draw, (1010, 275), (1115, 275), "315A7D")
    draw.rounded_rectangle((370, 510, 1230, 630), radius=18, fill="#FFF7E6", outline="#A7651A", width=3)
    centered(draw, (400, 530, 1200, 610), "Scenario JSON is the versioned source of truth. Canvas positions are editor metadata and never decide a trainee outcome.", font(19, True), "#5E4615")
    image.save(path)
    return path

def shade(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)

def set_cell_border(cell, color="D9D9D9"):
    tc_pr = cell._tc.get_or_add_tcPr()
    borders = tc_pr.first_child_found_in("w:tcBorders")
    if borders is None:
        borders = OxmlElement("w:tcBorders")
        tc_pr.append(borders)
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        tag = "w:" + edge
        element = borders.find(qn(tag))
        if element is None:
            element = OxmlElement(tag)
            borders.append(element)
        element.set(qn("w:val"), "single")
        element.set(qn("w:sz"), "4")
        element.set(qn("w:color"), color)

def set_cell_text(cell, text, bold=False, color=None):
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(2)
    r = p.add_run(text)
    r.bold = bold
    r.font.size = Pt(9.5)
    if color:
        r.font.color.rgb = RGBColor.from_string(color)
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    set_cell_border(cell)

def heading(doc, text, level=1):
    p = doc.add_paragraph(style=f"Heading {level}")
    p.paragraph_format.space_before = Pt(14 if level == 1 else 9)
    p.paragraph_format.space_after = Pt(5)
    p.add_run(text)
    return p

def para(doc, text, bold_lead=None):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(7)
    p.paragraph_format.line_spacing = 1.12
    if bold_lead and text.startswith(bold_lead):
        p.add_run(bold_lead).bold = True
        p.add_run(text[len(bold_lead):])
    else:
        p.add_run(text)
    return p

def bullet(doc, text, level=0):
    p = doc.add_paragraph(style="List Bullet" if level == 0 else "List Bullet 2")
    p.paragraph_format.space_after = Pt(3)
    p.add_run(text)
    return p

def add_table(doc, headers, rows, widths=None):
    table = doc.add_table(rows=1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.style = "Table Grid"
    for idx, value in enumerate(headers):
        cell = table.rows[0].cells[idx]
        shade(cell, "1F4E78")
        set_cell_text(cell, value, True, "FFFFFF")
        if widths: cell.width = Inches(widths[idx])
    for row_index, row in enumerate(rows):
        cells = table.add_row().cells
        for idx, value in enumerate(row):
            if row_index % 2 == 1: shade(cells[idx], "F2F7FA")
            set_cell_text(cells[idx], str(value))
            if widths: cells[idx].width = Inches(widths[idx])
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return table

def add_footer(section):
    footer = section.footer
    p = footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run("AI Scenario Training Platform   |   Visual Scenario Designer")
    r.font.size = Pt(8)
    r.font.color.rgb = RGBColor(95, 95, 95)

doc = Document()
section = doc.sections[0]
section.top_margin = Inches(0.75)
section.bottom_margin = Inches(0.7)
section.left_margin = Inches(0.8)
section.right_margin = Inches(0.8)
add_footer(section)

styles = doc.styles
styles["Normal"].font.name = "Aptos"
styles["Normal"]._element.rPr.rFonts.set(qn("w:ascii"), "Aptos")
styles["Normal"]._element.rPr.rFonts.set(qn("w:hAnsi"), "Aptos")
styles["Normal"].font.size = Pt(10.5)
for style_name, size in (("Title", 22), ("Heading 1", 15), ("Heading 2", 12)):
    style = styles[style_name]
    style.font.name = "Aptos Display" if style_name == "Title" else "Aptos"
    style._element.rPr.rFonts.set(qn("w:ascii"), style.font.name)
    style._element.rPr.rFonts.set(qn("w:hAnsi"), style.font.name)
    style.font.size = Pt(size)
    style.font.color.rgb = RGBColor(0, 0, 0)
title_ppr = styles["Title"]._element.get_or_add_pPr()
title_border = title_ppr.find(qn("w:pBdr"))
if title_border is not None:
    title_ppr.remove(title_border)

title = doc.add_paragraph(style="Title")
title.alignment = WD_ALIGN_PARAGRAPH.LEFT
title.add_run("Visual Scenario Designer Implementation Plan")
subtitle = doc.add_paragraph()
subtitle.paragraph_format.space_after = Pt(14)
run = subtitle.add_run("AI Scenario Training Platform")
run.font.size = Pt(13)
run.font.color.rgb = RGBColor(54, 80, 111)

para(doc, "Decision: build the Expert Portal scenario authoring experience as a visual drag-and-drop workflow canvas. The canvas will make scenarios easier to understand and design without changing the established safety model: Scenario JSON remains the versioned source of truth, API validation remains the publication gate, and the Training Runtime remains the only component that changes a trainee session.")
para(doc, "This document defines the product behaviour, technical design, staged delivery and acceptance criteria for the Visual Scenario Designer. It applies to the existing Next.js and Material UI frontend and the current ASP.NET Core scenario APIs.")

heading(doc, "1 Outcome and scope")
para(doc, "The desired outcome is an authoring tool where an Expert can see a scenario as connected states, select a state, configure its content and evaluation rules, and validate or publish through the existing platform workflow. A visual line means a possible transition; it never bypasses validation, versioning, critical-rule enforcement or organisation authorisation.")
add_table(doc, ["In scope", "Not changed by this work"], [
    ["Visual state and transition canvas in the Next.js Designer", "ASP.NET Core API contracts and authorisation policies"],
    ["MUI component palette and selected-node property inspector", "Published scenario immutability"],
    ["Conversion between canvas data and the existing Scenario JSON", "Training Runtime decision authority"],
    ["Draft validation, preview and publish controls", "Trainee, Trainer, Reports and Audit behaviour"],
], [3.2, 3.2])

heading(doc, "2 Author workflow")
para(doc, "An Expert signs in through the normal role-aware login and opens the Designer portal. They load a template or draft, see the workflow canvas, select or arrange states, edit configuration in an inspector, and save the draft. Validation identifies structural or business-rule problems. Preview and publish remain separate explicit actions.")
workflow_diagram = create_workflow_diagram()
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.add_run().add_picture(str(workflow_diagram), width=Inches(6.75))
caption = doc.add_paragraph("Figure 1. Author workflow from draft loading to immutable publishing.")
caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
caption.paragraph_format.space_after = Pt(8)
caption.runs[0].italic = True
caption.runs[0].font.size = Pt(9)
add_table(doc, ["Step", "Author action", "Platform result"], [
    ["1", "Load reference template or existing draft", "JSON definition is parsed and rendered as workflow states and transitions."],
    ["2", "Inspect the canvas and select a state", "The right inspector presents the current state configuration and outgoing transitions."],
    ["3", "Add, move or connect visual components", "The editor updates its draft model; runtime data is not changed until save and publish."],
    ["4", "Save and validate", "The existing draft endpoint persists the definition and the validator returns errors and warnings."],
    ["5", "Preview and publish", "A valid immutable version becomes available to the trainee runtime."],
], [0.55, 2.65, 3.2])

heading(doc, "3 Canvas model")
para(doc, "The first component palette should focus on the scenario concepts already understood by the runtime. It should not introduce generic workflow features that cannot be represented in the current definition.")
add_table(doc, ["Canvas component", "Scenario JSON mapping", "Author purpose"], [
    ["Start", "scenario.startStateId", "Marks the entry state for the training session."],
    ["Interaction state", "states[]", "Defines customer context, trainee prompt, evaluation and retry policy."],
    ["Transition", "transitions[]", "Connects a source state to a target state with an outcome condition."],
    ["Score threshold", "transition.condition.minimumScore", "Shows the score required to follow a path."],
    ["Retry path", "retryPolicy and transition condition", "Represents a repeat or coaching outcome without changing runtime authority."],
    ["End", "transition target END", "Represents successful scenario completion."],
], [1.45, 2.4, 2.55])

architecture_heading = heading(doc, "4 Technical architecture")
architecture_intro = para(doc, "The visual layer uses the React Flow package named @xyflow/react inside the existing Next.js client component. React Flow provides the canvas, node drag behaviour, edges, zoom controls, minimap and custom node rendering. Material UI remains responsible for the surrounding portal shell, forms, dialogs, buttons, palette and property inspector.")
architecture_detail = para(doc, "The browser converts Scenario Definition states into canvas nodes and transitions into edges. The conversion is deterministic so a draft loaded from file or SQL storage can always be rendered. A terminal END state is represented visually when a transition targets END.")
architecture_diagram = create_architecture_diagram()
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.add_run().add_picture(str(architecture_diagram), width=Inches(6.75))
caption = doc.add_paragraph("Figure 2. The visual editor adds an authoring layer without replacing API or runtime authority.")
caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
caption.paragraph_format.space_after = Pt(8)
caption.runs[0].italic = True
caption.runs[0].font.size = Pt(9)
add_table(doc, ["Layer", "Responsibility"], [
    ["Next.js Designer", "Canvas, palette, inspector, draft editing, local layout state and API requests."],
    ["Scenario JSON", "Portable versioned definition used by validation, publishing and runtime."],
    ["ASP.NET Core API", "Authorisation, draft persistence, validation, preview and immutable publish."],
    ["Training Runtime", "Starts sessions and applies assessment, retry, critical-rule and transition rules."],
], [1.65, 4.75])
para(doc, "Canvas positions are editor metadata, not runtime behaviour. The initial release may calculate a clean layout from the state order. The next persistence increment should store a layout map against the draft only, or store editor metadata that is removed before publishing. This prevents visual coordinates from becoming part of the runtime contract.")

heading(doc, "5 Implementation stages")
add_table(doc, ["Stage", "Deliverable", "Completion rule"], [
    ["Stage 1 implemented", "Read-only canvas with draggable state cards, labelled transition arrows, zoom, minimap and selected-state inspection.", "Existing template and drafts render without changing their JSON, validation or publish path."],
    ["Stage 2", "Persistent canvas positions and automatic layout command.", "Reloaded drafts retain an understandable editor layout while runtime JSON remains clean."],
    ["Stage 3", "Palette-driven Add State and editable property inspector.", "An Expert can create and edit an interaction state without manually writing JSON."],
    ["Stage 4", "Connect, delete and edit transitions with guarded dialogs.", "Invalid or dangling connections are prevented locally and caught by API validation."],
    ["Stage 5", "Advanced JSON tab, import/export and authoring test suite.", "Power users retain an escape hatch and all visual changes round-trip correctly."],
], [1.2, 3.8, 1.4])

heading(doc, "6 Current implementation")
para(doc, "Stage 1 is now included in the Next.js Designer route. After an Expert loads the reference template or a draft, the page renders each state as a custom React Flow card and each valid transition as a directed labelled edge. The canvas supports pan, zoom, minimap, node dragging and selection. Selecting a card updates the existing state inspector. The JSON editor remains visible as the current source-of-truth and advanced editing fallback.")
para(doc, "The first implementation deliberately does not yet save canvas coordinates or allow new visual nodes and edges to change the definition. That boundary avoids silently producing a scenario that the existing validator or runtime cannot safely execute. Stage 2 and Stage 3 should be the next build increment.")

heading(doc, "7 Safety and validation rules")
bullet(doc, "Only Expert and Admin users can access the Designer route and its authoring APIs.")
bullet(doc, "The visual editor must reject or clearly flag a missing start state, dangling transition, duplicate state ID, missing target, unknown measurement, invalid threshold and unreachable state.")
bullet(doc, "Publish remains disabled or rejected when API validation finds errors.")
bullet(doc, "Critical rules, retry limits and score logic remain visible in the inspector and are enforced by the existing runtime, not by the canvas.")
bullet(doc, "The published definition is immutable. Later canvas edits create or update a draft, then publish a new version.")

heading(doc, "8 Acceptance criteria")
add_table(doc, ["Area", "Acceptance criterion"], [
    ["Rendering", "The Angry Customer template shows all states, transitions and the END terminal path on the canvas."],
    ["Selection", "Selecting a state on the canvas updates the inspector with its objective, interaction mode, customer context and outgoing transitions."],
    ["Compatibility", "Load, save, validate, preview and publish continue to use the existing API endpoints and keep their server-side role checks."],
    ["Usability", "An Expert can pan, zoom and drag cards to understand a scenario containing at least five states."],
    ["Safety", "The canvas alone cannot publish an invalid scenario or alter a live trainee session."],
], [1.45, 5.0])

heading(doc, "9 Next build decision")
para(doc, "Proceed next with Stage 2 and Stage 3 together: retain canvas positions per draft, provide an automatic layout command, add an Interaction State palette item, and replace the common JSON-only state fields with a structured MUI property form. Keep the Advanced JSON tab during the transition so expert authors can review the exact scenario definition and recover from unusual cases.")

heading(doc, "10 Assisted learning and hint policy")
para(doc, "Decision: scenarios intended for formative learning may offer an assisted continuation path after repeated unsuccessful attempts. The feature prevents a learner becoming stuck while keeping the assessment record honest. Assistance is not an ordinary pass. The platform must record the failed attempts, assistance type, state, score treatment and resulting outcome for trainers and reports.")
para(doc, "The feature is configurable per state. It is appropriate for practice and coaching scenarios. It should be disabled for certification, compliance, employment or other high-stakes assessment scenarios unless a human reviewer explicitly approves its use.")
add_table(doc, ["Point in flow", "Learner option", "Runtime outcome"], [
    ["Attempt 1 fails", "Retry with an optional small hint", "Remain in the current state. Record the attempt and any hint use."],
    ["Attempt 2 fails", "Retry with a stronger contextual hint", "Remain in the current state. Customer wording may vary within the expert instruction."],
    ["Maximum attempts reached", "Request guided hint", "Permit assisted continuation only when the state policy allows it; record a score cap and assisted outcome."],
    ["Maximum attempts reached", "Request trainer or expert help", "Move the session to a review or coaching queue; do not invent an expert answer."],
    ["Maximum attempts reached", "End for review", "Preserve the existing needs review route."],
], [1.35, 2.25, 3.75])

heading(doc, "11 Assessment integrity")
para(doc, "An assisted learner may complete the scenario, but the system must distinguish completion from unaided competency. Recommended outcomes are completed, completed with assistance and needs review. A completed with assistance result should retain the original failed scores and use a configured score cap, such as 60 or 70, rather than silently replacing the result with a normal pass.")
add_table(doc, ["Outcome", "Meaning", "Reporting treatment"], [
    ["Completed", "All required states passed without assistance.", "Eligible for the normal score calculation."],
    ["Completed with assistance", "The learner continued after a hint or guided support.", "Show assistance count and apply the configured score cap."],
    ["Needs review", "Attempts were exhausted or trainer support was requested.", "Require trainer decision before a final outcome."],
], [1.65, 2.8, 2.9])

heading(doc, "12 State configuration and AI boundary")
para(doc, "The Visual Designer will expose an assistance policy on each interaction state. The Expert defines when help is available, how many attempts are allowed, the hint guidance, the score cap, and whether expert escalation is permitted. The runtime remains responsible for applying the policy and recording its outcome.")
para(doc, "A future JSON shape is shown below. The exact field names may evolve with the schema version, but the behaviour and audit requirements are part of the product decision.")
code = doc.add_paragraph()
code.paragraph_format.left_indent = Inches(0.25)
code.paragraph_format.space_after = Pt(8)
for line in ['"assistancePolicy": {', '  "maxAttempts": 3,', '  "hintEnabled": true,', '  "hintGuidance": "Prompt empathy and minimum required information without revealing the answer.",', '  "hintScoreCap": 60,', '  "expertHelpEnabled": true,', '  "continuationOutcome": "completed_with_assistance"', '}']:
    run = code.add_run(line + "\n")
    run.font.name = "Consolas"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Consolas")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Consolas")
    run.font.size = Pt(9)
para(doc, "AI may produce a short varied customer response or a bounded coaching hint only from the current Expert-defined state, persona, rubric and hint guidance. AI must not reveal an exact expected answer, invent policy, decide that a learner has passed, bypass a critical rule, or select the next workflow state. The platform records assistance use in the session history and audit trail.")

heading(doc, "13 Delivery sequence")
add_table(doc, ["Increment", "Deliverable", "Safety rule"], [
    ["A", "Expose max attempts, variation instruction and expert-authored hint guidance in the State editor.", "No assistance is available until the state policy is explicitly configured."],
    ["B", "Add a trainee hint action and session history records.", "Hints do not change a passed result or hide failed attempts."],
    ["C", "Add assisted continuation and score-cap calculations.", "The result is labelled completed with assistance, not completed."],
    ["D", "Add trainer or expert-help queue and reporting fields.", "Human support is recorded; runtime does not fabricate expert advice."],
], [0.8, 3.5, 3.05])

doc.core_properties.title = "Visual Scenario Designer Implementation Plan"
doc.core_properties.subject = "AI Scenario Training Platform"
doc.core_properties.author = "AI Scenario Training Platform"
OUT.parent.mkdir(parents=True, exist_ok=True)
doc.save(OUT)
print(OUT)
