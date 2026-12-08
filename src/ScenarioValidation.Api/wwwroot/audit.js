const $ = (id) => document.getElementById(id);

async function loadEvents() {
  const identity = $("identity").value;
  localStorage.setItem("trainingUser", identity);
  $("message").textContent = "Loading audit events...";
  const response = await fetch(`/api/audit-events?limit=${encodeURIComponent($("limit").value)}`, { headers: { "X-Training-User": identity } });
  const items = await response.json().catch(() => ({}));
  if (!response.ok) throw new Error(items.message || `Request failed (${response.status}).`);
  const body = $("events"); body.replaceChildren();
  if (!items.length) { const row=document.createElement("tr"); const cell=document.createElement("td"); cell.colSpan=6; cell.textContent="No audit events have been recorded for this organisation yet."; row.append(cell); body.append(row); }
  for (const item of items) {
    const row = document.createElement("tr");
    const details = item.metadataJson ? safeDetails(item.metadataJson) : "—";
    for (const value of [new Date(item.occurredAtUtc).toLocaleString(), item.actorUserId, item.action, `${item.resourceType}: ${item.resourceId}`, item.outcome, details]) { const cell=document.createElement("td"); cell.textContent=value; row.append(cell); }
    body.append(row);
  }
  $("message").textContent = `${items.length} event(s) shown for this organisation.`;
}

function safeDetails(json) { try { return JSON.stringify(JSON.parse(json)); } catch { return "Recorded metadata"; } }
$("refresh").addEventListener("click", () => loadEvents().catch(error => $("message").textContent = error.message));
$("limit").addEventListener("change", () => loadEvents().catch(error => $("message").textContent = error.message));
loadEvents().catch(error => $("message").textContent = error.message);
