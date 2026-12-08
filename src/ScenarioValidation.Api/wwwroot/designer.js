const $ = (id) => document.getElementById(id);
let selectedStateId = null;
const authHeaders = { "X-Training-User": localStorage.getItem("trainingUser") || "expert-demo" };

function setMessage(message) { $("action-message").textContent = message; }
function currentDraftId() { return $("draft-id").value.trim(); }
function readDefinition() {
  try { return JSON.parse($("definition").value); }
  catch { throw new Error("The scenario definition is not valid JSON."); }
}
function writeDefinition(definition) {
  $("definition").value = JSON.stringify(definition, null, 2);
  renderGraph(definition);
}
async function api(path, options = {}) {
  options.headers = { ...authHeaders, ...(options.headers || {}) };
  const response = await fetch(path, options);
  const body = await response.json().catch(() => ({}));
  if (!response.ok) throw new Error(body.message || `Request failed (${response.status}).`);
  return body;
}
function renderValidation(validation) {
  const list = $("validation-list");
  list.replaceChildren();
  if (!validation) { list.innerHTML = "<li>No validation results yet.</li>"; return; }
  if (validation.isValid) {
    const item = document.createElement("li"); item.className = "success"; item.textContent = "Valid scenario definition."; list.append(item);
  }
  for (const issue of validation.errors || []) addIssue("error", issue);
  for (const issue of validation.warnings || []) addIssue("warning", issue);
}
function addIssue(type, issue) { const item = document.createElement("li"); item.className = type; item.textContent = `${issue.path}: ${issue.message}`; $("validation-list").append(item); }
function renderGraph(definition) {
  const graph = $("graph"); graph.replaceChildren();
  const states = definition?.states || [];
  $("graph-summary").textContent = states.length ? `${states.length} states` : "No states loaded";
  if (!states.length) { graph.innerHTML = "<p class=\"placeholder\">Your state graph will appear here.</p>"; return; }
  const transitions = definition.transitions || [];
  states.forEach((state, index) => {
    const node = document.createElement("button"); node.type = "button"; node.className = `state-node ${state.id === selectedStateId ? "selected" : ""}`;
    const id = document.createElement("span"); id.className = "id"; id.textContent = state.id || "Unnamed state";
    const title = document.createElement("h3"); title.textContent = state.name || "Unnamed state";
    const description = document.createElement("p"); description.textContent = state.objective || state.type || "No objective defined.";
    node.append(id, title, description); node.addEventListener("click", () => { selectedStateId = state.id; renderGraph(definition); inspectState(state, transitions); }); graph.append(node);
    if (index < states.length - 1) {
      const outgoing = transitions.filter((item) => item.fromStateId === state.id);
      const connector = document.createElement("div"); connector.className = "connector"; connector.textContent = outgoing[0]?.condition?.minimumScore ? `≥ ${outgoing[0].condition.minimumScore}` : "next"; graph.append(connector);
    }
  });
}
function inspectState(state, transitions) {
  const preview = $("preview"); preview.replaceChildren();
  const title = document.createElement("h3"); title.textContent = `${state.id || "State"} — ${state.name || "Unnamed"}`;
  const objective = document.createElement("p"); objective.textContent = state.objective || "No objective defined.";
  const interaction = document.createElement("p"); interaction.textContent = `Interaction: ${state.interaction?.mode || "not configured"}`;
  const customer = document.createElement("p"); customer.textContent = `Customer: ${state.aiPersona?.emotion || "—"} — ${state.aiPersona?.context || "not configured"}`;
  const heading = document.createElement("h3"); heading.textContent = "Outgoing transitions";
  const list = document.createElement("ul"); const outgoing = transitions.filter((item) => item.fromStateId === state.id);
  if (!outgoing.length) { const item = document.createElement("li"); item.textContent = "No outgoing transitions."; list.append(item); }
  outgoing.forEach((item) => { const li = document.createElement("li"); li.textContent = `${item.toStateId} (${item.condition?.type || "condition"}${item.condition?.minimumScore ? ` ≥ ${item.condition.minimumScore}` : ""})`; list.append(li); });
  preview.append(title, objective, interaction, customer, heading, list);
}
function applyDraft(draft, message) {
  writeDefinition(draft.definition); renderValidation(draft.validation); $("draft-state").textContent = `Draft: ${draft.draftId}`; setMessage(message);
}

$("load-template").addEventListener("click", async () => {
  try { writeDefinition(await api("/api/scenario-templates/angry-customer")); renderValidation(null); $("draft-state").textContent = "Template loaded"; setMessage("Reference template loaded. Give it a draft ID and create the draft."); }
  catch (error) { setMessage(error.message); }
});
$("create-draft").addEventListener("click", async () => {
  try { const draft = await api("/api/scenario-drafts", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ draftId: currentDraftId(), definition: readDefinition() }) }); applyDraft(draft, "Draft created. You can now edit and save it."); }
  catch (error) { setMessage(error.message); }
});
$("load-draft").addEventListener("click", async () => {
  try { const draft = await api(`/api/scenario-drafts/${encodeURIComponent(currentDraftId())}`); applyDraft(draft, "Draft loaded."); }
  catch (error) { setMessage(error.message); }
});
$("save-draft").addEventListener("click", async () => {
  try { const draft = await api(`/api/scenario-drafts/${encodeURIComponent(currentDraftId())}`, { method: "PUT", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ definition: readDefinition() }) }); applyDraft(draft, draft.validation.isValid ? "Draft saved and valid." : "Draft saved. Resolve the highlighted validation issues before publishing."); }
  catch (error) { setMessage(error.message); }
});
$("validate-draft").addEventListener("click", async () => {
  try { const draft = await api(`/api/scenario-drafts/${encodeURIComponent(currentDraftId())}`); renderValidation(draft.validation); renderGraph(draft.definition); setMessage(draft.validation.isValid ? "Draft is valid." : "Draft has validation issues."); }
  catch (error) { setMessage(error.message); }
});
$("preview-draft").addEventListener("click", async () => {
  try { const result = await api(`/api/scenario-drafts/${encodeURIComponent(currentDraftId())}/preview`, { method: "POST" }); renderValidation(result.validation); if (!result.isValid) { setMessage("Preview is unavailable until the draft is valid."); return; } selectedStateId = result.preview.startStateId; renderGraph(readDefinition()); inspectState(result.preview.startState, result.preview.outgoingTransitions.map((item) => ({ fromStateId: result.preview.startStateId, toStateId: item.toStateId, condition: { type: item.conditionType, minimumScore: item.minimumScore } }))); setMessage("Start-state preview loaded."); }
  catch (error) { setMessage(error.message); }
});
$("publish-draft").addEventListener("click", async () => {
  try { const result = await api(`/api/scenario-drafts/${encodeURIComponent(currentDraftId())}/publish`, { method: "POST" }); setMessage(`Published ${result.scenarioId} version ${result.version}. It is now available in the trainee runtime.`); $("draft-state").textContent = "Published"; }
  catch (error) { setMessage(error.message); }
});
$("definition").addEventListener("input", () => { try { renderGraph(readDefinition()); } catch { $("graph-summary").textContent = "Fix JSON to update graph"; } });
