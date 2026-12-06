// QA de integración: DB sintética y ambos transportes sustituidos. Nunca abre hardware.
import assert from 'node:assert/strict';
import {spawn,execFileSync} from 'node:child_process';
import {createServer} from 'node:net';
import {mkdir,readFile,writeFile,copyFile} from 'node:fs/promises';
import {resolve} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
const root=fileURLToPath(new URL('../',import.meta.url));
const path=process.env.SCANNER_PLAYWRIGHT_MODULE;
const {chromium}=await import(path?pathToFileURL(path).href:'playwright');
const {expect}=await import(path?new URL('test.mjs',pathToFileURL(path)).href:'playwright/test');
const artifacts=resolve(root,'.artifacts/etiquetas-b1',String(Date.now()));await mkdir(artifacts,{recursive:true});
const fixtures=resolve(artifacts,'fixtures');
execFileSync('dotnet',['test','ResellManager.sln','--no-build','--filter','FullyQualifiedName~Migracion_SobreCopia','-v','quiet'],{cwd:root,stdio:'inherit',env:{...process.env,ETIQUETAS_QA_DIRECTORY:fixtures}});
const db=resolve(artifacts,'qa.db');await copyFile(resolve(fixtures,'anterior.db'),db);
const portServer=createServer();await new Promise(r=>portServer.listen(0,'127.0.0.1',r));const port=portServer.address().port;await new Promise(r=>portServer.close(r));
const base=`http://127.0.0.1:${port}`;let app,browser,log='';const checks=[],errors=[];
const btMock=`globalThis.Niimbot={identify:async()=>{await navigator.bluetooth.requestDevice();return {modelId:4096,dpi:203};},disconnect:async()=>{},getStatus:async()=>({}),printImage:async(url,o)=>{window.__prints.push({transport:'bluetooth',copies:o.copies,density:o.density,width:o.size.w_px,height:o.size.h_px});o.onProgress('sending');await new Promise(r=>setTimeout(r,80));if(window.__fail&&window.__prints.length%2===0)throw Error('Desconexión simulada después del envío');}};`;
const usbMock=`export const PageColorType={SingleColor:0};export const ImageEncoder={encodeCanvas:c=>({cols:c.width,rows:c.height})};export class NiimbotSerialClient{connected=false;setHeartbeatAutoStart(){}on(){}off(){}async connect(){this.connected=true;}async disconnect(){this.connected=false;}isConnected(){return this.connected;}getPrinterInfo(){return {modelId:4096,printheadWidth:384};}protocol={newPrintTask:(name,o)=>({printInit:async()=>window.__usbTotal=o.totalPages,printPage:async(image,copies)=>window.__prints.push({transport:'usb',copies,width:image.cols,height:image.rows,density:o.density}),waitForFinished:async()=>{},printEnd:async()=>true})};}`;
function passed(s){checks.push(s);console.log(s);}
async function context(mode){
 const ctx=await browser.newContext({viewport:{width:390,height:1000}});
 await ctx.addInitScript(mode=>{
  window.__prints=[];window.__fail=false;
  Object.defineProperty(navigator,'bluetooth',{value:mode==='none'?undefined:{requestDevice:async()=>{if(!navigator.userActivation.isActive)throw Error('Se perdió el gesto del usuario');return {};},addEventListener(){},removeEventListener(){}}});
  Object.defineProperty(navigator,'serial',{value:mode==='usb'?{requestPort:async()=>{if(!navigator.userActivation.isActive)throw Error('Se perdió el gesto del usuario');return {getInfo:()=>({usbVendorId:0x3513,usbProductId:2})};}}:undefined});
  if(mode==='none')Object.defineProperty(navigator,'userAgent',{value:'iPhone Safari'});
 },mode);
 // La sustitución se limita a este contexto de pruebas y a los dos assets del módulo.
 await ctx.route('**/vendor/etiquetas/bluetooth.js',r=>r.fulfill({contentType:'text/javascript',body:btMock}));
 await ctx.route('**/vendor/etiquetas/usb.mjs',r=>r.fulfill({contentType:'text/javascript',body:usbMock}));
 const page=await ctx.newPage();page.on('pageerror',e=>errors.push(e.message));
 await page.goto(base+'/login');await page.locator('#correo').fill('etiquetas-b1@example.test');await page.locator('#contrasena').fill('QaOnly!EtiquetasB1');await page.getByRole('button',{name:'Entrar',exact:true}).click();await expect(page).not.toHaveURL(/\/login/);
 return {ctx,page};
}
async function preparar(page,existencias=false){
 await page.goto(base+'/productos/etiquetas');
 await page.waitForLoadState('networkidle');
 await page.waitForFunction(()=>Object.keys(document.querySelector('#producto-etiqueta')).some(k=>k.startsWith('_blazorEvents_')));
 for(const [term,copies] of [['Camisa','2'],['Fragancia','3']]){
  await page.locator('#producto-etiqueta').fill(term);
  const choice=page.getByRole('button',{name:new RegExp(term)}).first();
  await choice.waitFor();await choice.click();await page.getByRole('button',{name:'Agregar al lote',exact:true}).click();
  await page.getByLabel(new RegExp('Copias de '+term)).fill(copies);await page.getByLabel(new RegExp('Copias de '+term)).blur();
 }
 if(existencias){
  await page.getByRole('button',{name:'Usar existencias disponibles del lote',exact:true}).click();
  await expect(page.getByLabel('Copias de Camisa sintética',{exact:true})).toHaveValue('1');
  await expect(page.getByLabel('Copias de Fragancia sintética',{exact:true})).toHaveValue('0');
  await expect(page.getByRole('button',{name:'Preparar y revisar etiquetas',exact:true})).toBeDisabled();
  await expect(page.getByRole('alert')).toContainText('sin existencias');
  for(const [name,copies] of [['Camisa sintética','2'],['Fragancia sintética','3']])await page.getByLabel('Copias de '+name,{exact:true}).fill(copies);
  passed('Existencias libres en UI: disponible 1, agotado 0 bloquea; permite ajuste manual');
 }
 await page.getByRole('button',{name:'Impresión directa',exact:true}).click();
 await expect(page.getByRole('dialog')).toBeVisible();await expect(page.locator('[data-total]')).toContainText('5 etiquetas');
 await expect(page.locator('[data-preview] img')).toHaveCount(2);
 assert.deepEqual(await page.locator('[data-preview] img').first().evaluate(i=>[i.naturalWidth,i.naturalHeight]),[384,240]);
 return (await page.locator('a[href^="/productos/etiquetas?lote="]').getAttribute('href')).split('lote=')[1];
}
async function pantallaLimpia(page){
 await expect(page.getByRole('dialog')).toHaveCount(0);
 await expect(page.locator('[data-b1-root]')).toHaveCount(0);
 await expect(page.locator('a[href^="/productos/etiquetas?lote="]')).toHaveCount(0);
 await expect(page.locator('input[id^="copias-etiqueta-"]')).toHaveCount(0);
 await expect(page.locator('#producto-etiqueta')).toHaveValue('');
 await expect(page.getByText('Total de etiquetas: 0',{exact:true})).toBeVisible();
 await expect(page.getByRole('button',{name:'Impresión directa',exact:true})).toBeDisabled();
 await expect(page.getByRole('button',{name:'Preparar y revisar etiquetas',exact:true})).toBeDisabled();
}
try{
 app=spawn('dotnet',[resolve(root,'src/ResellManager.Web/bin/Debug/net10.0/ResellManager.Web.dll')],{cwd:resolve(root,'src/ResellManager.Web'),env:{...process.env,ASPNETCORE_ENVIRONMENT:'Development',ASPNETCORE_URLS:base,
  ConnectionStrings__ResellManager:`Data Source=${db}`,DataProtection__KeysPath:resolve(artifacts,'keys'),AlmacenamientoImagenesProducto__DirectorioBase:resolve(artifacts,'imagenes'),AlmacenamientoComprobantes__DirectorioBase:resolve(artifacts,'comprobantes'),UsuarioInicial__Correo:'etiquetas-b1@example.test',UsuarioInicial__Contrasena:'QaOnly!EtiquetasB1',ProductoLookup__OpenFactsHabilitado:'false',ProductoLookup__UpcitemdbHabilitado:'false'}});
 app.stdout.on('data',d=>log+=d);app.stderr.on('data',d=>log+=d);
 for(let i=0;i<150;i++){if(app.exitCode!==null)throw Error(log);try{if((await fetch(base+'/health')).ok)break;}catch{}await new Promise(r=>setTimeout(r,200));if(i===149)throw Error(log);}
 browser=await chromium.launch({headless:true,channel:process.env.SCANNER_BROWSER_CHANNEL||'chromium'});
 const {ctx,page}=await context('bt');const id=await preparar(page,true);
 await page.locator('[data-bt]').click();await expect(page.locator('[data-status]')).toHaveAttribute('data-estado','conectada');
 await expect(page.locator('[data-connection]')).toContainText('conectada por Bluetooth');
 await expect(page.locator('[data-print]')).toBeDisabled();await page.locator('[data-confirm]').check();
 await page.getByText('Ajustes técnicos',{exact:true}).click();
 await page.locator('[data-density]').selectOption('4');await expect(page.locator('[data-print]')).toBeDisabled();
 await page.locator('[data-review]').click();await expect(page.locator('[data-total]')).toContainText('5 etiquetas');await page.locator('[data-confirm]').check();
 await page.locator('[data-dismiss]').click();await expect(page.getByRole('dialog')).toHaveCount(0);
 await expect(page.getByLabel('Copias de Camisa sintética',{exact:true})).toHaveValue('2');
 await expect(page.getByLabel('Copias de Fragancia sintética',{exact:true})).toHaveValue('3');
 await expect(page.getByRole('button',{name:'Impresión directa',exact:true})).toBeFocused();
 await page.getByRole('button',{name:'Impresión directa',exact:true}).click();
 await expect(page.locator('[data-connection]')).toContainText('conectada por Bluetooth');
 await expect(page.locator('[data-confirm]')).toBeChecked();await expect(page.locator('[data-density]')).toHaveValue('4');
 await expect(page.locator('[data-print]')).toBeEnabled();
 await page.keyboard.press('Escape');await expect(page.getByRole('dialog')).toHaveCount(0);
 await page.getByRole('button',{name:'Impresión directa',exact:true}).click();
 passed('Diálogo: cierre y Escape conservan selección, cantidades, conexión, revisión y ajustes; foco devuelto al botón');
 for(const width of [390,1440]){
  await page.setViewportSize({width,height:1000});
  const ruta='**/etiquetas/*/b1/directa?*';
  await page.route(ruta,r=>r.fulfill({status:422,contentType:'application/json',body:JSON.stringify({error:'Perfil sintético rechazado'})}));
  await page.locator('[data-review]').click();await expect(page.locator('[data-status]')).toContainText('Perfil sintético rechazado');
  await expect(page.locator('[data-total]')).toContainText('Revisión fallida');await expect(page.locator('[data-progress]')).toBeHidden();
  await expect(page.locator('[data-preview] img')).toHaveCount(0);await expect(page.locator('[data-print]')).toBeDisabled();
  await expect(page.locator('[data-confirm]')).not.toBeChecked();await expect(page.locator('[data-review]')).toBeEnabled();
  await expect(page.locator('[data-connection]')).toContainText('conectada por Bluetooth');
  await page.locator('[data-dismiss]').click();await expect(page.getByLabel('Copias de Camisa sintética',{exact:true})).toHaveValue('2');
  await expect(page.getByLabel('Copias de Fragancia sintética',{exact:true})).toHaveValue('3');
  assert.equal(await page.evaluate(()=>window.__prints.length),0);
  await page.unroute(ruta);await page.getByRole('button',{name:'Impresión directa',exact:true}).click();
  await expect(page.locator('[data-total]')).toContainText('5 etiquetas');await expect(page.locator('[data-progress]')).toBeHidden();
  await expect(page.locator('[data-print]')).toBeDisabled();await page.locator('[data-confirm]').check();
  await expect(page.locator('[data-print]')).toBeEnabled();
 }
 passed('Revisión fallida en móvil/escritorio: finaliza progreso, conserva selección/conexión, reintenta y exige confirmar de nuevo sin enviar');
 for(const width of [320,390,1440]){await page.setViewportSize({width,height:1000});assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
  assert.ok(await page.locator('dialog[open]').evaluate(d=>d.scrollWidth<=d.clientWidth&&d.getBoundingClientRect().width<=innerWidth&&d.getBoundingClientRect().height<=innerHeight));await page.screenshot({path:resolve(artifacts,'vista-'+width+'.png'),fullPage:true});}
 const token=await page.locator('section:has([data-b1-root]) input[name="__RequestVerificationToken"]').inputValue();
 const preferencias=await page.evaluate(()=>localStorage.getItem('resellmanager.etiquetas.b1.v1'));
 await page.locator('[data-print]').click();await pantallaLimpia(page);
 assert.deepEqual(await page.evaluate(()=>window.__prints.map(x=>x.copies)),[2,3]);assert.equal(await page.evaluate(()=>window.__prints[0].density),4);
 assert.equal(await page.evaluate(()=>localStorage.getItem('resellmanager.etiquetas.b1.v1')),preferencias);
 passed('Bluetooth simulado: registro exitoso cierra diálogo y limpia lote, selección, copias y vista previa; conserva preferencias');
 assert.equal((await ctx.request.post(base+`/etiquetas/${id}/b1/intento`,{data:{densidad:3,x:0,y:0}})).status(),400);
 assert.equal((await ctx.request.post(base+`/etiquetas/${id}/b1/intento`,{headers:{RequestVerificationToken:token},data:{densidad:3,x:0,y:0}})).status(),409);
 await page.goto(base+'/productos/etiquetas?lote='+id);await expect(page.getByText(/Impresión confirmada/)).toBeVisible();await page.getByRole('button',{name:'Impresión directa',exact:true}).click();
 await expect(page.locator('[data-density]')).toHaveValue('4');await expect(page.locator('[data-confirm]')).not.toBeChecked();
 await expect(page.locator('[data-status]')).toContainText('ya tiene un intento');await expect(page.locator('[data-print]')).toBeDisabled();
 passed('Preferencias del dispositivo restauradas tras recarga; confirmación de revisión no persiste');
 passed('Servidor: anti-CSRF, intento persistente tras recarga y exclusión de otros envíos');
 await preparar(page);await page.evaluate(()=>{window.__prints=[];window.__fail=true;});await page.locator('[data-bt]').click();await expect(page.locator('[data-status]')).toHaveAttribute('data-estado','conectada');await page.locator('[data-confirm]').check();await page.locator('[data-print]').click();await expect(page.locator('[data-status]')).toHaveAttribute('data-estado','incierto');await expect(page.locator('[data-print]')).toBeDisabled();assert.equal(await page.evaluate(()=>window.__prints.length),2);
 await expect(page.getByRole('dialog')).toBeVisible();await expect(page.locator('[data-preview] img')).toHaveCount(2);
 await page.locator('[data-dismiss]').click();await expect(page.getByText('Total de etiquetas: 5',{exact:true})).toBeVisible();
 await expect(page.getByLabel('Copias de Camisa sintética',{exact:true})).toHaveValue('2');
 await expect(page.getByLabel('Copias de Fragancia sintética',{exact:true})).toHaveValue('3');
 await page.getByRole('button',{name:'Impresión directa',exact:true}).click();await expect(page.locator('[data-print]')).toBeDisabled();
 passed('Desconexión simulada a mitad de lote: resultado incierto, sin reintento');
 const desktop=await context('usb');await desktop.page.setViewportSize({width:1440,height:1000});await preparar(desktop.page);await desktop.page.locator('[data-usb]').click();await expect(desktop.page.locator('[data-status]')).toHaveAttribute('data-estado','conectada');await desktop.page.locator('[data-confirm]').check();await desktop.page.locator('[data-print]').click();await pantallaLimpia(desktop.page);assert.equal(await desktop.page.evaluate(()=>window.__usbTotal),5);assert.deepEqual(await desktop.page.evaluate(()=>window.__prints.map(x=>x.copies)),[2,3]);
 passed('USB simulado: selector local, B1 384 puntos y cantidades por producto');
 for(const width of [390,1440]){
  await desktop.page.setViewportSize({width,height:1000});const manual=await preparar(desktop.page);
  await desktop.page.locator('[data-dismiss]').click();
  await desktop.page.getByRole('checkbox',{name:'Confirmo que las etiquetas se imprimieron físicamente',exact:true}).check();
  await desktop.page.getByRole('button',{name:'Registrar impresión realizada',exact:true}).click();await pantallaLimpia(desktop.page);
  assert.equal(await desktop.page.evaluate(()=>window.__prints.length),2);
  await desktop.page.goto(base+'/productos/etiquetas?lote='+manual);await expect(desktop.page.getByText(/Impresión confirmada/)).toBeVisible();
 }
 passed('Registro manual en móvil/escritorio: limpia solo tras éxito, conserva historial y no envía a la impresora');
 const ios=await context('none');await preparar(ios.page);await expect(ios.page.locator('[data-compat]')).toContainText('Bluefy');await expect(ios.page.locator('[data-bt]')).toBeDisabled();await expect(ios.page.locator('[data-usb]')).toBeDisabled();
 passed('Safari iOS simulado: instrucciones Bluefy y conexión no compatible deshabilitada');
 // Cargar los bundles reales tampoco debe abrir selectores ni usar hardware.
 const exports=await ios.page.evaluate(async()=>{
  const lib=await import('/vendor/etiquetas/usb.mjs?qa-real-load=1');
  await import('/vendor/etiquetas/bluetooth.js?qa-real-load=1');
  return [typeof lib.NiimbotSerialClient,typeof lib.ImageEncoder.encodeCanvas,typeof Niimbot.identify,typeof Niimbot.printImage];
 });
 assert.deepEqual(exports,['function','function','function','function']);
 passed('Assets reales locales: importación de ambos SDK sin abrir hardware');
 assert.deepEqual(errors,[]);await writeFile(resolve(artifacts,'resultado.json'),JSON.stringify({checks,errors,impresionesFisicas:0},null,2));console.log('Artefactos: '+artifacts);
}finally{await browser?.close();app?.kill();await writeFile(resolve(artifacts,'app.log'),log);}
