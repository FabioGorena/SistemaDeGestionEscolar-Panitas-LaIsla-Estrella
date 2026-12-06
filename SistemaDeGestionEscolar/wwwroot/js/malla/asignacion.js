(() => {
 const form = document.getElementById('guardar'); if (!form) return;
 const disponibles=document.getElementById('disponibles'), asignadas=document.getElementById('asignadas');
 const ids=()=>Array.from(asignadas.querySelectorAll('.option'),e=>Number(e.dataset.id)).sort((a,b)=>a-b);
 const inicial=JSON.stringify(ids());
 const seleccionados=lista=>Array.from(lista.querySelectorAll('.option')).filter(e=>e.querySelector('input').checked);
 const pendientes=()=>JSON.stringify(ids())!==inicial;
 function actualizar(){
   for(const [lista,sufijo] of [[disponibles,'Disponibles'],[asignadas,'Asignadas']]){
     const n=lista.querySelectorAll('.option').length;
     document.getElementById('count'+sufijo).textContent=n;
     document.getElementById('empty'+sufijo).hidden=n!==0;
   }
   document.getElementById('asignar').disabled=!seleccionados(disponibles).some(e=>e.dataset.active==='true');
   document.getElementById('quitar').disabled=!seleccionados(asignadas).length;
   document.getElementById('confirmar').disabled=!pendientes();
   document.getElementById('estadoCambios').textContent=pendientes()?'Cambios sin guardar.':'No hay cambios pendientes.';
 }
 function mover(origen,destino,soloActivos){
   seleccionados(origen).filter(e=>!soloActivos||e.dataset.active==='true').forEach(e=>{e.querySelector('input').checked=false;destino.append(e);});
   Array.from(destino.children).sort((a,b)=>a.querySelector('strong').textContent.localeCompare(b.querySelector('strong').textContent,'es')).forEach(e=>destino.append(e));
   actualizar();
 }
 document.getElementById('asignar').addEventListener('click',()=>mover(disponibles,asignadas,true));
 document.getElementById('quitar').addEventListener('click',()=>mover(asignadas,disponibles,false));
 form.addEventListener('change',actualizar);
 form.addEventListener('submit',e=>{
   if(!pendientes()){e.preventDefault();return;}
   if(!window.confirm('¿Confirmar los cambios en esta malla curricular?')){e.preventDefault();return;}
   const container=document.getElementById('materiasIds');container.replaceChildren();
   ids().forEach(id=>{const input=document.createElement('input');input.type='hidden';input.name='MateriasIds';input.value=id;container.append(input);});
 });
 document.getElementById('filtros').addEventListener('submit',e=>{if(pendientes()&&!window.confirm('Hay cambios sin guardar. ¿Deseas descartarlos?'))e.preventDefault();});
 actualizar();
})();

