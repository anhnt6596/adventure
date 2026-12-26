// Takes the stage map's scene out of its mockup (Docs/ui-mockups/stage-wheel.js) for the game: every shape, the scenes' colours and the
// numbers of its motion, in Assets/_Project/Resources/Drawings/MapScene.json. MapScene.cs draws and moves it by the same rules.
// node Tools/Mockup/map_scene.mjs, after changing the scene in the mockup. How it is built: Docs/art/MAP_SCENE.md.
// A node is what moves or fades by itself, named by its class in the mockup; the shapes in it stand where they are drawn, in
// mockup units, x from the scene's middle.
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {join,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=join(dirname(fileURLToPath(import.meta.url)),'../..'),mockups=join(root,'Docs/ui-mockups'),read=name=>readFileSync(join(mockups,name),'utf8');
const {art}=new Function(read('stage-data.js')+';'+read('stage-wheel.js')+';return stageWheel')();
const Half=600,Top=-60,Foot=620;                                // wider and taller than any screen shows of it
const svg=art.deck(0,Half,Top,Foot);
const round=v=>+v.toFixed(2);

// ---- colours ----
const names=[],days=[];
const long=hex=>hex.length===4?'#'+[...hex.slice(1)].map(c=>c+c).join(''):hex;
const colors=text=>{for(const [,name,hex] of text.matchAll(/var\(--at-([a-z-]+),(#\w+)\)/g))if(!names.includes(name)){names.push(name);days.push(long(hex))}};
colors(svg);colors(art.wheel(0,Array(9).fill('won'),[]));
const paint=v=>!v||v==='none'?'':v.startsWith('url(#')?'@'+v.slice(5,-1):v.startsWith('var')?v.match(/--at-([a-z-]+)/)[1]:long(v);

// ---- paths: absolute moves, lines and cubics, laid through a matrix [a b c d e f] ----
const times=(m,n)=>[m[0]*n[0]+m[2]*n[1],m[1]*n[0]+m[3]*n[1],m[0]*n[2]+m[2]*n[3],m[1]*n[2]+m[3]*n[3],m[0]*n[4]+m[2]*n[5]+m[4],m[1]*n[4]+m[3]*n[5]+m[5]];
const at=(m,x,y)=>[m[0]*x+m[2]*y+m[4],m[1]*x+m[3]*y+m[5]];
function matrix(text){let m=[1,0,0,1,0,0];
  for(const [,kind,list] of (text||'').matchAll(/(\w+)\(([^)]*)\)/g)){const v=list.trim().split(/[\s,]+/).map(Number);
    m=times(m,kind==='translate'?[1,0,0,1,v[0],v[1]||0]:kind==='scale'?[v[0],0,0,v[1]??v[0],0,0]:(a=>[Math.cos(a),Math.sin(a),-Math.sin(a),Math.cos(a),0,0])(v[0]*Math.PI/180))}
  return m}
function arc(x,y,rx,ry,turn,large,sweep,u,v){                    // an SVG arc as cubics
  if(!rx||!ry)return[['L',u,v]];
  const p=turn*Math.PI/180,c=Math.cos(p),s=Math.sin(p),dx=(x-u)/2,dy=(y-v)/2,X=c*dx+s*dy,Y=-s*dx+c*dy;
  const over=X*X/rx/rx+Y*Y/ry/ry;if(over>1){rx*=Math.sqrt(over);ry*=Math.sqrt(over)}
  const k=(large===sweep?-1:1)*Math.sqrt(Math.max(0,(rx*rx*ry*ry-rx*rx*Y*Y-ry*ry*X*X)/(rx*rx*Y*Y+ry*ry*X*X))),CX=k*rx*Y/ry,CY=-k*ry*X/rx;
  const cx=c*CX-s*CY+(x+u)/2,cy=s*CX+c*CY+(y+v)/2,from=Math.atan2((Y-CY)/ry,(X-CX)/rx);
  let by=Math.atan2((-Y-CY)/ry,(-X-CX)/rx)-from;if(sweep&&by<0)by+=2*Math.PI;if(!sweep&&by>0)by-=2*Math.PI;
  const n=Math.ceil(Math.abs(by)/(Math.PI/2)-1e-6),h=by/n,q=4/3*Math.tan(h/4),out=[];
  const spot=(a,b)=>[cx+rx*a*c-ry*b*s,cy+rx*a*s+ry*b*c];
  for(let i=0;i<n;i++){const a=from+i*h,b=a+h;out.push(['C',...spot(Math.cos(a)-q*Math.sin(a),Math.sin(a)+q*Math.cos(a)),...spot(Math.cos(b)+q*Math.sin(b),Math.sin(b)-q*Math.cos(b)),...spot(Math.cos(b),Math.sin(b))])}
  return out}
function path(d){                                              // [[M|L|C|Z, ...numbers]]
  const out=[];let x=0,y=0,sx=0,sy=0,q=null;
  for(const [,op,list] of d.matchAll(/([a-zA-Z])([^a-zA-Z]*)/g)){const v=(list.match(/-?(?:\d+\.?\d*|\.\d+)/g)||[]).map(Number),rel=op>='a',o=op.toUpperCase();let i=0;
    const next=()=>{const p=[v[i]+(rel?x:0),v[i+1]+(rel?y:0)];i+=2;return p},go=p=>{[x,y]=p};
    if(o==='Z'){out.push(['Z']);x=sx;y=sy;continue}
    do{
      if(o==='M'){const p=next();out.push([i===2?'M':'L',...p]);go(p);if(i===2)[sx,sy]=p}
      else if(o==='L'){const p=next();out.push(['L',...p]);go(p)}
      else if(o==='H'){x=v[i++]+(rel?x:0);out.push(['L',x,y])}
      else if(o==='V'){y=v[i++]+(rel?y:0);out.push(['L',x,y])}
      else if(o==='Q'||o==='T'){const c=o==='Q'?next():q?[2*x-q[0],2*y-q[1]]:[x,y],p=next();out.push(['C',x+2/3*(c[0]-x),y+2/3*(c[1]-y),p[0]+2/3*(c[0]-p[0]),p[1]+2/3*(c[1]-p[1]),...p]);go(p);q=c;continue}
      else if(o==='A'){const [rx,ry,turn,large,sweep]=v.slice(i,i+5);i+=5;const p=next();out.push(...arc(x,y,rx,ry,turn,large,sweep,...p));go(p)}
      else throw Error('path '+op);
      q=null}while(i<v.length)}
  return out}
const oval=(cx,cy,rx,ry)=>path(`M${cx-rx} ${cy}A${rx} ${ry} 0 1 1 ${cx+rx} ${cy}A${rx} ${ry} 0 1 1 ${cx-rx} ${cy}Z`);
const box=(x,y,w,h,r=0)=>path(r?`M${x+r} ${y}H${x+w-r}A${r} ${r} 0 0 1 ${x+w-r} ${y+h}H${x+r}A${r} ${r} 0 0 1 ${x+r} ${y}Z`:`M${x} ${y}H${x+w}V${y+h}H${x}Z`);
const laid=(d,m)=>{let ops='',v=[];for(const [op,...n] of d){ops+=op;for(let i=0;i<n.length;i+=2)v.push(...at(m,n[i],n[i+1]).map(round))}return{ops,v}};
// What of a shape lies inside another, convex, one: for the wheel's shadow on its post. Both as points.
const points=d=>{const out=[];let last;for(const [op,...n] of d){if(op==='C')for(let k=1;k<=16;k++){const t=k/16,u=1-t;out.push([0,1].map(i=>u*u*u*last[i]+3*u*u*t*n[i]+3*u*t*t*n[2+i]+t*t*t*n[4+i]))}else if(op!=='Z')out.push(n);last=out[out.length-1]}return out};
function inside(shape,clip){const turned=Math.sign(clip.reduce((s,p,i)=>{const q=clip[(i+1)%clip.length];return s+p[0]*q[1]-q[0]*p[1]},0));
  return clip.reduce((poly,a,i)=>{const b=clip[(i+1)%clip.length],side=p=>turned*((b[0]-a[0])*(p[1]-a[1])-(b[1]-a[1])*(p[0]-a[0]));
    return poly.flatMap((p,k)=>{const q=poly[(k+1)%poly.length],s=side(p),t=side(q),cut=[0,1].map(n=>p[n]+(q[n]-p[n])*s/(s-t));return s>=0?(t>=0?[p]:[p,cut]):t>=0?[cut]:[]})},shape)}

// ---- the drawing's tree ----
const nodes=[],gradients=[],clips={};
const node=(parent,cls,m,fade='')=>nodes.push({parent,cls,x:round(m[4]),y:round(m[5]),turn:round(Math.atan2(m[1],m[0])*180/Math.PI),index:-1,fade,shapes:[]})-1;
const Same=[1,0,0,1,0,0],top={id:-1,m:Same,style:{},over:'sky',alpha:1};
const attrs=text=>Object.fromEntries([...text.matchAll(/([\w-]+)="([^"]*)"/g)].map(([,k,v])=>[k,v]));
const stack=[top];let gradient=null,clipping=null;
for(const [,close,tag,text,alone] of svg.matchAll(/<(\/?)([a-zA-Z]+)((?:\s+[\w-]+="[^"]*")*)\s*(\/?)>/g)){
  if(tag==='radialGradient'||tag==='linearGradient'){if(close){if(gradient.id[0]!=='r')gradients.push(gradient);gradient=null}else gradient={id:attrs(text).id,r:+(attrs(text).r||0),stops:[]};continue}
  if(tag==='stop'){const a=attrs(text);gradient.stops.push({at:+(a.offset||0),color:paint(a['stop-color']),alpha:+(a['stop-opacity']??1)});continue}
  if(tag==='clipPath'){clipping=close?null:attrs(text).id;continue}
  if(close){stack.pop();continue}
  const a=attrs(text),up=stack[stack.length-1];
  if(clipping){clips[clipping]=points(path(a.d));continue}
  if(up.birds)delete a.transform;                                   // where the motion puts each
  const fade=a.opacity?.match(/--at-([a-z-]+)/)?.[1]||'',solid=fade?1:+(a.opacity??1),own=a.class||fade;
  const style={...up.style};for(const k of ['fill','stroke','stroke-width','stroke-linecap','stroke-linejoin'])if(a[k]!==undefined)style[k]=a[k];
  const here={style,curtain:a.class==='curtain',birds:a.class==='birds',over:a.class==='moonpath'||a.class==='fall'?'sea':a['clip-path']?'mast':up.over,clip:a['clip-path']?clips[a['clip-path'].slice(5,-1)]:up.clip};
  // What moves by itself starts from where its parents put it; its own place is given by the motion.
  if(a.class==='drop'){                                             // all of them of one place are one node, drawn as they move
    const last=nodes[nodes.length-1],cls='drops-'+a['data-where'];if(last.cls===cls)last.index++;else nodes[node(up.id,cls,Same)].index=1;continue}
  if(own){here.id=node(up.id,a.class||'',a.class?up.m:Same,fade);here.m=a.class?Same:times(up.m,matrix(a.transform));here.alpha=a.class?1:up.alpha*solid;
    const n=nodes[here.id];if(a['data-layer'])n.index=+a['data-layer'];if(a['data-at'])n.index=+a['data-at']}
  else Object.assign(here,{id:up.id,m:times(up.m,matrix(a.transform)),alpha:up.alpha*solid});
  if(tag==='g'){if(!alone)stack.push(here);continue}
  if(a.class==='shade'||up.curtain)continue;                        // drawn as they move
  if(a.class==='puff')a.r=35;                                       // drawn at its largest, and scaled down
  const d=tag==='path'?path(a.d):tag==='circle'?oval(+(a.cx||0),+(a.cy||0),+a.r,+a.r):tag==='ellipse'?oval(+a.cx,+a.cy,+a.rx,+a.ry):tag==='rect'?box(+a.x,+a.y,+a.width,+a.height,+(a.rx||0)):null;
  if(!d)throw Error('tag '+tag);
  const fill=paint(style.fill??'#000000'),stroke=paint(style.stroke),wide=+(style['stroke-width']||1),shape={fill:'',stroke:'',wide:0,round:style['stroke-linecap']==='round',alpha:here.alpha*(a.class&&a.class!=='flash'&&a.class!=='bolt'?solid:1),over:here.over,dots:false};
  const add=(more,{ops,v})=>{
    // Shapes and nodes of one parent lie over each other in the order they come: a run of shapes is a node too.
    let to=here.id;
    if(!own){const last=nodes.length-1;to=nodes[last]?.run&&nodes[last].parent===here.id&&!special(nodes[last].shapes[0])&&!special({...shape,...more})?last:node(here.id,'',Same);nodes[to].run=true}
    nodes[to].shapes.push({...shape,...more,ops,v})};
  const special=s=>s.fill[0]==='@'||s.dots;
  if(here.clip){                                                    // a disc, or the lower half of a ring
    const r=+a.r,cx=+a.cx,cy=+a.cy,bow=(R,back)=>Array.from({length:49},(_,k)=>{const t=(back?48-k:k)*Math.PI/48;return[cx+R*Math.cos(t),cy+R*Math.sin(t)]});
    const cut=inside(stroke?[...bow(r+wide/2),...bow(r-wide/2,true)]:points(d),here.clip);
    add({fill:fill||stroke,stroke:''},laid(cut.map((p,k)=>[k?'L':'M',...p]).concat([['Z']]),here.m));continue}
  if(a.class==='fall'&&/l0 0/.test(a.d)){add({fill:stroke,wide,dots:true},laid(d.filter(([op])=>op==='M'),here.m));continue}
  if(fill)add({fill},laid(d,here.m));
  if(stroke)add({fill:'',stroke,wide},laid(d,here.m));
}
for(const n of nodes)delete n.run;
const drawing={names,days,
  scenes:Object.entries(art.scenes).map(([name,s])=>({name,under:'',smoke:'',full:0,rain:0,snow:0,low:0,aurora:0,lava:0,sun:-1,...s})),
  nodes,gradients,
  drifting:art.drifting.map(({at,y,size,wind=0,half=0})=>({at,y,size,wind,high:!!half})),
  falls:art.falls.map(({long,speed,run})=>({long,speed,run})),curtains:art.curtains,swells:art.swells.map(({at,run,roll})=>({at:at+Half-300,run,roll})),   // the waves start at its left edge: as far in as on the mockup, drawn 300 to each side
 
  sea:art.lands.sea.map(([from,to,layer])=>({from,to,layer})),deck:art.lands.deck.map(([from,to])=>({from,to,layer:-1})),
  flock:art.flock.map(([x,y,size])=>({x,y,size}))};
const out=join(root,'Assets/_Project/Resources/Drawings');mkdirSync(out,{recursive:true});
writeFileSync(join(out,'MapScene.json'),JSON.stringify(drawing));
const count={};for(const n of nodes)count[n.cls||'-']=(count[n.cls||'-']||0)+1;
console.log(names.length+' colours,',nodes.length+' nodes',JSON.stringify(count),gradients.map(g=>g.id).join(' '));
