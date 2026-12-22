// Same column-major matrices and face masks as ship_dump.html. No WebGL scene required.
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
const read=path=>fs.readFileSync(new URL('../../'+path,import.meta.url),'utf8');
const mock=name=>read('Docs/ui-mockups/'+name);
const html=mock('cat-island.html');
const cache=fileURLToPath(new URL('../../Temp/PortVerify/three.module.js',import.meta.url));
const source=fs.existsSync(cache)?fs.readFileSync(cache,'utf8'):
  await (await fetch('https://unpkg.com/three@0.160.0/build/three.module.js')).text();
const T=await import('data:text/javascript;base64,'+Buffer.from(source).toString('base64'));
if(T.REVISION!=='160') throw Error('Expected three.js r160');
function section(start,end){
  const a=html.indexOf(start), b=html.indexOf(end,a);
  if(a<0 || b<0) throw Error('Missing cat island builder: '+start);
  return html.slice(a,b);
}
const palette=mock('cat-kit.js').match(/coral:\s*\[[^,]+,([^\]]+)\]/)[1];
const context=Function('THREE',`
  const D=Math.PI/180, top=new THREE.Group(), box=new THREE.BoxGeometry();
  const mat=color=>({color}), rgb=hex=>new THREE.Color(hex).toArray();
  const [CatRed,CatDark,Wall]=[${palette}].map(rgb);
  ${section('const [Road,Path','const SandWet')}
  ${section('function pivot(parent','// Repeatable dressing')}
  ${section('function kitten(parent','// ---------- dressing pieces')}
  ${mock('cat-forts.js')}
  return {CatForts,top,box,openBox,kitten,part,pivot,rgb,CatRed,CatDark,Wall,Gold,White};
`)(T);
const {CatForts,top,openBox}=context;
function dump(index){
  const guards=[];
  const scene=CatForts.build({...context,kitten:(parent,x,y,z,...rest)=>{
    guards.push({name:'Guard'+guards.length,at:[x,y,z]});
    context.kitten(parent,x,y,z,...rest);
  }},top,[0,0,0],index);
  const {root,actor,joints=[]}=scene, movers=[], parts=[], spots=guards;
  const shield=joints.find(o=>o.name==='PracticeShield');
  if(shield) shield.removeFromParent();
  if(actor){
    // Bake the seated limb angles. Unity rotates relative to this rest pose.
    const body=root.getObjectByName('Body');
    body.rotation.set(0,0,0);
    body.position.set(0,0,0);
    root.getObjectByName('Head').rotation.set(0,0,0);
    spots.push({name:'ShieldAt',at:shield.position.toArray()});
  }else spots.push({name:'Gate',at:[0,0,-2]});
  root.updateMatrixWorld(true);
  function owner(o){
    for(;o && o!==root;o=o.parent) if(joints.includes(o)) return o.name;
    return null;
  }
  function part(o){
    return {mover:owner(o),m:o.matrixWorld.toArray(),c:o.material.color,side:o.material.color===context.CatRed,
      t:o.receiveShadow,h:o.geometry===openBox?4:0};
  }
  root.traverse(o=>{
    const at=new T.Vector3().setFromMatrixPosition(o.matrixWorld).toArray();
    if(o.isMesh) parts.push(part(o));
    else if(joints.includes(o)) movers.push({name:o.name,parent:owner(o.parent),at});
    else if(o.name) spots.push({name:o.name,at});
  });
  top.remove(root);
  const model={name:'CatFort'+String(index+1).padStart(2,'0'),label:CatForts.names[index],movers,parts,spots};
  if(shield && !models.CatFortShield){
    shield.position.set(0,0,0);
    shield.updateMatrixWorld(true);
    models.CatFortShield={name:'CatFortShield',parts:shield.children.map(o=>({...part(o),mover:null})),movers:[],spots:[]};
  }
  return model;
}
const models={};
CatForts.names.forEach((_,i)=>{const model=dump(i);models[model.name]=model;});
process.stdout.write(JSON.stringify(models));
