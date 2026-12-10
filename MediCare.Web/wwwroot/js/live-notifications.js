(() => {
 const badges=[...document.querySelectorAll("[data-unread-count]")];if(!badges.length)return;
 let busy=false;
 async function refresh(){if(busy)return;busy=true;try{const res=await fetch("/api/notifications/unread-count",{credentials:"same-origin",cache:"no-store",headers:{Accept:"application/json"}});if(!res.ok)return;const data=await res.json();if(!Number.isInteger(data.count)||data.count<0)return;for(const b of badges){b.textContent=String(data.count);b.hidden=data.count===0;}}catch{}finally{busy=false;}}
 refresh();window.addEventListener("focus",refresh);setInterval(refresh,60000);
 if(!window.signalR)return;
 const connection=new signalR.HubConnectionBuilder().withUrl("/hubs/notifications").withAutomaticReconnect().configureLogging(signalR.LogLevel.Warning).build();
 connection.on("ReceiveNotification",refresh);connection.onreconnected(refresh);
 connection.start().then(refresh).catch(()=>{});
})();