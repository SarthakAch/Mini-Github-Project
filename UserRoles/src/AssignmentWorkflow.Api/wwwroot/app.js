(() => {
  const SESSION_KEY_STORAGE = "assignmentStudio.registrationKey";

  const state = {
    role: "Admin",
    adminKey: sessionStorage.getItem(SESSION_KEY_STORAGE) || "",
    users: [],
    activeUserId: "",
    allowRoleMismatch: false,
    assignments: [],
    selectedInstructorAssignmentId: "",
    selectedStudentAssignmentId: "",
    acceptedReposByKey: {},
    traces: []
  };

  const els = {
    roleTabs: document.querySelectorAll(".role-tab"),
    workspaces: document.querySelectorAll(".workspace"),
    activeUserSelect: document.getElementById("activeUserSelect"),
    allowRoleMismatch: document.getElementById("allowRoleMismatch"),
    globalBanner: document.getElementById("globalBanner"),
    adminKeyInput: document.getElementById("adminKeyInput"),
    connectAdminBtn: document.getElementById("connectAdminBtn"),
    registerUserForm: document.getElementById("registerUserForm"),
    newUserName: document.getElementById("newUserName"),
    newUserRole: document.getElementById("newUserRole"),
    refreshUsersBtn: document.getElementById("refreshUsersBtn"),
    usersListContainer: document.getElementById("usersListContainer"),
    refreshInstructorBtn: document.getElementById("refreshInstructorBtn"),
    createAssignmentForm: document.getElementById("createAssignmentForm"),
    assignmentName: document.getElementById("assignmentName"),
    assignmentDescription: document.getElementById("assignmentDescription"),
    assignmentDueDate: document.getElementById("assignmentDueDate"),
    instructorAssignmentsList: document.getElementById("instructorAssignmentsList"),
    instructorReviewPanel: document.getElementById("instructorReviewPanel"),
    reviewPanelTitle: document.getElementById("reviewPanelTitle"),
    reviewPanelSub: document.getElementById("reviewPanelSub"),
    instructorSubmissionsContainer: document.getElementById("instructorSubmissionsContainer"),
    historyPanelTitle: document.getElementById("historyPanelTitle"),
    historyPanelSub: document.getElementById("historyPanelSub"),
    showAssignmentHistoryBtn: document.getElementById("showAssignmentHistoryBtn"),
    historyTimelineContainer: document.getElementById("historyTimelineContainer"),
    refreshStudentBtn: document.getElementById("refreshStudentBtn"),
    studentAssignmentsList: document.getElementById("studentAssignmentsList"),
    selectedStudentAssignmentLabel: document.getElementById("selectedStudentAssignmentLabel"),
    submitWorkForm: document.getElementById("submitWorkForm"),
    submissionUrlInput: document.getElementById("submissionUrlInput"),
    submitWorkBtn: document.getElementById("submitWorkBtn"),
    latestSubmissionCard: document.getElementById("latestSubmissionCard"),
    latestSubmissionBadges: document.getElementById("latestSubmissionBadges"),
    latestSubmissionMeta: document.getElementById("latestSubmissionMeta"),
    refreshNotificationsBtn: document.getElementById("refreshNotificationsBtn"),
    notificationsList: document.getElementById("notificationsList"),
    toggleTraceBtn: document.getElementById("toggleTraceBtn"),
    traceCount: document.getElementById("traceCount"),
    traceDrawer: document.getElementById("traceDrawer"),
    clearTraceBtn: document.getElementById("clearTraceBtn"),
    closeTraceBtn: document.getElementById("closeTraceBtn"),
    traceList: document.getElementById("traceList")
  };

  function escapeHtml(value) {
    return String(value ?? "")
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;")
      .replaceAll("'", "&#39;");
  }

  function formatUtc(iso) {
    if (!iso) return "—";
    const date = new Date(iso);
    if (Number.isNaN(date.getTime())) return iso;
    return date.toLocaleString(undefined, {
      year: "numeric",
      month: "short",
      day: "numeric",
      hour: "2-digit",
      minute: "2-digit",
      second: "2-digit"
    });
  }

  function showBanner(message, tone = "success") {
    els.globalBanner.className = `banner banner-${tone}`;
    els.globalBanner.innerHTML = `<span>${escapeHtml(message)}</span>`;
    els.globalBanner.classList.remove("hidden");
  }

  function clearBanner() {
    els.globalBanner.classList.add("hidden");
  }

  function extractErrorMessage(payload, status) {
    if (!payload) return `Request failed with HTTP ${status}.`;
    if (typeof payload === "string") return payload;
    if (payload.message) return payload.message;
    if (payload.errors && typeof payload.errors === "object") {
      const firstKey = Object.keys(payload.errors)[0];
      if (firstKey && Array.isArray(payload.errors[firstKey]) && payload.errors[firstKey].length > 0) {
        return payload.errors[firstKey][0];
      }
    }
    if (payload.detail) return payload.detail;
    if (payload.title) return payload.title;
    return `Request failed with HTTP ${status}.`;
  }

  async function apiFetch(method, path, { body, headers = {} } = {}) {
    const started = performance.now();
    const requestHeaders = { ...headers };
    if (body !== undefined) {
      requestHeaders["Content-Type"] = "application/json";
    }

    const response = await fetch(path, {
      method,
      headers: requestHeaders,
      body: body !== undefined ? JSON.stringify(body) : undefined
    });

    const durationMs = Math.round(performance.now() - started);
    const rawText = await response.text();
    let payload = null;
    if (rawText) {
      try {
        payload = JSON.parse(rawText);
      } catch {
        payload = rawText;
      }
    }

    recordTrace({
      time: new Date().toLocaleTimeString(),
      method,
      path,
      status: response.status,
      durationMs,
      payload
    });

    return { ok: response.ok, status: response.status, payload };
  }

  function recordTrace(entry) {
    state.traces.unshift(entry);
    if (state.traces.length > 40) {
      state.traces.pop();
    }
    els.traceCount.textContent = String(state.traces.length);
    renderTraces();
  }

  function renderTraces() {
    if (state.traces.length === 0) {
      els.traceList.innerHTML = `<p class="empty-state">Interact with any workspace to inspect live HTTP requests and status codes.</p>`;
      return;
    }

    els.traceList.innerHTML = state.traces.map((t) => {
      const tone = t.status >= 200 && t.status < 300
        ? "pill-success"
        : t.status === 409 || t.status === 400
          ? "pill-warning"
          : "pill-danger";
      const preview = t.payload !== null ? JSON.stringify(t.payload, null, 2) : "(empty body)";
      return `
        <div class="trace-entry">
          <div class="trace-entry-head">
            <span><strong>${escapeHtml(t.method)}</strong> ${escapeHtml(t.path)}</span>
            <span class="pill-group">
              <span class="pill ${tone}">${t.status}</span>
              <span>${t.durationMs} ms · ${escapeHtml(t.time)}</span>
            </span>
          </div>
          <details>
            <summary>Response payload</summary>
            <pre>${escapeHtml(preview)}</pre>
          </details>
        </div>`;
    }).join("");
  }

  function getActiveUser() {
    return state.users.find((u) => u.userId === state.activeUserId) || null;
  }

  function renderPersonaSelect() {
    const eligible = state.allowRoleMismatch || state.role === "Admin"
      ? state.users
      : state.users.filter((u) => u.userRole === state.role);

    if (eligible.length === 0) {
      const label = state.users.length === 0
        ? "Connect Admin key to load users"
        : `No ${state.role} users registered yet`;
      els.activeUserSelect.innerHTML = `<option value="">${escapeHtml(label)}</option>`;
      state.activeUserId = "";
      return;
    }

    if (!eligible.some((u) => u.userId === state.activeUserId)) {
      state.activeUserId = eligible[0].userId;
    }

    els.activeUserSelect.innerHTML = eligible.map((u) => {
      const selected = u.userId === state.activeUserId ? "selected" : "";
      return `<option value="${escapeHtml(u.userId)}" ${selected}>${escapeHtml(u.name)} (${escapeHtml(u.userRole)})</option>`;
    }).join("");
  }

  function switchRole(nextRole, preferredUserId = "") {
    state.role = nextRole;
    if (preferredUserId) {
      state.activeUserId = preferredUserId;
    }

    els.roleTabs.forEach((tab) => {
      const isActive = tab.dataset.role === nextRole;
      tab.classList.toggle("active", isActive);
      tab.setAttribute("aria-selected", String(isActive));
    });

    els.workspaces.forEach((ws) => {
      ws.classList.toggle("active", ws.id === `view-${nextRole}`);
    });

    renderPersonaSelect();
    clearBanner();

    if (nextRole === "Instructor") {
      loadAssignments();
    } else if (nextRole === "Student") {
      loadAssignments();
      loadStudentNotifications();
      loadLatestSubmissionForSelected();
    }
  }

  async function loadUsers() {
    if (!state.adminKey) {
      showBanner("Enter your X-Registration-Key to load or register users.", "warning");
      return;
    }

    const res = await apiFetch("GET", "/api/users", {
      headers: { "X-Registration-Key": state.adminKey }
    });

    if (!res.ok) {
      showBanner(`Could not load users (HTTP ${res.status}): ${extractErrorMessage(res.payload, res.status)}`, "danger");
      return;
    }

    state.users = Array.isArray(res.payload) ? res.payload : [];
    renderUsersTable();
    renderPersonaSelect();
    showBanner(`Connected. Loaded ${state.users.length} registered user(s).`, "success");
  }

  function renderUsersTable() {
    if (state.users.length === 0) {
      els.usersListContainer.innerHTML = `<p class="empty-state">No users registered yet. Create an Instructor and a Student on the left.</p>`;
      return;
    }

    const rows = state.users.map((u) => {
      const roleClass = u.userRole === "Instructor" ? "pill-accent" : "pill-neutral";
      return `
        <tr>
          <td><strong>${escapeHtml(u.name)}</strong></td>
          <td><span class="pill ${roleClass}">${escapeHtml(u.userRole)}</span></td>
          <td class="mono">${escapeHtml(u.userId.slice(0, 8))}…</td>
          <td>
            <button type="button" class="btn btn-sm btn-ghost use-persona-btn" data-user-id="${escapeHtml(u.userId)}" data-user-role="${escapeHtml(u.userRole)}">
              Open as ${escapeHtml(u.userRole)}
            </button>
          </td>
        </tr>`;
    }).join("");

    els.usersListContainer.innerHTML = `
      <table>
        <thead>
          <tr><th>Name</th><th>Role</th><th>User ID</th><th>Action</th></tr>
        </thead>
        <tbody>${rows}</tbody>
      </table>`;
  }

  async function loadAssignments() {
    const res = await apiFetch("GET", "/api/assignments");
    if (!res.ok) {
      showBanner(`Failed to load assignments: ${extractErrorMessage(res.payload, res.status)}`, "danger");
      return;
    }

    state.assignments = Array.isArray(res.payload) ? res.payload : [];
    renderInstructorAssignments();
    renderStudentAssignments();
  }

  function renderInstructorAssignments() {
    if (state.assignments.length === 0) {
      els.instructorAssignmentsList.innerHTML = `<p class="empty-state">No assignments published yet. Create one on the left.</p>`;
      els.instructorReviewPanel.classList.add("hidden");
      return;
    }

    els.instructorAssignmentsList.innerHTML = state.assignments.map((a) => {
      const selected = a.assignmentId === state.selectedInstructorAssignmentId ? "selected" : "";
      return `
        <div class="item-tile ${selected}">
          <div class="item-tile-head">
            <h4>${escapeHtml(a.name)}</h4>
            <span class="pill pill-accent">Due ${escapeHtml(a.dueDate)}</span>
          </div>
          <p>${escapeHtml(a.description)}</p>
          <div class="item-tile-foot">
            <span class="mono muted">ID: ${escapeHtml(a.assignmentId.slice(0, 8))}…</span>
            <button type="button" class="btn btn-sm btn-ghost inspect-assignment-btn" data-assignment-id="${escapeHtml(a.assignmentId)}">
              Inspect Submissions &amp; History
            </button>
          </div>
        </div>`;
    }).join("");
  }

  async function inspectInstructorAssignment(assignmentId) {
    state.selectedInstructorAssignmentId = assignmentId;
    renderInstructorAssignments();

    const assignment = state.assignments.find((a) => a.assignmentId === assignmentId);
    els.reviewPanelTitle.textContent = assignment ? `Submissions — ${assignment.name}` : "Submissions";
    els.reviewPanelSub.textContent = assignment ? `Due ${assignment.dueDate} · Ordered newest first` : "";
    els.instructorReviewPanel.classList.remove("hidden");

    const [subRes, histRes] = await Promise.all([
      apiFetch("GET", `/api/assignments/${assignmentId}/submissions`),
      apiFetch("GET", `/api/assignments/${assignmentId}/history`)
    ]);

    if (subRes.ok) {
      renderInstructorSubmissions(Array.isArray(subRes.payload) ? subRes.payload : []);
    } else {
      els.instructorSubmissionsContainer.innerHTML = `<p class="empty-state">${escapeHtml(extractErrorMessage(subRes.payload, subRes.status))}</p>`;
    }

    if (histRes.ok) {
      els.historyPanelTitle.textContent = "Assignment History Log";
      els.historyPanelSub.textContent = "All Submitted, Resubmitted & Reviewed events across this assignment";
      renderHistoryTimeline(Array.isArray(histRes.payload) ? histRes.payload : []);
    }
  }

  function renderInstructorSubmissions(submissions) {
    if (submissions.length === 0) {
      els.instructorSubmissionsContainer.innerHTML = `<p class="empty-state">No student submissions received for this assignment yet.</p>`;
      return;
    }

    const rows = submissions.map((s) => {
      const timeClass = s.isLate ? "pill-warning" : "pill-success";
      const statusClass = s.status === "Reviewed" ? "pill-success" : "pill-neutral";
      const reviewBtn = s.status === "Reviewed"
        ? `<span class="pill pill-success">Reviewed</span>`
        : `<button type="button" class="btn btn-sm btn-primary mark-reviewed-btn" data-submission-id="${escapeHtml(s.submissionId)}">Mark Reviewed</button>`;
      return `
        <tr>
          <td>
            <strong>${escapeHtml(s.studentName)}</strong><br />
            <a href="${escapeHtml(s.repositoryUrl)}" target="_blank" rel="noopener noreferrer" class="mono">${escapeHtml(s.repositoryUrl)}</a>
          </td>
          <td>
            <span class="pill ${timeClass}">${escapeHtml(s.timelinessStatus)}</span><br />
            <span class="muted">${escapeHtml(formatUtc(s.submittedAtUtc))}</span>
          </td>
          <td><span class="pill ${statusClass}">${escapeHtml(s.status)}</span></td>
          <td>
            <div class="card-actions">
              ${reviewBtn}
              <button type="button" class="btn btn-sm btn-ghost view-sub-history-btn" data-submission-id="${escapeHtml(s.submissionId)}">History</button>
            </div>
          </td>
        </tr>`;
    }).join("");

    els.instructorSubmissionsContainer.innerHTML = `
      <table>
        <thead>
          <tr><th>Student &amp; Repository</th><th>Timeliness</th><th>Status</th><th>Actions</th></tr>
        </thead>
        <tbody>${rows}</tbody>
      </table>`;
  }

  async function markSubmissionReviewed(submissionId) {
    const actor = getActiveUser();
    if (!actor) {
      showBanner("Select an Active Persona in the top bar first.", "warning");
      return;
    }

    const res = await apiFetch("PATCH", `/api/submissions/${submissionId}/review`, {
      body: { instructorId: actor.userId, status: "Reviewed" }
    });

    if (!res.ok) {
      showBanner(`HTTP ${res.status}: ${extractErrorMessage(res.payload, res.status)}`, res.status === 403 ? "danger" : "warning");
      return;
    }

    showBanner("Submission marked as Reviewed and logged to history.", "success");
    if (state.selectedInstructorAssignmentId) {
      await inspectInstructorAssignment(state.selectedInstructorAssignmentId);
    }
  }

  async function loadSubmissionHistory(submissionId) {
    const res = await apiFetch("GET", `/api/submissions/${submissionId}/history`);
    if (!res.ok) {
      showBanner(`Could not load submission history: ${extractErrorMessage(res.payload, res.status)}`, "danger");
      return;
    }
    els.historyPanelTitle.textContent = `Submission History (${submissionId.slice(0, 8)}…)`;
    els.historyPanelSub.textContent = "Chronological audit trail for this single submission";
    renderHistoryTimeline(Array.isArray(res.payload) ? res.payload : []);
  }

  function renderHistoryTimeline(entries) {
    if (entries.length === 0) {
      els.historyTimelineContainer.innerHTML = `<p class="empty-state">No history events recorded yet.</p>`;
      return;
    }

    els.historyTimelineContainer.innerHTML = entries.map((e) => {
      const badgeClass = e.action === "Reviewed"
        ? "pill-success"
        : e.action === "Resubmitted"
          ? "pill-warning"
          : "pill-accent";
      return `
        <div class="timeline-item">
          <div>
            <span class="pill ${badgeClass}">${escapeHtml(e.action)}</span>
            <span class="mono muted"> · Sub ${escapeHtml(e.submissionId.slice(0, 8))}…</span>
          </div>
          <span class="muted">${escapeHtml(formatUtc(e.occurredAtUtc))}</span>
        </div>`;
    }).join("");
  }

  function renderStudentAssignments() {
    if (state.assignments.length === 0) {
      els.studentAssignmentsList.innerHTML = `<p class="empty-state">No assignments are currently available. Switch to Instructor to publish one.</p>`;
      return;
    }

    const actorId = state.activeUserId;
    els.studentAssignmentsList.innerHTML = state.assignments.map((a) => {
      const selected = a.assignmentId === state.selectedStudentAssignmentId ? "selected" : "";
      const repoName = state.acceptedReposByKey[`${actorId}:${a.assignmentId}`];
      const repoBadge = repoName
        ? `<span class="pill pill-success mono">Repo: ${escapeHtml(repoName)}</span>`
        : `<span class="muted">Click Accept twice to demo 409 Conflict</span>`;
      return `
        <div class="item-tile ${selected}">
          <div class="item-tile-head">
            <h4>${escapeHtml(a.name)}</h4>
            <span class="pill pill-accent">Due ${escapeHtml(a.dueDate)}</span>
          </div>
          <p>${escapeHtml(a.description)}</p>
          <div class="item-tile-foot">
            ${repoBadge}
            <div class="card-actions">
              <button type="button" class="btn btn-sm btn-ghost accept-assignment-btn" data-assignment-id="${escapeHtml(a.assignmentId)}">Accept Assignment</button>
              <button type="button" class="btn btn-sm btn-primary select-for-submit-btn" data-assignment-id="${escapeHtml(a.assignmentId)}">Submit Work</button>
            </div>
          </div>
        </div>`;
    }).join("");
  }

  async function acceptAssignment(assignmentId) {
    const actor = getActiveUser();
    if (!actor) {
      showBanner("Select an Active Persona in the top bar first.", "warning");
      return;
    }

    const res = await apiFetch("POST", "/api/acceptances", {
      body: { studentId: actor.userId, assignmentId }
    });

    if (res.status === 409) {
      const code = res.payload?.errorCode || "ASSIGNMENT_ALREADY_ACCEPTED";
      showBanner(`409 Conflict (${code}): ${extractErrorMessage(res.payload, 409)}`, "warning");
      return;
    }

    if (!res.ok) {
      showBanner(`HTTP ${res.status}: ${extractErrorMessage(res.payload, res.status)}`, "danger");
      return;
    }

    state.acceptedReposByKey[`${actor.userId}:${assignmentId}`] = res.payload.repositoryName;
    showBanner(`${res.payload.confirmationMessage} Repository: ${res.payload.repositoryName}`, "success");
    selectStudentAssignment(assignmentId);

    // Poll briefly so the async BackgroundService notification appears live.
    setTimeout(() => loadStudentNotifications(), 350);
    setTimeout(() => loadStudentNotifications(), 1100);
  }

  function selectStudentAssignment(assignmentId) {
    state.selectedStudentAssignmentId = assignmentId;
    const assignment = state.assignments.find((a) => a.assignmentId === assignmentId);
    if (assignment) {
      els.selectedStudentAssignmentLabel.textContent = `Submitting for: ${assignment.name} (Due ${assignment.dueDate})`;
      els.submitWorkBtn.disabled = false;
    } else {
      els.selectedStudentAssignmentLabel.textContent = "Select an assignment from the list to submit or inspect your latest timestamp.";
      els.submitWorkBtn.disabled = true;
    }
    renderStudentAssignments();
    loadLatestSubmissionForSelected();
  }

  async function loadLatestSubmissionForSelected() {
    const actor = getActiveUser();
    if (!actor || !state.selectedStudentAssignmentId) {
      els.latestSubmissionCard.classList.add("hidden");
      return;
    }

    const url = `/api/submissions/latest?studentId=${encodeURIComponent(actor.userId)}&assignmentId=${encodeURIComponent(state.selectedStudentAssignmentId)}`;
    const res = await apiFetch("GET", url);

    if (!res.ok || !res.payload) {
      els.latestSubmissionCard.classList.add("hidden");
      return;
    }

    const s = res.payload;
    const timeClass = s.isLate ? "pill-warning" : "pill-success";
    const statusClass = s.status === "Reviewed" ? "pill-success" : "pill-neutral";
    els.latestSubmissionBadges.innerHTML = `
      <span class="pill ${timeClass}">${escapeHtml(s.timelinessStatus)}</span>
      <span class="pill ${statusClass}">${escapeHtml(s.status)}</span>`;

    els.latestSubmissionMeta.innerHTML = `
      <div><dt>Submitted (UTC)</dt><dd>${escapeHtml(formatUtc(s.submittedAtUtc))}</dd></div>
      <div><dt>Assignment Due</dt><dd>${escapeHtml(s.assignmentDueDate)}</dd></div>
      <div><dt>Repository URL</dt><dd class="mono">${escapeHtml(s.repositoryUrl)}</dd></div>
      <div><dt>Submission ID</dt><dd class="mono">${escapeHtml(s.submissionId.slice(0, 8))}…</dd></div>`;

    els.latestSubmissionCard.classList.remove("hidden");
  }

  async function loadStudentNotifications() {
    const actor = getActiveUser();
    if (!actor) {
      els.notificationsList.innerHTML = `<p class="empty-state">Select a Student persona to inspect async notifications.</p>`;
      return;
    }

    const res = await apiFetch("GET", `/api/notifications/${encodeURIComponent(actor.userId)}`);
    if (!res.ok) {
      els.notificationsList.innerHTML = `<p class="empty-state">${escapeHtml(extractErrorMessage(res.payload, res.status))}</p>`;
      return;
    }

    const items = Array.isArray(res.payload) ? res.payload : [];
    if (items.length === 0) {
      els.notificationsList.innerHTML = `<p class="empty-state">No background notifications yet. Accept an assignment to trigger AssignmentAcceptedWorker.</p>`;
      return;
    }

    els.notificationsList.innerHTML = items.map((n) => `
      <div class="notif-item">
        <p>${escapeHtml(n.message)}</p>
        <span class="muted">${escapeHtml(formatUtc(n.createdAtUtc))}</span>
      </div>`).join("");
  }

  // Event wiring
  els.roleTabs.forEach((tab) => {
    tab.addEventListener("click", () => switchRole(tab.dataset.role));
  });

  els.activeUserSelect.addEventListener("change", (event) => {
    state.activeUserId = event.target.value;
    if (state.role === "Student") {
      renderStudentAssignments();
      loadStudentNotifications();
      loadLatestSubmissionForSelected();
    }
  });

  els.allowRoleMismatch.addEventListener("change", (event) => {
    state.allowRoleMismatch = event.target.checked;
    renderPersonaSelect();
  });

  els.connectAdminBtn.addEventListener("click", () => {
    state.adminKey = els.adminKeyInput.value.trim();
    sessionStorage.setItem(SESSION_KEY_STORAGE, state.adminKey);
    loadUsers();
  });

  els.refreshUsersBtn.addEventListener("click", loadUsers);
  els.refreshInstructorBtn.addEventListener("click", loadAssignments);
  els.refreshStudentBtn.addEventListener("click", () => {
    loadAssignments();
    loadStudentNotifications();
    loadLatestSubmissionForSelected();
  });
  els.refreshNotificationsBtn.addEventListener("click", loadStudentNotifications);

  els.registerUserForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (!state.adminKey) {
      state.adminKey = els.adminKeyInput.value.trim();
      sessionStorage.setItem(SESSION_KEY_STORAGE, state.adminKey);
    }
    if (!state.adminKey) {
      showBanner("Enter your X-Registration-Key first.", "warning");
      return;
    }

    const res = await apiFetch("POST", "/api/users", {
      headers: { "X-Registration-Key": state.adminKey },
      body: {
        name: els.newUserName.value.trim(),
        userRole: els.newUserRole.value
      }
    });

    if (!res.ok) {
      showBanner(`HTTP ${res.status}: ${extractErrorMessage(res.payload, res.status)}`, "danger");
      return;
    }

    els.newUserName.value = "";
    showBanner(`Registered ${res.payload.name} as ${res.payload.userRole}.`, "success");
    await loadUsers();
  });

  els.usersListContainer.addEventListener("click", (event) => {
    const btn = event.target.closest(".use-persona-btn");
    if (!btn) return;
    switchRole(btn.dataset.userRole, btn.dataset.userId);
  });

  els.createAssignmentForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const actor = getActiveUser();
    if (!actor) {
      showBanner("Select an Active Persona in the top bar first.", "warning");
      return;
    }

    const res = await apiFetch("POST", "/api/assignments", {
      body: {
        instructorId: actor.userId,
        name: els.assignmentName.value.trim(),
        description: els.assignmentDescription.value.trim(),
        dueDate: els.assignmentDueDate.value
      }
    });

    if (!res.ok) {
      showBanner(`HTTP ${res.status}: ${extractErrorMessage(res.payload, res.status)}`, res.status === 403 ? "danger" : "warning");
      return;
    }

    els.assignmentName.value = "";
    els.assignmentDescription.value = "";
    showBanner(res.payload.confirmationMessage || "Assignment published.", "success");
    await loadAssignments();
  });

  els.instructorAssignmentsList.addEventListener("click", (event) => {
    const btn = event.target.closest(".inspect-assignment-btn");
    if (!btn) return;
    inspectInstructorAssignment(btn.dataset.assignmentId);
  });

  els.instructorSubmissionsContainer.addEventListener("click", (event) => {
    const reviewBtn = event.target.closest(".mark-reviewed-btn");
    if (reviewBtn) {
      markSubmissionReviewed(reviewBtn.dataset.submissionId);
      return;
    }
    const historyBtn = event.target.closest(".view-sub-history-btn");
    if (historyBtn) {
      loadSubmissionHistory(historyBtn.dataset.submissionId);
    }
  });

  els.showAssignmentHistoryBtn.addEventListener("click", () => {
    if (state.selectedInstructorAssignmentId) {
      inspectInstructorAssignment(state.selectedInstructorAssignmentId);
    }
  });

  els.studentAssignmentsList.addEventListener("click", (event) => {
    const acceptBtn = event.target.closest(".accept-assignment-btn");
    if (acceptBtn) {
      acceptAssignment(acceptBtn.dataset.assignmentId);
      return;
    }
    const submitBtn = event.target.closest(".select-for-submit-btn");
    if (submitBtn) {
      selectStudentAssignment(submitBtn.dataset.assignmentId);
    }
  });

  els.submitWorkForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    const actor = getActiveUser();
    if (!actor || !state.selectedStudentAssignmentId) {
      showBanner("Select a Student persona and an assignment first.", "warning");
      return;
    }

    const res = await apiFetch("POST", "/api/submissions", {
      body: {
        studentId: actor.userId,
        assignmentId: state.selectedStudentAssignmentId,
        repositoryUrl: els.submissionUrlInput.value.trim()
      }
    });

    if (!res.ok) {
      showBanner(`HTTP ${res.status}: ${extractErrorMessage(res.payload, res.status)}`, res.status === 403 ? "danger" : "warning");
      return;
    }

    showBanner(
      `${res.payload.confirmationMessage} Timeliness: ${res.payload.timelinessStatus}.`,
      res.payload.isLate ? "warning" : "success"
    );
    els.submissionUrlInput.value = "";
    await loadLatestSubmissionForSelected();
  });

  els.toggleTraceBtn.addEventListener("click", () => {
    els.traceDrawer.classList.toggle("hidden");
  });
  els.closeTraceBtn.addEventListener("click", () => {
    els.traceDrawer.classList.add("hidden");
  });
  els.clearTraceBtn.addEventListener("click", () => {
    state.traces = [];
    els.traceCount.textContent = "0";
    renderTraces();
  });

  // Initial defaults
  const defaultDue = new Date();
  defaultDue.setDate(defaultDue.getDate() + 7);
  els.assignmentDueDate.value = defaultDue.toISOString().slice(0, 10);

  if (state.adminKey) {
    els.adminKeyInput.value = state.adminKey;
    loadUsers();
  }
  loadAssignments();
})();
