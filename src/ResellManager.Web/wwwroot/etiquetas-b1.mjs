import {ImpresionB1,compatibilidad} from './etiquetas-b1-core.mjs';
import {BluetoothB1,UsbB1} from './etiquetas-b1-adapters.mjs';
const vistas=new WeakMap();
const librerias=Promise.all([import('./vendor/etiquetas/bluetooth.js'),import('./vendor/etiquetas/usb.mjs')]);
async function json(url,options){const r=await fetch(url,{credentials:'same-origin',cache:'no-store',...options});
 if(r.redirected||!r.headers.get('content-type')?.includes('application/json'))throw Error('La sesión caducó. Recarga la página.');
 const data=await r.json();if(!r.ok)throw Error(data.error??'No pudimos comprobar el lote.');return data;
}
export async function desmontar(root){const vista=vistas.get(root);if(!vista)return;vistas.delete(root);vista.abort.abort();globalThis.removeEventListener('beforeunload',vista.unload);await vista.core.dispose().catch(()=>{});}
export async function montar(root,id,referencia){
 await desmontar(root);
 const abort=new AbortController();
 root.innerHTML=`<p data-compat role="status"></p>
 <div class="flex flex-wrap gap-3"><button type="button" class="ui-button border-ui-control bg-white" data-bt disabled>Conectar Bluetooth</button><button type="button" class="ui-button border-ui-control bg-white" data-usb disabled>Conectar USB</button><button type="button" class="ui-button border-ui-control bg-white" data-close disabled>Desconectar</button></div>
 <p data-connection role="status" aria-live="polite">Impresora desconectada.</p>
 <p data-status role="status" aria-live="polite">Cargando conexión…</p>
 <div class="grid gap-3 sm:grid-cols-3"><label class="grid gap-1">Densidad<select class="ui-input" data-density><option>1</option><option>2</option><option selected>3</option><option>4</option><option>5</option></select></label><label class="grid gap-1">Desplazamiento horizontal (mm)<input class="ui-input" data-x type="number" min="-5" max="5" step="0.1" value="0"></label><label class="grid gap-1">Desplazamiento vertical (mm)<input class="ui-input" data-y type="number" min="-5" max="5" step="0.1" value="0"></label></div>
 <button type="button" class="ui-button border-ui-control bg-white" data-review>Revisar vista previa B1</button>
 <div data-preview class="grid min-w-0 gap-4 lg:grid-cols-2"></div>
 <p data-total>Total pendiente de revisión.</p><progress data-progress class="w-full" value="0" max="1" aria-label="Progreso de impresión"></progress>
 <label class="flex min-h-11 items-center gap-3"><input type="checkbox" data-confirm> He revisado la vista previa y el total de etiquetas</label>
 <button type="button" class="ui-button bg-ui-accent text-white" data-print disabled>Imprimir etiquetas</button>
 <p class="text-sm">Si el envío se interrumpe, comprueba las etiquetas que salieron antes de preparar otro lote con las restantes. No se reenviará automáticamente.</p>`;
 const q=s=>root.querySelector(s);let loaded=false,reviewing=false,revision=0,manifest=null,usb=null,transporte='';
 const status=q('[data-status]'),print=q('[data-print]');let ocupacionAnterior=false;
 const settings=()=>({densidad:Number(q('[data-density]').value),x:Number(q('[data-x]').value),y:Number(q('[data-y]').value)});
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
  for(const field of root.querySelectorAll('select,input,button[data-review]'))field.disabled=busy;
  print.disabled=busy||!manifest||!q('[data-confirm]').checked||core.bloqueado||core.estado!=='conectada';
  q('[data-progress]').max=manifest?.total??1;q('[data-progress]').value=core.completadas;
  status.dataset.estado=core.estado;
 }
 const core=new ImpresionB1({notificar:refresh,reservar:(lote,options)=>json(`/etiquetas/${lote}/b1/intento`,{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':root.closest('section').querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify(options)})});
 function listen(selector,type,fn){q(selector).addEventListener(type,fn,{signal:abort.signal});}
 const unload=e=>{if(core.busy){e.preventDefault();e.returnValue='';}};
 globalThis.addEventListener('beforeunload',unload);
 vistas.set(root,{core,abort,unload});
 for(const selector of ['[data-x]','[data-y]','[data-density]'])listen(selector,'input',()=>{revision++;manifest=null;q('[data-confirm]').checked=false;q('[data-preview]').replaceChildren();q('[data-total]').textContent='Ajustes modificados: vuelve a revisar la vista previa.';refresh();});
 listen('[data-confirm]','change',()=>refresh());
 listen('[data-bt]','click',()=>{transporte='Bluetooth';return core.conectar(new BluetoothB1(globalThis.Niimbot));});
 listen('[data-usb]','click',()=>{transporte='USB';return core.conectar(new UsbB1(usb));});
 listen('[data-close]','click',()=>core.desconectar().catch(e=>refresh({mensaje:e.message})));
 listen('[data-print]','click',()=>core.imprimir().catch(e=>refresh({mensaje:e.message})));
 listen('[data-review]','click',async()=>{
  if(core.busy||reviewing)return;const version=++revision;reviewing=true;manifest=null;q('[data-confirm]').checked=false;q('[data-preview]').replaceChildren();q('[data-total]').textContent='Revisando el lote…';refresh();
  try{
   const a=ajustes();const lote=await json(`/etiquetas/${id}/b1/directa?x=${a.x}&y=${a.y}`,{signal:abort.signal});
   if(version!==revision)return;core.revisar(lote,a);manifest=lote;
   const preview=q('[data-preview]');preview.replaceChildren();
   for(const fila of lote.filas){const card=document.createElement('article');card.className='grid min-w-0 gap-2 rounded-xl border border-solid border-ui-border bg-ui-canvas p-3';
    const title=document.createElement('p');title.textContent=`${fila.nombre} · ${fila.copias} etiquetas`;
    const img=document.createElement('img');img.src='data:image/png;base64,'+fila.pngBase64;img.width=384;img.height=240;img.alt='Vista previa B1 de '+fila.nombre;img.className='block h-auto w-full max-w-sm bg-white';card.append(title,img);preview.append(card);}
   q('[data-total]').textContent=`Total a imprimir: ${lote.total} etiquetas · ${lote.filas.length} productos · 384 × 240 puntos.`;
  }catch(e){if(e.name!=='AbortError')refresh({mensaje:e.message});}
  finally{reviewing=false;refresh();}
 });
 try{const libs=await librerias;usb=libs[1];loaded=true;refresh({mensaje:'Impresora desconectada. Revisa el lote y conecta la B1.'});}
 catch{refresh({mensaje:'No se pudieron cargar los controladores. Recarga la página.'});}
}
