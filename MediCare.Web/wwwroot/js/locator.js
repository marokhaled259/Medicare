/* Branch locator for Views/Branches/Index.cshtml.
   Data: the view serializes the server model with @Json.Serialize(Model) into window.MEDICARE_BRANCHES and calls
   MediCareLocator.init(window.MEDICARE_BRANCHES). This file never calls an API.
   Branch shape (camelCase): { id, name, address, lat, lng, open, close, h24, days, closedDays[], specialties[] }
     open/close = hours of the day in Cairo time (e.g. 9, 21.5); closedDays use JS getDay() numbers (0 = Sunday ... 5 = Friday).
   Map: Leaflet from cdnjs (loaded by the view). Tile providers are listed in PROVIDERS; for production use one with an API key. */
const MediCareLocator = (() => {
  const $ = (s, r = document) => r.querySelector(s);
  const esc = s => String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  const ic = d => `<svg class="mc-i" viewBox="0 0 24 24" aria-hidden="true">${d}</svg>`;
  const P = {
    steth: '<path d="M6 3v6a4 4 0 0 0 8 0V3M10 13v2a4 4 0 0 0 8 0v-2"/><circle cx="18" cy="11" r="2"/>',
    clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    pin: '<path d="M12 21s-7-6.2-7-11.5a7 7 0 0 1 14 0C19 14.8 12 21 12 21z"/><circle cx="12" cy="9.5" r="2.5"/>',
    nav: '<path d="M3 11 21 3l-8 18-2-8z"/>',
  };
  // Tried in order; if one cannot be reached the next is used. OpenStreetMap needs a Referer, so only over http(s).
  const PROVIDERS = [
    { url: "https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}", maxZoom: 19, attribution: "Tiles &copy; Esri" },
    { url: "https://tile.openstreetmap.org/{z}/{x}/{y}.png", maxZoom: 19, needsReferer: true,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors' },
  ].filter(p => !p.needsReferer || /^https?:$/.test(location.protocol));

  let all = [], map = null, markers = {}, selected = null;
  const state = { q: "", spec: "", pos: null };

  const hm = h => { const H = Math.floor(h), M = Math.round((h - H) * 60); return `${H % 12 || 12}:${String(M).padStart(2, "0")} ${H < 12 || H === 24 ? "AM" : "PM"}`; };
  const hoursLabel = b => b.h24 ? "Open 24 hours · Daily" : (b.open == null || b.close == null) ? (b.days || "") : `${hm(b.open)} – ${hm(b.close)}${b.days ? " · " + b.days : ""}`;
  function isOpen(b) {
    const d = new Date(new Date().toLocaleString("en-US", { timeZone: "Africa/Cairo" }));
    if ((b.closedDays || []).includes(d.getDay())) return false;
    if (b.h24) return true;
    if (b.open == null || b.close == null) return false;
    const h = d.getHours() + d.getMinutes() / 60;
    return b.open <= b.close ? (h >= b.open && h < b.close) : (h >= b.open || h < b.close);
  }
  const km = (a, b) => {
    const r = x => x * Math.PI / 180, dLat = r(b.lat - a.lat), dLng = r(b.lng - a.lng);
    const h = Math.sin(dLat / 2) ** 2 + Math.cos(r(a.lat)) * Math.cos(r(b.lat)) * Math.sin(dLng / 2) ** 2;
    return 6371 * 2 * Math.asin(Math.sqrt(h));
  };

  function visible() {
    const q = state.q.trim().toLowerCase();
    let v = all.filter(b => (!state.spec || (b.specialties || []).includes(state.spec)) && (!q || (b.name + " " + b.address).toLowerCase().includes(q)));
    if (state.pos) v = v.map(b => ({ ...b, dist: km(state.pos, b) })).sort((a, b) => a.dist - b.dist);
    return v;
  }

  function card(b) {
    const open = isOpen(b), id = esc(b.id);
    return `<article class="loc-card${String(selected) === String(b.id) ? " loc-sel" : ""}" data-id="${id}">
      <div class="loc-head"><span class="loc-ic">${ic(P.steth)}</span><div class="loc-body">
        <div class="loc-title"><b>${esc(b.name)}</b><span class="loc-status${open ? " loc-on" : ""}">${open ? "Open" : "Closed"}</span></div>
        <p class="loc-addr">${esc(b.address)}</p>
        <p class="loc-hours">${ic(P.clock)}${esc(hoursLabel(b))}${b.dist != null ? ` · ${b.dist.toFixed(1)} km` : ""}</p>
        <div class="loc-tags">${(b.specialties || []).map(s => `<span>${esc(s)}</span>`).join("")}</div></div></div>
      <div class="loc-actions"><button type="button" class="loc-btn loc-btn-p" data-a="map">${ic(P.pin)}View on Map</button>
        <a class="loc-btn loc-btn-g" target="_blank" rel="noopener" href="https://www.google.com/maps/dir/?api=1&destination=${Number(b.lat)},${Number(b.lng)}">${ic(P.nav)}Directions</a></div></article>`;
  }

  // fit = true re-frames the map to the visible branches (search / filter / location change). Selecting a branch does NOT re-frame.
  function render(fit = true) {
    const v = visible();
    $("#lstat").textContent = state.pos ? `${v.length} branch${v.length === 1 ? "" : "es"} · sorted by distance` : `${v.length} branch${v.length === 1 ? "" : "es"}`;
    $("#llist").innerHTML = v.length ? v.map(card).join("") : '<p class="loc-empty">No branches match your search. Try another area or specialty.</p>';
    if (!map) return;
    const ids = new Set(v.map(b => String(b.id)));
    all.forEach(b => { const m = markers[b.id]; if (ids.has(String(b.id))) m.addTo(map); else m.remove(); });
    if (!fit) return;
    const pts = v.map(b => [b.lat, b.lng]);
    if (state.pos) { pts.length = Math.min(pts.length, 1); pts.push([state.pos.lat, state.pos.lng]); } // you + nearest branch
    if (pts.length) map.fitBounds(pts, { padding: [50, 50], maxZoom: 13 });
  }

  function focus(id) {
    const b = all.find(x => String(x.id) === String(id)); if (!b) return;
    selected = b.id; render(false);
    if (map) { map.flyTo([b.lat, b.lng], 15); markers[b.id].openPopup(); }
    $("#mapw").scrollIntoView({ block: "nearest", behavior: "smooth" });
  }

  function addTiles(i) {
    const p = PROVIDERS[i]; let ok = 0, bad = 0, done = false;
    const layer = L.tileLayer(p.url, { subdomains: p.subdomains || "abc", maxZoom: p.maxZoom, attribution: p.attribution }).addTo(map);
    layer.on("tileload", () => { ok++; });
    layer.on("tileerror", () => {
      if (done || ok || ++bad < 4) return;
      done = true; map.removeLayer(layer);
      if (i + 1 < PROVIDERS.length) addTiles(i + 1);
      else $("#mapw").insertAdjacentHTML("beforeend", '<div class="loc-msg">Map images could not be loaded. Check your internet connection, VPN or ad blocker, then refresh. The branch list still works.</div>');
    });
  }

  function initMap() {
    const el = $("#map");
    if (typeof L === "undefined") { el.innerHTML = '<div class="loc-msg">The map could not load. Check your internet connection and refresh. The branch list still works.</div>'; return; }
    map = L.map(el).setView([30.05, 31.28], 11);
    addTiles(0);
    const icon = L.divIcon({ className: "loc-mk", iconSize: [34, 42], iconAnchor: [17, 41], popupAnchor: [0, -38],
      html: '<svg width="34" height="42" viewBox="0 0 34 42"><path d="M17 40S2 26 2 15a15 15 0 0 1 30 0c0 11-15 25-15 25z" fill="#2563eb" stroke="#fff" stroke-width="2"/><path d="M17 9v12M11 15h12" stroke="#fff" stroke-width="3.5" stroke-linecap="round"/></svg>' });
    all.forEach(b => {
      markers[b.id] = L.marker([b.lat, b.lng], { icon, title: b.name }).bindPopup(`<b>${esc(b.name)}</b><br>${esc(b.address)}`);
      markers[b.id].on("click", () => { selected = b.id; render(false); document.querySelector(`.loc-card[data-id="${CSS.escape(String(b.id))}"]`)?.scrollIntoView({ block: "nearest" }); });
    });
    setTimeout(() => map.invalidateSize(), 100);
    window.addEventListener("resize", () => map.invalidateSize());
  }

  function init(branches) {
    all = (branches || []).filter(b => Number.isFinite(Number(b.lat)) && Number.isFinite(Number(b.lng))).map(b => ({ ...b, lat: Number(b.lat), lng: Number(b.lng) }));
    const specs = [...new Set(all.flatMap(b => b.specialties || []))].sort();
    $("#lchips").innerHTML = specs.map(s => `<button type="button" aria-pressed="false">${esc(s)}</button>`).join("");
    initMap(); render();
    $("#lchips").onclick = e => {
      const b = e.target.closest("button"); if (!b) return;
      state.spec = state.spec === b.textContent ? "" : b.textContent;
      [...$("#lchips").children].forEach(x => x.setAttribute("aria-pressed", String(x.textContent === state.spec)));
      render();
    };
    $("#lf").onsubmit = e => { e.preventDefault(); state.q = $("#lq").value; render(); };
    $("#lq").oninput = e => { state.q = e.target.value; render(); };
    $("#llist").onclick = e => { const c = e.target.closest(".loc-card"); if (c && e.target.closest('[data-a="map"]')) focus(c.dataset.id); };
    $("#ldetect").onclick = () => {
      const stat = $("#lstat");
      if (!navigator.geolocation) { stat.textContent = "Location isn’t available in this browser."; return; }
      stat.textContent = "Finding your location…";
      navigator.geolocation.getCurrentPosition(
        p => { state.pos = { lat: p.coords.latitude, lng: p.coords.longitude }; render(); },
        () => { stat.textContent = "We couldn’t get your location. Check your browser permissions."; },
        { timeout: 10000 });
    };
  }
  return { init };
})();
