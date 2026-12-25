// How a troop's colours go together, measured as they show on the screen (the recorded numbers are linear light) by the
// area of the blocks that wear them. check.mjs takes its faults:
// - pale: too much of it in washed-out colours: the sign of a picker's number written down without being made linear.
// - dull: greys, browns and creams alone, no accent; one mostly grey needs twice as much of it.
// - many: more hues than an eye takes in at once.
// - even: no colour leads.
// Painted parts are not measured; a troop mostly painted is let be. A palette that breaks a rule on purpose has its reason
// in palette.json.
// To see the measure: node Tools/Mockup/troops/palette.mjs [Troop ...] (none: all)
import {readFileSync,readdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
const Pale=.3,Accent=.015,Hues=3,Lead=.25,Near=35;   // shares of the area; how many hues; degrees that count as one hue
const meant=JSON.parse(readFileSync(new URL('palette.json',import.meta.url),'utf8'));

const shown=v=>v<=.0031308?v*12.92:1.055*v**(1/2.4)-.055;
const hex=c=>'#'+c.map(v=>Math.round(shown(v)*255).toString(16).padStart(2,'0')).join('');
// OKLCH: lightness 0 to 1, how colourful, the hue in degrees (red 29, yellow 110, green 142, blue 264, purple 300).
function look(c){
 const l=Math.cbrt(.4122214708*c[0]+.5363325363*c[1]+.0514459929*c[2]),m=Math.cbrt(.2119034982*c[0]+.6806995451*c[1]+.1073969566*c[2]),s=Math.cbrt(.0883024619*c[0]+.2817188376*c[1]+.6299787005*c[2]);
 const a=1.9779984951*l-2.428592205*m+.4505937099*s,b=.0259040371*l+.7827717662*m-.808675766*s,rgb=c.map(shown),top=Math.max(...rgb);
 return {L:.2104542553*l+.793617785*m-.0040720468*s,C:Math.hypot(a,b),h:(Math.atan2(b,a)*180/Math.PI+360)%360,S:top?(top-Math.min(...rgb))/top:0,V:top};
}
const apart=(a,b)=>{const d=Math.abs(a-b)%360;return Math.min(d,360-d)};

export function palette(t){
 const bin=new Int16Array(Uint8Array.from(Buffer.from(t.data,'base64')).buffer),clip=t.clips[0],by=new Map();
 let all=0,painted=0;
 t.nodes.forEach((n,i)=>{
  if(!['cube','octagon','atlas'].includes(n.k)||n.a<.3)return;
  const [x,y,z]=[0,1,2].map(k=>Math.abs(bin[clip.m[i][4]+k])/t.unit),area=x*y+y*z+x*z;
  if(n.k==='atlas'){painted+=area;return}
  all+=area;by.set(n.c,(by.get(n.c)??0)+area);
 });
 const colours=[...by].map(([c,a])=>{
  const rgb=[c>>16,c>>8&255,c&255].map(v=>v/255),k=look(rgb);
  const cream=k.L>.86&&k.C<.085,plain=k.C<.045||cream||(k.h>30&&k.h<85&&k.L<.66&&k.C<.125);   // greys, creams, wood and leather
  return {hex:hex(rgb),raw:'#'+c.toString(16).padStart(6,'0'),share:a/all,...k,plain,pale:!plain&&k.S<.6&&k.V>.5};
 }).sort((a,b)=>b.share-a.share);
 const hues=[];
 for(const c of colours)if(!c.plain){const f=hues.find(f=>apart(f.h,c.h)<=Near);if(f)f.share+=c.share;else hues.push({h:c.h,hex:c.hex,share:c.share})}
 hues.sort((a,b)=>b.share-a.share);
 const main=hues.filter(f=>f.share>=.03),gaps=main.flatMap((a,i)=>main.slice(i+1).map(b=>apart(a.h,b.h))),wide=Math.max(0,...gaps);
 const scheme=main.length<2?'one hue':wide<=75?'neighbours':main.length===3&&Math.min(...gaps)>=90?'triad':wide>=150?'opposites':'contrast';
 const plain={};for(const c of colours)if(c.plain){const k=c.C>=.045&&c.L<.7?'brown':c.L>.8?'light':c.L<.45?'dark':'grey';plain[k]=(plain[k]??0)+c.share}
 return {colours,hues:main,plain,scheme,wide,painted:painted/(all+painted),
  pale:colours.reduce((s,c)=>s+(c.pale?c.share:0),0),vivid:colours.reduce((s,c)=>s+(!c.plain&&!c.pale?c.share:0),0),
  lead:Math.max(0,...main.map(f=>f.share),...Object.values(plain))};
}

const pc=v=>Math.round(v*100)+'%';
export function colourFaults(id,t){
 const p=palette(t),out=[],free=meant[id]??{};
 if(p.painted>.4)return out;
 const say=(rule,text)=>{if(!free[rule])out.push({kind:'colour',text:`colour ${rule}: ${text}`})};
 if(p.pale>=Pale)say('pale',`${pc(p.pale)} of it is washed out (${p.colours.filter(c=>c.pale).slice(0,4).map(c=>c.raw+' shows as '+c.hex).join(', ')}): a deeper colour, its number made linear`);
 if(p.vivid<(p.plain.grey>.5?2:1)*Accent)say('dull','no accent: one strong colour on the eyes, the weapon or a trim');
 if(p.hues.length>Hues)say('many',`${p.hues.length} hues (${p.hues.map(f=>f.hex+' '+pc(f.share)).join(', ')}): at most ${Hues}`);
 if(p.lead<Lead)say('even',`no colour leads, the largest covers ${pc(p.lead)}`);
 return out;
}

if(process.argv[1]===fileURLToPath(import.meta.url)){
 // Not awaited: check.mjs waits for this file.
 import('./check.mjs').then(({load})=>{
 const at=new URL('../../../Docs/ui-mockups/troops/',import.meta.url);
 const ids=process.argv.length>2?process.argv.slice(2):readdirSync(at).filter(f=>f.endsWith('.js')&&!/\.trial|^(index|atlas|trials)\.js/.test(f)).map(f=>f.slice(0,-3));
 for(const id of ids){
  const t=load(id),p=palette(t);
  console.log(id.padEnd(17),p.scheme.padEnd(10),`${Math.round(p.wide)}°`.padEnd(5),`pale ${pc(p.pale)}`.padEnd(9),`vivid ${pc(p.vivid)}`.padEnd(10),
   p.hues.map(f=>f.hex+' '+pc(f.share)).join('  '),'|',Object.entries(p.plain).map(([k,v])=>k+' '+pc(v)).join('  '));
  for(const f of colourFaults(id,t))console.log('    '+f.text);
 }
 });
}
