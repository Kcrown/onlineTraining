from pathlib import Path
from docx import Document
from docx.shared import Pt

path = Path(__file__).resolve().parents[1] / "docs" / "AI Scenario Training Platform Visual Scenario Designer Implementation Plan.docx"
doc = Document(path)

def heading(text):
    p = doc.add_paragraph(style="Heading 1")
    p.paragraph_format.space_before = Pt(14)
    p.paragraph_format.space_after = Pt(6)
    p.add_run(text)

def body(text):
    p = doc.add_paragraph(text)
    p.paragraph_format.space_after = Pt(7)
    p.paragraph_format.line_spacing = 1.12
    for run in p.runs:
        run.font.size = Pt(10.5)

def bullet(text):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.space_after = Pt(3)
    p.add_run(text).font.size = Pt(10.5)

heading("18 Three layer scoring design")
body("Decision: the Designer will expose scoring at scenario, state and transition level. This separates what the platform assesses, how a particular training step is assessed, and the score required to progress. The model must remain visible to authors without requiring routine editing of Advanced JSON.")

heading("19 Scenario measures")
body("Scenario measures are reusable assessment dimensions defined once for the whole scenario. Examples for a retail sales scenario include needs discovery, product recommendation, objection handling, ethical selling and closing. Each measure has a stable ID, display name and description. The Designer will provide a Scenario measures panel beside scenario metadata where an Expert can add, edit and remove measures.")

heading("20 State assessment")
body("Each interaction state selects the scenario measures relevant to that step. For every selected measure, the Expert defines its relative weight and the evidence or criteria expected from the trainee response. For example, a Handle hesitation state could assess empathy at 30 percent, objection handling at 50 percent and ethical selling at 20 percent. The State editor will include a State assessment section to add and remove measures, set weights, and record criteria. Optional critical rules remain visible and are evaluated by the runtime.")

heading("21 Transition pass scores")
body("Each transition defines the minimum score required to leave its source state and move to its target state. The visual canvas will continue to show this as an editable score threshold on the transition. A default of 70 is appropriate for ordinary progression, but Experts can set a different value per transition. The runtime uses the state assessment result and transition threshold to progress, retry, offer configured assistance, or route the session for trainer review.")

heading("22 Overall scenario result")
body("The final scenario result will be calculated from completed state assessments using their configured weights. Reports should present both the overall score and individual measure scores so trainers and trainees can distinguish, for example, strong product knowledge from weaker objection handling. Assistance, retries, critical-rule failures and trainer review must remain recorded separately and must not be hidden by a passing aggregate score.")

heading("23 Author workflow")
for text in [
    "Define reusable scenario measures.",
    "Assign relevant measures, weights and criteria to each state.",
    "Set the minimum score on each transition.",
    "Validate the definition, then publish an immutable scenario version.",
]: bullet(text)
body("This scoring model is the next Visual Scenario Designer increment. It preserves Scenario JSON as the source of truth and leaves evaluation, retry policy and progression decisions with the existing runtime.")
doc.save(path)
