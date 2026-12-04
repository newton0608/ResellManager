// Circuito Blazor real, cuentas y SQLite exclusivamente sintéticos en .artifacts.
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import { createServer } from 'node:net';
import { mkdir, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
const modulePath=process.env.SCANNER_PLAYWRIGHT_MODULE;
const {chromium}=await import(modulePath?pathToFileURL(modulePath).href:'playwright');
const {expect}=await import(modulePath?new URL('test.mjs',pathToFileURL(modulePath)).href:'playwright/test');
const root=fileURLToPath(new URL('../',import.meta.url));
const artifacts=resolve(root,'.artifacts/finanzas-productos',String(Date.now()));await mkdir(artifacts,{recursive:true});
const reservation=createServer();await new Promise((r,reject)=>{reservation.once('error',reject);reservation.listen(0,'127.0.0.1',r);});const port=reservation.address().port;await new Promise(r=>reservation.close(r));
const address=`http://127.0.0.1:${port}`,db=resolve(artifacts,'qa.db');
let app,browser,page,log='';const checks=[],errors=[];
async function start(admin){
 app=spawn('dotnet',[resolve(root,'src/ResellManager.Web/bin/Debug/net10.0/ResellManager.Web.dll')],{
  cwd:resolve(root,'src/ResellManager.Web'),env:{...Object.fromEntries(Object.entries(process.env).filter(([k])=>!k.startsWith('SeguridadOperaciones__'))),ASPNETCORE_ENVIRONMENT:'Development',ASPNETCORE_URLS:address,
   ConnectionStrings__ResellManager:`Data Source=${db}`,AlmacenamientoImagenesProducto__DirectorioBase:resolve(artifacts,'productos'),
   AlmacenamientoComprobantes__DirectorioBase:resolve(artifacts,'comprobantes'),DataProtection__KeysPath:resolve(artifacts,'keys'),
   UsuarioInicial__Correo:'finanzas-qa@example.test',UsuarioInicial__Contrasena:'QaOnly!Finanzas22',
   ...(admin?{SeguridadOperaciones__AdministradoresIds__0:admin}:{}),ProductoLookup__OpenFactsHabilitado:'false',ProductoLookup__UpcitemdbHabilitado:'false'}});
 app.stdout.on('data',d=>log+=d);app.stderr.on('data',d=>log+=d);
 for(let i=0;i<150;i++){if(app.exitCode!==null)throw Error(log);try{if((await fetch(address+'/health')).ok)return;}catch{}await new Promise(r=>setTimeout(r,200));}throw Error('No arrancó: '+log);
}
async function stop(){if(app&&app.exitCode===null){app.kill();await new Promise(r=>app.once('exit',r));}}
async function open(path){await page.goto(address+path);await page.waitForLoadState('networkidle');}
async function fill(id,value){await page.locator('#'+id).fill(value);await page.locator('#'+id).blur();}
async function field(label,value,scope=page){await scope.getByLabel(label,{exact:true}).fill(value);await scope.getByLabel(label,{exact:true}).blur();}
async function views(name){
 for(const width of [320,390,1440]){
  await page.setViewportSize({width,height:1000});assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),`${name}: overflow ${width}`);
  if(name.startsWith('reversion-')&&await page.locator('dialog[open]').count())assert.ok(await page.locator('dialog[open]').evaluate(e=>{
   const r=e.getBoundingClientRect();return r.left>=0&&r.right<=innerWidth&&r.top>=0&&r.bottom<=innerHeight&&e.scrollWidth<=e.clientWidth;
  }),`${name}: límites del diálogo ${width}`);
  await page.screenshot({path:resolve(artifacts,`${name}-${width}.png`),fullPage:true});
 }
 await page.setViewportSize({width:390,height:1000});
}
async function aperturaViews(name){
 for(const width of [320,390,1440]){
  await page.setViewportSize({width,height:1000});
  assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),`${name}: overflow ${width}`);
  const outside=await page.locator('.apertura-cartera').evaluate(root=>Array.from(root.querySelectorAll('section,label,details,pre,input,button,a,nav,li,p')).filter(el=>{
   const r=el.getBoundingClientRect();return r.width>0&&(r.left<0||r.right>innerWidth+1);
  }).map(el=>el.outerHTML.slice(0,250)));
  assert.deepEqual(outside,[],`${name}: controles fuera del viewport ${width}`);
  assert.ok(await page.locator('.apertura-cartera').evaluate(el=>!['hidden','clip'].includes(getComputedStyle(el).overflowX)));
  await page.screenshot({path:resolve(artifacts,`${name}-${width}.png`),fullPage:true});
 }
 await page.setViewportSize({width:390,height:1000});
}
async function aperturaQa(){
 await open('/clientes/apertura');
 const add=page.getByRole('button',{name:'Agregar a vista previa',exact:true});
 const picker=page.locator('#apertura-cliente');
 await expect(add).toBeDisabled();
 await page.getByText('Plantilla CSV',{exact:true}).click();await aperturaViews('apertura-plantilla');
 await picker.fill('Ana QA');
 const result=page.getByRole('button',{name:/Ana QA.*55551234/});await expect(result).toBeVisible();
 await aperturaViews('apertura-busqueda');
 await picker.press('Tab');await expect(result).toBeFocused();await page.keyboard.press('Enter');
 await expect(page.locator('#apertura-cliente-estado')).toContainText('Seleccionado: Ana QA');
 await expect(page.getByLabel('Nombre',{exact:true})).toHaveCount(0);
 await field('Deuda Q','1250');await field('Observación','ObservacionSintetica'.repeat(26));
 await page.getByRole('button',{name:'Limpiar selección',exact:true}).click();await expect(add).toBeDisabled();
 await expect(page.getByLabel('Deuda Q',{exact:true})).toHaveValue('1250');
 await picker.fill('55551234');await expect(result).toBeVisible();await result.click();
 // Editar la búsqueda invalida la selección anterior; Escape cierra resultados.
 await picker.fill('Ana');await expect(add).toBeDisabled();await expect(result).toBeVisible();
 await picker.press('Escape');await expect(result).toHaveCount(0);
 await picker.fill('Ana QA');await result.click();await aperturaViews('apertura-seleccion');
 await add.click();await expect(page.getByText('Total de cartera: Q 1,250.00')).toBeVisible();
 await expect(picker).toHaveValue('');await expect(add).toBeDisabled();
 await page.getByRole('radio',{name:'Cliente nuevo',exact:true}).check();
 const nombre='ClienteNuevoSintetico'.repeat(5).slice(0,100),apellido='ApellidoSintetico'.repeat(6).slice(0,100);
 await field('Nombre',nombre);await field('Apellido',apellido);await field('Teléfono obligatorio','55550004');await field('Deuda Q','25');
 await aperturaViews('apertura-cliente-nuevo');await add.click();await expect(page.getByText('Total de cartera: Q 1,275.00')).toBeVisible();
 await open('/clientes/apertura');await expect(page.locator('.apertura-cartera li')).toHaveCount(2);
 await expect(page.getByText(nombre+' '+apellido,{exact:false})).toBeVisible();
 await field('Deuda Q','99');await picker.fill('Ana QA');await result.click();
 await page.getByRole('button',{name:'Limpiar captura',exact:true}).click();
 await expect(picker).toHaveValue('');await expect(page.getByLabel('Deuda Q',{exact:true})).toHaveValue('0');
 await expect(page.locator('.apertura-cartera li')).toHaveCount(2);await expect(page.getByText('Total de cartera: Q 1,275.00')).toBeVisible();
 await page.locator('.apertura-cartera li').filter({hasText:nombre}).getByRole('button',{name:'Quitar fila',exact:true}).click();
 await expect(page.locator('.apertura-cartera li')).toHaveCount(1);await expect(page.getByText('Total de cartera: Q 1,250.00')).toBeVisible();
 // Reemplazo CSV con más de una página, textos largos y archivo de nombre largo.
 const csvFile=page.getByLabel('Cargar CSV',{exact:true});
 const csv=['clienteId,telefono,nombre,apellido,deuda,observacion','1,55551234,Ana QA,,1250.00,Existente',`,55550004,${nombre},${apellido},25.00,Nuevo`,
  ...Array.from({length:49},(_,i)=>`,${55560000+i},${'NombreLargo'.repeat(9)},,0.00,${'TextoLargo'.repeat(50)}`)].join('\n');
 await csvFile.setInputFiles({name:'cartera-sintetica-'+ 'nombre-largo-'.repeat(12)+'.csv',mimeType:'text/csv',buffer:Buffer.from(csv)});
 await expect(page.locator('.apertura-cartera li')).toHaveCount(50);await aperturaViews('apertura-csv-pagina-1');
 await page.getByRole('button',{name:'Filas siguientes',exact:true}).click();await expect(page.locator('.apertura-cartera li')).toHaveCount(1);await aperturaViews('apertura-csv-pagina-2');
 await page.getByRole('button',{name:'Filas anteriores',exact:true}).click();
 await expect(page.locator('.apertura-cartera li')).toHaveCount(50);
 // CSV inválido conserva el borrador persistido y presenta el error sin desbordar.
 await csvFile.setInputFiles({name:'invalido.csv',mimeType:'text/csv',buffer:Buffer.from('encabezado-invalido')});
 await expect(page.getByRole('alert')).toContainText('Usa la plantilla CSV');await aperturaViews('apertura-error-csv');
 await open('/clientes/apertura');await expect(page.getByText('Total de cartera: Q 1,275.00')).toBeVisible();
 passed('Apertura: nombre/teléfono y teclado, selección real sin ID, nuevo manual, reset, borrador/CSV y paginación sin overflow a 320/390/1440 px');
 return {nombre,apellido};
}
function passed(name){checks.push(name);console.log(name);}
async function scan(cantidad){
 await page.getByRole('button',{name:'Escanear código de barras con la cámara'}).first().click();
 const dialog=page.locator('dialog.rm-barcode-scanner[open]');await expect(dialog).toBeVisible();
 await dialog.locator('[data-barcode-file]').setInputFiles(resolve(root,'tests/fixtures/barcodes/ean.jpg'));
 await expect(dialog.locator('[data-barcode-code]')).toHaveText('3574660239843',{timeout:30000});await dialog.getByRole('button',{name:'Usar código',exact:true}).click();
 await fill('directa-cantidad-scanner',String(cantidad));await page.getByRole('button',{name:'Agregar unidades',exact:true}).click();
}
try{
 await start();
 // Solo lee el ID de la cuenta creada en esta DB de QA; no modifica Identity mediante SQL.
 const admin=execFileSync('python3',['-c','import sqlite3,sys; print(sqlite3.connect(sys.argv[1]).execute("SELECT Id FROM AspNetUsers").fetchone()[0])',db],{encoding:'utf8'}).trim();
 browser=await chromium.launch({headless:true,channel:process.env.SCANNER_BROWSER_CHANNEL||'chromium'});
 const context=await browser.newContext({viewport:{width:390,height:1000}});page=await context.newPage();page.on('pageerror',e=>errors.push(e.message));
 await open('/login');await fill('correo','finanzas-qa@example.test');await fill('contrasena','QaOnly!Finanzas22');await page.getByRole('button',{name:'Entrar',exact:true}).click();await expect(page).not.toHaveURL(/\/login/);
 await open('/categorias/nueva');await fill('categoria-nombre','Categoría financiera QA');await page.getByRole('button',{name:'Guardar categoría',exact:true}).click();await expect(page).toHaveURL(/\/categorias\?/);
 await open('/proveedores/nuevo');await fill('proveedor-nombre','Proveedor financiero QA');await page.getByRole('button',{name:'Guardar proveedor',exact:true}).click();await expect(page).toHaveURL(/\/proveedores(?:\?|$)/);
 await open('/clientes/nuevo');await fill('cliente-nombres','Ana QA');await fill('cliente-telefono','55551234');await page.getByRole('button',{name:'Guardar cliente',exact:true}).click();await expect(page).toHaveURL(/\/clientes\?/);
 const png=await page.evaluate(()=>{const c=document.createElement('canvas');c.width=300;c.height=400;const x=c.getContext('2d');x.fillStyle='#4e6476';x.fillRect(0,0,300,400);return c.toDataURL('image/png').split(',')[1];});
 await open('/productos/nuevo');await fill('producto-nombre','Producto financiero QA');await fill('producto-codigo-barras','3574660239843');await fill('producto-precio-sugerido','0');await page.locator('#producto-categoria').selectOption({label:'Categoría financiera QA'});
 await page.locator('#producto-imagen').setInputFiles({name:'producto.png',mimeType:'image/png',buffer:Buffer.from(png,'base64')});await page.getByText('1 de 8 fotografías preparadas',{exact:true}).waitFor();await page.getByRole('button',{name:'Guardar producto',exact:true}).click();await expect(page).toHaveURL(/\/productos\?/);
 await page.getByLabel('Sin precio asignado',{exact:true}).check();await page.getByRole('button',{name:'Buscar',exact:true}).click();
 await page.getByRole('button',{name:'Asignar precio',exact:true}).click();await expect(page.locator('dialog[open] img')).toBeVisible();await field('Precio de venta Q','100',page.locator('dialog[open]'));
 await views('precio-movil');await page.getByRole('button',{name:'Guardar precio',exact:true}).click();await expect(page.locator('dialog[open]')).toHaveCount(0);await expect(page.getByRole('button',{name:'Asignar precio',exact:true})).toHaveCount(0);await expect(page.getByLabel('Sin precio asignado',{exact:true})).toBeChecked();passed('Filtro backend y diálogo de precio conservan contexto y retiran el producto valorado');
 await open('/compras/nueva');await page.locator('#compra-origen').selectOption('CompraLocal');await fill('compra-proveedor','Proveedor financiero QA');await page.getByRole('button',{name:'Proveedor financiero QA',exact:true}).click();
 await fill('producto-compra-1','Producto financiero QA');await page.getByRole('button',{name:/Producto financiero QA/}).click();await fill('cantidad-compra-1','5');await page.getByLabel('Costo conocido',{exact:true}).uncheck();await page.getByRole('button',{name:'Revisar compra',exact:true}).click();await page.getByRole('button',{name:'Confirmar compra',exact:true}).click();await expect(page).toHaveURL(/\/compras\/\d+/);
 const nuevoApertura=await aperturaQa();
 await page.getByLabel('He revisado la cartera completa.',{exact:false}).check();await page.getByRole('button',{name:'Confirmar apertura global',exact:true}).click();await expect(page.getByRole('heading',{name:'Apertura confirmada y cerrada'})).toBeVisible();
 await aperturaViews('apertura-confirmada');
 const clientesApertura=JSON.parse(execFileSync('python3',['-c','import sqlite3,sys,json; print(json.dumps(sqlite3.connect(sys.argv[1]).execute("SELECT Nombres,Apellidos,Telefono FROM Clientes ORDER BY Id").fetchall()))',db],{encoding:'utf8'}));
 assert.deepEqual(clientesApertura,[['Ana QA',null,'55551234'],[nuevoApertura.nombre,nuevoApertura.apellido,'55550004']]);
 for(const ext of ['xlsx','pdf']){const r=await context.request.get(address+'/informes/apertura/'+ext);assert.equal(r.status(),200);assert.ok((await r.body()).length>100);}
 passed('Apertura global con corte automático y exportaciones reales XLSX/PDF');
 await open('/movimientos?cliente=1');await expect(page.getByText('Saldo actual global: Q 1,250.00')).toBeVisible();await views('movimientos');
 const ajuste=page.locator('section').filter({has:page.getByRole('heading',{name:'Crear ajuste',exact:true})});await field('Importe con signo en Q','-50',ajuste);await field('Motivo obligatorio','Corrección sintética',ajuste);await ajuste.getByRole('button',{name:'Revisar ajuste',exact:true}).click();await ajuste.getByRole('button',{name:'Confirmar operación',exact:true}).click();await expect(page.getByText('Saldo actual global: Q 1,200.00')).toBeVisible();passed('Ajuste revisado y confirmado en backend mantiene el saldo global');
 // Diálogo independiente: cancelación, foco, motivo obligatorio y borrador intacto.
 await field('Importe con signo en Q','7',ajuste);await field('Motivo obligatorio','Borrador conservado',ajuste);
 const revertir=page.getByRole('button',{name:'Revertir ajuste',exact:true});
 await revertir.click();const dialog=page.getByRole('dialog',{name:'Revertir ajuste',exact:true});await expect(dialog).toBeVisible();
 await expect(dialog.getByRole('button',{name:'Cancelar',exact:true})).toBeFocused();
 await expect(dialog).toContainText('Importe inverso fijo: Q 50.00');
 await dialog.getByRole('button',{name:'Revisar reversión',exact:true}).click();await expect(dialog.getByRole('alert')).toHaveText('Introduce un motivo.');
 await views('reversion-motivo-error');await dialog.getByRole('button',{name:'Cancelar',exact:true}).click();
 await expect(dialog).toHaveCount(0);await expect(revertir).toBeFocused();await expect(ajuste.getByLabel('Importe con signo en Q',{exact:true})).toHaveValue('7');
 await expect(ajuste.getByLabel('Motivo obligatorio',{exact:true})).toHaveValue('Borrador conservado');
 await page.locator('form select').filter({has:page.getByRole('option',{name:'Todos',exact:true})}).selectOption('Ajuste');await page.getByRole('button',{name:'Consultar',exact:true}).click();
 await revertir.click();await field('Motivo obligatorio','Reversión sintética',dialog);await dialog.getByRole('button',{name:'Revisar reversión',exact:true}).click();
 await expect(dialog).toContainText('Saldo anterior');await expect(dialog).toContainText('1,200.00');await expect(dialog).toContainText('1,250.00');
 await views('reversion-revision');await page.keyboard.press('Escape');await expect(dialog).toHaveCount(0);
 await expect(page.getByText('Saldo actual global: Q 1,200.00')).toBeVisible();
 // La revisión queda obsoleta cuando otro circuito aplica la misma reversión.
 await revertir.click();await field('Motivo obligatorio','Reversión desde primer circuito',dialog);await dialog.getByRole('button',{name:'Revisar reversión',exact:true}).click();
 const otra=await context.newPage();await otra.goto(address+'/movimientos?cliente=1');await otra.waitForLoadState('networkidle');
 await otra.getByRole('button',{name:'Revertir ajuste',exact:true}).click();const otroDialogo=otra.getByRole('dialog',{name:'Revertir ajuste',exact:true});
 await field('Motivo obligatorio','Reversión desde segundo circuito',otroDialogo);await otroDialogo.getByRole('button',{name:'Revisar reversión',exact:true}).click();
 await otroDialogo.getByRole('button',{name:'Confirmar reversión',exact:true}).click();await expect(otroDialogo).toHaveCount(0);
 await expect(otra.getByRole('status').filter({hasText:'Reversión aplicada'})).toBeVisible();
 const principal=page;page=otra;await views('reversion-exito');page=principal;await otra.close();
 await dialog.getByRole('button',{name:'Confirmar reversión',exact:true}).click();await expect(dialog.getByRole('alert')).toContainText('ya fue revertido');
 await expect(dialog.getByLabel('Motivo obligatorio',{exact:true})).toHaveValue('Reversión desde primer circuito');await views('reversion-error-backend');
 await dialog.getByRole('button',{name:'Cancelar',exact:true}).click();await page.getByRole('button',{name:'Consultar',exact:true}).click();
 await expect(page.getByText('Saldo actual global: Q 1,250.00')).toBeVisible();await expect(page.locator('form select').filter({has:page.getByRole('option',{name:'Todos',exact:true})})).toHaveValue('Ajuste');
 await expect(page.getByRole('button',{name:'Ajuste revertido',exact:true})).toBeDisabled();
 await expect(ajuste.getByLabel('Motivo obligatorio',{exact:true})).toHaveValue('Borrador conservado');
 passed('Reversión modal 320/390/1440: cancelar/Escape, foco, motivo, revisión, éxito en segundo circuito, error backend conservado y bloqueo de segunda reversión');
 await field('Importe con signo en Q','-50');await field('Motivo obligatorio','Ajuste posterior a reversión');await page.getByRole('button',{name:'Revisar ajuste',exact:true}).click();await page.getByRole('button',{name:'Confirmar operación',exact:true}).click();await expect(page.getByText('Saldo actual global: Q 1,200.00')).toBeVisible();passed('Reversión accesible sin concesión administrativa conserva original y saldo');
 await open('/ventas/nueva?modo=directa');await expect(page.getByRole('radio',{name:'Consumidor Final (CF)',exact:true})).toBeChecked();await scan(2);await field('Nombre opcional','Comprador ocasional');
 await field('Importe aplicado Q','200');await field('Importe entregado Q','250');await page.getByRole('button',{name:'Revisar venta',exact:true}).click();await expect(page.locator('dialog[open]')).toContainText('Cambio: Q 50.00');await views('cf-revision');await page.getByRole('button',{name:'Confirmar venta',exact:true}).click();await expect(page).toHaveURL(/\/ventas\/\d+$/);await expect(page.getByRole('heading',{name:'Consumidor Final',exact:true})).toBeVisible();
 await field('Motivo de solicitud','Devolución completa sintética');await page.getByRole('button',{name:'Solicitar anulación completa',exact:true}).click();await field('Motivo de decisión','Aceptada por operador autenticado');await page.getByRole('button',{name:'Aprobar solicitud',exact:true}).click();
 await field('Importe Q','200');await page.getByLabel('Método de devolución',{exact:true}).selectOption('Transferencia');await field('Referencia o constancia','QA devolución real simulada');await page.getByRole('button',{name:'Confirmar devolución efectuada',exact:true}).click();
 const unidades=await page.getByLabel('Unidad',{exact:true}).locator('option').evaluateAll(xs=>xs.map(x=>x.value).filter(x=>x!=='0'));assert.equal(unidades.length,2);
 for(let i=0;i<unidades.length;i++){await page.getByLabel('Unidad',{exact:true}).selectOption(unidades[i]);await page.getByLabel('Apta para reventa',{exact:true}).setChecked(i===0);await field('Condición y observación',i===0?'Apta, recibida':'Dañada, no apta');await page.getByRole('button',{name:'Confirmar artículo recibido',exact:true}).click();await expect(page.getByText(`Artículos recibidos ${i+1} de 2`,{exact:false})).toBeVisible();}
 await views('cf-anulacion');await page.getByRole('button',{name:'Finalizar anulación completa',exact:true}).click();await expect(page.getByRole('heading',{name:/Completada/})).toBeVisible();passed('CF con cambio y anulación aprobada, reembolso por otro método y recepción apta/no apta');
 for(const informe of ['apertura','movimientos','cliente','ventas-cf']) for(const formato of ['xlsx','pdf']) {
  const r=await context.request.get(`${address}/informes/${informe}/${formato}?cliente=1`);assert.equal(r.status(),200);assert.match(r.headers()['cache-control'],/no-store/);
 }
 await open('/costos?unidad='+unidades[0]);await expect(page.getByRole('button',{name:'Registrar nota de corrección',exact:true})).toHaveCount(0);
 passed('Sin concesión administrativa: apertura, ajustes, anulación CF y ocho exportaciones; costos conserva su restricción');
 // La concesión se activa solamente para la regresión de costos, fuera del cambio financiero.
 await stop();await start(admin);
 await open('/costos?unidad='+unidades[0]);await field('Costo real Q','25');await field('Motivo','Costo real comprobado sintético');await page.getByLabel('Confirmo el costo real.',{exact:false}).check();await page.getByRole('button',{name:'Registrar nota de corrección',exact:true}).click();await expect(page.getByText(/Costo real comprobado sintético/)).toBeVisible();
 await page.getByRole('button',{name:'Consultar informe',exact:true}).click();await expect(page.getByText('Utilidad calculable:',{exact:false})).toBeVisible();await views('costos-informe');passed('Nota de costo e informe revisado con corte explícito');
 await open('/productos/etiquetas');await fill('producto-etiqueta','Producto financiero QA');await page.getByRole('button',{name:/Producto financiero QA/}).click();await page.getByRole('button',{name:'Agregar al lote',exact:true}).click();await expect(page.getByRole('spinbutton',{name:'Copias de Producto financiero QA',exact:true})).toHaveValue('1');await page.getByRole('button',{name:'Preparar y revisar etiquetas',exact:true}).click();await expect(page.getByRole('link',{name:'Descargar PDF',exact:true})).toBeVisible();await expect(page.getByRole('link',{name:'Exportar Excel para NIIMBOT',exact:true})).toBeVisible();await expect(page.getByText('Impresión física sin confirmar.',{exact:true})).toBeVisible();await views('etiquetas');passed('Etiquetas 50 × 30 mm con código corto, una fila por producto y confirmación física manual');
 const prod=execFileSync('python3',['-c','import sqlite3,sys; print(sqlite3.connect(sys.argv[1]).execute("SELECT Id FROM Productos").fetchone()[0])',db],{encoding:'utf8'}).trim();
 await open('/catalogo/'+prod);await expect(page.getByRole('heading',{name:'Producto financiero QA',exact:true})).toBeVisible();await views('catalogo-publico');
 // Respuestas públicas sintéticas; las pruebas HTTP .NET certifican elegibilidad real y campos.
 const opciones=[
  {productoId:9001,nombre:'Variante M',atributos:'LEGADO NO USAR',disponible:true,precioPublico:50,tieneImagenPrincipal:true,atributosEstructurados:{Talla:'M',Color:'Borgoña',Presentación:'Unidad',Tejido:'Lino'}},
  {productoId:9002,nombre:'Variante L',atributos:'LEGADO NO USAR',disponible:true,precioPublico:0,tieneImagenPrincipal:false,atributosEstructurados:{Talla:'L',Color:'Azul',Presentación:'Unidad',Tejido:'Lino'}},
  {productoId:9003,nombre:'Variante XL',atributos:'LEGADO NO USAR',disponible:false,precioPublico:75,tieneImagenPrincipal:true,atributosEstructurados:{Talla:'XL',Color:'Borgoña',Presentación:'Unidad',Tejido:'Algodón'}},
  {productoId:9004,nombre:'Variante XXL',atributos:'LEGADO NO USAR',disponible:false,precioPublico:0,tieneImagenPrincipal:false,atributosEstructurados:{Talla:'XXL',Color:'Azul',Presentación:'Unidad',Tejido:'Algodón'}}
 ];
 await context.route(/\/api\/catalogo\/productos\/900/,async route=>{
  const path=new URL(route.request().url()).pathname;const id=Number(path.split('/')[4]);const v=opciones.find(x=>x.productoId===id);
  if(path.endsWith('/imagen'))return route.fulfill({contentType:'image/png',body:Buffer.from(png,'base64')});
  if(id===9005)return route.fulfill({json:{id,nombre:'Única opción',categoriaId:1,categoria:'QA',precioPublico:10,disponible:true,tieneImagenPrincipal:false,variantes:[opciones[0]]}});
  if(!v)return route.fulfill({status:404});
  return route.fulfill({json:{id,nombre:v.nombre,categoriaId:1,categoria:'QA',precioPublico:v.precioPublico,disponible:v.disponible,tieneImagenPrincipal:v.tieneImagenPrincipal,variantes:opciones}});
 });
 for(const width of [320,390,1440]){
  await page.setViewportSize({width,height:1000});await open('/catalogo/9001');
  const selector=page.getByRole('navigation',{name:'Variantes del producto',exact:true});await expect(selector).toBeVisible();
  await expect(selector.locator('.store-variant')).toHaveCount(4);await expect(selector.locator('[aria-current="page"]')).toHaveAttribute('href','/catalogo/9001');
  await expect(selector).not.toContainText('Presentación');await expect(selector).not.toContainText('Unidad');await expect(selector).not.toContainText('LEGADO');
  for(const texto of ['Talla: M','Color: Borgoña','Tejido: Algodón','Consultar precio','Q 75.00'])await expect(selector).toContainText(texto);
  await expect(selector.locator('.store-variant img')).toHaveCount(2);await expect(selector.locator('.store-image-placeholder')).toHaveCount(2);
  await expect(selector.locator('a')).toHaveCount(2);await expect(selector.locator('[aria-disabled="true"] .store-variant-soldout')).toHaveCount(2);
  assert.ok(await selector.evaluate(e=>e.scrollWidth>e.clientWidth),'Selector permite desplazamiento horizontal');
  assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'Sin overflow '+width);
  await selector.scrollIntoViewIfNeeded();await page.screenshot({path:resolve(artifacts,`variantes-${width}.png`),fullPage:true});
  await selector.locator('a[href="/catalogo/9002"]').click();await expect(page).toHaveURL(/catalogo\/9002$/);
  await expect(page.locator('.store-variant[aria-current="page"]')).toHaveAttribute('href','/catalogo/9002');
  await open('/catalogo/9003');await expect(page.getByRole('heading',{name:'Variante XL',exact:true})).toBeVisible();
  await expect(page.locator('.store-variant[aria-current="page"]')).toHaveAttribute('aria-disabled','true');
  await expect(page.getByRole('link',{name:'Consultar por WhatsApp',exact:true})).toHaveCount(0);
  assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));await page.screenshot({path:resolve(artifacts,`variante-agotada-${width}.png`),fullPage:true});
 }
 await open('/catalogo/9004');await expect(page.getByRole('heading',{name:'Variante XXL',exact:true})).toBeVisible();
 await expect(page.locator('.store-variant[aria-current="page"] .store-image-placeholder')).toBeVisible();
 await open('/catalogo/9005');await expect(page.getByRole('heading',{name:'Única opción',exact:true})).toBeVisible();await expect(page.locator('.store-variants')).toHaveCount(0);
 passed('Variantes 320/390/1440: atributos diferentes y extras, imágenes propias, agotadas con/sin imagen, selección y URL directa, grupo sin selector');
 await open('/movimientos?cliente=1');await expect(page.getByText('Saldo actual global: Q 1,200.00')).toBeVisible();assert.deepEqual(errors,[]);
 await writeFile(resolve(artifacts,'report.json'),JSON.stringify({browser:await browser.version(),liveCircuit:true,syntheticDatabase:true,checks,errors},null,2));console.log('Informe: '+artifacts);
}catch(e){if(page&&!page.isClosed()){await page.screenshot({path:resolve(artifacts,'failure.png'),fullPage:true}).catch(()=>{});await writeFile(resolve(artifacts,'failure.html'),await page.content());}throw e;}
finally{await browser?.close();await stop();await writeFile(resolve(artifacts,'app.log'),log);}
