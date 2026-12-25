// Tap a building: it squashes and glows, and its feature opens at once. The camera stays where it is.
function islandFeatures(T,host,canvas,camera,world,landmarks,{hit:gemAt,earn},places){
  const ray=new T.Raycaster(),pointer=new T.Vector2(),entry=new T.Vector3();
  const blockers=world.children.filter(o=>o.isMesh && !o.isSkinnedMesh);
  const spots=Object.entries(places).map(([id,[w,h,d]])=>{
    const group=landmarks[id],materials=group.children.filter(m=>m.isMesh).map(m=>m.material);
    for(const m of materials) m.emissive.set(0xffc060);
    const box=new T.Box3(),size=new T.Vector3(w,h,d);
    return {id,group,size,box,materials,height:1,speed:0,glow:0};
  });
  let press=null,hover=null,mouse=null;

  function spotAt(e){
    const r=canvas.getBoundingClientRect();
    ray.setFromCamera(pointer.set((e.clientX-r.left)/r.width*2-1,1-(e.clientY-r.top)/r.height*2),camera);
    let best=null,near=Infinity;
    for(const spot of spots){
      // The world is mirrored on Z, and the balloon drifts. The box is looser than the building, for fingers.
      const {x,y,z}=spot.group.position;
      spot.box.setFromCenterAndSize(entry.set(x,y+spot.size.y/2,-z),spot.size);
      if(!ray.ray.intersectBox(spot.box,entry)) continue;
      const distance=entry.distanceTo(camera.position);
      if(distance<near){best=spot;near=distance}
    }
    if(!best) return null;
    ray.far=near;
    const hidden=ray.intersectObjects(blockers,false).length>0;
    ray.far=Infinity;
    return hidden?null:best;
  }

  canvas.addEventListener('pointerdown',e=>{
    // A second finger means a pinch, never a tap.
    const spot=e.isPrimary && e.button===0 && !gemAt(e) && spotAt(e);
    press=spot?{spot,x:e.clientX,y:e.clientY,id:e.pointerId}:null;
    hover=mouse=null;
  });
  canvas.addEventListener('pointermove',e=>{
    if(press && Math.hypot(e.clientX-press.x,e.clientY-press.y)>7) press=null;
    mouse=e.pointerType==='mouse' && !e.buttons?e:null;
    if(!mouse) hover=null;
  });
  canvas.addEventListener('pointerleave',()=>{hover=mouse=null});
  canvas.addEventListener('pointercancel',()=>{press=null});
  canvas.addEventListener('pointerup',e=>{
    if(press?.id===e.pointerId) tap(press.spot,e);
    press=null;
  });

  function tap(spot,e){
    spot.speed=3.4;
    spot.glow=1;
    const r=host.getBoundingClientRect(),burst=document.createElement('div');
    burst.className='tap';
    burst.style.left=e.clientX-r.left+'px';
    burst.style.top=e.clientY-r.top+'px';
    burst.innerHTML=Array.from({length:7},(_,i)=>`<i style="--turn:${i*360/7}deg"></i>`).join('');
    host.append(burst);
    setTimeout(()=>burst.remove(),600);
    open[spot.id]();
  }

  const panel=document.createElement('div');
  panel.id='feature';
  panel.hidden=true;
  panel.tabIndex=-1;
  host.append(panel);
  let frame=null,fromMenu=false;
  function show(kind,html){
    panel.className=kind;
    panel.innerHTML=html;
    panel.hidden=false;
    frame=panel.querySelector('iframe');
    for(const b of panel.querySelectorAll('[data-close]')) b.onclick=close;
    panel.focus({preventScroll:true});
    fit();
  }
  // The wheel page is one 960x540 stage inside a 20px margin: show the stage alone, as large as fits.
  function fit(){
    const stage=panel.querySelector('.stage-only');
    if(stage) stage.style.scale=Math.min(host.clientWidth/960,host.clientHeight/540);
  }
  function close(){
    if(panel.hidden || panel.querySelector('.film')) return;
    if(frame && fromMenu){fromMenu=false;open.castle();return}
    panel.hidden=true;
    panel.innerHTML='';
    frame=null;
  }
  panel.onclick=e=>{if(e.target===panel) close()};
  addEventListener('keydown',e=>{if(e.key==='Escape') close()});
  // The feature pages are the UI V2 mockups. Their own back button closes them.
  addEventListener('message',e=>{
    if(!frame || e.source!==frame.contentWindow || !e.data?.page) return;
    if(['back','lobby','menu'].includes(e.data.page)) close();
    else page(e.data.page,e.data.card);
  });
  function page(name,card){
    show('page',`<iframe title="${name}" src="${name}.html?skin=c${Number.isInteger(card)?'&card='+card:''}"></iframe>
      <button class="x" data-close aria-label="Đóng">✕</button>`);
  }

  const AdGems=20,AdsPerDay=5;
  let watched=0;
  function playAd(){
    let seconds=3;
    show('page',`<div class="film"><small>Quảng cáo mẫu</small><b>${seconds}</b></div>`);
    const timer=setInterval(()=>{
      if(--seconds){panel.querySelector('.film b').textContent=seconds;return}
      clearInterval(timer);
      watched++;
      open.balloon();
      earn(AdGems,host.clientWidth/2,host.clientHeight/2-30);
    },1000);
  }

  const open={
    fishing(){
      show('dialog',`<section role="dialog" aria-label="Khu câu cá"><h2>Khu câu cá</h2>
        <button class="x" data-close aria-label="Đóng">✕</button></section>`);
    },
    lighthouse(){
      show('dialog',`<section role="dialog" aria-label="Quà hàng ngày"><h2>Quà hàng ngày</h2>
        <button class="x" data-close aria-label="Đóng">✕</button></section>`);
    },
    castle(){
      const items=[['cards','Thẻ','deck'],null,['quest','Nhiệm vụ','quests'],null,['trophy','Thành tựu','achievements'],null];
      show('menu','<div class="ring"><img src="icons/bone.svg" alt="">'+items.map((item,i)=>{
        const a=i*Math.PI/3,at=`style="--dx:${Math.sin(a)*158}px;--dy:${-Math.cos(a)*158}px"`;
        return item?`<button ${at} data-page="${item[2]}"><span><img src="icons/menu-${item[0]}.svg" alt=""></span>${item[1]}</button>`
          :`<div class="empty" ${at}></div>`;
      }).join('')+'</div>');
      for(const b of panel.querySelectorAll('[data-page]')) b.onclick=()=>{fromMenu=true;page(b.dataset.page)};
    },
    wheel(){show('page','<div class="stage-only"><iframe title="Vòng quay" src="wheel.html"></iframe></div>')},
    chests(){
      // Names, prices and counts are the shop's in the game.
      const chest=(id,name,cards,price,free)=>`<article class="${id}"><h3>${name}</h3>
        <img src="icons/menu-chest.svg" alt=""><p>${cards} thẻ</p>
        <button class="${free?'free':'gems'}">${free?'Mở miễn phí':`<img src="icons/gem.svg" alt="Kim cương">${price}`}</button></article>`;
      show('dialog',`<section role="dialog" aria-label="Tiệm rương"><h2>Tiệm rương</h2>
        <div class="chests">${chest('basic','Rương cơ bản',3,10,true)}${chest('tower','Rương tháp',5,20,false)}</div>
        <button class="x" data-close aria-label="Đóng">✕</button></section>`);
    },
    // The balloon: an ad watched to the end pays gems, a few times a day. Here a countdown stands in for the ad.
    balloon(){
      const left=AdsPerDay-watched;
      show('dialog',`<section class="ad" role="dialog" aria-label="Kim cương miễn phí"><h2>Kim cương miễn phí</h2>
        <div class="prize"><img src="icons/gem.svg" alt="Kim cương"><b>+${AdGems}</b></div>
        <div class="turns" aria-hidden="true">${Array.from({length:AdsPerDay},(_,i)=>`<i class="${i<left?'':'used'}"></i>`).join('')}</div>
        <p>${left?`Còn ${left}/${AdsPerDay} lần hôm nay`:'Hết lượt hôm nay, mai quay lại nhé!'}</p>
        <button class="watch" ${left?'':'disabled'}><i></i>Xem quảng cáo</button>
        <button class="x" data-close aria-label="Đóng">✕</button></section>`);
      panel.querySelector('.watch').onclick=playAd;
    },
    market(){
      show('dialog',`<section role="dialog" aria-label="Đổi Xu Cún"><h2>Đổi Xu Cún</h2>
        <button class="x" data-close aria-label="Đóng">✕</button></section>`);
    },
    // Placeholder: the map is not designed yet.
    lookout(){
      show('dialog',`<section role="dialog" aria-label="Bản đồ"><h2>Bản đồ</h2>
        <img class="chart" src="icons/sea-chart.svg" alt=""><p>Sắp ra mắt</p>
        <button class="x" data-close aria-label="Đóng">✕</button></section>`);
    }
  };

  // What the balloon gives, on a tag under its basket, for as long as there are turns left.
  const tag=document.createElement('div'),at=new T.Vector3();
  tag.className='balloon-tag';
  host.append(tag);
  function hangTag(){
    tag.hidden=watched===AdsPerDay;
    if(tag.hidden) return;
    const {x,y,z}=landmarks.balloon.position;
    at.set(x,y-.6,-z).project(camera);
    tag.style.transform=`translate(${(at.x+1)*host.clientWidth/2}px,${(1-at.y)*host.clientHeight/2}px) translateX(-50%)`;
    const left=String(AdsPerDay-watched);
    if(tag.dataset.left!==left){
      tag.dataset.left=left;
      tag.innerHTML=`<img src="icons/gem.svg" alt="">+${AdGems}<b>${left}</b>`;
    }
  }

  return {
    resize:fit,
    update(dt){
      hangTag();
      if(mouse){
        hover=gemAt(mouse)?null:spotAt(mouse);
        if(hover) canvas.style.cursor='pointer';
        mouse=null;
      }
      for(const spot of spots){
        const held=press?.spot===spot;
        // A light spring: squash while held, overshoot on release.
        spot.speed+=((held?.9:1)-spot.height)*260*dt;
        spot.speed*=Math.exp(-9*dt);
        spot.height+=spot.speed*dt;
        const wide=1+(1-spot.height)*.45;
        spot.group.scale.set(wide,spot.height,wide);
        spot.glow=Math.max(0,spot.glow-dt*2.2);
        const light=Math.max(spot.glow*.42,held?.32:hover===spot?.16:0);
        for(const m of spot.materials) m.emissiveIntensity=light;
      }
    }
  };
}
