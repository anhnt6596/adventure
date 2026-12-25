// Draws the UI's pictures from the mockups to PNG in Assets/_Project/UI/Icons, by headless Chrome.
// node Tools/Mockup/ui_icons.mjs, after changing one of them in Docs/ui-mockups.
// Every icon stands in the same square frame: its drawing alone (no disc, no border), measured by what is really drawn, in the
// middle, its longer side the same for all. So one size in a style sheet shows every one of them right.
import {readFileSync,writeFileSync,existsSync,mkdtempSync,rmSync} from 'node:fs';
import {join,dirname} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {tmpdir} from 'node:os';
import {execFileSync} from 'node:child_process';
import {randomUUID} from 'node:crypto';
const root=join(dirname(fileURLToPath(import.meta.url)),'../..'),mockups=join(root,'Docs/ui-mockups'),out=join(root,'Assets/_Project/UI/Icons');
const svg=name=>readFileSync(join(mockups,'icons',name+'.svg'),'utf8');
const Frame=192,Drawn=168;
// In the config's order of chapters.
const chapters=['fish','moon','ridge','archipelago','limestone','mushroom','cloud','lotus','cube','crystal','fire','castle'];
const page=`<body><script>${readFileSync(join(mockups,'stage-data.js'),'utf8')};${readFileSync(join(mockups,'stage-wheel.js'),'utf8')};
const files=${JSON.stringify(Object.fromEntries(['menu-cards','menu-quest','menu-trophy','menu-bag','menu-bone','bone-plain','back','guide-arrow'].map(n=>[n,svg(n)])))};
const {art}=stageWheel, X=450;
const wrap=(box,body)=>'<svg xmlns="http://www.w3.org/2000/svg" viewBox="'+box+'">'+body+'</svg>';
async function draw(source,box,w,h){                       // box: x, y, width, height of the drawing, over w by h pixels
  const s=new DOMParser().parseFromString(source,'image/svg+xml').documentElement;
  s.setAttribute('viewBox',box.join(' '));s.setAttribute('width',w);s.setAttribute('height',h);s.setAttribute('preserveAspectRatio','none');
  const i=new Image();i.src='data:image/svg+xml,'+encodeURIComponent(new XMLSerializer().serializeToString(s));await i.decode();
  const c=document.createElement('canvas');c.width=w;c.height=h;c.getContext('2d').drawImage(i,0,0);return c}
async function framed(source,wide=false){                  // wide: the frame as tall as the drawing, for one that is no icon in a slot
  const K=8,c=await draw(source,[-40,-40,180,180],180*K,180*K),d=c.getContext('2d').getImageData(0,0,180*K,180*K).data;
  let l=1e9,r=0,t=1e9,b=0;for(let y=0;y<180*K;y++)for(let x=0;x<180*K;x++)if(d[(y*180*K+x)*4+3]>40){l=Math.min(l,x);r=Math.max(r,x+1);t=Math.min(t,y);b=Math.max(b,y+1)}
  [l,r,t,b]=[l,r,t,b].map(v=>v/K-40);
  const k=${Drawn}/Math.max(r-l,b-t),side=${Frame}/k,tall=wide?(b-t)+(${Frame}-${Drawn})/k:side;
  return draw(source,[(l+r)/2-side/2,(t+b)/2-tall/2,side,tall],${Frame},Math.round(tall*k))}
(async()=>{const got={};
  for(const n of ['menu-cards','menu-quest','menu-trophy','menu-bag','back'])got[n]=await framed(files[n]);
  for(const n of ['menu-bone','bone-plain'])got[n]=await framed(files[n],true);
  got['guide-arrow']=await draw(files['guide-arrow'],[0,0,72,84],144,168);
  ${JSON.stringify(chapters)}.forEach((id,c)=>got['chapter-'+id]=framed(wrap('0 0 64 64',art.symbol(c,32,32))));
  got['chapter-stitch']=draw(wrap('0 0 1 1','<circle r="36" fill="none" stroke="#fff1cf" stroke-width="2" stroke-dasharray="4 4"/>'),[-44,-44,88,88],264,264);
  got['map-deck']=draw(wrap('0 0 1 1',art.deck(X,X,-60,540)),[0,-60,900,600],1350,900);
  // Four chapters tall, repeating down the sheet.
  got['map-coasts']=draw(wrap('0 0 1 1','<g fill="none" stroke="#8a5228" stroke-linejoin="round" stroke-linecap="round" opacity=".5">'+[-568,0,568].map(y=>'<g transform="translate(0 '+y+')">'+art.isles(0,4)+'</g>').join('')+'</g>'),[0,0,349,568],698,1136);
  const [x,y]=art.stampAt(0),[u,v]=art.stampAt(1);
  got['map-course']=draw(wrap('0 0 1 1','<path d="M'+x+' '+y+'H'+(u-60)+'Q'+u+' '+y+' '+u+' '+(y+60)+'V'+(v-60)+'" fill="none" stroke="#a8673a" stroke-width="5" stroke-linecap="round" stroke-dasharray="12 13"/>'),[x,y-4,u-x+4,v-y+4],2*(u-x+4),2*(v-y+4));
  got['map-compass']=draw(wrap('0 0 1 1',art.compass),[-100,-100,200,200],220,220);
  got['menu-ring']=draw(wrap('0 0 1 1','<circle r="127.750" fill="none" stroke="#22213c" stroke-opacity=".94" stroke-width="122.500"/><circle r="67" fill="none" stroke="#2d2c4e" stroke-width="3"/><circle r="190.750" fill="none" stroke="#2d2c4e" stroke-width="3"/>'),[-194,-194,388,388],776,776);
  for(const n in got)got[n]=(await got[n]).toDataURL('image/png');
  document.body.textContent=JSON.stringify(got)})().catch(e=>document.body.textContent='ERR '+e.stack)</script>`;
const temp=mkdtempSync(join(tmpdir(),'icons-'));
writeFileSync(join(temp,'a.html'),'<!doctype html><meta charset="utf-8">'+page);
const chrome=process.env.CHROME||'C:/Program Files/Google/Chrome/Application/chrome.exe';
const dom=execFileSync(chrome,['--headless=new',`--user-data-dir=${join(temp,'c')}`,'--virtual-time-budget=30000','--dump-dom',pathToFileURL(join(temp,'a.html')).href],{encoding:'utf8',timeout:90000,maxBuffer:1<<28,stdio:['ignore','pipe','ignore']});
rmSync(temp,{recursive:true,force:true,maxRetries:5});
const text=dom.match(/<body>([\s\S]*)<\/body>/)[1];
if(!text.startsWith('{'))throw new Error(text.slice(0,600));
for(const [name,url] of Object.entries(JSON.parse(text))){
  const file=join(out,name+'.png');
  writeFileSync(file,Buffer.from(url.split(',')[1],'base64'));
  // A new one is imported as its siblings are.
  if(!existsSync(file+'.meta'))writeFileSync(file+'.meta',readFileSync(join(out,'guide-arrow.png.meta'),'utf8').replace(/guid: \w+/,'guid: '+randomUUID().replaceAll('-','')));
}
console.log(Object.keys(JSON.parse(text)).join(' '));
