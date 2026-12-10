(() => {
 const colors=["#2563eb","#14b8a6","#f59e0b","#8b5cf6","#ef4444","#0ea5e9","#64748b","#16a34a"];
 async function load(card){
  const status=card.querySelector(".chart-status");
  try {
   const response=await fetch(card.dataset.endpoint,{credentials:"same-origin",headers:{Accept:"application/json"},cache:"no-store"});
   if(!response.ok)throw Error("Request failed");
   const result=await response.json(),data=result.data;
   if(!data||!Array.isArray(data.labels)||!Array.isArray(data.values)||data.labels.length!==data.values.length)throw Error("Unexpected data");
   const labels=data.labels.map(String),values=data.values.map(Number);
   if(values.some(x=>!Number.isFinite(x)))throw Error("Invalid values");
   const body=card.querySelector("tbody");
   labels.forEach((l,i)=>{const tr=document.createElement("tr");for(const v of [l,values[i].toLocaleString()]){const td=document.createElement("td");td.textContent=v;tr.append(td);}body.append(tr);});
   if(!labels.length||values.every(v=>v===0)){status.textContent="No activity in this period.";return;}
   if(typeof Chart==="undefined"){status.textContent="Chart unavailable; open the data table.";return;}
   const type=card.dataset.chart,dark=document.documentElement.getAttribute("data-bs-theme")==="dark",ink=dark?"#e2e8f0":"#334155";
   new Chart(card.querySelector("canvas"),{type,data:{labels,datasets:[{label:card.querySelector("h3").textContent,data:values,backgroundColor:type==="doughnut"?labels.map((_,i)=>colors[i%colors.length]):"rgba(37,99,235,0.55)",borderColor:type==="doughnut"?colors[0]:"#2563eb",borderWidth:2,tension:.25,fill:false}]},options:{responsive:true,maintainAspectRatio:false,plugins:{legend:{display:type==="doughnut",labels:{color:ink}}},...(type==="doughnut"?{}:{scales:{x:{ticks:{color:ink}},y:{beginAtZero:true,ticks:{color:ink}}}})}});
   status.textContent="";
  }catch{status.textContent="Unable to load analytics. Refresh or check your admin session.";}
 }
 document.querySelectorAll(".mc-analytics").forEach(load);
})();