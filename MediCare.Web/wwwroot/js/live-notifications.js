(() => {
    const badges = [...document.querySelectorAll("[data-unread-count]")];
    const root = document.getElementById("mcNotif");
    const btn = document.getElementById("mcNotifBtn");
    const pop = document.getElementById("mcNotifPop");
    const list = document.getElementById("mcNotifList");
    const readAllBtn = document.getElementById("mcNotifReadAll");
    if (!badges.length && !root) return;

    const role = (root && root.dataset.role) || "Patient";
    const tokenInput = root ? root.querySelector('input[name="__RequestVerificationToken"]') : null;
    let unreadCount = 0;
    let refreshingCount = false;
    let loadingList = false;

    function getToken() {
        return tokenInput ? tokenInput.value : "";
    }

    function updateBadges(count) {
        unreadCount = Math.max(0, count);
        for (const b of badges) {
            b.textContent = unreadCount > 99 ? "99+" : String(unreadCount);
            b.hidden = unreadCount === 0;
        }
        if (readAllBtn) readAllBtn.hidden = unreadCount === 0;
    }

    function normalizeType(t) {
        if (typeof t === "number") {
            const names = [
                "AppointmentBooked", "AppointmentConfirmed", "AppointmentRejected",
                "AppointmentCancelled", "AppointmentRescheduled", "AppointmentReminder",
                "DoctorApproved", "DoctorRejected", "PrescriptionIssued",
                "MedicalDocumentUploaded", "AccountSuspended", "General"
            ];
            return names[t] || "General";
        }
        return String(t || "General");
    }

    function resolveAction(n) {
        const type = normalizeType(n.type);
        const apptId = Number.isInteger(n.appointmentId) && n.appointmentId > 0 ? n.appointmentId : null;

        if (type === "PrescriptionIssued") {
            if (role === "Patient") return { url: "/MyPrescriptions", label: "Check prescription" };
            if (role === "Doctor") return { url: apptId ? `/ClinicalWorkspace/Visit?appointmentId=${apptId}` : "/Doctor/Dashboard", label: "Check" };
        }
        if (type === "MedicalDocumentUploaded") {
            if (apptId && (role === "Doctor" || role === "Patient"))
                return { url: `/ClinicalWorkspace/Visit?appointmentId=${apptId}`, label: "Check record" };
            return { url: role === "Doctor" ? "/Doctor/Dashboard" : "/ClinicalWorkspace/History", label: "Check" };
        }
        if (type === "DoctorApproved" || type === "DoctorRejected") {
            return { url: role === "Admin" ? "/UserManagement/PendingDoctors" : "/Doctor/Dashboard", label: "Check" };
        }
        if (type.startsWith("Appointment")) {
            if (role === "Doctor") return { url: "/Doctor/Dashboard", label: "Check" };
            if (role === "Admin") return { url: "/Admin/Appointments", label: "Check" };
            return { url: "/Appointments", label: "Check" };
        }
        return { url: "/NotificationCenter", label: "Check" };
    }

    function formatTime(iso) {
        if (!iso) return "";
        const normalized = /([zZ]|[+-]\d{2}:\d{2})$/.test(iso) ? iso : iso + "Z";
        const dt = new Date(normalized);
        if (Number.isNaN(dt.getTime())) return "";
        const diffSec = Math.floor((Date.now() - dt.getTime()) / 1000);
        if (diffSec < 60) return "Just now";
        if (diffSec < 3600) return `${Math.floor(diffSec / 60)}m ago`;
        if (diffSec < 86400) return `${Math.floor(diffSec / 3600)}h ago`;
        return dt.toLocaleString(undefined, { day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" });
    }

    async function refreshCount() {
        if (refreshingCount) return;
        refreshingCount = true;
        try {
            const res = await fetch("/api/notifications/unread-count", {
                credentials: "same-origin",
                cache: "no-store",
                headers: { Accept: "application/json" }
            });
            if (!res.ok) return;
            const data = await res.json();
            if (Number.isInteger(data.count) && data.count >= 0) updateBadges(data.count);
        } catch { } finally {
            refreshingCount = false;
        }
    }

    function renderEmpty(text) {
        if (!list) return;
        list.textContent = "";
        const el = document.createElement("div");
        el.className = "mc-notif-empty";
        el.textContent = text;
        list.appendChild(el);
    }

    function renderItems(items) {
        if (!list) return;
        if (!Array.isArray(items) || !items.length) {
            renderEmpty("No notifications yet.");
            return;
        }
        list.textContent = "";
        for (const n of items) {
            const item = document.createElement("div");
            item.className = "mc-notif-item" + (n.isRead ? "" : " is-unread");
            item.dataset.id = String(n.notificationId);

            const top = document.createElement("div");
            top.className = "mc-notif-row";

            const title = document.createElement("span");
            title.className = "mc-notif-title";
            title.textContent = n.title || "Notification";

            const time = document.createElement("span");
            time.className = "mc-notif-time";
            time.textContent = formatTime(n.createdAt);

            top.append(title, time);

            const msg = document.createElement("p");
            msg.className = "mc-notif-msg";
            msg.textContent = n.message || "";

            const actions = document.createElement("div");
            actions.className = "mc-notif-actions";

            const target = resolveAction(n);
            const checkLink = document.createElement("a");
            checkLink.className = "mc-notif-check";
            checkLink.href = target.url;
            checkLink.textContent = target.label + " →";
            checkLink.addEventListener("click", () => {
                if (item.classList.contains("is-unread")) {
                    markOneRead(n.notificationId, item, true);
                }
            });
            actions.appendChild(checkLink);

            if (!n.isRead) {
                const readBtn = document.createElement("button");
                readBtn.type = "button";
                readBtn.className = "mc-notif-mark";
                readBtn.textContent = "Mark read";
                readBtn.addEventListener("click", () => {
                    markOneRead(n.notificationId, item, false);
                    readBtn.remove();
                });
                actions.appendChild(readBtn);
            }

            item.append(top, msg, actions);
            list.appendChild(item);
        }
    }

    async function loadList() {
        if (!list || loadingList) return;
        loadingList = true;
        try {
            const res = await fetch("/api/notifications?page=1&pageSize=10", {
                credentials: "same-origin",
                cache: "no-store",
                headers: { Accept: "application/json" }
            });
            if (!res.ok) {
                renderEmpty("Could not load notifications.");
                return;
            }
            const items = await res.json();
            renderItems(items);
        } catch {
            renderEmpty("Could not load notifications.");
        } finally {
            loadingList = false;
        }
    }

    async function markOneRead(id, itemEl, keepalive) {
        if (!itemEl.classList.contains("is-unread")) return;
        itemEl.classList.remove("is-unread");
        updateBadges(unreadCount - 1);
        try {
            const res = await fetch(`/api/notifications/${encodeURIComponent(id)}/read`, {
                method: "PUT",
                credentials: "same-origin",
                keepalive: Boolean(keepalive),
                headers: { RequestVerificationToken: getToken() }
            });
            if (!res.ok && !keepalive) {
                itemEl.classList.add("is-unread");
                refreshCount();
            }
        } catch {
            if (!keepalive) {
                itemEl.classList.add("is-unread");
                refreshCount();
            }
        }
    }

    async function markAllRead() {
        if (!readAllBtn) return;
        readAllBtn.disabled = true;
        try {
            const res = await fetch("/api/notifications/read-all", {
                method: "PUT",
                credentials: "same-origin",
                headers: { RequestVerificationToken: getToken() }
            });
            if (res.ok) {
                updateBadges(0);
                if (list) {
                    list.querySelectorAll(".mc-notif-item.is-unread").forEach(el => el.classList.remove("is-unread"));
                    list.querySelectorAll(".mc-notif-mark").forEach(el => el.remove());
                }
            }
        } catch { } finally {
            readAllBtn.disabled = false;
        }
    }

    function setOpen(open) {
        if (!pop || !btn) return;
        pop.hidden = !open;
        btn.setAttribute("aria-expanded", String(open));
        if (open) {
            const acctMenu = document.getElementById("mcAcm");
            const acctBtn = document.getElementById("mcAcb");
            if (acctMenu && !acctMenu.hidden) {
                acctMenu.hidden = true;
                if (acctBtn) acctBtn.setAttribute("aria-expanded", "false");
            }
            renderEmpty("Loading…");
            loadList();
        }
    }

    function showToast(dto) {
        if (!dto || (!dto.title && !dto.message)) return;
        let stack = document.getElementById("mcNotifToasts");
        if (!stack) {
            stack = document.createElement("div");
            stack.id = "mcNotifToasts";
            stack.className = "mc-notif-toasts";
            stack.setAttribute("aria-live", "polite");
            document.body.appendChild(stack);
        }

        const card = document.createElement("div");
        card.className = "mc-notif-toast";
        card.setAttribute("role", "status");

        const icon = document.createElement("span");
        icon.className = "mc-notif-toast-ic";
        icon.innerHTML = '<i class="bi bi-bell-fill" aria-hidden="true"></i>';

        const body = document.createElement("div");
        body.className = "mc-notif-toast-body";
        const strong = document.createElement("strong");
        strong.textContent = dto.title || "New notification";
        const p = document.createElement("p");
        p.textContent = dto.message || "";
        const target = resolveAction(dto);
        const link = document.createElement("a");
        link.className = "mc-notif-check mt-1";
        link.href = target.url;
        link.textContent = target.label + " →";
        body.append(strong, p, link);

        const close = document.createElement("button");
        close.type = "button";
        close.className = "mc-notif-toast-x";
        close.setAttribute("aria-label", "Dismiss");
        close.innerHTML = '<i class="bi bi-x-lg" aria-hidden="true"></i>';
        close.addEventListener("click", e => { e.stopPropagation(); card.remove(); });

        card.append(icon, body, close);
        card.addEventListener("click", () => {
            card.remove();
            window.location.href = target.url;
        });

        stack.appendChild(card);
        setTimeout(() => card.remove(), 6000);
    }

    if (btn && pop) {
        btn.addEventListener("click", e => {
            e.stopPropagation();
            setOpen(pop.hidden);
        });
        pop.addEventListener("click", e => e.stopPropagation());
        if (readAllBtn) readAllBtn.addEventListener("click", markAllRead);

        document.addEventListener("click", () => { if (!pop.hidden) setOpen(false); });
        document.addEventListener("keydown", e => {
            if (e.key === "Escape" && !pop.hidden) { setOpen(false); btn.focus(); }
        });
    }

    refreshCount();
    window.addEventListener("focus", refreshCount);
    setInterval(refreshCount, 60000);

    if (!window.signalR) return;
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on("ReceiveNotification", dto => {
        refreshCount();
        if (pop && !pop.hidden) loadList();
        showToast(dto);
    });
    connection.onreconnected(refreshCount);
    connection.start().then(refreshCount).catch(() => { });
})();
