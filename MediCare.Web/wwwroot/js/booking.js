(() => {
    const $ = id => document.getElementById(id);
    const modal = new bootstrap.Modal($("bookModal"));
    if (location.hash === "#book" || $("doctor").value) modal.show();
    document.querySelectorAll('a[href$="#book"]').forEach(a =>
        a.addEventListener("click", e => { e.preventDefault(); modal.show(); }));

    const day = () => document.querySelector("[name=day]:checked").value;
    const time = () => document.querySelector("[name=time]:checked");
    const msg = (text, ok) => $("msg").innerHTML = text ? `<div class="alert alert-${ok ? "success" : "danger"} mb-0">${text}</div>` : "";
    const toggle = () => $("confirmBtn").disabled = !($("doctor").value && time());

    const slotGroup = (title, items) => !items.length ? "" :
        `<div class="cap mt-3 mb-2">${title}</div><div class="slots">` +
        items.map((s, i) => `<input type="radio" class="btn-check" name="time" id="s-${title}-${i}" value="${s.value}" ${s.available ? "" : "disabled"}><label class="slot" for="s-${title}-${i}">${s.label}</label>`).join("") +
        `</div>`;

    async function loadSlots() {
        msg("");
        toggle();
        if (!$("doctor").value) { $("slotsBox").innerHTML = `<p class="text-secondary">Select a doctor to see available times.</p>`; return; }
        const r = await fetch(`/Booking/Slots?doctorId=${$("doctor").value}&date=${day()}`);
        if (!r.ok) { $("slotsBox").innerHTML = `<p class="text-danger">Could not load times.</p>`; return; }
        const s = await r.json();
        $("slotsBox").innerHTML = slotGroup("Morning", s.filter(x => x.morning)) + slotGroup("Afternoon", s.filter(x => !x.morning));
        toggle();
    }

    $("doctor").addEventListener("change", loadSlots);
    document.querySelectorAll("[name=day]").forEach(d => d.addEventListener("change", loadSlots));
    $("slotsBox").addEventListener("change", toggle);
    $("reason").addEventListener("input", e => $("count").textContent = e.target.value.length + "/500");

    $("confirmBtn").addEventListener("click", async () => {
        $("confirmBtn").disabled = true;
        const r = await fetch("/Booking/Confirm", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": document.querySelector("[name=__RequestVerificationToken]").value
            },
            body: JSON.stringify({
                doctorId: +$("doctor").value,
                date: day(),
                time: time().value,
                telehealth: $("type-tele").checked,
                reason: $("reason").value
            })
        });
        const data = await r.json().catch(() => ({}));
        msg(data.message || "Something went wrong.", r.ok);
        if (r.ok) loadSlots(); else toggle();
    });

    loadSlots();
})();