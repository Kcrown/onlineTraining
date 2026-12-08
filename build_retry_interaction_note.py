from pathlib import Path
from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor

OUT = Path(__file__).parent / 'docs' / 'Scenario Retry and Interaction Design Notes.docx'
NAVY = '17365D'

def shade(cell):
    p = cell._tc.get_or_add_tcPr(); e = OxmlElement('w:shd'); e.set(qn('w:fill'), NAVY); p.append(e)

def table(doc, rows):
    t = doc.add_table(rows=len(rows), cols=len(rows[0])); t.style = 'Table Grid'; t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, row in enumerate(rows):
        for j, value in enumerate(row):
            cell = t.cell(i,j); cell.text = value; cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            for p in cell.paragraphs:
                p.paragraph_format.space_after = Pt(2)
                for r in p.runs:
                    r.font.size = Pt(9); r.bold = i == 0
                    if i == 0: r.font.color.rgb = RGBColor(255,255,255)
            if i == 0: shade(cell)
    doc.add_paragraph()

doc = Document()
sec = doc.sections[0]; sec.top_margin = Inches(.75); sec.bottom_margin = Inches(.75); sec.left_margin = Inches(.8); sec.right_margin = Inches(.8)
doc.styles['Normal'].font.name = 'Aptos'; doc.styles['Normal'].font.size = Pt(10.5)
for s in ['Title','Heading 1','Heading 2']:
    doc.styles[s].font.name = 'Aptos'; doc.styles[s].font.color.rgb = RGBColor(0,0,0)

p = doc.add_paragraph(style='Title'); p.alignment = WD_ALIGN_PARAGRAPH.CENTER; p.add_run('Scenario Retry and Interaction Design Notes')
p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER; p.add_run('AI Scenario Training Platform  |  English and Chinese').italic = True

doc.add_heading('1 Retry Behaviour', 1)
doc.add_paragraph('English: A retry does not restart the entire scenario. The learner remains in the same logical state, while the AI produces a different customer response based on the behaviour the learner missed.')
doc.add_paragraph('中文：重试不代表重新开始整个 Scenario。学员仍然停留在同一个逻辑 State，但是 AI 会根据学员遗漏的行为，生成不同的客户回应。')
table(doc, [
    ['Attempt', 'Customer response', 'Learning objective'],
    ['S01 attempt 1', '“I have been charged twice and nobody has helped me.”', 'Professional greeting, ownership and empathy'],
    ['S01 attempt 2', '“Hello? Are you actually going to help me?”', 'The same objective, but with different pressure and wording']
])
doc.add_paragraph('English: Record this as `stateId: S01`, `attempt: 2`, `retryReason: missing_empathy`. It is not a new scenario.')
doc.add_paragraph('中文：技术上记录为 `stateId: S01`、`attempt: 2`、`retryReason: missing_empathy`。这不是一个新的 Scenario。')

doc.add_heading('2 When to Use a Separate Retry State', 1)
doc.add_paragraph('English: Use the same state when the objective is unchanged. Use a separate retry branch only when the objective or situation changes materially. For example, after a trainee fails to request the required transaction details in S03 Investigate, an S03 Retry branch can make the customer more resistant and require the trainee to explain why the information is needed.')
doc.add_paragraph('中文：如果学习目标不变，就保留在同一个 State。只有当学习目标或情境明显改变时，才使用独立的 Retry 分支。例如，学员在 S03 Investigate 没有询问必要的交易资料时，S03 Retry 分支可以让客户更不耐烦，并要求学员解释为什么需要这些资料。')

doc.add_heading('3 AI and Workflow Responsibilities', 1)
table(doc, [
    ['Component', 'English responsibility', '中文职责'],
    ['Expert', 'Defines states, allowed transitions, rules and scoring rubrics.', '定义 State、允许的跳转、规则和评分标准。'],
    ['AI', 'Roleplays the customer; evaluates evidence; suggests the next action.', '扮演客户；分析回答证据；建议下一步。'],
    ['Workflow Engine', 'Validates fixed rules and is the only component that commits the next state.', '验证固定规则，并且是唯一可以正式切换 State 的组件。']
])
doc.add_paragraph('English: AI returns scores, evidence, missed behaviours, critical-rule checks and a suggested next state. The system validates these before allowing progression.')
doc.add_paragraph('中文：AI 返回分数、回答证据、遗漏行为、关键规则检查结果和建议的下一状态。系统验证后才允许进入下一步。')

doc.add_heading('4 Trainee Response Modes', 1)
table(doc, [
    ['Interaction mode', 'English', '中文'],
    ['free_text', 'The trainee writes their own response. Best for communication, empathy and problem solving.', '学员自行输入回答。最适合评估沟通、同理心和解决问题能力。'],
    ['single_choice', 'The trainee selects the best answer from, for example, four options. Useful for beginners, product knowledge and compliance.', '学员从例如四个选项中选择最佳答案。适合初学者、产品知识和合规培训。'],
    ['multi_choice', 'The trainee selects every appropriate action. Useful for process and safety checks.', '学员选择所有正确的处理步骤。适合流程和安全检查。']
])
doc.add_heading('5 MVP Recommendation', 1)
doc.add_paragraph('English: Support both single choice and free text. Build single choice first because it is deterministic and easy to test. Add free text next because it is the core AI-powered capability and produces more realistic training.')
doc.add_paragraph('中文：建议同时支持 single choice 和 free text。先实现 single choice，因为规则明确、容易测试；之后加入 free text，因为它是产品最核心的 AI 功能，也更接近真实工作情境。')

OUT.parent.mkdir(exist_ok=True)
doc.save(OUT)
print(OUT)
