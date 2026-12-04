import {copyFile,mkdir,readFile,writeFile} from 'node:fs/promises';
import {build} from 'esbuild';
import {fileURLToPath} from 'node:url';
const root=new URL('../',import.meta.url);
const target=new URL('src/ResellManager.Web/wwwroot/vendor/etiquetas/',root);
await mkdir(target,{recursive:true});
for(const [pkg,version] of [['niimbot-web-bluetooth','2.6.0'],['@mmote/niimbluelib','0.49.1']]){
 const dir=new URL('node_modules/'+pkg+'/',root);
 const metadata=JSON.parse(await readFile(new URL('package.json',dir),'utf8'));
 if(metadata.version!==version)throw Error('Versión inesperada: '+pkg);
 await copyFile(new URL('LICENSE',dir),new URL(pkg.startsWith('@')?'LICENSE-niimbluelib':'LICENSE-bluetooth',target));
}
// Copia exacta: conserva el protocolo y pacing de la biblioteca validada en Bluefy.
await copyFile(new URL('node_modules/niimbot-web-bluetooth/src/niimbot.js',root),new URL('bluetooth.js',target));
for(const pkg of ['async-mutex','crc-32','eventemitter3','@capacitor/core','@capacitor-community/bluetooth-le']){
 const dir=new URL('node_modules/'+pkg+'/',root);
 for(const name of ['LICENSE','LICENSE.md','LICENSE.txt']){
  try{await copyFile(new URL(name,dir),new URL('LICENSE-'+pkg.replace(/[@/]/g,'-'),target));break;}
  catch(e){if(e.code!=='ENOENT')throw e;if(name==='LICENSE.txt')throw Error('Falta licencia de '+pkg);}
 }
}
await build({stdin:{contents:'export {NiimbotSerialClient,ImageEncoder,PageColorType} from "@mmote/niimbluelib";',resolveDir:fileURLToPath(root)},
 bundle:true,format:'esm',platform:'browser',target:'es2020',minify:true,legalComments:'eof',
 outfile:fileURLToPath(new URL('usb.mjs',target))});
await writeFile(new URL('VERSIONES.txt',target),'Bluetooth: iscarelli/niimbot-web-bluetooth 2.6.0 (MIT), copia sin cambios.\nUSB: MultiMote/niimbluelib 0.49.1 (MIT), bundle navegador.\nGenerado por scripts/sync-etiquetas-vendor.mjs; versiones e integridad en package-lock.json.\n');
