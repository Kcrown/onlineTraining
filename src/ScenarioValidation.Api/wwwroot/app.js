const state = { session: null };
const $ = (id) => document.getElementById(id);
const authHeaders = { "X-Training-User": localStorage.getItem("trainingUser") || "trainee-demo" };

function addMessage(kind, label, text) {
  if (!text) return;
  const messages = $("messages");
  messages.querySelector(".empty-state")?.remove();
  const item = document.createElement("li");
  item.className = `message ${kind}`;
  item.innerHTML = `<strong>${label}</strong><span></span>`;
  item.querySelector("span").textContent = text;
  messages.append(item);
  messages.scrollTop = messages.scrollHeight;
}

function updateSession(session) {
  state.session = session;
  $("state-value").textContent = session.currentStateId;
  $("attempt-value").textContent = session.attempt;
  $("status-value").textContent = session.status.replace("_", " ");
  $("score-value").textContent = session.latestScore ?? "—";
  $("status-pill").textContent = session.status.replace("_", " ");
  $("chat-title").textContent = `State: ${session.currentStateId}`;
  $("feedback").textContent = session.feedback || "No response submitted yet.";
  renderEvidence(session.latestAssessment);
  const active = session.status === "active";
  $("response").disabled = !active;
  $("send-button").disabled = !active;
}

function renderEvidence(assessment) {
  const evidence = $("evidence");
  evidence.replaceChildren();
  if (!assessment) { evidence.innerHTML = "<li>Evidence will appear after your response.</li>"; return; }
  for (const item of assessment.evidence) {
    const row = document.createElement("li");
    row.className = item.met ? "met" : "missed";
    row.textContent = `${item.measurementId}: ${item.met ? "met" : "not met"}`;
    evidence.append(row);
  }
  for (const rule of assessment.criticalRuleChecks) {
    const row = document.createElement("li");
    row.className = rule.passed ? "met" : "missed";
    row.textContent = `${rule.ruleId}: ${rule.passed ? "passed" : "failed"}`;
    evidence.append(row);
  }
}

async function readResponse(response) {
  const body = await response.json().catch(() => ({}));
  if (!response.ok) throw new Error(body.message || `Request failed (${response.status}).`);
  return body;
}

$("start-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const button = $("start-button");
  button.disabled = true;
  $("setup-message").textContent = "Starting session…";
  try {
    const session = await readResponse(await fetch("/api/training-sessions", {
      method: "POST", headers: { "Content-Type": "application/json", ...authHeaders },
      body: JSON.stringify({ scenarioId: $("scenario-id").value.trim(), scenarioVersion: $("scenario-version").value.trim(), traineeId: $("trainee-id").value.trim() })
    }));
    $("messages").replaceChildren();
    updateSession(session);
    addMessage("customer", "Customer", session.customerMessage);
    $("setup-message").textContent = "Session started.";
    $("response").focus();
  } catch (error) { $("setup-message").textContent = error.message; }
  finally { button.disabled = false; }
});

$("response-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const text = $("response").value.trim();
  if (!text || !state.session) return;
  $("send-button").disabled = true;
  try {
    addMessage("trainee", "You", text);
    const session = await readResponse(await fetch(`/api/training-sessions/${encodeURIComponent(state.session.sessionId)}/responses`, {
      method: "POST", headers: { "Content-Type": "application/json", ...authHeaders }, body: JSON.stringify({ response: text })
    }));
    $("response").value = "";
    updateSession(session);
    addMessage("customer", "Customer", session.customerMessage);
  } catch (error) { $("feedback").textContent = error.message; }
  finally { if (state.session?.status === "active") $("send-button").disabled = false; }
});
