import {ImpresionB1,compatibilidad} from './etiquetas-b1-core.mjs';
import {BluetoothB1,UsbB1} from './etiquetas-b1-adapters.mjs';
const vistas=new WeakMap();
const librerias=Promise.all([import('./vendor/etiquetas/bluetooth.js'),import('./vendor/etiquetas/usb.mjs')]);
async function json(url,options){const r=await fetch(url,{credentials:'same-origin',cache:'no-store',...options});
 if(r.redirected||!r.headers.get('content-type')?.includes('application/json'))throw Error('La sesión caducó. Recarga la página.');
 const data=await r.json();if(!r.ok)throw Error(data.error??'No pudimos comprobar el lote.');return data;
}
export function abrir(root){vistas.get(root)?.abrir();}
export async function desmontar(root){const vista=vistas.get(root);if(!vista)return;vistas.delete(root);vista.cerrar();vista.abort.abort();globalThis.removeEventListener('beforeunload',vista.unload);await vista.core.dispose().catch(()=>{});}
export async function montar(root,id,referencia){
 await desmontar(root);
 const abort=new AbortController();
 root.innerHTML=`<dialog class="b1-dialog ui-card font-sans text-ui-ink" aria-labelledby="b1-titulo-${id}" aria-describedby="b1-descripcion-${id}">
 <div class="flex flex-wrap items-center justify-between gap-3"><h2 id="b1-titulo-${id}" class="m-0 text-xl font-semibold">Impresión directa · NIIMBOT B1</h2><button type="button" class="ui-button border-ui-control bg-white" data-dismiss autofocus>Cerrar</button></div>
 <p id="b1-descripcion-${id}">50 × 30 mm · 203 dpi · 384 puntos imprimibles. Revisa las etiquetas y el total antes de imprimir.</p>
 <div class="grid min-w-0 gap-4"><p data-compat role="status"></p>
 <div class="flex flex-wrap gap-3"><button type="button" class="ui-button border-ui-control bg-white" data-bt disabled>Conectar Bluetooth</button><button type="button" class="ui-button border-ui-control bg-white" data-usb disabled>Conectar USB</button><button type="button" class="ui-button border-ui-control bg-white" data-close disabled>Desconectar</button></div>
 <p data-connection role="status" aria-live="polite">Impresora desconectada.</p>
 <p data-status role="status" aria-live="polite">Cargando conexión…</p>
 <button type="button" class="ui-button border-ui-control bg-white" data-review>Revisar vista previa B1</button>
 <div data-preview class="grid min-w-0 gap-4 lg:grid-cols-2"></div>
 <p data-total>Total pendiente de revisión.</p><progress data-progress class="w-full" value="0" max="1" aria-label="Progreso de impresión"></progress>
 <label class="flex min-h-11 items-center gap-3"><input type="checkbox" data-confirm> He revisado la vista previa y el total de etiquetas</label>
 <button type="button" class="ui-button bg-ui-accent text-white" data-print disabled>Imprimir etiquetas</button>
 <details data-settings class="min-w-0"><summary class="ui-button border-ui-control bg-white">Ajustes técnicos</summary>
 <p class="text-sm">Se guardan en este dispositivo. Cambiarlos requiere volver a revisar las etiquetas.</p>
 <div class="grid gap-3 sm:grid-cols-3"><label class="grid gap-1">Densidad<select class="ui-input" data-density><option>1</option><option>2</option><option selected>3</option><option>4</option><option>5</option></select></label><label class="grid gap-1">Desplazamiento horizontal (mm)<input class="ui-input" data-x type="number" min="-5" max="5" step="0.1" value="0"></label><label class="grid gap-1">Desplazamiento vertical (mm)<input class="ui-input" data-y type="number" min="-5" max="5" step="0.1" value="0"></label></div>
 </details>
 <p class="text-sm">Si el envío se interrumpe, comprueba las etiquetas que salieron antes de preparar otro lote con las restantes. No se reenviará automáticamente.</p></div></dialog>`;
 const q=s=>root.querySelector(s);let loaded=false,reviewing=false,revision=0,manifest=null,usb=null,transporte='';
 const status=q('[data-status]'),print=q('[data-print]'),dialog=q('dialog');let ocupacionAnterior=false;
 const preferenceKey='resellmanager.etiquetas.b1.v1';
 // Sólo preferencias de este navegador/dispositivo; nunca persiste autorizaciones ni confirmaciones.
 let preferences={densidad:3,x:0,y:0,transporte:''};
 try{const p=JSON.parse(localStorage.getItem(preferenceKey));
  if(p&&Number.isInteger(p.densidad)&&p.densidad>=1&&p.densidad<=5&&Number.isFinite(p.x)&&Math.abs(p.x)<=5&&Number.isFinite(p.y)&&Math.abs(p.y)<=5)
   preferences={densidad:p.densidad,x:p.x,y:p.y,transporte:['Bluetooth','USB'].includes(p.transporte)?p.transporte:''};
 }catch{}
 q('[data-density]').value=String(preferences.densidad);q('[data-x]').value=String(preferences.x);q('[data-y]').value=String(preferences.y);
 transporte=preferences.transporte;
 function guardar(){try{localStorage.setItem(preferenceKey,JSON.stringify({...ajustes(),transporte}));}catch{}}
 let overflowAnterior;
 function cerrar(){if(dialog.open)dialog.close();}
 function restaurarScroll(){if(overflowAnterior!==undefined){document.body.style.overflow=overflowAnterior;overflowAnterior=undefined;}}
 const settings=()=>({densidad:Number(q('[data-density]').value),x:q('[data-x]').valueAsNumber,y:q('[data-y]').valueAsNumber});
 function ajustes(){const a=settings();if(!Number.isInteger(a.densidad)||a.densidad<1||a.densidad>5||!Number.isFinite(a.x)||!Number.isFinite(a.y)||Math.abs(a.x)>5||Math.abs(a.y)>5)throw Error('Revisa densidad y desplazamientos (-5 a 5 mm).');return a;}
 const capability=compatibilidad();
 q('[data-compat]').textContent=!capability.secure?'Abre ResellManager mediante HTTPS para conectar la impresora.':capability.ios&&!capability.bluetooth?'En iPhone o iPad abre esta misma dirección en Bluefy y permite Bluetooth. Safari no permite esta conexión.':!capability.bluetooth&&!capability.usb?'Este navegador no permite conectar la B1. Usa Chrome o Edge en una computadora; en iOS, Bluefy.':'Elige Bluetooth o USB. En iOS utiliza Bluetooth con Bluefy.';
 function refresh(event={}){
  if(event.mensaje)status.textContent=event.mensaje;
  const busy=core.busy||reviewing;
  q('[data-connection]').textContent=core.estado==='conectando'?'Conectando la B1…':core.adapter?.isConnected()?`NIIMBOT B1 conectada por ${transporte}.`:'Impresora desconectada.';
  if(busy!==ocupacionAnterior){ocupacionAnterior=busy;referencia?.invokeMethodAsync('CambiarOcupacion',busy).catch(()=>{});}
  q('[data-bt]').disabled=!loaded||!capability.bluetooth||busy||!!core.adapter?.isConnected();
  q('[data-usb]').disabled=!loaded||!capability.usb||busy||!!core.adapter?.isConnected();
  q('[data-close]').disabled=busy||!core.adapter?.isConnected();
  q('[data-dismiss]').disabled=busy;
  for(const field of root.querySelectorAll('select,input,button[data-review]'))field.disabled=busy;
  print.disabled=busy||!manifest||!q('[data-confirm]').checked||core.bloqueado||core.estado!=='conectada';
  const progress=q('[data-progress]');progress.hidden=!busy&&(!manifest||core.completadas===0);
  progress.max=manifest?.total??1;
  if(reviewing)progress.removeAttribute('value');else progress.value=core.completadas;
  status.dataset.estado=core.estado;
 }
 const core=new ImpresionB1({notificar:refresh,finalizar:async()=>{await referencia.invokeMethodAsync('RegistrarImpresion');cerrar();},reservar:(lote,options)=>json(`/etiquetas/${lote}/b1/intento`,{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':root.closest('section').querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify(options)})});
 function listen(selector,type,fn){q(selector).addEventListener(type,fn,{signal:abort.signal});}
 const unload=e=>{if(core.busy){e.preventDefault();e.returnValue='';}};
 globalThis.addEventListener('beforeunload',unload);
 vistas.set(root,{core,abort,unload,cerrar:()=>{cerrar();restaurarScroll();},abrir:()=>{
  if(dialog.open)return;overflowAnterior=document.body.style.overflow;document.body.style.overflow='hidden';dialog.showModal();
  if(!manifest&&!reviewing)q('[data-review]').click();
 }});
 listen('[data-dismiss]','click',()=>{if(!core.busy&&!reviewing)cerrar();});
 dialog.addEventListener('cancel',e=>{if(core.busy||reviewing)e.preventDefault();},{signal:abort.signal});
 dialog.addEventListener('close',restaurarScroll,{signal:abort.signal});
 for(const selector of ['[data-x]','[data-y]','[data-density]'])listen(selector,'input',()=>{guardar();revision++;manifest=null;core.invalidarRevision();q('[data-confirm]').checked=false;q('[data-preview]').replaceChildren();q('[data-total]').textContent='Ajustes modificados: vuelve a revisar la vista previa.';refresh();});
 listen('[data-confirm]','change',()=>refresh());
 listen('[data-bt]','click',()=>{transporte='Bluetooth';guardar();return core.conectar(new BluetoothB1(globalThis.Niimbot));});
 listen('[data-usb]','click',()=>{transporte='USB';guardar();return core.conectar(new UsbB1(usb));});
 listen('[data-close]','click',()=>core.desconectar().catch(e=>refresh({mensaje:e.message})));
 listen('[data-print]','click',()=>core.imprimir().catch(e=>refresh({mensaje:e.message})));
 listen('[data-review]','click',async()=>{
  if(core.busy||reviewing||abort.signal.aborted)return;const version=++revision;reviewing=true;manifest=null;core.invalidarRevision();q('[data-confirm]').checked=false;q('[data-preview]').replaceChildren();q('[data-total]').textContent='Revisando el lote…';refresh({mensaje:'Revisando el lote…'});
  try{
   const a=ajustes();const lote=await json(`/etiquetas/${id}/b1/directa?x=${a.x}&y=${a.y}`,{signal:abort.signal});
   if(version!==revision||abort.signal.aborted)throw Object.assign(Error('Revisión cancelada.'),{name:'AbortError'});core.revisar(lote,a);
   const preview=q('[data-preview]');preview.replaceChildren();
   for(const fila of lote.filas){const card=document.createElement('article');card.className='grid min-w-0 gap-2 rounded-xl border border-solid border-ui-border bg-ui-canvas p-3';
    const title=document.createElement('p');title.textContent=`${fila.nombre} · ${fila.copias} etiquetas`;
    const img=document.createElement('img');img.src='data:image/png;base64,'+fila.pngBase64;img.width=384;img.height=240;img.alt='Vista previa B1 de '+fila.nombre;img.className='block h-auto w-full max-w-sm bg-white';card.append(title,img);preview.append(card);}
   q('[data-total]').textContent=`Total a imprimir: ${lote.total} etiquetas · ${lote.filas.length} productos · 384 × 240 puntos.`;
   manifest=lote;
  }catch(e){manifest=null;core.invalidarRevision();q('[data-preview]').replaceChildren();
   const cancelada=e.name==='AbortError';q('[data-total]').textContent=cancelada?'Revisión cancelada. Vuelve a revisar el lote.':'Revisión fallida. Vuelve a revisar el lote.';
   refresh({mensaje:cancelada?'Revisión cancelada.':e.message});}
  finally{reviewing=false;refresh();}
 });
 try{const libs=await librerias;usb=libs[1];loaded=true;
 if(preferences.transporte)q('[data-compat]').textContent+=` Última conexión en este dispositivo: ${preferences.transporte}.`;
 refresh({mensaje:'Impresora desconectada. Revisa el lote y conecta la B1.'});}
 catch{refresh({mensaje:'No se pudieron cargar los controladores. Recarga la página.'});}
}
