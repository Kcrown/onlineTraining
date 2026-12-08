const $ = (id) => document.getElementById(id);
const authHeaders = { "X-Training-User": localStorage.getItem("trainingUser") || "trainer-demo" };
const percent = (value) => `${Number(value || 0).toFixed(1)}%`;
const score = (value) => value === null || value === undefined ? "—" : Number(value).toFixed(1);
async function loadReport() {
  $("report-message").textContent = "Loading report data...";
  try {
    const response = await fetch("/api/reports/overview", { headers: authHeaders }); const report = await response.json(); if (!response.ok) throw new Error(report.message || "Unable to load report data.");
    $("total").textContent = report.totalSessions; $("completion").textContent = percent(report.completionRate); $("average").textContent = score(report.averageLatestScore); $("needs-review").textContent = report.needsReviewSessions;
    renderCompetencies(report.competencies); renderScenarios(report.scenarios); renderTrainees(report.trainees); $("report-message").textContent = `Report refreshed. ${report.totalSessions} session(s) included.`;
  } catch (error) { $("report-message").textContent = error.message; }
}
function renderCompetencies(items) { const target=$("competencies"); target.replaceChildren(); if(!items.length){target.innerHTML='<p class="empty">No assessment evidence is available yet.</p>';return;} for(const item of items){const row=document.createElement("div");row.className="bar-row";const label=document.createElement("span");label.className="bar-label";label.textContent=item.measurementId;const track=document.createElement("div");track.className="bar-track";const fill=document.createElement("div");fill.className="bar-fill";fill.style.width=`${Math.min(100,Number(item.metRate))}%`;track.append(fill);const rate=document.createElement("span");rate.className="bar-rate";rate.textContent=percent(item.metRate);row.append(label,track,rate);target.append(row);}}
function cell(row,text){const td=document.createElement("td");td.textContent=text;row.append(td)}
function renderScenarios(items){const target=$("scenarios");target.replaceChildren();for(const item of items){const row=document.createElement("tr");cell(row,item.scenarioName);cell(row,item.sessionCount);cell(row,`${item.completedCount} (${percent(item.completionRate)})`);cell(row,item.needsReviewCount);cell(row,score(item.averageLatestScore));target.append(row)}}
function renderTrainees(items){const target=$("trainees");target.replaceChildren();for(const item of items){const row=document.createElement("tr");cell(row,item.traineeId);cell(row,item.sessionCount);cell(row,item.completedCount);cell(row,item.needsReviewCount);cell(row,item.reviewedCount);cell(row,score(item.averageLatestScore));target.append(row)}}
$("refresh").addEventListener("click",loadReport);loadReport();
