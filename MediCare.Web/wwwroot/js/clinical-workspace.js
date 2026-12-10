(() => {
 const items=document.getElementById("rxItems"),add=document.getElementById("addRx");if(!items||!add)return;
 const fields=[["MedicationName","Medication name",200],["Dosage","Dosage",100],["Frequency","Frequency",100],["Duration","Duration",100],["Instructions","Instructions",1000]];
 function append(){const n=items.children.length;if(n>=30)return;const row=document.createElement("fieldset");row.className="border rounded p-3 mb-2";
 const title=document.createElement("legend");title.className="fs-6";title.textContent="Medicine "+(n+1);row.append(title);
 for(const [key,label,max] of fields){const l=document.createElement("label");l.className="d-block mb-2";l.textContent=label;const i=document.createElement("input");i.name="Items["+n+"]."+key;i.maxLength=max;i.required=key!=="Instructions";i.className="form-control";l.append(i);row.append(l);}items.append(row);if(items.children.length>=30)add.disabled=true;}
 add.addEventListener("click",append);append();
})();