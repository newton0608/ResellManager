const modelo={name_prefixes:['B1'],task:'b1',density:3,label_type:1,speed:1};
const tamano={w_px:384,h_px:240,offset_y_px:0};
async function canvases(lote){
 return Promise.all(lote.filas.map(async fila=>{
  const image=new Image();image.src='data:image/png;base64,'+fila.pngBase64;await image.decode();
  if(image.naturalWidth!==384||image.naturalHeight!==240)throw Error('Imagen de etiqueta con dimensiones incorrectas.');
  const c=document.createElement('canvas');c.width=384;c.height=240;c.getContext('2d').drawImage(image,0,0);return c;
 }));
}
export class BluetoothB1 {
 constructor(driver,nav=globalThis.navigator){this.driver=driver;this.nav=nav;this.connected=false;this.drop=()=>{this.connected=false;this.onDisconnect?.();};}
 async connect(){
  // identify llama al selector dentro del gesto local; no pasa por Blazor/SignalR.
  const info=await this.driver.identify(modelo);
  if(info?.modelId!==4096||info?.dpi!==203){await this.driver.disconnect();throw Error('Selecciona una NIIMBOT B1 de 203 dpi; B1 Pro y otros modelos no son compatibles con este perfil.');}
  this.connected=true;this.nav.bluetooth?.addEventListener?.('gattserverdisconnected',this.drop);
 }
 isConnected(){return this.connected;}
 async prepare(lote){return (await canvases(lote)).map(c=>c.toDataURL('image/png'));}
 async print(images,lote,ajustes,progress){
  let completed=0;
  for(let i=0;i<images.length;i++){
   if(!this.connected)throw Error('Bluetooth desconectado.');
   // El polyfill iOS puede no propagar el evento global: consulta de lectura,
   // sin reconnect, antes de CADA imagen. El driver falla si perdió su enlace.
   await this.driver.getStatus();
   if(!this.connected)throw Error('Bluetooth desconectado.');
   await this.driver.printImage(images[i],{model:modelo,size:tamano,copies:lote.filas[i].copias,density:ajustes.densidad,offsetY:0,
    onProgress:()=>progress(completed,`Enviando o imprimiendo producto ${i+1} de ${images.length}…`)});
   completed+=lote.filas[i].copias;progress(completed,`${completed} de ${lote.total} etiquetas confirmadas por la impresora.`);
  }
 }
 async disconnect(){this.connected=false;this.nav.bluetooth?.removeEventListener?.('gattserverdisconnected',this.drop);await this.driver.disconnect();}
}
export class UsbB1 {
 constructor(lib,nav=globalThis.navigator,stallMs=60000){this.lib=lib;this.nav=nav;this.stallMs=stallMs;this.connected=false;this.client=new lib.NiimbotSerialClient();this.client.setHeartbeatAutoStart(false);this.client.on('disconnect',()=>{this.connected=false;this.onDisconnect?.();});}
 async connect(){
  const port=await this.nav.serial.requestPort({filters:[{usbVendorId:0x3513,usbProductId:0x0002}]});
  const usb=port.getInfo();
  if(usb.usbVendorId!==0x3513||usb.usbProductId!==0x0002)throw Error('El puerto elegido no corresponde al USB de la B1.');
  try{
   await this.client.connect({authorizedPort:port});const info=this.client.getPrinterInfo();
   if(info.modelId!==4096||info.printheadWidth!==384)throw Error('La impresora debe identificarse como B1 con cabezal de 384 puntos.');
   this.connected=true;
  }catch(e){await this.client.disconnect().catch(()=>{});throw e;}
 }
 isConnected(){return this.connected&&this.client.isConnected();}
 async prepare(lote){return (await canvases(lote)).map(c=>this.lib.ImageEncoder.encodeCanvas(c,this.lib.PageColorType.SingleColor,'top'));}
 async print(images,lote,ajustes,progress){
  if(!this.isConnected())throw Error('USB desconectado.');
  const task=this.client.protocol.newPrintTask('B1',{density:ajustes.densidad,labelType:1,totalPages:lote.total});
  let ultimoAvance=Date.now(),ultimaPagina=-1,vigilante;
  const report=e=>{if(e.page>ultimaPagina){ultimaPagina=e.page;ultimoAvance=Date.now();}progress(Math.min(lote.total,e.page),`La impresora informa ${e.page} de ${lote.total} etiquetas.`);};
  this.client.on('printprogress',report);
  try{
   await task.printInit();
   for(let i=0;i<images.length;i++){
    if(!this.isConnected())throw Error('USB desconectado.');
    progress(0,`Enviando producto ${i+1} de ${images.length}…`);await task.printPage(images[i],lote.filas[i].copias);
   }
   ultimoAvance=Date.now();
   const sinAvance=new Promise((_,reject)=>{vigilante=setInterval(()=>{
    if(Date.now()-ultimoAvance>=this.stallMs)reject(Error('La B1 no confirmó más etiquetas durante 60 segundos. Comprueba el resultado físico.'));
   },Math.min(1000,this.stallMs));});
   await Promise.race([task.waitForFinished(),sinAvance]);
   if(await task.printEnd()!==true)throw Error('La B1 no confirmó el cierre del trabajo.');
  }finally{clearInterval(vigilante);this.client.protocol.cancelStatusPoll?.();this.client.off('printprogress',report);}
  // No printEnd ni reenvíos en catch: tras un timeout el resultado es incierto.
 }
 async disconnect(){this.connected=false;await this.client.disconnect();}
}
