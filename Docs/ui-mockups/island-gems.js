// Local demo only. Anchor each pickup in the water, using the lobby's gem icon.
function islandGems(T,host,canvas,camera,world,water,balloon,boats,mooring,landmarks){
  const purse=host.querySelector('#purse'),count=host.querySelector('#gems');
  const shores=[[-36,2],[-33,14],[-23,23],[-10,22],[4,24],[18,21],[31,16],
    [37,5],[36,-8],[29,-16],[20,-24],[6,-26],[-6,-23],[-20,-25],[-35,-21]];
  const drops=new Set(),point=new T.Vector3(),ray=new T.Raycaster();
  const blockers=[...world.children,...Object.values(landmarks).flatMap(o=>o.children)]
    .filter(o=>o.isMesh && !o.isSkinnedMesh);
  let next=2.5,press=null,previous=null;
  const screen=new T.Vector3(),obstacle=new T.Vector3();
  function overlaps(object,height,radius,w,h){
    obstacle.set(0,height,0).applyMatrix4(object.matrixWorld).project(camera);
    if(obstacle.z< -1||obstacle.z>1) return false;
    const scale=h*camera.projectionMatrix.elements[5]/(2*camera.position.distanceTo(object.getWorldPosition(point)));
    return Math.hypot((screen.x-obstacle.x)*w/2,(screen.y-obstacle.y)*h/2-10)<24+radius*scale;
  }
  function project(d,w,h){
    screen.set(d.site[0],water.position.y+.38,-d.site[1]).project(camera);
    d.x=(screen.x+1)*w/2;
    d.y=(1-screen.y)*h/2;
    return screen.z>-1 && screen.z<1 && d.x>25 && d.x<w-25 &&
      d.y>Math.max(60,h*.13) && d.y<h-(w<760?115:76) &&
      !overlaps(balloon,7,4.3,w,h) && !overlaps(balloon,1,1.7,w,h) &&
      !overlaps(mooring,2,6,w,h) && !boats.some(boat=>overlaps(boat,.8,2.5,w,h));
  }
  function visible(d){
    point.set(d.site[0],water.position.y+.38,-d.site[1]);
    const direction=screen.subVectors(point,camera.position);
    ray.far=direction.length()-.1;
    ray.set(camera.position,direction.normalize());
    return !ray.intersectObjects(blockers,false).length;
  }
  function remove(d){
    drops.delete(d);
    d.button.remove();
  }
  function collect(d){
    if(!drops.has(d)||d.button.hidden) return;
    remove(d);
    earn(1,d.x,d.y);
  }
  // A gem flies from a point on the stage to the purse, which then holds `n` more.
  function earn(n,x,y){
    const icon=document.createElement('img');
    icon.className='reward';
    icon.src='icons/gem.svg';
    icon.alt='';
    host.append(icon);
    const target=purse.getBoundingClientRect(),bounds=host.getBoundingClientRect();
    const dx=target.left-bounds.left+20-x,dy=target.top-bounds.top+target.height/2-y;
    icon.style.left=(x-17)+'px';
    icon.style.top=(y-22)+'px';
    count.value=String(Number(count.value)+n);
    icon.animate([{transform:'scale(1)'},{transform:'translateY(-18px) scale(1.35)',offset:.23},
      {transform:'translate('+dx+'px,'+dy+'px) scale(.6)'}],
      {duration:520,easing:'ease-in-out'}).onfinish=()=>{
      icon.remove();
      purse.animate([{transform:'scale(1)'},{transform:'scale(1.23)'},{transform:'scale(1)'}],240);
    };
  }
  // Pointer events pass through the icons to OrbitControls. A drag cancels a
  // pickup, including a drag that returns to its starting position.
  function hit(e){
    const r=canvas.getBoundingClientRect();
    return [...drops].find(d=>!d.button.hidden && Math.hypot(e.clientX-r.left-d.x,e.clientY-r.top-d.y+5)<25);
  }
  canvas.addEventListener('pointerdown',e=>{
    const d=e.isPrimary&&e.button===0&&hit(e);
    press=d?{d,x:e.clientX,y:e.clientY,id:e.pointerId}:null;
  });
  canvas.addEventListener('pointermove',e=>{
    if(press&&Math.hypot(e.clientX-press.x,e.clientY-press.y)>7) press=null;
    canvas.style.cursor=e.buttons?'grabbing':hit(e)?'pointer':'';
  });
  canvas.addEventListener('pointercancel',()=>{press=null});
  canvas.addEventListener('pointerup',e=>{
    if(press&&press.id===e.pointerId&&hit(e)===press.d) collect(press.d);
    press=null;canvas.style.cursor='';
  });
  function update(time){
    const w=canvas.clientWidth,h=canvas.clientHeight;
    if(time>=next && drops.size<3){
      const start=Math.floor(Math.random()*shores.length);
      next=time+1;
      for(let i=0;i<shores.length;i++){
        const site=shores[(i+start)%shores.length],d={site,expires:time+55};
        if(site===previous||!project(d,w,h)||[...drops].some(o=>o.site===site||Math.hypot(o.x-d.x,o.y-d.y)<90)||!visible(d)) continue;
        const button=document.createElement('button');
        button.className='pickup';
        button.setAttribute('aria-label','Nhặt 1 kim cương');
        button.innerHTML='<img src="icons/gem.svg" alt="">';
        button.onclick=()=>collect(d);
        d.button=button;
        host.append(button);
        drops.add(d);
        previous=site;
        next=time+12+Math.random()*10;
        break;
      }
    }
    for(const d of drops){
      if(time>=d.expires){remove(d);continue}
      const inside=project(d,w,h);
      if(inside&&(!d.checkAt||time>=d.checkAt)){
        d.clear=visible(d);
        d.checkAt=time+.18;
      }
      d.button.hidden=!inside||!d.clear;
      d.button.style.transform='translate('+(d.x-24)+'px,'+(d.y-30)+'px)';
    }
  }
  return Object.assign(update,{hit,earn});
}
