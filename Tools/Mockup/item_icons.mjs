// The items' pictures: Docs/ui-mockups/items/<id>.png made 128 pixels a side into Assets/_Project/UI/Items, by headless Chrome,
// and each given to its item in the config. node Tools/Mockup/item_icons.mjs, after changing or adding one.
import {readFileSync,writeFileSync,existsSync,mkdirSync,mkdtempSync,rmSync,readdirSync} from 'node:fs';
import {join,dirname} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {tmpdir} from 'node:os';
import {execFileSync} from 'node:child_process';
import {randomUUID} from 'node:crypto';
const root=join(dirname(fileURLToPath(import.meta.url)),'../..'),from=join(root,'Docs/ui-mockups/items'),out=join(root,'Assets/_Project/UI/Items');
const config=join(root,'Assets/_Project/Configs/CardBattle/CardBattleConfig.asset'),Side=128;
const ids=readdirSync(from).filter(f=>f.endsWith('.png')).map(f=>f.slice(0,-4));
// Pictures in the page itself, so that it is not read before they are in.
const page=`<!doctype html><meta charset="utf-8"><body>${ids.map(id=>`<img id="${id}" src="data:image/png;base64,${readFileSync(join(from,id+'.png'),'base64')}">`).join('')}<script>onload=()=>{const got={};
  for(const i of document.images){
    const c=document.createElement('canvas');c.width=c.height=${Side};const g=c.getContext('2d');
    g.imageSmoothingQuality='high';g.drawImage(i,0,0,${Side},${Side});got[i.id]=c.toDataURL('image/png')}
  document.body.textContent=JSON.stringify(got)}</script>`;
const temp=mkdtempSync(join(tmpdir(),'items-'));
writeFileSync(join(temp,'a.html'),page);
const chrome=process.env.CHROME||'C:/Program Files/Google/Chrome/Application/chrome.exe';
let dom;
try{dom=execFileSync(chrome,['--headless=new',`--user-data-dir=${join(temp,'c')}`,'--virtual-time-budget=30000','--dump-dom',pathToFileURL(join(temp,'a.html')).href],{encoding:'utf8',timeout:90000,maxBuffer:1<<28,stdio:['ignore','pipe','ignore']})}
finally{rmSync(temp,{recursive:true,force:true,maxRetries:5})}
const text=dom.match(/<body>([\s\S]*)<\/body>/)[1];
if(!text.startsWith('{'))throw new Error(text.slice(0,600));
mkdirSync(out,{recursive:true});
const id32=()=>randomUUID().replaceAll('-','');
// Imported as the chapters' stamps are, but a sprite (what an item holds) and compressed: these are paintings.
const meta=()=>readFileSync(join(root,'Assets/_Project/UI/Icons/chapter-moon.png.meta'),'utf8').replace(/guid: \w+/,'guid: '+id32())
  .replace('spriteMode: 0','spriteMode: 1').replace('textureType: 0','textureType: 8').replaceAll('textureCompression: 0','textureCompression: 1')
  .replace(/spriteID:.*/,'spriteID: '+id32());
let asset=readFileSync(config,'utf8');
for(const [id,url] of Object.entries(JSON.parse(text))){
  const file=join(out,id+'.png');
  writeFileSync(file,Buffer.from(url.split(',')[1],'base64'));
  if(!existsSync(file+'.meta'))writeFileSync(file+'.meta',meta());
  const guid=readFileSync(file+'.meta','utf8').match(/guid: (\w+)/)[1];
  const line=new RegExp(`(\\n  - id: ${id}\\r?\\n    displayName: [^\\n]*\\n    icon: )\\{[^}]*\\}`,'g');
  const found=asset.match(line)?.length??0;
  if(found!==1){console.log(`${id}: ${found} items of that id in the config, not joined`);continue}
  asset=asset.replace(line,`$1{fileID: 21300000, guid: ${guid}, type: 3}`);
}
writeFileSync(config,asset);
const items=asset.slice(asset.indexOf('\n  items:'),asset.indexOf('\n  energyMax:'));
console.log(`${ids.length} pictures; items without one:`,[...items.matchAll(/- id: (\w+)\r?\n[^\n]*\n    icon: \{fileID: 0\}/g)].map(m=>m[1]).join(' ')||'none');
