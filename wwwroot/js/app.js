// LeaveTrack client script.
// Handles the AJAX features: dashboard review queue, inline approve/reject,
// SmartReview advice, leave balance hints, live employee search and the
// client-side working-day preview on the leave form.
(function () {
  "use strict";

  const token = document.querySelector('meta[name="csrf-token"]')?.content ?? "";

  async function api(url, options = {}) {
    const response = await fetch(url, {
      headers: {
        "Accept": "application/json",
        "Content-Type": "application/json",
        "RequestVerificationToken": token,
        ...(options.headers || {})
      },
      credentials: "same-origin",
      ...options
    });
    if (!response.ok) {
      throw new Error(`Request failed (${response.status})`);
    }
    return response.json();
  }

  /* ---------- Dashboard: pending review queue ---------- */
  const queue = document.getElementById("reviewQueue");
  if (queue) {
    loadQueue();
  }

  async function loadQueue() {
    try {
      const data = await api("/api/pending");
      document.querySelectorAll("[data-queue-count]").forEach(function (el) {
        const key = el.getAttribute("data-queue-count");
        el.textContent = key === "total" ? data.counts.total : data.counts[key];
      });

      if (!data.items.length) {
        queue.innerHTML = '<div class="empty-state">Nothing waiting for review. You are all caught up.</div>';
        return;
      }

      queue.innerHTML = data.items.map(function (item) {
        return `
          <div class="queue-item" data-type="${item.type}" data-id="${item.id}">
            <div>
              <div class="cell-strong">${escapeHtml(item.employee)}
                <span class="pill">${escapeHtml(item.type)}</span>
              </div>
              <div class="meta">${escapeHtml(item.detail)} &middot; ${escapeHtml(item.when)} &middot; ${escapeHtml(item.quantity)}</div>
              <div class="meta">${escapeHtml(item.reason)}</div>
            </div>
            <div class="queue-actions">
              <button class="btn btn-accent btn-xs" data-action="approve">Approve</button>
              <button class="btn btn-ghost btn-xs" data-action="reject">Reject</button>
            </div>
          </div>`;
      }).join("");
    } catch (error) {
      queue.innerHTML = `<div class="empty-state">Could not load the queue: ${escapeHtml(error.message)}</div>`;
    }
  }

  if (queue) {
    queue.addEventListener("click", async function (event) {
      const button = event.target.closest("[data-action]");
      if (!button) return;

      const item = button.closest(".queue-item");
      const approve = button.getAttribute("data-action") === "approve";
      button.disabled = true;

      try {
        const result = await api("/api/review", {
          method: "POST",
          body: JSON.stringify({
            type: item.dataset.type,
            id: Number(item.dataset.id),
            approve: approve,
            remarks: approve ? "Approved from dashboard." : "Rejected from dashboard."
          })
        });

        if (!result.success) {
          alert(result.message);
          button.disabled = false;
          return;
        }

        item.style.opacity = "0.45";
        item.querySelector(".queue-actions").innerHTML =
          `<span class="pill-soft pill">${approve ? "Approved" : "Rejected"}</span>`;
        loadQueue();
      } catch (error) {
        alert(error.message);
        button.disabled = false;
      }
    });
  }

  /* ---------- Details page: load SmartReview on demand ---------- */
  const adviceButton = document.getElementById("loadAdvice");
  if (adviceButton) {
    adviceButton.addEventListener("click", async function () {
      const box = document.getElementById("adviceBox");
      box.innerHTML = '<div class="empty-state">Analysing request…</div>';
      try {
        const data = await api(`/api/advice?type=${adviceButton.dataset.type}&id=${adviceButton.dataset.id}`);
        const css = data.recommendation === "Approve" ? "advice-approve"
          : data.recommendation === "Reject" ? "advice-reject" : "advice-review";
        box.innerHTML = `
          <div class="advice">
            <div class="advice-head">
              <div class="small-caps">SmartReview suggestion</div>
              <span class="advice-badge ${css}">${escapeHtml(data.recommendation)} &middot; ${data.confidence}%</span>
            </div>
            <div class="confidence"><span style="width:${data.confidence}%"></span></div>
            <ul>${data.reasons.map(r => `<li>${escapeHtml(r)}</li>`).join("")}</ul>
            <p class="form-text mt-2 mb-0">${escapeHtml(data.suggestedRemarks)}</p>
          </div>`;
      } catch (error) {
        box.innerHTML = `<div class="empty-state">${escapeHtml(error.message)}</div>`;
      }
    });
  }

  /* ---------- Leave form: balance hint + working day preview ---------- */
  const leaveType = document.getElementById("LeaveTypeId");
  const balanceHint = document.getElementById("balanceHint");
  if (leaveType && balanceHint) {
    leaveType.addEventListener("change", async function () {
      balanceHint.textContent = "";
      if (!leaveType.value) return;
      try {
        const data = await api(`/api/balance?leaveTypeId=${leaveType.value}`);
        balanceHint.textContent = data.found
          ? `Remaining ${data.leaveType} balance: ${data.remaining} day(s) (used ${data.used} of ${data.entitlement}).`
          : "No balance is recorded for this leave type this year.";
      } catch {
        balanceHint.textContent = "";
      }
    });
  }

  const startDate = document.getElementById("StartDate");
  const endDate = document.getElementById("EndDate");
  const daysPreview = document.getElementById("daysPreview");
  if (startDate && endDate && daysPreview) {
    const update = function () {
      if (!startDate.value || !endDate.value) { daysPreview.textContent = ""; return; }
      const start = new Date(startDate.value);
      const end = new Date(endDate.value);
      if (end < start) { daysPreview.textContent = "End date is before the start date."; return; }
      let days = 0;
      for (let d = new Date(start); d <= end; d.setDate(d.getDate() + 1)) {
        const day = d.getDay();
        if (day !== 0 && day !== 6) days++;
      }
      daysPreview.textContent = `${days} working day(s) (weekends excluded).`;
    };
    startDate.addEventListener("change", update);
    endDate.addEventListener("change", update);
    update();
  }

  /* ---------- Admin employee list: live search ---------- */
  const searchInput = document.getElementById("employeeSearch");
  const tbody = document.getElementById("employeeTableBody");
  if (searchInput && tbody) {
    let timer = null;
    searchInput.addEventListener("input", function () {
      clearTimeout(timer);
      timer = setTimeout(async function () {
        try {
          const rows = await api(`/api/employees?q=${encodeURIComponent(searchInput.value)}`);
          if (!rows.length) {
            tbody.innerHTML = '<tr><td colspan="5" class="empty-state">No employees match your search.</td></tr>';
            return;
          }
          tbody.innerHTML = rows.map(e => `
            <tr>
              <td><div class="cell-strong">${escapeHtml(e.fullName)}</div>
                  <div class="cell-sub">${escapeHtml(e.employeeCode)}</div></td>
              <td>${escapeHtml(e.department)}</td>
              <td>${escapeHtml(e.position)}</td>
              <td>${e.isActive ? '<span class="badge-status badge-approved">Active</span>'
                              : '<span class="badge-status badge-rejected">Inactive</span>'}</td>
              <td><a href="/Employees/Details/${e.id}">View</a></td>
            </tr>`).join("");
        } catch {
          /* Keep the server-rendered rows when the search request fails. */
        }
      }, 250);
    });
  }

  function escapeHtml(value) {
    return String(value ?? "").replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }
})();
