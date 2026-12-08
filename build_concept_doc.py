from pathlib import Path
from textwrap import wrap

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).parent
OUT = ROOT / "docs" / "AI Scenario Training Platform Concept.docx"
ASSETS = ROOT / "docs" / "_assets"
ASSETS.mkdir(parents=True, exist_ok=True)

NAVY = "17365D"
BLUE = "DDEBF7"
GRID = "D9E2F3"

def font(size=18, bold=False):
    try:
        return ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf", size)
    except Exception:
        return ImageFont.load_default()

def box(draw, xy, text, fill, size=18):
    x1,y1,x2,y2 = xy
    draw.rounded_rectangle(xy, radius=14, fill=fill, outline="#17365D", width=2)
    f = font(size, True)
    lines = []
    for part in text.split("\n"):
        lines += wrap(part, width=max(12, int((x2-x1)/13)))
    h = sum(draw.textbbox((0,0), line, font=f)[3] + 4 for line in lines)
    y = (y1+y2-h)//2
    for line in lines:
        w = draw.textbbox((0,0), line, font=f)[2]
        draw.text(((x1+x2-w)//2, y), line, font=f, fill="#000000")
        y += draw.textbbox((0,0), line, font=f)[3] + 4

def arrow(draw, p1, p2):
    draw.line([p1,p2], fill="#17365D", width=4)
    x,y = p2
    draw.polygon([(x,y),(x-12,y-7),(x-12,y+7)], fill="#17365D")

def diagrams():
    # Architecture
    im = Image.new("RGB", (1500, 800), "white"); d = ImageDraw.Draw(im)
    box(d,(80,90,420,260),"Expert Portal\nVisual Designer\nRubrics and Publishing", "#DDEBF7")
    box(d,(580,90,920,260),"Training Runtime\nState Machine\nSession Management", "#E2F0D9")
    box(d,(1080,90,1420,260),"Assessment Engine\nScores Evidence Feedback", "#FCE4D6")
    box(d,(580,470,920,640),"Shared Data Platform\nScenarios Versions Sessions\nInteractions Competencies", "#EDEDED")
    arrow(d,(420,175),(580,175)); arrow(d,(920,175),(1080,175)); arrow(d,(750,260),(750,470)); arrow(d,(1250,260),(850,470))
    d.text((80,20), "AI Scenario Training Platform Architecture", font=font(34, True), fill="#17365D")
    im.save(ASSETS / "architecture.png")
    # Scenario flow
    im = Image.new("RGB", (1500, 600), "white"); d = ImageDraw.Draw(im)
    labels=["Start","S01\nGreeting","S02\nIdentify Issue","S03\nInvestigate","S04\nPropose Solution","S05\nConfirm","End"]
    xs=[40,230,430,640,850,1080,1310]
    for x,label in zip(xs,labels): box(d,(x,210,x+140,340),label,"#DDEBF7",15)
    for a,b in zip(xs[:-1],xs[1:]): arrow(d,(a+140,275),(b,275))
    d.line([(710,340),(710,455),(630,455)], fill="#C00000", width=4); d.polygon([(630,455),(642,448),(642,462)], fill="#C00000")
    box(d,(430,410,630,530),"S03 Retry\nAdditional Practice","#FCE4D6",14)
    d.text((40,40), "Handling an Angry Customer - Example State Flow", font=font(34, True), fill="#17365D")
    d.text((650,370), "Insufficient information", font=font(15), fill="#C00000")
    im.save(ASSETS / "scenario_flow.png")
    # Learning loop
    im = Image.new("RGB", (1500, 450), "white"); d = ImageDraw.Draw(im)
    labels=["Scenario","AI Interaction","Assessment","Identify Gaps","Targeted Practice","Progress"]
    xs=[40,280,520,760,1000,1240]
    for x,label in zip(xs,labels): box(d,(x,160,x+180,300),label,"#E2F0D9",15)
    for a,b in zip(xs[:-1],xs[1:]): arrow(d,(a+180,230),(b,230))
    d.arc((40,280,1420,430),0,180,fill="#17365D",width=3)
    d.text((520,45), "Continuous Competency Development", font=font(34, True), fill="#17365D")
    im.save(ASSETS / "learning_loop.png")

def shade(cell, fill):
    tcPr = cell._tc.get_or_add_tcPr(); shd = OxmlElement("w:shd"); shd.set(qn("w:fill"), fill); tcPr.append(shd)

def set_cell(cell, text, header=False):
    cell.text = text.strip()
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    for p in cell.paragraphs:
        p.paragraph_format.space_after = Pt(2)
        for r in p.runs:
            r.font.name = "Aptos"; r.font.size = Pt(9); r.bold = header
            if header: r.font.color.rgb = RGBColor(255,255,255)
    if header: shade(cell, NAVY)

def add_table(doc, rows):
    t=doc.add_table(rows=len(rows), cols=len(rows[0])); t.alignment=WD_TABLE_ALIGNMENT.CENTER; t.style="Table Grid"
    for i,row in enumerate(rows):
        for j,val in enumerate(row): set_cell(t.cell(i,j), val, i==0)
    doc.add_paragraph()

def add_bullets(doc, lines):
    for line in lines:
        p=doc.add_paragraph(style="List Bullet"); p.add_run(line)

def add_code(doc, lines):
    p=doc.add_paragraph()
    p.paragraph_format.left_indent=Inches(.25)
    p.paragraph_format.space_after=Pt(8)
    r=p.add_run("\n".join(lines)); r.font.name="Consolas"; r.font.size=Pt(8.5)

def build():
    diagrams()
    doc=Document()
    sec=doc.sections[0]; sec.top_margin=Inches(.72); sec.bottom_margin=Inches(.72); sec.left_margin=Inches(.78); sec.right_margin=Inches(.78)
    styles=doc.styles
    styles["Normal"].font.name="Aptos"; styles["Normal"].font.size=Pt(10.5)
    for s in ["Title","Heading 1","Heading 2","Heading 3"]:
        styles[s].font.name="Aptos"; styles[s].font.color.rgb=RGBColor(0,0,0)
    styles["Title"].font.size=Pt(24); styles["Heading 1"].font.size=Pt(16); styles["Heading 2"].font.size=Pt(13); styles["Heading 3"].font.size=Pt(11)
    title=doc.add_paragraph(style="Title"); title.alignment=WD_ALIGN_PARAGRAPH.CENTER; title.add_run("AI Scenario Training Platform")
    sub=doc.add_paragraph(); sub.alignment=WD_ALIGN_PARAGRAPH.CENTER; sub.add_run("Product concept and MVP design archive").italic=True
    doc.add_paragraph("This document preserves the product direction from the shared planning conversation: a platform where experts create executable training scenarios, trainees practise with AI, and organisations measure competency with evidence-based assessment.")
    doc.add_picture(str(ASSETS/"architecture.png"), width=Inches(6.7)); cap=doc.add_paragraph("Figure 1. Proposed platform architecture."); cap.alignment=WD_ALIGN_PARAGRAPH.CENTER
    doc.add_heading("Original concept", 1)
    doc.add_paragraph("The project is not intended to be a conventional online training system. It is an AI-powered scenario-based training and assessment platform. It tests whether a person can make appropriate judgments, responses and actions in realistic work situations.")
    doc.add_heading("Confirmed design direction",1)
    add_table(doc, [["Decision","Direction"],["Expert designer","Visual workflow designer"],["Trainee interaction","Dynamic AI conversation in a controlled state"],["Assessment","State-level scoring plus a long-term competency profile"],["Scenario freedom","Hybrid: expert-defined states and rules; AI handles dialogue and permitted branching"]])
    doc.add_heading("Product model",1)
    add_table(doc, [["Role","Responsibilities"],["Expert or trainer","Create scenarios, personas, rules, rubrics and measurements"],["Trainee","Practise in simulated work scenarios"],["Administrator or manager","Review results, evidence, competency and team performance"]])
    doc.add_heading("Core engines",2)
    add_bullets(doc,["Scenario Engine: runs a versioned state machine or workflow.","AI Interaction Engine: keeps role-play grounded in the current state and persona.","Competency Assessment Engine: applies rubrics, critical checks and evidence.","Learning Engine: identifies gaps and recommends targeted practice."])
    doc.add_heading("Scenario state model",1)
    doc.add_picture(str(ASSETS/"scenario_flow.png"), width=Inches(6.7)); cap=doc.add_paragraph("Figure 2. First demonstration scenario: handling an angry customer."); cap.alignment=WD_ALIGN_PARAGRAPH.CENTER
    doc.add_paragraph("Every state defines its objective, context, AI persona, expected behaviours, measurements, critical rules, entry and exit conditions, and permitted transitions. The workflow engine, not the language model, owns the authoritative session state.")
    doc.add_heading("Example state definition",2)
    add_code(doc,['{','  "stateId": "S03",','  "name": "Customer Investigation",','  "aiPersona": {"role": "Angry Customer", "emotion": "Frustrated"},','  "evaluation": {"communication": 25, "productKnowledge": 35, "empathy": 25, "compliance": 15},','  "transitions": [{"condition": "successful_resolution", "nextState": "S04"},','                  {"condition": "insufficient_information", "nextState": "S03_RETRY"}]','}'])
    doc.add_heading("Assessment and adaptive learning",1)
    doc.add_picture(str(ASSETS/"learning_loop.png"), width=Inches(6.7)); cap=doc.add_paragraph("Figure 3. Competency-development loop."); cap.alignment=WD_ALIGN_PARAGRAPH.CENTER
    doc.add_paragraph("Assessment works at three levels: state, scenario and competency profile. A state score assesses the measures relevant to that step; a scenario report explains strengths and gaps; a competency profile aggregates results from multiple sessions. Scores must be accompanied by behaviour evidence, matched rubric criteria and human-review capability for consequential decisions.")
    add_table(doc, [["Example measurement","Purpose"],["Communication","Clarity, structure and listening"],["Empathy","Acknowledgement of the customer situation"],["Product knowledge","Accurate policy and product explanation"],["Problem solving","Relevant investigation and resolution"],["Compliance","Completion of mandatory behaviours"],["Response efficiency","Timely, focused progress"]])
    doc.add_heading("MVP",1)
    doc.add_paragraph("The first product is an AI Customer Service Training Simulator. It begins with text interaction and one fully worked customer-complaint scenario rather than a complete learning management system.")
    add_table(doc, [["Module","MVP capability"],["Authentication","Expert, trainee and administrator roles"],["Scenario designer","Visual creation and editing of states and transitions"],["AI persona","One configurable AI customer"],["Runtime","State-machine session execution and dynamic text conversation"],["Assessment","State scores, evidence and transition checks"],["Reporting","Final score, feedback and competency view"],["Versioning","Immutable published scenario versions"]])
    doc.add_heading("Deferred beyond MVP",2)
    add_bullets(doc,["Voice conversations and video avatars.","Multi-person collaborative authoring.","Expert marketplace and full LMS functions.","Complex employee management and fully automatic multi-industry course generation.","Advanced adaptive-learning automation."])
    doc.add_heading("Technical design",1)
    add_table(doc, [["Layer","Recommendation","Purpose"],["Frontend","Next.js and TypeScript","Expert, trainee and administrator portals"],["Workflow canvas","React Flow","States, links, branches and properties"],["Backend","ASP.NET Core Web API","Business and session logic"],["Data","Azure SQL","Scenarios, sessions, scores and competencies"],["AI","Azure OpenAI or OpenAI API","Dialogue and controlled rubric analysis"],["Real-time","SignalR","Interactive session updates"],["Voice later","Speech to text and text to speech","Voice training"],["Hosting","Azure App Service and Blob Storage","Application and artifacts"]])
    doc.add_heading("Core data model",2)
    add_bullets(doc,["Scenarios and ScenarioVersions","ScenarioStates and StateTransitions","AI Personas, Measurements and StateMeasurements","TrainingSessions, SessionStates and Interactions","Assessments, AssessmentEvidence and CompetencyProfiles"])
    doc.add_paragraph("Published scenarios must be versioned. Every training session records its exact scenario version. An assessment preserves evidence and rationale, not merely a number.")
    doc.add_heading("Market and commercial direction",1)
    doc.add_paragraph("The market already includes AI roleplay products such as Zenarate, Second Nature, SymTrain, Yoodli and Mursion. A generic customer simulator is not enough differentiation. The strategic position is an expert-defined, reusable scenario model coupled with a dependable state engine and evidence-based competency assessment.")
    add_table(doc, [["Priority market","Why"],["Call centre and customer service","Clear scenarios and repeatable measures; strongest first MVP candidate"],["Aged care and healthcare","Communication value, but needs strict validation, safety and privacy controls"],["Sales and business development","Roleplay, discovery and objection-handling use cases"],["Leadership and management","Difficult conversations, coaching and performance discussions"],["Vocational education","Practical skills and competency assessment"]])
    doc.add_heading("Critical validation questions",1)
    add_bullets(doc,["Will domain experts author scenarios if the visual designer is sufficiently simple?","Will organisations pay for lower onboarding cost and faster time to competence?","Will managers trust scores that show clear evidence and organisation-specific rubrics?","Can privacy, access, retention and human-review expectations be met for Australian enterprise customers?"])
    doc.add_heading("Delivery sequence",1)
    add_bullets(doc,["Product design: user roles, end-to-end workflow and scenario schema.","Technical design: database, versioned Scenario JSON, APIs, state engine and AI boundaries.","Implementation: create the Next.js and .NET solution, then deliver the angry-customer demo."])
    doc.add_paragraph("The original estimate for a focused text-only, single-industry MVP was approximately seven to ten weeks for one developer using AI programming tools. It is a planning estimate, not a commitment.")
    doc.add_heading("Conversation visual references",1)
    doc.add_paragraph("The shared conversation displayed visual references for AI customer simulators, workflow/state machines, contact-centre training, scenario design and React Flow. The source page exposes those visuals as third-party preview cards rather than transferable image files. The three diagrams in this document preserve their relevant product-design information in an editable project archive.")
    OUT.parent.mkdir(exist_ok=True)
    doc.save(OUT)
    print(OUT)

if __name__ == "__main__": build()
