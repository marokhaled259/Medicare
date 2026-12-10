(() => {
 const el=document.getElementById("doctorCalendar"),status=document.getElementById("calendarStatus");
 if(!el)return;if(!window.FullCalendar){status.textContent="Calendar unavailable. Use the appointment list.";return;}
 const cal=new FullCalendar.Calendar(el,{initialView:"dayGridMonth",timeZone:"UTC",height:"auto",headerToolbar:{left:"prev,next today",center:"title",right:"dayGridMonth,timeGridWeek,listWeek"},events:el.dataset.events,eventTimeFormat:{hour:"2-digit",minute:"2-digit",hour12:false},eventSourceFailure:()=>status.textContent="Unable to load appointments.",loading:isLoading=>{if(isLoading)status.textContent="Loading appointments…";},eventsSet:()=>{status.textContent="";}});
 cal.render();
})();