import {test} from 'node:test';
import assert from 'node:assert/strict';
import {EventEmitter} from 'node:events';
import {createRequire} from 'node:module';
import {ImpresionB1,compatibilidad,validarLote} from '../src/ResellManager.Web/wwwroot/etiquetas-b1-core.mjs';
import {BluetoothB1,UsbB1} from '../src/ResellManager.Web/wwwroot/etiquetas-b1-adapters.mjs';
const require=createRequire(import.meta.url);const sdk=require('@mmote/niimbluelib');
const lote=()=>({id:'lote-sintetico',ancho:384,alto:240,dpi:203,total:5,intentoRegistrado:false,filas:[{productoId:1,nombre:'Camisa',copias:2,pngBase64:'png'},{productoId:2,nombre:'Perfume',copias:3,pngBase64:'png'}]});
class Simulada{
 connected=false;envios=0;
 async connect(){this.connected=true;}async disconnect(){this.connected=false;}isConnected(){return this.connected;}
 async prepare(l){return l.filas.map(f=>f.pngBase64);}async print(images,l,a,report){this.envios++;report(l.total,'Confirmado');}
}
async function lista(adapter=new Simulada(),reservar=async()=>{}){const c=new ImpresionB1({reservar});c.revisar(lote(),{densidad:3,x:0,y:0});await c.conectar(adapter);return c;}
test('Detecta APIs y Bluefy por capacidades, sin asumir que iOS/Safari soporta Bluetooth',()=>{
 assert.deepEqual(compatibilidad({userAgent:'iPhone'},true),{bluetooth:false,usb:false,ios:true,secure:true});
 assert.equal(compatibilidad({userAgent:'iPhone',bluetooth:{requestDevice(){}}},true).bluetooth,true);
 assert.equal(compatibilidad({serial:{requestPort(){}}},false).usb,false);
});
test('Validación impide totales erróneos, copias fuera de rango y modelos/perfiles incorrectos',()=>{
 assert.equal(validarLote(lote()),5);
 for(const change of [{total:6},{ancho:400},{dpi:300},{filas:[{productoId:1,copias:0,pngBase64:'x'}]}])assert.throws(()=>validarLote({...lote(),...change}));
});
test('Doble clic produce una reserva y un envío; no se reimprime un lote completado',async()=>{
 let claims=0;const a=new Simulada();const c=await lista(a,async()=>claims++);
 await Promise.all([c.imprimir(),c.imprimir()]);await c.imprimir();
 assert.equal(claims,1);assert.equal(a.envios,1);assert.equal(c.estado,'completado');assert.equal(c.completadas,5);
});
test('Finaliza una sola vez tras el envío completo y espera el registro antes de completar',async()=>{
 let resolver,registros=0;const a=new Simulada();
 const c=new ImpresionB1({reservar:async()=>{},finalizar:async()=>{registros++;assert.equal(a.envios,1);assert.equal(c.completadas,5);await new Promise(r=>resolver=r);}});
 c.revisar(lote(),{densidad:3,x:0,y:0});await c.conectar(a);
 const envio=c.imprimir();await new Promise(r=>setImmediate(r));assert.equal(typeof resolver,'function');
 assert.equal(c.estado,'registrando');assert.equal(c.busy,true);assert.equal(c.bloqueado,true);
 await c.imprimir();assert.equal(registros,1);assert.equal(a.envios,1);
 resolver();await envio;assert.equal(c.estado,'completado');assert.equal(c.busy,false);
 await c.imprimir();assert.equal(registros,1);
});
test('Registro fallido o respuesta perdida conserva lote y bloqueo sin repetir impresión',async()=>{
 for(const mensaje of ['Registro rechazado','Respuesta de registro perdida']){
  let registros=0;const a=new Simulada();const c=new ImpresionB1({reservar:async()=>{},finalizar:async()=>{registros++;throw Error(mensaje);}});
  const original=lote();c.revisar(original,{densidad:4,x:0.5,y:0});await c.conectar(a);await c.imprimir();
  assert.equal(c.estado,'incierto');assert.equal(c.lote,original);assert.equal(c.bloqueado,true);assert.equal(c.completadas,5);
  const b=new Simulada();await c.conectar(b);await c.imprimir();assert.equal(a.envios,1);assert.equal(b.envios,0);assert.equal(registros,1);
 }
});
test('Error, desconexión y envío parcial nunca registran finalización ni descartan el lote',async()=>{
 for(const modo of ['error','desconexion','parcial']){
  let registros=0;const a=new Simulada();a.print=async(images,l,ajustes,report)=>{
   a.envios++;if(modo==='parcial')report(2,'Primera imagen');
   if(modo==='desconexion'){a.connected=false;a.onDisconnect();return;}
   throw Error('Envío interrumpido');
  };
  const c=new ImpresionB1({reservar:async()=>{},finalizar:async()=>registros++});const original=lote();
  c.revisar(original,{densidad:3,x:0,y:0});await c.conectar(a);await c.imprimir();await c.imprimir();
  assert.equal(c.estado,'incierto');assert.equal(registros,0);assert.equal(c.lote,original);assert.equal(c.bloqueado,true);assert.equal(a.envios,1);
  assert.equal(c.completadas,modo==='parcial'?2:0);
 }
});
test('Resultado incierto bloquea reenvío tras timeout, reconexión y cambio de transporte',async()=>{
 const a=new Simulada();a.print=async()=>{a.envios++;a.connected=false;a.onDisconnect();throw Error('Timeout después del envío');};
 const c=await lista(a);await c.imprimir();assert.equal(c.estado,'incierto');
 const b=new Simulada();await c.conectar(b);await c.imprimir();assert.equal(a.envios,1);assert.equal(b.envios,0);
});
test('La reserva del servidor impide duplicados desde otra pestaña, aunque pierda la respuesta',async()=>{
 let claim=false;const reservar=async()=>{if(claim)throw Error('Lote ya iniciado');claim=true;throw Error('Respuesta perdida');};
 const a=new Simulada();const uno=await lista(a,reservar);await uno.imprimir();assert.equal(a.envios,0);assert.equal(uno.estado,'incierto');
 const b=new Simulada();const dos=await lista(b,reservar);await dos.imprimir();assert.equal(b.envios,0);
});
test('Una imagen inválida o desconexión anterior a reserva no inicia ni reclama impresión',async()=>{
 let claims=0;const a=new Simulada();a.prepare=async()=>{throw Error('PNG corrupto');};const c=await lista(a,async()=>claims++);await c.imprimir();
 assert.equal(claims,0);assert.equal(a.envios,0);assert.equal(c.bloqueado,false);
});
test('Selector de conexión se llama sin esperar ninguna promesa previa',async()=>{
 const c=new ImpresionB1({reservar:async()=>{}});let gesture=false;const a=new Simulada();a.connect=()=>{gesture=true;return Promise.resolve();};
 const pending=c.conectar(a);assert.equal(gesture,true);await pending;
});
test('Bluetooth usa el driver solicitado: copias individuales, densidad y geometría exactas',async()=>{
 const calls=[];const driver={identify:async()=>({modelId:4096,dpi:203}),disconnect:async()=>{},getStatus:async()=>({}),printImage:async(url,o)=>calls.push({url,...o})};
 const a=new BluetoothB1(driver,{});await a.connect();await a.print(['a','b'],lote(),{densidad:4},()=>{});
 assert.deepEqual(calls.map(c=>c.copies),[2,3]);assert.equal(calls[0].density,4);assert.equal(calls[0].size.w_px,384);assert.equal(calls[0].size.h_px,240);assert.equal(calls[0].offsetY,0);
});
test('Bluetooth rechaza B1 Pro y detiene lote parcial sin reenviar páginas confirmadas',async()=>{
 const wrong=new BluetoothB1({identify:async()=>({modelId:4097,dpi:300}),disconnect:async()=>{}},{});await assert.rejects(()=>wrong.connect(),/B1/);
 let calls=0;const driver={identify:async()=>({modelId:4096,dpi:203}),disconnect:async()=>{},getStatus:async()=>({}),printImage:async()=>{calls++;if(calls===2)throw Error('ACK perdido');}};
 const a=new BluetoothB1(driver,{});await a.connect();await assert.rejects(()=>a.print(['a','b'],lote(),{densidad:3},()=>{}));assert.equal(calls,2);
});
test('USB simulado ejecuta B1PrintTask y PacketGenerator reales, respetando cantidades y ancho',async()=>{
 const packets=[];let options;let end=0;
 class Client extends EventEmitter{
  connected=false;setHeartbeatAutoStart(){}async connect(){this.connected=true;}isConnected(){return this.connected;}async disconnect(){this.connected=false;}
  getPrinterInfo(){return {modelId:4096,printheadWidth:384};}
  getModelMetadata(){return {printheadPixels:384};}
  protocol={newPrintTask:(name,o)=>{assert.equal(name,'B1');options=o;return new sdk.B1PrintTask(this.protocol,o);},getClient:()=>this,
   sendAll:async p=>packets.push(...p),setPacketTimeout(){},setDefaultPacketTimeout(){},waitUntilPrintFinishedByStatusPoll:async n=>assert.equal(n,5),printEnd:async()=>{end++;return true;}};
 }
 let requested;const a=new UsbB1({...sdk,NiimbotSerialClient:Client},{serial:{requestPort:async o=>{requested=o;return {getInfo:()=>({usbVendorId:0x3513,usbProductId:2})};}}});
 await a.connect();const image=sdk.ImageEncoder.encode({width:384,height:240,getPixelColor:()=>0xffffff},sdk.PageColorType.SingleColor,'top');
 await a.print([image,image],lote(),{densidad:5},()=>{});
 assert.equal(requested.filters[0].usbVendorId,0x3513);assert.equal(options.totalPages,5);assert.equal(options.density,5);assert.equal(end,1);
 const sizes=packets.filter(p=>p.command===0x13);assert.equal(sizes.length,2);assert.deepEqual(sizes.map(p=>Array.from(p.data)),[[0,240,1,128,0,2],[0,240,1,128,0,3]]);
 const init=packets.find(p=>p.command===0x01);assert.ok(init);assert.equal(packets.filter(p=>p.command===0x21).length,1);
});
test('USB detiene un lote parcial sin cierre extra ni reenvíos tras perder el ACK',async()=>{
 let pages=0,ends=0,waits=0;
 class Client extends EventEmitter{
  connected=false;setHeartbeatAutoStart(){}async connect(){this.connected=true;}async disconnect(){this.connected=false;}isConnected(){return this.connected;}
  getPrinterInfo(){return {modelId:4096,printheadWidth:384};}
  protocol={newPrintTask:()=>({printInit:async()=>{},printPage:async()=>{pages++;if(pages===2)throw Error('ACK perdido');},waitForFinished:async()=>waits++,printEnd:async()=>ends++})};
 }
 const a=new UsbB1({NiimbotSerialClient:Client},{serial:{requestPort:async()=>({getInfo:()=>({usbVendorId:0x3513,usbProductId:2})})}});
 await a.connect();await assert.rejects(()=>a.print(['a','b'],lote(),{densidad:3},()=>{}),/ACK/);
 assert.equal(pages,2);assert.equal(ends,0);assert.equal(waits,0);
});
test('USB informa cierre rechazado y detiene consultas si el contador deja de avanzar',async()=>{
 for(const mode of ['rechazo','sinAvance']){
  let ends=0,cancels=0;
  class Client extends EventEmitter{
   connected=false;setHeartbeatAutoStart(){}async connect(){this.connected=true;}async disconnect(){this.connected=false;}isConnected(){return this.connected;}
   getPrinterInfo(){return {modelId:4096,printheadWidth:384};}
   protocol={cancelStatusPoll:()=>cancels++,newPrintTask:()=>({printInit:async()=>{},printPage:async()=>{},waitForFinished:()=>mode==='rechazo'?Promise.resolve():new Promise(()=>{}),printEnd:async()=>{ends++;return false;}})};
  }
  const a=new UsbB1({NiimbotSerialClient:Client},{serial:{requestPort:async()=>({getInfo:()=>({usbVendorId:0x3513,usbProductId:2})})}},10);
  await a.connect();await assert.rejects(()=>a.print(['a','b'],lote(),{densidad:3},()=>{}),mode==='rechazo'?/cierre/:/60 segundos/);
  assert.equal(ends,mode==='rechazo'?1:0);assert.equal(cancels,1);
 }
});
