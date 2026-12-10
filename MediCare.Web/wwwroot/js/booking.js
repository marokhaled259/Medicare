(() => {
  const $ = id => document.getElementById(id);
  const form = $("bookForm"); if (!form) return;
  const modal = new bootstrap.Modal($("bookModal"));
  if (location.hash === "#book" || $("doctor").value) modal.show();
  document.querySelectorAll('a[href$="#book"]').forEach(a => a.addEventListener("click", e => {e.preventDefault(); modal.show();}));
  const day = () => document.querySelector("[name=day]:checked")?.value;
  const time = () => document.querySelector("[name=time]:checked");
  let generation = 0, loading = false, submitting = false;
  function msg(text, ok) {
    $("msg").replaceChildren();
    if (!text) return;
    const el = document.createElement("div"); el.className = "alert alert-" + (ok ? "success" : "danger");
    el.textContent = text; $("msg").append(el);
  }
  const toggle = () => { $("confirmBtn").disabled = loading || submitting || !($("doctor").value && day() && time()); };
  async function loadSlots() {
    const id = ++generation; $("slotsBox").replaceChildren(); loading = true; toggle();
    try {
      if (!$("doctor").value || !day()) { $("slotsBox").textContent = "Select a doctor to see available times."; return; }
      const q = new URLSearchParams({ doctorId: $("doctor").value, date: day() });
      const r = await fetch("/Booking/Slots?" + q, {headers:{Accept:"application/json"}});
      const data = await r.json();
      if(id !== generation) return;
      if (!r.ok || !Array.isArray(data)) throw new Error(data.message || "Could not load available times.");
      if (!data.length) $("slotsBox").textContent = "No slots available.";
      for (const [title, slots] of [["Morning",data.filter(s=>s.morning)],["Afternoon",data.filter(s=>!s.morning)]]) {
        if (!slots.length) continue;
        const h=document.createElement("div");h.className="cap mt-3 mb-2";h.textContent=title; $("slotsBox").append(h);
        const g=document.createElement("div");g.className="slots";$("slotsBox").append(g);
        slots.forEach((s,i)=>{const input=document.createElement("input");input.type="radio";input.className="btn-check";input.name="time";input.id="slot-"+title+"-"+i;input.value=s.value;input.disabled=!s.available;const label=document.createElement("label");label.className="slot";label.htmlFor=input.id;label.textContent=s.label;g.append(input,label);});
      }
    } catch(e) { if(id===generation) $("slotsBox").textContent = "Could not load available times."; }
    finally { if(id===generation){loading=false;toggle();} }
  }
  $("doctor").addEventListener("change",()=>{msg("");loadSlots();});
  document.querySelectorAll("[name=day]").forEach(d=>d.addEventListener("change",()=>{msg("");loadSlots();}));
  $("slotsBox").addEventListener("change",toggle);
  $("reason").addEventListener("input", e=>$("count").textContent=e.target.value.length+"/500");
  $("confirmBtn").addEventListener("click",async()=>{
    if(submitting||!time()) return;
    submitting=true;toggle();
    try {
      const r=await fetch("/Booking/Confirm",{method:"POST",headers:{"Content-Type":"application/json","RequestVerificationToken":form.querySelector("[name=__RequestVerificationToken]").value},body:JSON.stringify({doctorId:+$("doctor").value,date:day(),time:time().value,telehealth:$("type-tele").checked,reason:$("reason").value})});
      const data=await r.json().catch(()=>({}));msg(data.message || (r.ok?"Appointment requested.":"Could not book appointment."),r.ok);
      if(r.ok) await loadSlots();
    }catch(e){msg("Could not complete booking. Check your appointments before retrying.",false);}
    finally{submitting=false;toggle();}
  });
  loadSlots();
})();