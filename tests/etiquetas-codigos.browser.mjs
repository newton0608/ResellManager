// QA de migración, etiquetas físicas y scanner con datos exclusivamente sintéticos.
import assert from 'node:assert/strict';
import {spawn,execFileSync} from 'node:child_process';
import {createServer} from 'node:net';
import {mkdir,readFile,writeFile,copyFile,access} from 'node:fs/promises';
import {resolve} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
const root=fileURLToPath(new URL('../',import.meta.url));
const modulePath=process.env.SCANNER_PLAYWRIGHT_MODULE;
const {chromium}=await import(modulePath?pathToFileURL(modulePath).href:'playwright');
const {expect}=await import(modulePath?new URL('test.mjs',pathToFileURL(modulePath)).href:'playwright/test');
const artifacts=resolve(root,'.artifacts/etiquetas-copias-scanner-browser',String(Date.now()));await mkdir(artifacts,{recursive:true});
const fixtures=process.env.ETIQUETAS_QA_DIRECTORY||resolve(artifacts,'fixtures');
try{await access(resolve(fixtures,'fixture.json'));}catch{
 execFileSync('dotnet',['test','ResellManager.sln','--no-build','--filter','FullyQualifiedName~Migracion_SobreCopia|FullyQualifiedName~PdfYSvg_50x30|FullyQualifiedName~CodigoLargoAnterior','-v','quiet'],
  {cwd:root,stdio:'inherit',env:{...process.env,ETIQUETAS_QA_DIRECTORY:fixtures}});
}
const fixture=JSON.parse(await readFile(resolve(fixtures,'fixture.json'),'utf8'));
const db=resolve(artifacts,'qa.db');await copyFile(resolve(fixtures,'anterior.db'),db);
const reservado=createServer();await new Promise(r=>reservado.listen(0,'127.0.0.1',r));const port=reservado.address().port;await new Promise(r=>reservado.close(r));
const address=`http://127.0.0.1:${port}`;let app,browser,page,log='';const checks=[],errors=[];
function sql(consulta){return execFileSync('python3',['-c','import sqlite3,sys,json,pathlib; print(json.dumps(sqlite3.connect(pathlib.Path(sys.argv[1]).as_uri()+"?mode=ro",uri=True).execute(sys.argv[2]).fetchall()))',db,consulta],{encoding:'utf8'}).trim();}
async function open(path){await page.goto(address+path);await page.waitForLoadState('networkidle');
 if(/\/(?:nueva|nuevo)(?:\?|$)/.test(path))await page.waitForFunction(()=>[...document.querySelectorAll('form')].some(f=>Object.keys(f).some(k=>k.startsWith('_blazorEvents_'))));
}
async function fill(id,value){await page.locator('#'+id).fill(value);await page.locator('#'+id).blur();}
async function views(name){for(const width of [390,1440]){await page.setViewportSize({width,height:1000});assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),`${name}: overflow a ${width}`);await page.screenshot({path:resolve(artifacts,`${name}-${width}.png`),fullPage:true});}await page.setViewportSize({width:390,height:1000});}
function passed(s){checks.push(s);console.log(s);}
async function scan(file,expected){await page.getByRole('button',{name:'Escanear código de barras con la cámara'}).first().click();const d=page.locator('dialog.rm-barcode-scanner[open]');await expect(d).toBeVisible();await d.locator('[data-barcode-file]').setInputFiles(file);await expect(d.locator('[data-barcode-code]')).toHaveText(expected,{timeout:30000});await d.getByRole('button',{name:'Usar código',exact:true}).click();await expect(d).toHaveCount(0);}
async function rasterSvg(svgFile,nombre,ancho,alto){
 const data='data:image/svg+xml;base64,'+(await readFile(svgFile)).toString('base64');
 const bytes=await page.evaluate(async({data,ancho,alto})=>{const image=new Image();image.src=data;await image.decode();const c=document.createElement('canvas');c.width=Math.ceil(ancho/25.4*203);c.height=Math.ceil(alto/25.4*203);const ctx=c.getContext('2d');ctx.fillStyle='white';ctx.fillRect(0,0,c.width,c.height);ctx.drawImage(image,0,0,c.width,c.height);return c.toDataURL('image/png').split(',')[1];},{data,ancho,alto});
 const path=resolve(artifacts,nombre+'.png');await writeFile(path,Buffer.from(bytes,'base64'));return path;
}
try{
 app=spawn('dotnet',[resolve(root,'src/ResellManager.Web/bin/Debug/net10.0/ResellManager.Web.dll')],{cwd:resolve(root,'src/ResellManager.Web'),env:{...process.env,
 ASPNETCORE_ENVIRONMENT:'Development',ASPNETCORE_URLS:address,ConnectionStrings__ResellManager:`Data Source=${db}`,
 AlmacenamientoImagenesProducto__DirectorioBase:resolve(artifacts,'productos'),AlmacenamientoComprobantes__DirectorioBase:resolve(artifacts,'comprobantes'),DataProtection__KeysPath:resolve(artifacts,'keys'),
 UsuarioInicial__Correo:'etiquetas-qa@example.test',UsuarioInicial__Contrasena:'QaOnly!Etiquetas29',ProductoLookup__OpenFactsHabilitado:'false',ProductoLookup__UpcitemdbHabilitado:'false'}});
 app.stdout.on('data',d=>log+=d);app.stderr.on('data',d=>log+=d);
 for(let i=0;i<150;i++){if(app.exitCode!==null)throw Error(log);try{if((await fetch(address+'/health')).ok)break;}catch{}if(i===149)throw Error('No arrancó la aplicación: '+log);await new Promise(r=>setTimeout(r,200));}
 assert.equal(sql('SELECT Id,CodigoInterno FROM Productos ORDER BY Id'),'[[1, "PRO-000001"], [2, "PRO-000002"]]');
 assert.equal(sql('SELECT COUNT(*) FROM UnidadesInventario'),'[[2]]');assert.equal(sql('SELECT COUNT(*) FROM CodigosAnterioresProducto'),'[[2]]');
 passed('Arranque sobre copia antigua: migración automática, IDs y unidades conservados');
 browser=await chromium.launch({headless:true,channel:process.env.SCANNER_BROWSER_CHANNEL||'chromium'});
 const context=await browser.newContext({viewport:{width:390,height:1000}});page=await context.newPage();page.on('pageerror',e=>errors.push(e.message));
 await open('/login');await fill('correo','etiquetas-qa@example.test');await fill('contrasena','QaOnly!Etiquetas29');await page.getByRole('button',{name:'Entrar',exact:true}).click();await expect(page).not.toHaveURL(/\/login/);
 const largo='Producto especial de prueba con nombre largo y sin atributos adicionales';
 await open('/productos/nuevo');await fill('producto-nombre',largo);await page.locator('#producto-categoria').selectOption({label:'Etiquetas sintéticas'});await fill('producto-precio-sugerido','0');await page.getByRole('button',{name:'Guardar producto',exact:true}).click();await expect(page).toHaveURL(/\/productos\?/);
 assert.equal(sql('SELECT CodigoInterno FROM Productos WHERE Id=3'),'[["PRO-000003"]]');passed('Alta real: código corto automático y producto sin atributos con nombre largo');
 const codigoNuevoPng=await rasterSvg(resolve(fixtures,'PRO-000001.svg'),'codigo-nuevo',50,30);
 const aliasPng=await rasterSvg(resolve(fixtures,'codigo-anterior.svg'),'alias-anterior',120,40);
 const desconocidoPng=await rasterSvg(resolve(fixtures,'PRO-2147483647.svg'),'codigo-desconocido',50,30);
 await open('/productos/etiquetas');
 const agregar=page.getByRole('button',{name:'Agregar al lote',exact:true});
 const preparar=page.getByRole('button',{name:'Preparar y revisar etiquetas',exact:true});
 const copias=nombre=>page.getByRole('spinbutton',{name:'Copias de '+nombre,exact:true});
 async function buscar(termino,nombre){await fill('producto-etiqueta',termino);await page.getByRole('button',{name:new RegExp(nombre)}).click();await expect(page.locator('#producto-etiqueta-estado')).toContainText(nombre);}
 await expect(page.getByRole('button',{name:'Escanear código de barras con la cámara'})).toBeVisible();
 for(const termino of ['misa sint','PRO-000001','3574660239843',fixture.CodigoAnterior])await buscar(termino,'Camisa sintética');
 passed('Buscador existente: nombre parcial, código interno, fabricante y alias seleccionables');
 await scan(codigoNuevoPng,'PRO-000001');await expect(page.locator('#producto-etiqueta-estado')).toContainText('Camisa sintética');
 await expect(page.locator('input[id^="copias-etiqueta-"]')).toHaveCount(0);await agregar.click();
 await expect(copias('Camisa sintética')).toHaveValue('1');await copias('Camisa sintética').fill('5');
 await expect(page.getByText('Total de etiquetas: 5',{exact:true})).toBeVisible();
 for(const [file,codigo] of [[codigoNuevoPng,'PRO-000001'],[aliasPng,fixture.CodigoAnterior],[resolve(root,'tests/fixtures/barcodes/ean.jpg'),'3574660239843']]){
  await scan(file,codigo);await expect(page.getByRole('alert')).toContainText('ya fue agregado');await expect(agregar).toBeDisabled();
  await expect(copias('Camisa sintética')).toHaveValue('5');await expect(page.locator('input[id^="copias-etiqueta-"]')).toHaveCount(1);
 }
 passed('Scanner reutilizado selecciona sin agregar; lecturas repetidas no duplican filas ni incrementan copias');
 await buscar('Fragancia','Fragancia sintética');await page.getByRole('button',{name:'Escanear código de barras con la cámara'}).click();
 await page.locator('dialog.rm-barcode-scanner[open]').getByRole('button',{name:'Cancelar',exact:true}).click();
 await expect(page.locator('#producto-etiqueta-estado')).toContainText('Fragancia sintética');await expect(copias('Camisa sintética')).toHaveValue('5');
 await agregar.click();await expect(copias('Fragancia sintética')).toHaveValue('1');await copias('Fragancia sintética').fill('3');
 await buscar('nombre largo',largo);await scan(desconocidoPng,'PRO-2147483647');await expect(page.getByRole('alert')).toContainText('No hay un producto registrado');
 await expect(page.locator('#producto-etiqueta-estado')).toContainText(largo);await expect(page.getByText('Total de etiquetas: 8',{exact:true})).toBeVisible();
 await agregar.click();await expect(copias(largo)).toHaveValue('1');
 for(const valor of ['0','1.5','1001','']){
  await copias('Camisa sintética').fill(valor);await expect(preparar).toBeDisabled();await expect(page.getByText('Total de etiquetas: pendiente; revisa las copias.',{exact:true})).toBeVisible();
 }
 await copias('Camisa sintética').fill('5');await expect(preparar).toBeEnabled();await expect(page.getByText('Total de etiquetas: 9',{exact:true})).toBeVisible();
 await views('seleccion-copias');
 passed('Cancelación y código inexistente conservan selección/lote; copias editables 5/3/1 y total 9, inválidas bloqueadas');
 await page.getByRole('button',{name:'Preparar y revisar etiquetas',exact:true}).click();await expect(page.getByRole('heading',{name:'Vista previa · 3 productos'})).toBeVisible();
 await expect(page.getByRole('link',{name:'Descargar PDF',exact:true})).toBeVisible();
 await page.waitForFunction(()=>[...document.querySelectorAll('img[alt^="Vista previa de etiqueta"]')].length===3&&[...document.querySelectorAll('img[alt^="Vista previa de etiqueta"]')].every(i=>i.complete&&i.naturalWidth>0));
 await views('etiquetas-50x30');
 const link=await page.getByRole('link',{name:'Enlace a este lote',exact:true}).getAttribute('href');
 const xlsx=await context.request.get(address+await page.getByRole('link',{name:'Exportar Excel para NIIMBOT'}).getAttribute('href'));assert.equal(xlsx.status(),200);await writeFile(resolve(artifacts,'niimbot.xlsx'),await xlsx.body());
 const excel=JSON.parse(execFileSync('python3',['-c','import zipfile,xml.etree.ElementTree as E,sys,json; z=zipfile.ZipFile(sys.argv[1]); r=E.fromstring(z.read("xl/worksheets/sheet1.xml")); n={"x":"http://schemas.openxmlformats.org/spreadsheetml/2006/main"}; print(json.dumps([[("".join(t.text or "" for t in c.findall(".//x:t",n)) if c.get("t")=="inlineStr" else int(c.find("x:v",n).text)) for c in row] for row in r.findall(".//x:row",n)]))',resolve(artifacts,'niimbot.xlsx')],{encoding:'utf8'}));
 assert.deepEqual(excel[0],['Nombre','Atributos','Precio','CodigoInterno','Copias']);assert.equal(excel.length,4);assert.ok(excel.some(r=>r[0]==='Camisa sintética'&&r[2]==='Q150.00'&&r[3]==='PRO-000001'&&r[4]===5));assert.ok(excel.some(r=>r[0]===largo&&r[1]===''&&r[2]==='Consultar precio'&&r[4]===1));assert.ok(excel.some(r=>r[0]==='Fragancia sintética'&&r[4]===3));assert.ok(excel.slice(1).every(r=>Number.isInteger(r[4])));
 const pdf=await context.request.get(address+await page.getByRole('link',{name:'Descargar PDF',exact:true}).getAttribute('href'));assert.equal(pdf.status(),200);const pdfFile=resolve(artifacts,'etiquetas.pdf');await writeFile(pdfFile,await pdf.body());
 const info=execFileSync('pdfinfo',[pdfFile],{encoding:'utf8'});assert.match(info,/Pages:\s+3/);const size=info.match(/Page size:\s+([\d.]+) x ([\d.]+) pts/);assert.ok(size&&Math.abs(Number(size[1])-50*72/25.4)<0.01&&Math.abs(Number(size[2])-30*72/25.4)<0.01);
 const texto=execFileSync('pdftotext',[pdfFile,'-'],{encoding:'utf8'});assert.ok(texto.includes('Camisa'));assert.ok(texto.includes('Lavanda'));assert.ok(texto.includes('Consultar precio'));assert.ok(texto.includes('PRO-000001'));
 execFileSync('pdftoppm',['-f','1','-l','1','-r','203','-png','-singlefile',pdfFile,resolve(artifacts,'pdf-203dpi')]);
 await expect(page.getByText('Impresión física sin confirmar.',{exact:true})).toBeVisible();
 passed('Excel: encabezado en fila 1, tres productos y Copias numéricas 5/3/1; PDF 50 × 30 mm conserva tres páginas y composición validada');
 const codigoPng=resolve(artifacts,'pdf-203dpi.png');const anteriorPng=await rasterSvg(resolve(fixtures,'codigo-anterior.svg'),'codigo-anterior',120,40);
 for(const [file,codigo] of [[codigoPng,'PRO-000001'],[anteriorPng,fixture.CodigoAnterior],[resolve(root,'tests/fixtures/barcodes/ean.jpg'),'3574660239843']]){
  await open('/inventario');await scan(file,codigo);await expect(page).toHaveURL(/\/productos\/1$/);
  await open('/ventas/nueva?modo=directa');await scan(file,codigo);await fill('directa-cantidad-scanner','1');await page.getByRole('button',{name:'Agregar unidades',exact:true}).click();await expect(page.locator('.rm-sale-lot')).toHaveCount(1);
  await open('/compras/nueva');await scan(file,codigo);await expect(page.locator('#producto-compra-1-estado')).toContainText('Camisa sintética');
 }
 passed('Code 128 nuevo y antiguo, y EAN de fabricante: misma identidad en Inventario, Venta Directa y Nueva Compra');
 await open('/productos/etiquetas?lote='+fixture.LoteAnterior);await expect(page.getByRole('button',{name:'Actualizar productos del lote'})).toBeVisible();await expect(page.getByRole('link',{name:'Exportar Excel para NIIMBOT'})).toHaveCount(0);
 await page.getByRole('button',{name:'Actualizar productos del lote'}).click();await expect(page.getByRole('link',{name:'Descargar PDF',exact:true})).toBeVisible();assert.equal(sql('SELECT COUNT(*) FROM LotesEtiquetas'),'[[3]]');
 await page.getByLabel('Confirmo que las etiquetas se imprimieron físicamente',{exact:true}).check();await page.getByRole('button',{name:'Registrar impresión realizada',exact:true}).click();await expect(page.getByText(/Impresión confirmada/)).toBeVisible();
 assert.equal(sql('SELECT COUNT(*) FROM UnidadesInventario'),'[[2]]');assert.equal(sql('SELECT COUNT(*) FROM Productos'),'[[3]]');assert.equal(sql('SELECT COUNT(*) FROM Ventas'),'[[1]]');assert.deepEqual(errors,[]);
 passed('Lote antiguo consultable, regeneración explícita, confirmación manual simulada e inventario intacto');
 await writeFile(resolve(artifacts,'report.json'),JSON.stringify({browser:await browser.version(),checks,errors,liveCircuit:true,syntheticDatabase:true,hardwarePrinter:false,hardwareCamera:false,fixtureDatabase:fixtures,loteNuevo:link},null,2));console.log('Informe: '+artifacts);
}catch(e){if(page&&!page.isClosed()){await page.screenshot({path:resolve(artifacts,'failure.png'),fullPage:true}).catch(()=>{});await writeFile(resolve(artifacts,'failure.html'),await page.content());}throw e;}
finally{await browser?.close();if(app&&app.exitCode===null){app.kill();await new Promise(r=>app.once('exit',r));}await writeFile(resolve(artifacts,'app.log'),log);}
