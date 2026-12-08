from pathlib import Path
from docx import Document
from docx.enum.text import WD_BREAK, WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Pt, RGBColor

ROOT=Path(__file__).parent
src=ROOT/'docs'/'AI Scenario Training Platform Concept.docx'
out=ROOT/'docs'/'AI Scenario Training Platform Conversation Archive.docx'
NAVY='17365D'

def shade(c, fill):
    p=c._tc.get_or_add_tcPr(); e=OxmlElement('w:shd'); e.set(qn('w:fill'),fill); p.append(e)
def table(doc, rows):
    t=doc.add_table(rows=len(rows),cols=len(rows[0])); t.style='Table Grid'; t.alignment=WD_TABLE_ALIGNMENT.CENTER
    for i,row in enumerate(rows):
        for j,v in enumerate(row):
            c=t.cell(i,j); c.text=str(v); c.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
            for p in c.paragraphs:
                p.paragraph_format.space_after=Pt(2)
                for r in p.runs:
                    r.font.size=Pt(9); r.bold=(i==0)
                    if i==0:r.font.color.rgb=RGBColor(255,255,255)
            if i==0:shade(c,NAVY)
    doc.add_paragraph()
def bullet(doc, text): doc.add_paragraph(text,style='List Bullet')

d=Document(src)
d.add_paragraph().add_run().add_break(WD_BREAK.PAGE)
d.add_heading('Detailed Conversation Capture',0)
d.add_paragraph('This appendix preserves the original prompts, all substantive tables, examples, technical configurations and visual reference labels from the shared conversation. It is intended as a durable working archive for the project.')
d.add_heading('Original User Prompt',1)
d.add_paragraph('有个想法就是先做这个所谓的 online training 这样的一个 concept。这个 concept 以前就有了，但是一直没有实现。可能现在 AI 出来之后实现更容易些。它主要的思想就是做一个 expert portal。expert 通过 portal 提供工具，design 一个 scenario。例如 training call centre operator 的 skills、soft skills、如何回答 customer questions、如何提供数据。expert 设计不同的 model，类似 state model。每个 state 包含不同 measure，例如 customer 满意度、专业知识和速度。trainee 回答问题后，model 根据不同 measure 给分，移动到下一个 state，反复十个步骤，最终给出结果和评判。这个构想是否有开发价值，市场是否有需求？')
d.add_heading('Original Design Choices',1)
d.add_paragraph('我对这个 AI Scenario based Training Platform 的设计选择是：1. Expert Designer: visual；2. Trainee Interaction: dynamic；3. Assessment: combined。请根据这些选择继续设计产品架构和 MVP。')
d.add_heading('Call Centre Example State Sequence',1)
table(d,[['State','场景','主要考核内容'],['S1','接听电话','礼貌和专业'],['S2','理解客户问题','Listening'],['S3','识别客户情绪','Empathy'],['S4','询问更多信息','Communication'],['S5','查找相关资料','Product Knowledge'],['S6','解释解决方案','Accuracy'],['S7','处理客户异议','Problem Solving'],['S8','客户仍然不满意','Conflict Resolution'],['S9','提出最终方案','Decision Making'],['S10','结束通话','Customer Satisfaction']])
d.add_heading('Interaction and Example Scoring',1)
d.add_paragraph('Example AI customer: “I have been charged twice for the same service. I have called three times already, and nobody has fixed this problem.” Trainee interaction may be text, voice or interactive tasks. The next state is not necessarily fixed; effective performance can advance, while inadequate performance can route to supplementary practice.')
table(d,[['Measurement','Example score'],['Customer Satisfaction','75'],['Communication Skills','85'],['Product Knowledge','60'],['Problem Solving','70'],['Response Efficiency','90']])
d.add_heading('Direct Competitor Notes',1)
table(d,[['Product','Relevant focus'],['Zenarate','Contact-centre simulations across phone, chat, email and software tools; AI customer simulation and assessment'],['Second Nature','AI customer roleplay, voice practice, feedback and certification'],['SymTrain','Contact-centre and BPO training built from real service records'],['Yoodli','Communication, presentation, sales and customer-service coaching; voice/video roleplay'],['Mursion','Soft skills, leadership, conflict resolution and interpersonal communication'],['Other references','Virti, VirtualSpeech and Mindtickle']])
d.add_heading('Differentiation Matrix',1)
table(d,[['Function','Common market capability','Priority direction'],['Scenario Design','Available','Experts visually design complete, reusable scenarios'],['AI Conversation','Available','Dynamic multi-role and multi-turn interaction'],['Scoring','Available','Multi-dimensional configurable scoring model'],['State Transition','Partial','Independent general-purpose workflow engine'],['Competency Model','Partial','Long-term competency profile and growth tracking'],['Training Adaptation','Partial','Training changes based on identified skill gaps'],['Expert Portal','Available','Experts create and publish reusable training models']])
d.add_heading('Three Models',1)
d.add_paragraph('Scenario State Model: each state has Entry Condition, AI Persona, Scenario Context, Expected Behaviour, Evaluation Rules, Transition Rules and Exit Condition. Example: the customer accepts the solution and moves forward; otherwise the workflow enters an alternative or retry branch.')
table(d,[['Competency','Illustrative profile'],['Communication','85/100'],['Product Knowledge','65/100'],['Empathy','90/100'],['Problem Solving','72/100'],['Compliance','95/100'],['Response Efficiency','80/100']])
d.add_paragraph('Adaptive Training Model: a profile such as Communication 90, Knowledge 55, Empathy 85 and Compliance 95 results in targeted knowledge scenarios, more information-retrieval questions, rising difficulty, re-assessment and comparison over time.')
d.add_heading('Markets and Commercial Model',1)
table(d,[['Market','Training examples'],['Call Centre and Customer Service','Complaints, communication, product knowledge, compliance, resolution'],['Aged Care and Healthcare','Resident/family communication, complaints, emergency communication, care processes'],['Sales and Business Development','Discovery, product presentation, negotiation, objection handling'],['Leadership and Management','Performance discussions, conflict and difficult conversations'],['Education and Vocational Training','Practical skills, customer service, student support, capability assessment']])
table(d,[['Commercial model','Illustrative value'],['Small Business','AUD 199 to 399 per month'],['Professional','AUD 499 to 999 per month'],['Enterprise','AUD 2,000+ per month'],['Expert Scenario Marketplace','Revenue share on sales']])
d.add_heading('Detailed Runtime Rules',1)
bullet(d,'AI owns conversation behaviour; the workflow engine owns state transitions.')
bullet(d,'Supported transition conditions: score-based, behaviour-based and expert-defined.')
bullet(d,'Critical rules override total scores. For example, a banking learner who omits identity verification must not pass merely because the total score is 80.')
bullet(d,'Each AI interaction receives a controlled context: scenario, current state, state objective, customer persona, emotion, expected behaviours, conversation history and allowed next states.')
d.add_heading('State Configuration Example',1)
table(d,[['Field','Example'],['State','S03 Understanding Customer Problem'],['AI persona','Angry Customer, frustrated'],['Expected behaviours','Listen carefully; ask relevant questions; show empathy; avoid assumptions'],['Measurement weights','Communication 25%; Empathy 30%; Problem Understanding 30%; Professionalism 15%']])
d.add_heading('Assessment Detail',1)
table(d,[['Level','Captured output'],['State level','Per-state, measurement-specific scores and evidence'],['Scenario level','Overall score, strengths, improvement areas and recommendation'],['Competency profile','Cross-session capability trend; distinct from a one-off training score']])
table(d,[['State','Communication','Empathy','Knowledge','Total'],['S1','90','85','80','85'],['S2','80','90','75','82'],['S3','85','80','65','75'],['S4','90','85','80','85']])
d.add_heading('Data Model and API Capture',1)
table(d,[['Entity','Key data'],['Scenario','ScenarioId, Name, Description, Version, Status'],['ScenarioState','StateId, ScenarioId, StateType, Configuration'],['StateTransition','FromState, ToState, Condition'],['StateMeasurement','MeasurementId, Weight, Criteria'],['TrainingSession','SessionId, UserId, ScenarioVersion, Status, StartedAt, CompletedAt'],['Interaction','Message, speaker, timestamp'],['Assessment','Scores, evidence, feedback'],['CompetencyProfile','UserId, CompetencyId, CurrentScore, History']])
table(d,[['API','Purpose'],['POST /api/scenarios','Create scenario'],['GET /api/scenarios/{id}','Get scenario'],['PUT /api/scenarios/{id}','Update scenario'],['POST /api/scenarios/{id}/publish','Publish scenario'],['GET /api/scenarios/{id}/definition','Get versioned definition'],['POST /api/training-sessions','Start training'],['POST /api/training-sessions/{id}/messages','Send trainee response'],['GET /api/training-sessions/{id}/state','Get current state'],['GET /api/training-sessions/{id}/assessment','Get assessment'],['GET /api/users/{id}/competencies','Get competency profile']])
d.add_heading('MVP Phases and Boundaries',1)
table(d,[['Phase','Scope'],['1','Text interaction and complete state-machine execution'],['2','AI customer persona and dynamic responses'],['3','Multi-dimensional scoring and reporting'],['4','Voice conversation'],['5','Adaptive training']])
d.add_paragraph('Deferred from the initial release: voice, video avatar, collaborative authoring, marketplace, full LMS, complex employee administration, automatic all-industry course generation and advanced adaptive learning.')
d.add_heading('Visual References Found in the Shared Chat',1)
d.add_paragraph('The original chat contained third-party preview images labelled: Evolve agent training with the AI powered Bell Customer Simulator; States and Activities WorkflowEngine; Zenarate Call Analyzer; Second Nature; Yoodli AI; Mursion simulation; customer service recruitment; aged-care experiential training; sales roleplay; corporate training; ReflexAI contact-centre training; React Flow examples; an angry customer support image; customer engagement platform; Symfony workflows and state machines; and AI agent framework comparison. The shared page presents them as remote preview cards, so this archive retains their labels and the diagrams in the main document rather than embedding unexportable external thumbnails.')
d.save(out)
print(out)
