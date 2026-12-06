// Coordinación independiente de DOM/transporte. No reintenta impresiones.
export function compatibilidad(nav=globalThis.navigator,secure=globalThis.isSecureContext){
 const ios=/iPad|iPhone|iPod/.test(nav?.userAgent??'') || (nav?.platform==='MacIntel'&&nav?.maxTouchPoints>1);
 return {bluetooth:!!secure&&typeof nav?.bluetooth?.requestDevice==='function',usb:!!secure&&typeof nav?.serial?.requestPort==='function',ios,secure:!!secure};
}
export function validarLote(lote){
 if(lote?.ancho!==384||lote?.alto!==240||lote?.dpi!==203||!Array.isArray(lote.filas)||!lote.filas.length||lote.filas.length>500)throw Error('El lote no corresponde a la B1 de 50 × 30 mm.');
 let total=0;const ids=new Set();
 for(const f of lote.filas){
  if(!Number.isInteger(f.copias)||f.copias<1||f.copias>1000||ids.has(f.productoId)||!f.pngBase64)throw Error('Cantidades o imágenes inválidas.');
  ids.add(f.productoId);total+=f.copias;
 }
 if(total!==lote.total||total>65535)throw Error('El total de etiquetas no es válido.');
 return total;
}
export class ImpresionB1 {
 constructor({reservar,finalizar=async()=>{},notificar=()=>{}}){this.reservar=reservar;this.finalizar=finalizar;this.notificar=notificar;this.estado='desconectada';this.busy=false;this.bloqueado=false;this.completadas=0;this.adapter=null;this.disposed=false;}
 publicar(mensaje){this.notificar({estado:this.estado,mensaje,completadas:this.completadas,total:this.lote?.total??0,busy:this.busy,bloqueado:this.bloqueado});}
 invalidarRevision(){if(this.busy)throw Error('Hay una operación en curso.');this.lote=null;this.ajustes=null;}
 revisar(lote,ajustes){if(this.busy)throw Error('Hay una operación en curso.');validarLote(lote);this.lote=lote;this.ajustes={...ajustes};this.bloqueado=this.bloqueado||!!lote.intentoRegistrado;this.publicar(this.bloqueado?'Este lote ya tiene un intento. Comprueba el resultado físico antes de preparar otro lote.':'Vista previa lista.');}
 async conectar(adapter){
  if(this.busy||this.disposed)return;this.busy=true;this.estado='conectando';this.publicar('Selecciona tu NIIMBOT B1.');
  try{const previo=this.adapter;if(previo)previo.onDisconnect=null;this.adapter=adapter;adapter.onDisconnect=()=>this.perdida();
   // Abrir el selector antes de cualquier await: preserva activación transitoria.
   const cierre=previo?.disconnect();const conexion=adapter.connect();await Promise.all([cierre,conexion]);
   if(this.disposed)throw Error('La vista se cerró.');this.estado='conectada';this.publicar('NIIMBOT B1 conectada.');}
  catch(e){await adapter.disconnect().catch(()=>{});this.estado='desconectada';this.publicar(e.message);}
  finally{this.busy=false;this.publicar();}
 }
 perdida(){if(this.estado==='imprimiendo')this.estado='incierto';else this.estado='desconectada';this.publicar(this.bloqueado?'Conexión perdida. Resultado incierto; no se reenviará el lote.':'Impresora desconectada.');}
 async imprimir(){
  if(this.busy||this.bloqueado||this.disposed)return;
  if(!this.lote||this.estado!=='conectada'||!this.adapter?.isConnected())throw Error('Conecta la B1 y revisa las etiquetas antes de imprimir.');
  validarLote(this.lote);this.busy=true;this.completadas=0;this.publicar('Comprobando el lote…');
  try{
   // Decodificar todas las imágenes ANTES de registrar el intento o enviar órdenes.
   const preparado=await this.adapter.prepare(this.lote);
   if(this.disposed||!this.adapter.isConnected())throw Error('Impresora desconectada antes del envío.');
   // Reserva duradera en servidor: nunca repetir ante pérdida de la respuesta.
   this.bloqueado=true;
   await this.reservar(this.lote.id,this.ajustes);
   if(this.disposed||!this.adapter.isConnected())throw Error('La conexión se perdió antes de iniciar.');
   this.estado='imprimiendo';this.publicar('Imprimiendo…');
   await this.adapter.print(preparado,this.lote,this.ajustes,(completadas,mensaje)=>{
    this.completadas=Math.max(this.completadas,Math.min(this.lote.total,completadas));this.publicar(mensaje);
   });
   if(this.disposed||this.estado==='incierto')throw Error('Se perdió la confirmación de la impresora.');
   this.estado='registrando';this.completadas=this.lote.total;this.publicar('La impresora confirmó el trabajo. Registrando impresión…');
   await this.finalizar();
   this.estado='completado';this.publicar('Impresión registrada.');
  }catch(e){this.estado=this.bloqueado?'incierto':(this.adapter?.isConnected()?'conectada':'desconectada');this.publicar(e.message+(this.bloqueado?' Resultado incierto; no se reenviará automáticamente.':''));}
  finally{this.busy=false;this.publicar();}
 }
 async desconectar(){if(this.busy)return;await this.adapter?.disconnect();this.estado='desconectada';this.publicar('Impresora desconectada.');}
 async dispose(){this.disposed=true;await this.adapter?.disconnect();}
}
