(() => {
    const badges = [...document.querySelectorAll("[data-unread-count]")];
    const root = document.getElementById("mcNotif");
    const btn = document.getElementById("mcNotifBtn");
    const pop = document.getElementById("mcNotifPop");
    const list = document.getElementById("mcNotifList");
    const readAllBtn = document.getElementById("mcNotifReadAll");
    if (!badges.length && !root) return;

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
            const item = document.createElement("button");
            item.type = "button";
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

            item.append(top, msg);

            if (!n.isRead) {
                item.addEventListener("click", () => markOneRead(n.notificationId, item));
            }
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

    async function markOneRead(id, itemEl) {
        if (!itemEl.classList.contains("is-unread")) return;
        itemEl.classList.remove("is-unread");
        updateBadges(unreadCount - 1);
        try {
            const res = await fetch(`/api/notifications/${encodeURIComponent(id)}/read`, {
                method: "PUT",
                credentials: "same-origin",
                headers: { RequestVerificationToken: getToken() }
            });
            if (!res.ok) {
                itemEl.classList.add("is-unread");
                refreshCount();
            }
        } catch {
            itemEl.classList.add("is-unread");
            refreshCount();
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
                if (list) list.querySelectorAll(".mc-notif-item.is-unread").forEach(el => el.classList.remove("is-unread"));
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
        body.append(strong, p);

        const close = document.createElement("button");
        close.type = "button";
        close.className = "mc-notif-toast-x";
        close.setAttribute("aria-label", "Dismiss");
        close.innerHTML = '<i class="bi bi-x-lg" aria-hidden="true"></i>';
        close.addEventListener("click", e => { e.stopPropagation(); card.remove(); });

        card.append(icon, body, close);
        card.addEventListener("click", () => {
            card.remove();
            if (pop && pop.hidden) setOpen(true);
        });

        stack.appendChild(card);
        setTimeout(() => card.remove(), 5500);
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
