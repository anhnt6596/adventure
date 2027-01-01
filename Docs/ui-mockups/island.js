// Lobby units: two per tile. Keep every side around the island, including the north shore.
function buildDogIsland(T, OrbitControls) {
  const $ = s => document.querySelector(s), host = $('#model');
  const scene = new T.Scene(), world = new T.Group();
  world.scale.z = -1;
  scene.add(world);
  scene.background = new T.Color(0x9fd3ee);
  scene.fog = new T.Fog(0x9fd3ee, 125, 265);
  const renderer = new T.WebGLRenderer({antialias:true});
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFSoftShadowMap;
  renderer.setPixelRatio(Math.min(devicePixelRatio, 1.75));
  host.append(renderer.domElement);
  const camera = new T.PerspectiveCamera(32,1,.85,480);
  const controls = new OrbitControls(camera,renderer.domElement);
  Object.assign(controls,{enableDamping:true,enablePan:false,minDistance:9,maxDistance:180,
    minPolarAngle:.12,maxPolarAngle:1.36,autoRotateSpeed:.48});
  const sun = new T.DirectionalLight(0xffffff,1.6);
  sun.position.set(-36,58,30);
  sun.castShadow = true;
  Object.assign(sun.shadow.camera,{left:-43,right:43,top:43,bottom:-43,near:1,far:145});
  sun.shadow.mapSize.set(2048,2048);
  sun.shadow.normalBias = .025;
  sun.shadow.bias = -.0002;
  scene.add(sun,new T.HemisphereLight(0xffffff,0x88aa77,1.1));
  let seed=716;
  const rand=()=> (seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296;
  const pi=Math.PI, {sin,cos,abs,hypot}=Math;
  const cream=0xffedc0, gold=0xffbc32, blue=0x267cea, navy=0x203f74, ice=0x64c9ff,
    red=0xf45434, wood=0x98502d, dark=0x582f29, stone=0xa59684, white=0xfff9df;
  // Batch by lighting. Coordinates of a block refer to its foot.
  const batches=new Map(), cube=new T.BoxGeometry(), matrix=new T.Matrix4(), point=new T.Vector3();
  const residents=[];
  let castingResident=false, residentMode='residents';
  let frame=new T.Matrix4(), full=0;
  function at(x,y,z,angle,fn,s=1) {
    const old=frame;
    frame=old.clone().multiply(new T.Matrix4().makeRotationY(angle).setPosition(x,y,z)).scale(new T.Vector3(s,s,s));
    fn();
    frame=old;
  }
  function batch(mode) {
    if(!batches.has(mode)) batches.set(mode,{vertices:[],colors:[],indices:[]});
    return batches.get(mode);
  }
  function quad(mode,c,pts) {
    const {vertices,colors,indices}=batch(mode), i=vertices.length/3, rgb=new T.Color(c);
    for(const p of pts) {vertices.push(...p);colors.push(rgb.r,rgb.g,rgb.b)}
    indices.push(i,i+1,i+2,i+2,i+1,i+3);
  }
  // While it is set, what is built is drawn with the ground ('floor') and casts no shadow: the small things, and all that
  // stands in the sea. The villagers keep theirs.
  let shadowless=false;
  function box(x,y,z,w,h,d,c,mode='prop',roll=0) {
    if(castingResident) mode=residentMode;
    else if(shadowless) mode='floor';
    full+=12;
    matrix.makeRotationZ(roll).scale(new T.Vector3(w,h,d)).setPosition(x,y+h/2,z).premultiply(frame);
    for(let i=0;i<24;i+=4) {
      if(i===12 && !roll && !castingResident) continue;
      quad(mode,c,[0,2,1,3].map(j=>point.fromBufferAttribute(cube.attributes.position,i+j).applyMatrix4(matrix).toArray()));
    }
  }
  function wall(...args){box(...args,'wall')}
  // Rigid skinning keeps all villagers in a single draw. Each vertex belongs
  // to one bone; index zero holds unmoving parts of baskets and boats.
  function skinBatch(g,material,parts){
    const count=g.attributes.position.count;
    const joints=new Uint16Array(count*4),weights=new Float32Array(count*4);
    const bones=[new T.Bone()];
    for(let i=0;i<count;i++) weights[i*4]=1;
    for(const {joint,first,end} of parts){
      const index=bones.includes(joint)?bones.indexOf(joint):bones.push(joint)-1;
      for(let i=first;i<end;i++) joints[i*4]=index;
    }
    g.setAttribute('skinIndex',new T.BufferAttribute(joints,4));
    g.setAttribute('skinWeight',new T.BufferAttribute(weights,4));
    const mesh=new T.SkinnedMesh(g,material);
    // Poses are local to the batch, including when its parent rocks or walks.
    mesh.bindMode=T.DetachedBindMode;
    mesh.bind(new T.Skeleton(bones),new T.Matrix4());
    g.computeBoundingSphere();
    mesh.boundingSphere=g.boundingSphere.clone();
    mesh.boundingSphere.radius+=2;
    return mesh;
  }
  function flush(parent) {
    for(const [mode,b] of batches) {
      const g=new T.BufferGeometry();
      g.setAttribute('position',new T.Float32BufferAttribute(b.vertices,3));
      g.setAttribute('color',new T.Float32BufferAttribute(b.colors,3));
      g.setIndex(b.indices); g.computeVertexNormals();
      const mat=new T.MeshLambertMaterial({vertexColors:true,shadowSide:T.DoubleSide});
      const mesh=b.parts?skinBatch(g,mat,b.parts):new T.Mesh(g,mat);
      if(mode==='spring'){
        mesh.userData.running=true;   // the bake gives it the game's own Stream shader
        mesh.material.onBeforeCompile=shader=>{
          shader.uniforms.flow=springTime;
          shader.vertexShader='varying vec3 streamPoint;\n'+shader.vertexShader.replace('#include <begin_vertex>',
            '#include <begin_vertex>\nstreamPoint=position;');
          shader.fragmentShader='varying vec3 streamPoint; uniform float flow;\n'+shader.fragmentShader.replace('#include <color_fragment>',
            `#include <color_fragment>
             float phase=streamPoint.y+streamPoint.z+.12*sin(streamPoint.x*11.);
             diffuseColor.rgb+=.32*smoothstep(.8,1.,sin(phase*8.+flow*6.));`);
        };
      }
      mesh.receiveShadow=mode!=='prop'&&mode!=='residents';
      mesh.castShadow=mode!=='floor';
      mesh.userData.land=mode==='floor'||mode==='wall';   // uneven in tone, as nature is
      parent.add(mesh);
    }
    batches.clear();
  }
  // A building the player can tap. It keeps its own meshes on a pivot at its foot, so it can bounce alone.
  const landmarks={};
  function landmark(id,x,y,z,angle,draw,s=1){
    const shared=[...batches],mode=residentMode,group=landmarks[id]=new T.Group();
    batches.clear();
    residentMode='prop';
    group.position.set(x,y,z);
    Object.assign(group.userData,{turn:angle,size:s});
    at(0,0,0,angle,draw,s);
    flush(group);
    world.add(group);
    for(const [key,b] of shared) batches.set(key,b);
    residentMode=mode;
  }

  // East inlet, low flooded shelf in the south-west and a separate western knoll.
  // The sea covers all that was sand; its floor is drawn from the depths below (sea-depth.js), never built.
  const sea=-.42, beach=sea-.3;
  const plaza=3.4, summit=8.4, knoll=4.35;
  // West and east limits, south and north limits, flooded field level.
  const paddies=[[-28,-19,-16,-12,1.65],[-31,-20,-20,-16,.84],[-32,-24,-24,-20,.12]];
  const village=[[-21.6,1,-.8,.77,red],[-11,6,.6,.74,blue],[7,12,2,.81,red],
    [-6,12,3,.85,blue],[16,6,2.8,.8,red],[17,-4,.5,.76,blue]];
  function radius(x,z) {
    // Overlapping headlands and sheltered coves. The same contour drives shallow water.
    const a=Math.atan2(z,x);
    const coast=Math.min(
      hypot((x+25)/7,(z+16)/6),hypot((x+28)/5.4,(z+21)/4.4),
      hypot((x+2)/24,(z-1)/18),
      hypot((x+20)/11,(z-8)/12),
      hypot((x+19)/9,(z+7)/6),
      hypot((x+13)/7,(z+13)/6),
      hypot((x-10)/13,(z-10)/10),
      hypot((x-21)/9,(z-9)/6),
      hypot((x-13)/14,(z+10)/7),
      hypot((x-6)/10,(z+15)/7)
    );
    return coast+.034*sin(a*11)+.03*sin(x*.72+z*.41)+.026*cos(z*1.2);
  }
  // Stepped outcrops around the keep. Higher terraces take precedence where
  // the footprints overlap, so the terrain pass only builds exposed walls.
  const terraces=[
    // west, east, south, north, elevation
    [-7,7,-5,5,summit],[-4,3,-6,6,summit],[-6,5,4,6,summit],
    [-9,-5,-3,3,7.35],[5,8,-4,4,7.15],[-3,5,5,7,7.1],
    [-7,-2,-7,-5,6.85],[2,6,-7,-5,6.55],[6,9,1,5,6.35],
    [-8,-4,3,7,6.2],[-11,-7,-2,2,5.95],[7,10,-5,1,5.75],
    [1,6,6,8,5.65],[-9,-5,-6,-2,5.5],[-5,-2,-8,-6,5.3],
    [3,8,-7,-4,5.1],[-6,1,6,8,4.95],[-10,-8,1,4,4.9],
    [7,11,0,6,4.8],[-12,-9,-4,1,4.65],[6,9,-6,-3,4.55],
    [-8,-5,-7,-5,4.5],[5,8,4,7,4.45],[-3,4,7,9,4.4]
  ];
  // The home in the ground: a mound of its own on the bank behind the market, and the way in to its door, one cell deep.
  const homeX=10,homeZ=16,mound=(x,z)=>{
    const i=Math.floor(x),j=Math.floor(z);
    if(i===homeX&&j===homeZ) return -1.72;
    if(i>7&&i<13&&(j===15||j===16)) return 1.1;
    return i>6&&i<14&&(j===14||j===15) ? .55 : 0;
  };
  function height(x,z){return ground(x,z)+mound(x,z)}
  function ground(x,z) {
    const r=radius(x,z);
    for(const [l,u,s,n,h] of paddies) if(x>l&&x<u&&z>s&&z<n) return h;
    if(x> -27&&x< -19&&z> -12&&z< -10) return .14;
    if(x> -19 && x< -8 && z< -19) return -4;
    if(x> -19 && x< -15 && z< -15) return -1.58;
    if(x> -9 && x< -5 && z< -15 && z> -19) return -1.33;
    if(x< -27 && z> -13 && z< -2) return -4;
    if(x>=-27 && x< -23 && z> -11 && z< -4) return .14;
    if(x>=-23 && x< -16 && z> -9 && z< -6) return plaza;
    if(x> -26 && x< -15 && z>9 && z<16) return plaza;
    if(x> -16 && x< -8 && z>9 && z<17) return plaza;
    if(x> -17 && x< -8 && z> -11 && z< -6) return plaza;
    if(x> -21 && x< -18 && z>=-6 && z<10 || x> -19 && x<12 && z>8 && z<10) return plaza;
    const cape=hypot((x-19)/4.2,(z+16)/3.8);
    if(cape<.75) return 1.68;
    if(cape<1) return .55;
    if(x>=21 && z>=-8 && z<5) return -4;
    if(x>=19 && x<21 && z>=2 && z<6) return beach;
    if(x>=-17 && x< -11 && z>=-19 && z< -13) return -.94;
    if(r>1) return -4;
    if(x>=-19 && x< -10 && z< -13) return -.94;
    if(abs(x)<5 && z>=-16 && z< -9) return plaza;
    if(x>=-10 && x< -7 && z>=-18 && z< -13) return .55;
    if(x>=-17 && x< -9 && z>=-13 && z< -11) return 1.68;
    if(abs(x-20)<3 && abs(z-10)<3) return plaza;
    if(x>5&&x<7&&z< -5&&z> -8) return 7.16-1.22*Math.floor(-z-5);
    if(x>4&&x<8&&z<=-8&&z> -10) return plaza;
    if(x>=7&&x<14&&z>=-16&&z< -10) return plaza;
    if(abs(x)<12 && abs(z)<9) {
      for(const [west,east,south,north,h] of terraces)
        if(x>west && x<east && z>south && z<north) return h;
    }
    if(hypot((x+16)/3.3,(z-6)/2.8)<1) return knoll;
    if(village.some(([u,v])=>abs(x-u)<2 && abs(z-v)<2) || (abs(x-11)<2&&abs(z-12)<2)) return plaza;
    if(abs(x)<13 && abs(z)<9 || x>=12 && x<19 && z>=-1 && z<5) return plaza;
    if(abs(x)<2 && z>7 && z<13) return plaza;
    if(r<.68 && x<19) return plaza;
    if(r<.81) return 1.68;
    if(r<.93) return .55;
    return beach;
  }
  const route=[
    [-18,0,-13,0],[12,0,19,0],[0,-16,0,0],[0,10,0,16],[-16,-8,-16,6],[-16,-8,0,-8],
    [0,-10,13,-10],[13,-10,13,9],[13,4,19,4],[-20,9,13,9],[-21,-3,-16,-3],
    [-19,-7,-19,12],[-23,-7,-16,-7],[-25,12,-16,12]
  ];
  function path(x,z) {
    return route.some(([a,b,c,d])=>x>a-1&&x<c+1&&z>b-1&&z<d+1);
  }
  function top(x,z){return height(Math.floor(x)+.5,Math.floor(z)+.5)}
  const cells=[];
  for(let i=-34;i<34;i++) for(let j=-27;j<24;j++) {
    const x=i+.5,z=j+.5,y=height(x,z);
    if(y<0) continue;   // the sea's floor
    full+=12;
    const road=path(x,z)&&(y<=plaza||abs(x)<1||x< -13), grass=[0x8cce4b,0x94d752,0x89cc49,0x9bd953];
    const color=road?0xf4c77d:y-mound(x,z)>4?0x97d74c:grass[Math.floor(rand()*4)];
    quad('floor',color,[[i,y,j+1],[i+1,y,j+1],[i,y,j],[i+1,y,j]]);
    for(const [dx,dz] of [[1,0],[-1,0],[0,1],[0,-1]]) {
      const low=height(x+dx,z+dz);
      if(low>=y) continue;
      const side=(a,b,c)=>{
        const p=(h,s)=>[x+dx*.5+s*dz,h,z+dz*.5-s*dx];
        quad('wall',c,[p(a,-.5),p(a,.5),p(b,-.5),p(b,.5)]);
      };
      const mid=y-.28;
      side(mid,y,color);
      const base=low<0?-6.2:low;   // down into the sea's floor
      if(mid-base>2.1){
        const seam=mid-1.2+.16*sin(x*1.7+z);
        side(seam,mid,0xd78b4c);
        side(base,seam,0xaa6243);
      } else side(base,mid,0xc07a49);
    }
    if(!road && y>0) cells.push([x,y,z]);
  }
  function stairs(x,z,angle,h,low,width=2.2,length=3) {
    const n=Math.ceil((h-low)/.39),step=length/n;
    at(x,low,z,angle,()=>{
      for(let i=0;i<n;i++) wall(0,0,-(i+.5)*step,width,(h-low)*(1-i/n)+.012,step-.002,0xffdc98);
    });
  }
  stairs(0,-6,0,summit,plaza,3.6,3.55);
  stairs(19,4,-pi/2,plaza,.33,2.5,3);
  stairs(-16,3,0,knoll,plaza,1.6,1.1);
  stairs(-9,-11,0,plaza,1.68,1.6,1.6);
  stairs(-9,-13,0,1.68,.55,1.6,.9);
  stairs(-23,-7,pi/2,plaza,.14,1.8,2.3);
  for(const k of [-1,1]){
    const x=k<0?-5.2:3.64,z=-5.94,y=top(x,z);
    flag(x,y,z,3.6);
    wall(x,y,z,.82,.53,.82,cream);
    // Two masonry cheeks frame the only continuous climb to the keep.
    for(let j=0;j<3;j++){
      const h=(summit-plaza)*(3-j)/3;
      wall(k*2.18,plaza,-6.6-j*1.2,.71,h,1.19,0xe4be86);
      wall(k*2.18,plaza+h,-6.6-j*1.2,.86,.21,1.23,cream);
    }
  }

  function flag(x,y,z,h) {
    box(x,y,z,.115,h,.115,dark);
    box(x,y+h,z,.24,.25,.24,gold);
    box(x+.86,y+h-1,z,1.65,.88,.09,blue);
    box(x+1.91,y+h-1.13,z+.06,.5,.84,.09,navy);
  }
  function gate(angle) {
    at(0,0,0,angle,()=>{
      wall(0,0,-3.7,3.5,3.7,1.12,cream);
      wall(0,.01,-4.29,2.25,2.65,.15,dark);
      wall(0,.01,-4.39,1.91,2.41,.1,wood);
      for(const k of [-1,1]) {
        box(k*.22,1,-4.52,.23,.24,.19,gold);
        wall(k*1.61,.05,-4.38,.41,3.1,.57,white);
      }
      wall(0,3.12,-4.2,4,.33,1.5,gold);
      wall(0,3.45,-4.1,3.61,.45,1.35,blue);
    });
  }
  function tower(x,z,w,h,n) {
    at(x,0,z,0,()=>{
      wall(0,.03,0,w,h,w,cream);
      wall(0,h-.98,0,w+.24,.32,w+.24,0xffc057);
      for(let i=0;i<4;i++) at(0,0,0,i*pi/2,()=>{
        for(const k of [-1,1]) {
          box(k*w*.22,h-2.54,-w/2,.45,1.21,.16,navy);
          box(k*w*.22,h-2.39,-w/2-.09,.26,.87,.06,ice);
        }
      });
      wall(0,h,0,w+.85,.36,w+.85,navy);
      for(let i=0;i<n;i++){
        const a=(w+.65)*(1-i/n);
        wall(0,h+.36+i*.53,0,a,.53,a,i===n-1?gold:i%2?0x2363d4:blue);
      }
      if(n>=6) flag(0,h+.36+n*.53,0,2.3);
    });
  }
  landmark('castle',0,summit,0,0,()=>{
    wall(0,0,0,8.1,3.5,7.35,cream);
    for(let i=0;i<4;i++) gate(i*pi/2);
    tower(-3.83,-2.78,2.7,4.65,4);
    tower(3.94,-2.8,2.83,5.44,5);
    tower(-3,2.54,3.5,7.55,6);
    tower(3.57,2.75,2.92,4.31,4);
    tower(0,0,4.87,7.21,7);
    // Dog guardian above the entry, floppy ears and a double muzzle.
    at(0,3.94,-3.25,0,()=>{
      wall(0,0,0,2.94,2.52,1.67,0xffb23c);
      for(const k of [-1,1]){
        box(k*1.56,.64,0,.69,2,1.49,wood,'prop',k*.17);
        box(k*.62,1.22,-.88,.31,.44,.21,dark);
        box(k*.42,.34,-1,.82,.77,.74,cream);
      }
      box(0,.94,-1.4,.61,.41,.43,dark);
      box(0,.1,-1.17,.41,.42,.18,red);
      box(0,2.52,0,1.58,.35,.89,gold);
      for(const k of [-1,0,1]) box(k*.62,2.87,0,.34,k?.34:.61,.76,gold);
    });
  });

  function house(x,y,z,a,s,roof) {
    at(x,y,z,a,()=>{
      wall(0,0,0,3.9,2.53,3.18,cream);
      wall(0,.01,-1.62,1.31,1.94,.17,wood);
      box(.41,.85,-1.74,.2,.18,.16,gold);
      for(const k of [-1,1]) {
        box(k*1.31,.98,-1.61,.74,.84,.14,navy);
        box(k*1.31,1.07,-1.7,.56,.62,.1,0xffcf51);
        box(k*1.91,.94,0,.23,.95,1,navy);
        box(k*.88,1,1.59,.74,.88,.15,navy);
      }
      for(let i=0;i<5;i++) wall(0,2.53+i*.35,0,4.63-i*.88,.35,3.96-i*.08,i===4?gold:roof);
      wall(1.23,3,.84,.6,1.37,.6,wood);
      box(1.23,4.37,.84,.72,.22,.72,cream);
    },s);
  }
  shadowless=true;
  // Four homes descend from the elder's doorstep into the drowned lane.
  house(-12.96,-.94,-15.92,-.18,.59,red);
  house(-17.21,-1.58,-16.86,.24,.56,0xd88332);
  house(-7.21,-1.33,-16.97,-.42,.54,blue);
  // Only the gable and chimney emerge above the seabed here.
  at(-14.98,-1.15,-21.56,.27,()=>{
    wall(0,-1.25,0,2.17,1.25,1.74,cream);
    for(let i=0;i<5;i++) wall(0,i*.19,0,2.62-i*.49,.19,2.21-i*.05,i===4?gold:0xbb482b);
    box(.69,.38,.32,.36,.69,.37,wood);
  });
  for(let i=0;i<6;i++) box(-17.8+i*1.49,-1.95,-18.91,.18,1.71-.16*i,.21,wood);
  shadowless=false;
  for(const [x,z,a,s,c] of village){
    house(x,top(x,z),z,a,s*.78,c);
  }
  shadowless=true;
  // Pier, piles and moorings.
  const pierZ=4, pierWidth=2.4, shipScale=5;   // a square of her deck to the land's smallest step: seven by nine of them
  for(let i=0;i<14;i++) wall(22.4+i*.79,.07,pierZ,.782,.27,pierWidth,i%2?0xde9857:0xf2b365);
  for(let i=0;i<5;i++) for(const z of [2.93,5.07]) box(22.6+i*2.49,-5,z,.31,5.78,.31,dark);
  flag(30,.34,5,3);
  shadowless=false;
  const mooring=landmarks.ship=new T.Group();
  world.add(mooring);
  const ship=LobbyDogShip(T,mooring);
  ship.ship.scale.setScalar(shipScale);
  mooring.rotation.y=-pi/2;

  // Fortune wheel, village market, postbox and treasure chests.
  // Until the player has its card only the footing is there: a stone rim, sand, and the foot of the post.
  const wheel={up:new T.Group(),footing:new T.Group()};
  landmark('wheel',-16,knoll,6,-.3,()=>{
    for(const k of [-1,1]){
      wall(0,0,.9*k,4.6,.34,.3,stone);
      wall(2.15*k,0,0,.3,.34,1.5,stone);
    }
    wall(0,0,0,4,.2,1.5,0xd9bf8c);
    box(0,.2,.36,.77,.5,.68,wood);
    flush(wheel.footing);
    wall(0,0,0,4.7,.4,2.15,wood);
    box(0,.4,.36,.77,3.2,.68,red);
    for(let i=0;i<16;i++){
      const a=i*pi/8, b=(i+1)*pi/8;
      const p=(angle,r,z)=>new T.Vector3(-r*sin(angle),3.35+r*cos(angle),z).applyMatrix4(frame).toArray();
      // Adjacent wedges share only their radial edge, on both sides of the wheel.
      for(const [inner,outer,depth,c] of [[.32,2.34,.195,[red,gold,blue,cream][i%4]],[2.34,2.72,.29,gold]]){
        for(const sign of [-1,1]){
          const [u,v]=sign>0?[a,b]:[b,a],z=sign*depth;
          quad('prop',c,[p(u,inner,z),p(u,outer,z),p(v,inner,z),p(v,outer,z)]);
          if(inner===2.34) quad('prop',gold,[p(u,inner,z),p(v,inner,z),p(u,inner,sign*.195),p(v,inner,sign*.195)]);
        }
        quad('prop',c,[p(a,outer,-depth),p(b,outer,-depth),p(a,outer,depth),p(b,outer,depth)]);
        full+=12;
      }
    }
    box(0,2.76,0,1.16,1.16,.84,navy,'prop',pi/4);
    box(0,2.99,-.54,.72,.72,.28,gold);
    flush(wheel.up);
  },.72);
  landmarks.wheel.add(wheel.up,wheel.footing);
  wheel.footing.visible=false;
  function fruitCrate(x,y,z,c){
    box(x,y,z,1.13,.53,.84,wood);
    for(const i of [-1,0,1]) for(const k of [-1,1])
      box(x+.34*i,y+.53,z+.19*k,.31,.26+.05*k,.32,c);
  }
  function fish(x,y,z){
    box(x,y,z,.65,.29,.21,0x87cfdf);
    box(x+.42,y-.05,z,.19,.4,.16,0x408198);
    box(x-.18,y+.16,z,.09,.09,.25,navy);
  }
  landmark('market',11,plaza,12,pi,()=>{
    for(const k of [-1,1]) box(k*1.69,0,.25,.14,2.46,.14,dark);
    for(let i=-3;i<=3;i++){
      box(i*.57,2.43,0,.566,.31,2.58,i%2?red:cream);
      box(i*.57,2.08,-1.19,.566,.35,.17,i%2?red:cream);
    }
    wall(0,0,-.46,3.06,.61,1.1,wood);
    fruitCrate(-.89,.61,-.46,gold);
    fruitCrate(.28,.61,-.46,red);
    fish(1.24,.64,-.67);
    dog(.55,0,.56,.1,blue,'vendor');
    dog(-.8,0,-1.61,pi,red,'customer');
  });
  at(-17,plaza,-3,0,()=>{
    box(0,0,0,.41,1.1,.43,wood);
    box(0,1,0,1.7,1.3,1,red);
    box(0,1.78,-.51,1.32,.2,.1,dark);
    box(0,2.3,0,1.86,.24,1.14,cream);
  });
  // A freestanding treasure shop faces the sea at the end of the plaza.
  const shopX=10.5,shopZ=-13;
  function chest(x,y,z,s,c){
    at(x,y,z,0,()=>{
      box(0,0,0,2,.85,1.31,c);
      box(0,.85,0,2.08,.16,1.4,gold);
      box(0,1.01,0,1.99,.31,1.33,c);
      box(0,1.32,0,1.96,.2,1.02,c);
      box(0,.55,-.73,.54,.62,.16,gold);
      box(0,.72,-.83,.16,.21,.06,dark);
    },s);
  }
  landmark('chests',shopX,plaza,shopZ,-.13,()=>{
    wall(0,0,0,5.68,.18,4.45,0xffdf97);
    wall(0,.18,-.61,4.83,.64,1.28,wood);
    wall(0,.82,-.61,5.01,.15,1.45,0xe8a659);
    wall(0,.18,.7,1.42,.24,1.12,wood);
    for(const k of [-1,1]) box(k*2.25,.18,.87,.22,2.49,.23,dark);
    for(let i=-3;i<=3;i++){
      const c=i%2?0x8341bc:0xffe4a1;
      wall(i*.77,2.67,.62,.766,.29,2.61,c);
      box(i*.77,2.31,-.61,.766,.36,.16,c);
    }
    wall(0,2.96,.62,3.05,.15,1.91,navy);
    chest(0,3.11,.62,1.17,red);
    chest(-1.57,.97,-.57,.69,blue);
    chest(1.51,.97,-.57,.67,0x913bbb);
    dog(0,.42,.51,.04,blue,'vendor');
    dog(.26,.18,-1.81,pi,red,'customer');
  });

  function dog(x,y,z,a,c,role='idle') {
    at(x,y,z,a,()=>{
      const elder=role==='elder',root=new T.Bone(),b=batch(residentMode);
      frame.decompose(root.position,root.quaternion,root.scale);
      castingResident=true;
      function part(parent,x,y,z,draw){
        const joint=new T.Bone(),first=b.vertices.length/3;
        parent.add(joint);
        joint.position.set(x,y,z);
        draw();
        (b.parts??=[]).push({joint,first,end:b.vertices.length/3});
        return joint;
      }
      // What of them never moves hangs on one joint for all in the batch: theirs, not the stall's or the boat's, so the game can take them away whole.
      function still(draw){
        const first=b.vertices.length/3;
        draw();
        (b.parts??=[]).push({joint:b.stands??=new T.Bone(),first,end:b.vertices.length/3});
      }
      if(role!=='carry') still(()=>{for(const k of [-1,1]) box(.16*k,0,0,.21,.24,.29,wood)});
      const torso=part(root,0,.22,0,()=>box(0,.22,0,.55,.53,.41,c));
      const head=part(torso,0,.53,0,()=>{
        box(0,.75,0,.78,.65,.58,elder?white:0xffb750);
        for(const k of [-1,1]){
          box(k*.4,.91,0,.21,.46,.49,elder?stone:wood);
          box(k*.18,1.06,-.3,.085,.11,.06,dark);
        }
        box(0,.82,-.32,.44,.23,.23,cream);
        box(0,.98,-.45,.15,.11,.07,dark);
        if(elder) box(0,.56,-.25,.39,.31,.24,white);
        if(role==='harvest'){
          box(0,1.4,0,1.46,.13,1.32,gold);
          box(0,1.53,0,.96,.24,.84,0xe9aa3a);
        }
      });
      const tail=part(torso,0,.13,.16,()=>{
        box(0,.29,.36,.15,.16,.44,elder?white:wood);
        box(0,.4,.51,.18,.17,.17,cream);
      });
      const arms=[-1,1].map(k=>part(torso,k*.35,.41,-.09,()=>{
        box(k*.35,.39,-.09,.17,.31,.19,c);
        box(k*.35,.24,-.09,.15,.17,.17,cream);
        if(k<0) return;
        if(role==='sword'){
          box(.35,.27,-.76,.12,.13,1.76,wood);
          box(.35,.24,-.39,.44,.26,.1,gold);
        }
        if(role==='fisher'){
          box(.35,.27,-1.26,.065,.08,2.7,wood);
          box(.35,.27,-2.63,.11,.1,.14,red);
        }
        if(role==='teacher') box(.35,.28,-.57,.06,.08,1.26,gold);
        if(role==='harvest'){
          box(.35,.3,-.6,.09,.1,1.46,wood);
          box(.35,.12,-1.28,.4,.33,.09,navy);
        }
      }));
      const line=role==='fisher'?part(arms[1],0,-.31,-2.54,()=>{
        box(.35,-.68,-2.63,.023,1,.023,cream);
      }):null;
      // The pail hangs between both paws, and its water flies in lumps that wait under the ground meanwhile.
      const pail=role==='bail'?part(arms[1],-.35,-.29,0,()=>{
        box(0,.03,-.09,.48,.34,.42,wood);
        box(0,.29,-.09,.52,.07,.46,stone);
        box(0,.34,-.09,.38,.04,.32,0x7fdcf0);
      }):null;
      const drops=role==='bail'?[.27,.21,.24,.16,.18].map((s,i)=>
        part(root,0,0,0,()=>box(0,-s/2,0,s,s,s,i%2?0xe9fbff:0x7fdcf0))):null;
      if(elder) still(()=>{
        box(.54,0,-.23,.09,1.12,.09,wood);
        box(.5,1.12,-.2,.15,.14,.16,gold);
      });
      castingResident=false;
      root.updateMatrixWorld(true);
      residents.push({root,torso,head,tail,arms,line,pail,drops,role,colour:c,phase:residents.length*2.4});
    });
    return residents.at(-1);
  }
  // Eased through [moment, value] stops of a motion that comes round, u from 0 to 1.
  function along(u,...stops){
    for(let i=1;i<stops.length;i++) if(u<=stops[i][0]){
      const [a,from]=stops[i-1],[b,to]=stops[i],k=(u-a)/(b-a);
      return from+(to-from)*k*k*(3-2*k);
    }
    return stops.at(-1)[1];
  }
  // Everything here comes round within the eight seconds the bake loops.
  function poseResidents(t){
    for(const {root,torso,head,tail,arms:[left,right],line,pail,drops,role,phase,hold=0,stride=0} of residents){
      const slow=t*pi/2+phase,sway=sin(slow),work=.5+.5*sin(2*slow);
      const lift=Math.pow(.5+.5*sin(slow*1.5),4);
      torso.rotation.x=.04*sway;
      torso.position.y=.22+.017*sin(1.5*slow);
      head.rotation.set(.07*sin(slow*1.5),.29*sway,.045*cos(slow));
      tail.rotation.y=.64*sin(2*pi*t+phase);
      left.rotation.x=.24+.14*sway;
      right.rotation.set(.24-.14*sway,0,0);
      switch(role){
        case 'sword': {
          const swing=Math.pow(work,3);
          torso.rotation.x=-.32*swing;
          // Keep the blade's absolute pitch above horizontal even in the lunge.
          right.rotation.x=1.56-1.52*swing-torso.rotation.x;
          torso.rotation.y=.48*(swing-.5);
          head.rotation.y=-torso.rotation.y;
          break;
        }
        case 'fisher':
          right.rotation.x=.34+.06*sway+.41*lift;
          torso.rotation.x=-.13+.12*lift;
          head.rotation.x=-.23+.13*lift;
          // Counter-rotate the fishing line so it hangs down to the water.
          line.rotation.x=-right.rotation.x-torso.rotation.x;
          line.scale.y=root.position.y+torso.position.y+.41*cos(torso.rotation.x)
            +.09*sin(torso.rotation.x)-.31*cos(line.rotation.x)-2.54*sin(line.rotation.x);
          break;
        case 'harvest':
          torso.rotation.x=-.13-.47*work;
          right.rotation.x=.69-.21*work;
          left.rotation.x=.75;
          break;
        case 'teacher':
          right.rotation.x=.93+.56*work;
          right.rotation.y=.57+.39*work;
          torso.rotation.y=.22+.35*sway;
          break;
        case 'pupil':
          right.rotation.x=1.44+1.35*lift;
          head.rotation.x=-.35+.65*lift;
          left.rotation.x=1.44;
          break;
        case 'pick': right.rotation.x=1.15+1.34*work; head.rotation.x=.31*work; break;
        case 'vendor': case 'wave':
          right.rotation.x=2.32+.52*sway;
          right.rotation.z=.42+.37*sin(1.5*pi*t+phase);
          break;
        case 'customer': case 'elder': head.rotation.x=-.23*work; break;
        case 'carry':
          left.rotation.x=1.35*hold+.46*stride*(1-hold);
          right.rotation.x=1.35*hold-.46*stride*(1-hold);
          break;
        case 'bail': {
          // Stoop and fill, heave it up, fling it out to sea. Two seconds, so it comes round within the baked eight.
          const u=(t/2+phase*.37)%1;
          torso.rotation.x=along(u,[0,-.1],[.28,-.72],[.36,-.72],[.54,.16],[.66,-.26],[1,-.1]);
          const reach=along(u,[0,.7],[.28,.5],[.36,.6],[.54,1.25],[.66,2],[1,.7]);
          left.rotation.x=right.rotation.x=reach-torso.rotation.x;
          pail.rotation.x=along(u,[0,0],[.18,-.7],[.34,0],[.54,.15],[.66,-1.7],[.8,-1.4],[1,0])-reach;
          head.rotation.set(-.5*torso.rotation.x,0,0);
          drops.forEach((drop,i)=>{
            const f=(u-.6)*2-.035*i;
            if(f<0||f>.62){drop.position.set(0,-3,0);return}
            drop.position.set((i-2)*.1*(1+3*f),1.05+(2.3+.22*(i%3))*f-5.6*f*f,-.75-(2.5+.3*((i*2)%5))*f);
            drop.rotation.set(5*f+i,3*f,0);
          });
          break;
        }
        case 'peek': {
          // Up out of his hole, a look to either side, and down again.
          const u=(t/8)%1;
          const up=along(u,[0,0],[.3,0],[.36,.45],[.44,.45],[.5,1],[.84,1],[.88,0],[1,0]);
          torso.position.y=.22+.92*up;
          head.rotation.set(0,along(u,[0,0],[.5,0],[.58,.75],[.66,.75],[.74,-.75],[.8,-.75],[.84,0],[1,0]),0);
          left.rotation.x=right.rotation.x=1.5*up;   // on the rim; by his sides below, or they stick out of the bank
          break;
        }
        case 'sort':
          torso.rotation.x=-.44*work;
          left.rotation.x=right.rotation.x=.69+.74*work;
          break;
      }
      root.updateMatrixWorld(true);
    }
  }
  for(const [x,z,a] of [[7.8,-10,.7],[-5.5,-9,2],[-16,-1.55,-1],[14,1,.1],[17,4,2],[-6,0,1],[0,12,1]])
    dog(x,top(x,z),z,a,rand()<.5?blue:red);
  shadowless=true;
  // A makeshift landing lets the elder reach the village at high tide.
  for(let i=0;i<5;i++) wall(-9.76-i*.39,.39-i*.16,-15,.38,.19,1.49,0xd58c49);
  for(const z of [-14.4,-15.6]) box(-11.32,-.94,z,.15,1.25,.17,wood);
  shadowless=false;
  // On a pivot of his own: he comes down to the pier for the homecoming.
  landmark('elder',-9.35,.55,-14.48,0,()=>dog(0,0,0,0,navy,'elder'));
  landmarks.elder.rotation.y=.6;
  dog(31.7,.34,3.4,.2,blue,'wave');

  // Village well. Leave the opening clear below the windlass.
  at(-13.67,plaza,-2.48,-.25,()=>{
    wall(0,0,0,3.42,.2,3.26,0xd9b584);
    for(let i=0;i<8;i++) at(0,0,0,i*pi/4,()=>{
      wall(0,.2,-1,.68,.69,.33,stone);
      wall(0,.89,-1,.65,.17,.4,cream);
    });
    box(0,.24,0,1.52,.28,1.52,0x1babb9);
    for(const k of [-1,1]) box(k*1.28,.2,0,.19,2.46,.2,dark);
    box(0,2,0,3.14,.21,.24,wood);
    box(0,1.28,0,.055,.72,.06,cream);
    box(0,.92,0,.52,.46,.5,wood);
    for(let i=0;i<4;i++) wall(0,2.66+i*.28,0,3.4-i*.13,.28,2.53-i*.64,i===3?gold:0x159499);
  });

  // Schoolyard and a bell above the classroom.
  at(-12,plaza,13.34,pi,()=>{
    wall(0,0,0,7.52,.08,6.27,0xf1cc87);
    wall(0,.08,1.22,5.34,2.5,2.58,cream);
    wall(0,.08,-.12,1.18,1.97,.16,wood);
    for(const k of [-1,1]){
      for(const z of [-.1,2.55]) box(k*1.68,1,z,1.32,.92,.14,navy);
      box(k*.41,3.68,1.2,.15,1.23,.16,wood);
    }
    for(let i=0;i<4;i++) wall(0,2.58+i*.31,1.22,5.94-i*.1,.31,3.14-i*.67,red);
    wall(0,4.91,1.2,1.63,.28,1.48,blue);
    wall(0,5.19,1.2,.9,.29,.84,navy);
    box(0,4.24,1.2,.52,.67,.57,gold);
    box(0,4.08,1.2,.78,.16,.71,gold);
    // Blackboard, teacher and pupils at outdoor desks.
    box(-1.66,.74,-.38,1.94,1.24,.16,0x165844);
    for(const k of [-1,1]) box(-1.66+k*.82,.08,-.31,.09,.84,.14,wood);
    dog(-.16,.08,-.65,.63,navy,'teacher');
    for(let i=0;i<3;i++){
      const x=-2.42+i*1.26;
      box(x,.08,-1.74,1.08,.55,.47,wood);
      box(x,.63,-1.74,.66,.05,.35,white);
      at(x,.08,-2.57,pi,()=>dog(0,0,0,0,i===1?blue:red,'pupil'),.67);
    }
  });

  // Practice yard at the western foot of the keep.
  at(-12.39,plaza,-8.53,.025,()=>{
    wall(0,0,0,7.35,.09,4.67,0xddad68);
    for(const k of [-1,1]){
      const x=k*2.31;
      box(x,.09,1.34,.21,2.19,.24,wood);
      for(let i=0;i<3;i++) box(x,1.12+i*.21,1.15-i*.14,1.44-i*.42,1.44-i*.42,.16,i===1?white:red);
      at(x,.09,-1.03,pi+k*.21,()=>{
        dog(0,0,0,0,blue,'sword');
      });
    }
    box(0,.09,.68,.38,2.11,.4,wood);
    box(0,1.34,.68,2,.28,.35,0xcd843e);
    box(0,1.87,.68,.88,.83,.78,0xeeb446);
    box(0,2.7,.68,1.22,.14,1.18,red);
    dog(.18,.09,-1.52,pi,navy);
  });

  // Two rows of fruit trees on the north-west bench, above the fishing lane.
  for(let j=0;j<2;j++) for(let i=0;i<3;i++){
    const fruit=j?0xff8424:0xf33922;
    at(-24.3+3.44*i,plaza,10.54+3.73*j,.2*i-.3*j,()=>{
      box(0,0,0,.45,1.61,.49,wood);
      box(0,1.27,0,2.62,1.22,2.25,j?0x428833:0x469d38);
      box(.11,2.49,0,1.92,.73,1.83,j?0x78b72e:0x85d244);
      for(const k of [-1,1]){
        box(.59*k,1.54+.23*k,1.13,.44,.44,.36,fruit);
        box(.63*k,1.94-.22*k,-1.14,.45,.45,.32,fruit);
        box(k*1.29,1.61,-.16,.36,.46,.45,fruit);
        box(.27*k,2.56,k*.9,.38,.4,.32,fruit);
      }
    },.87+i*.07);
  }
  for(let i=0;i<7;i++) box(-25.7+i*1.63,plaza,15.76,.15,1,.15,wood);
  box(-20.8,plaza+.55,15.66,10.22,.21,.13,0xd58c49);
  dog(-21.69,plaza,12.18,-.69,blue,'pick');
  fruitCrate(-22.89,plaza,12.3,red);
  fruitCrate(-17.19,plaza,12.39,gold);

  shadowless=true;
  // Shore-side fish drying rack and timber landing.
  for(let i=0;i<12;i++) wall(-26.35-i*.66,-.08,-7,.654,.24,1.83,i%2?0xd18d54:0xf1b569);
  for(const k of [-1,1]){
    for(let i=0;i<4;i++) box(-27.46-i*1.92,-5,-7+k*.75,.21,5.47,.21,wood);
    box(-25.05+k*1.43,.14,-9.51,.14,1.86,.16,dark);
  }
  box(-25.05,1.77,-9.58,3.25,.13,.16,wood);
  for(let i=0;i<5;i++) at(-26.11+i*.55,1.42,-9.62,0,()=>{
    box(0,-.38,0,.26,.76,.18,0x87cfdf);
    box(0,.24,0,.37,.15,.22,0x408198);
  });
  dog(-26.18,.14,-8.63,-.36,red,'sort');
  dog(-30,.16,-7,pi/2,blue,'sort');
  for(let i=0;i<2;i++){
    box(-32+i*1.08,.16,-7,1,.48,.93,wood);
    fish(-32+i*1.08,.64,-7);
  }

  shadowless=false;
  // The lower plots are still under water while the top crop is ready to harvest.
  paddies.forEach(([l,r,s,n,h],i)=>{
    const x=(l+r)/2,z=(s+n)/2,w=r-l;
    wall(x,h,z,w-.65,.045,n-s-.66,0x52c5bc);
    for(const k of [-1,1]){
      wall(x,h,z+k*1.82,w-.02,.22,.35,0xbb903e);
      wall(x+k*(w/2-.19),h,z,.37,.22,3.26,0xa7b438);
    }
    // What grows is drawn with the ground ('floor'): it takes shadows and casts none.
    for(let row=0;row<4;row++) for(let a=l+.88;a<r-1.25;a+=.73){
      const b=s+.94+row*.71,t=.05*sin(a*11+row*4);
      if(i===2){
        box(a,h+.045,b,.23,.38+t,.21,0x8ccd36,'floor');
        box(a+.15,h+.045,b+.06,.12,.32,.15,0xb5e739,'floor',-.4);
      }else{
        box(a,h+.045,b,.57,.55+t,.48,i?0x81b62d:0xd1ac2b,'floor');
        box(a+.05,h+.595+t,b,.48,.3,.42,i?0xb9df42:0xffdc48,'floor');
      }
    }
    if(i<2) stairs(paddies[i+1][1]-.78,s-.01,0,h+.22,paddies[i+1][4]+.22,.72,1.06);
  });
  at(-19.69,1.695,-14,.58,()=>{
    dog(0,0,0,0,navy,'harvest');
  });
  stairs(-24,-12,pi,1.87,.14,1.25,1.54);

  // Striped harbour light on the southern headland.
  landmark('lighthouse',19,1.68,-16,-.19,()=>{
    wall(0,0,0,4.49,.53,4.49,stone);
    wall(0,.53,0,3.8,.39,3.8,navy);
    for(let i=0;i<5;i++) wall(0,.92+i*1.44,0,3.35-i*.3,1.44,3.35-i*.3,i%2?red:white);
    wall(0,.92,-1.72,1.12,1.87,.19,navy);
    box(.31,1.72,-1.87,.15,.16,.16,gold);
    for(let i=0;i<4;i++) at(0,0,0,i*pi/2,()=>{
      box(0,4.08,-1.39,.47,.77,.17,navy);
      box(0,6.96,-1.1,.43,.73,.15,navy);
      box(1.02,8.46,1.02,.14,1.94,.14,navy);
      for(let k=-1;k<=1;k++) box(k*1.08,8.46,-1.61,.09,.65,.1,navy);
      box(0,9.11,-1.61,i%2?3.06:3.39,.12,.13,navy);
    });
    wall(0,8.12,0,3.6,.34,3.6,navy);
    wall(0,10.4,0,3.31,.25,3.31,navy);
    wall(0,10.65,0,2.91,.49,2.91,red);
    wall(0,11.14,0,1.89,.47,1.89,red);
    box(0,11.61,0,.7,.46,.7,gold);
  });

  // Leave the pedestal clear until the relic is designed.
  const shrineY=plaza+.08;
  wall(0,plaza-.08,-12,9,.16,7.4,0xfbe0af);
  at(0,shrineY,-12,0,()=>{
    wall(0,0,0,4.32,.34,4.32,stone);
    wall(0,.34,0,3.4,.34,3.4,cream);
    wall(0,.68,0,2.5,.52,2.5,navy);
    wall(0,1.2,0,2.72,.16,2.72,gold);
    wall(0,1.36,0,2.45,.08,2.45,navy);
  });

  // The gardens follow the actual ledges; the central ceremonial route stays clear. Drawn with the ground, as the crops are: no shadow of their own.
  function flowers(x,z,n,angle,c){
    at(x,top(x,z),z,angle,()=>{
      box(0,0,0,n*.55,.43,.61,0x398338,'floor');
      for(let i=0;i<n;i++){
        const u=(i-(n-1)/2)*.55;
        box(u,.43,i%2?.12:-.12,.42,.23,.36,i%3?c:white,'floor');
      }
    });
  }
  flowers(-3.98,-7.44,4,0,gold);
  flowers(-3.64,-6.43,3,0,red);
  flowers(-7.96,-4.05,5,pi/2,0xff8092);
  flowers(-10.42,-.18,6,pi/2,gold);
  flowers(-11.5,-1.49,5,pi/2,red);
  flowers(3.64,-6.64,3,0,gold);
  flowers(9.58,-2.28,6,pi/2,red);
  flowers(10.46,2.86,7,pi/2,white);
  flowers(1.21,8.47,7,0,gold);
  flowers(-2.98,7.49,6,0,0xff7fad);
  // A shaded bench looks north over the schoolyard.
  at(1,7.1,6.46,0,()=>{
    for(const k of [-1,1]){
      box(k*1.67,0,0,.17,2.12,.2,wood);
      box(k*1.08,0,0,.17,.45,.5,dark);
    }
    box(0,.45,0,2.85,.17,.69,wood);
    box(0,.62,-.32,2.84,.48,.13,wood);
    box(0,2.12,0,4.21,.17,.45,dark);
    for(let i=-3;i<=3;i++){
      box(i*.61,2.29,0,.59,.22,1.54,wood);
      box(i*.61,2.51,0,.6,.28+.13*cos(i),1.38,i%2?0x76bc38:0x489745);
      if(i%2) box(i*.61,2.14,.69,.31,.62,.27,0xaa77d8);
    }
  });
  // Spring water descends the south-east face, widening at each pool.
  const springTime={value:0};
  for(let i=0;i<4;i++){
    const z=-5-i,y=top(6,z+.5),below=top(6,z-.5),w=1.28+i*.13;
    box(6,y,z+.37,w,.13,1.26,0x43cfe4,'spring');
    box(6,below+.12,z-.12,w-.03,y-below,.25,0x45cde6,'spring');
    for(const k of [-1,1]) box(6+k*.91,y,z+.4,.23,.27,.94,stone);
    box(6,below+.13,z-.32,w+.08,.085,.25,0xdcffff);
  }
  box(6,plaza,-9,2.88,.13,2,0x3cc7d8,'spring');
  for(const k of [-1,1]) box(6+k*1.35,plaza,-9.01,.23,.26,2.04,stone);
  box(6,plaza,-10.18,2.96,.26,.25,stone);

  // The harbour lookout has an open timber frame so the island is still
  // visible through the tower on the eastward part of the orbit.
  const deckY=12.6;
  landmark('lookout',20,plaza,10,-.27,()=>{
    wall(0,0,0,4.3,.45,4.3,stone);
    for(const x of [-1.42,1.42]) for(const z of [-1.42,1.42]){
      wall(x,.45,z,.79,.84,.79,cream);
      box(x,1.29,z,.43,deckY-1.29-.4,.43,wood);
      box(x,deckY,z,.27,2.87,.27,dark);
    }
    for(let i=0;i<4;i++) at(0,0,0,i*pi/2,()=>{
      for(let j=0;j<3;j++){
        const base=1.29+3.71*j;
        box(0,base,-1.43,i%2?2.35:3.59,.32,.5,dark);
        box(0,base+.22,-1.46,.26,4.15,.27,0xd78a47,'prop',(j%2?1:-1)*.68);
      }
      for(let j=-2;j<=2;j++) if(i!==1||j!==0) box(j*.92,deckY,-2.21,.14,1,.14,cream);
      if(i===1){
        for(const k of [-1,1]){
          box(k*1.39,deckY+.96,-2.21,1.42,.17,.21,wood);
          box(k*.56,0,-2.56,.16,deckY+.92,.19,wood);
        }
        for(let j=0;j<23;j++) box(0,.34+j*.54,-2.61,1.03,.13,.15,0xffc36e);
      } else box(0,deckY+.96,-2.21,i%2?4.2:4.63,.17,.21,wood);
    });
    wall(0,deckY-.58,0,4.98,.36,4.98,dark);
    wall(0,deckY-.22,0,4.84,.22,4.84,0xe7a55d);
    dog(-.72,deckY,-.96,-.22,blue);
    // Brass telescope pointing out to sea.
    at(.72,deckY,-1.48,-.5,()=>{
      box(0,0,0,.2,1.39,.2,dark);
      box(0,1.26,-.18,.46,.46,1.38,gold);
      box(0,1.18,-1,.65,.63,.38,navy);
      box(0,1.26,-1.22,.46,.46,.11,ice);
    });
    wall(0,deckY+2.87,0,5.36,.28,5.36,navy);
    for(let i=0;i<5;i++){
      const w=4.98-i*.96;
      wall(0,deckY+3.15+i*.46,0,w,.46,w,i===4?gold:i%2?0x118487:0x1bb9ab);
    }
    flag(0,deckY+5.45,0,2.14);
  });
  shadowless=true;
  for(const [x,z] of [[-6.8,-4.9],[7.7,-3.1],[-8.7,1.2],[-4.9,6.3],[3.7,7.4],[8.7,3.7]]){
    at(x,top(x,z),z,.23,()=>{
      box(0,0,0,1.28,.65,1.04,0x348b43);
      box(.18,.65,0,.84,.38,.78,0x7ccc38);
      box(-.57,.59,-.3,.29,.31,.28,0xffca43);
    });
  }
  shadowless=false;
  // Groves leave four clear approach roads and low outer plots.
  const occupied=[];
  function groveSite(x,z,radius){
    const y=top(x,z);
    if(y<0||path(x,z)||occupied.some(([a,b])=>hypot(a-x,b-z)<2.6)) return false;
    if(abs(x-shopX)<5.4 && z< -8 || abs(x)<6&&z< -8 || abs(x+9)<2 && z< -9 ||
       abs(x)<11 && abs(z)<10 || x< -7&&x> -17&&(z>8||z<0) ||
       x< -15 && (z>8 || z< -4) || hypot(x-19,z+16)<4) return false;
    if([...village,[20,10],[11,12],[-16,6],[-10,-14]].some(([a,b])=>hypot(a-x,b-z)<3.4)) return false;
    // Test the whole rotated crown, not just the tile under the trunk.
    for(let i=Math.floor(x-radius);i<=Math.floor(x+radius);i++)
      for(let j=Math.floor(z-radius);j<=Math.floor(z+radius);j++)
        if(top(i,j)-mound(i,j)>y) return false;
    return true;
  }
  function tree(x,z,angle,scale,pine){
    const radius=(pine?1.24:1.345)*scale*(cos(angle)+sin(angle));
    if(!groveSite(x,z,radius)) return;
    occupied.push([x,z]);
    if(abs(x-1)<2.4&&z>13) x-=3;   // clear of the steps down to the pontoon
    at(x,top(x,z),z,angle,()=>{
      box(0,0,0,.47,1.62,.52,wood);
      for(let j=0;j<3;j++){
        const w=(pine?2.48:2.69)-j*(pine?.77:.49);
        box(0,1.18+j*.82,0,w,.82,w*.94,(pine?[0x197961,0x20965c,0x53bc53]:[0x379738,0x67bf31,0xa5e041])[j]);
      }
    },scale);
  }
  for(const [cx,cz] of [[-24,5],[-19,-8],[-8,-11],[7,-12],[17,-10],[20,9],[2,15],[-13,13],[-22,-4],[12,6],[-7,5],[6,5]]){
    for(let i=0;i<24;i++){
      const x=Math.floor(cx+rand()*7-3)+.5,z=Math.floor(cz+rand()*6-3)+.5,y=top(x,z);
      if(!groveSite(x,z,.48)) continue;
      const angle=rand(),scale=(.58+rand()*.52)*(y<1?.7:1),pine=rand()<.4;
      tree(x,z,angle,scale,pine);
    }
  }
  tree(-24.5,-3.5,.16,.68,true);
  tree(-28.5,2.5,.23,.56,false);
  for(const [x,y,z] of cells) if(rand()<.105 && y-mound(x,z)<4 && !(abs(x)<8 && z< -8) && !(x< -8&&(z<0||z>8))) {
    const tuft=rand()<.28?white:0x5ea334;
    if(!(x>5&&x<13&&z>17)) box(x,y,z,.31,.16,.29,tuft,'floor');   // none on the doorsteps of the burrows
  }
  // How deep the floor lies below the sea, 0 for land, two texels to a cell; softened under the water, so that no step of it shows.
  const Blocks=+new URLSearchParams(location.search).get('blocks')||0;   // the sea's floor in squares
  // The point under the lighthouse is a reef: why it stands there.
  const reefAt=(x,z)=>Math.min(.9,Math.max(0,1.9-hypot(x-21,z+18)/8));
  let spurs;
  const DepthN=256,depths=new Uint8Array(DepthN*DepthN);
  {
    const deep=SeaBed({n:DepthN,step:.5,x0:-DepthN/4,z0:-DepthN/4,blocks:Blocks,rough:reefAt,clear:(x,z)=>x>16&&z>-11&&z<8 || x<-6&&x>-21&&z<-12,land:(x,z)=>{const h=top(x,z);return h>-4?h-sea:null}});   // sea-bed.js
    for(let j=0;j<DepthN;j++) for(let i=0;i<DepthN;i++){
      const at=j*DepthN+i,x=(i+.5-DepthN/2)/2,z=(j+.5-DepthN/2)/2,h=top(x,z);
      if(h>-4) deep[at]=h>=0?0:sea-h;   // the ledge along the shore, the streets under water
      else if(x>-19&&x<-8&&z<-19&&z>-24) deep[at]=Blocks?2:Math.min(1.9,deep[at]);   // the drowned lane lies at the foot of its sunken house, neither deeper nor over its walls
      else if(Blocks&&z<-18&&z>-26&&x>-22&&x<-4) deep[at]=Math.max(x>-20&&x<-6?2:1.3,deep[at]);   // and the floor comes down to it in a step, from both sides
    }
    spurs=deep.spurs||[];
    deep.forEach((d,i)=>depths[i]=Math.round(d*255/6));
  }
  const bedAt=(x,z)=>{
    if(Math.max(abs(x),abs(z))>=DepthN/4) return 5.2;   // out at sea
    if(Blocks) [x,z]=[x,z].map(v=>(Math.floor(v/Blocks)+.5)*Blocks);
    const d=depths[Math.floor(z*2+DepthN/2)*DepthN+Math.floor(x*2+DepthN/2)]*6/255;
    return Blocks?Math.floor(d/.8)*.8+.4:d;
  };
  shadowless=true;
  const rocks=[];
  for(let i=0;i<230;i++){
    const a=rand()*2*pi;
    let r=40;
    while(r>1 && radius(r*cos(a),r*sin(a))>1) r-=.5;
    r+=.35+rand()*rand()*3;
    const x=r*cos(a),z=r*sin(a);
    if(top(x,z)>0 || x>18&&z>=-9&&z<6 || x< -5&&x> -20&&z< -12 || x< -25&&z< -1&&z> -15) continue;
    const s=.6+rand()*1.6,angle=rand(),color=rand()<.5?stone:0x748085;
    // It lies on the floor, its foot sunk in it, no taller than it is wide. Out where it is deep there is none.
    const deep=bedAt(x,z),h=s*(.68+.3*rand());
    if(deep>2.6 || x>-9&&x<8&&z>17.5 || rocks.some(([u,v,t])=>hypot(x-u,z-v)<(s+t)*.55)) continue;
    rocks.push([x,z,s]);
    const level=abs(sea-deep+h*.78-top(x,z))<.03||[.55,1.68].some(y=>abs(sea-deep+h*.78-y)<.03) ? .05 : 0;   // its top not in the plane of the land's
    at(x,sea-deep-h*.22-level,z,angle,()=>box(0,0,0,s,h,s*.84,color));
  }
  // The longest spurs come up out of the sea: one crag each, in steps like the land's, its high side toward the open water.
  for(const [i,o] of [...spurs].sort((a,b)=>b.long-a.long).slice(0,4).entries()){
    const k=o.long*.55,cx=Math.round(o.x+o.u*k),cz=Math.round(o.z+o.v*k),peak=[3.1,2.2,2.7,1.5][i],reach=[3.4,3,2.6,2.8][i];
    for(let a=-5;a<=5;a++) for(let b=-5;b<=5;b++){
      const x=cx+a+.5,z=cz+b+.5,along=(a+.5)*o.u+(b+.5)*o.v,side=(b+.5)*o.u-(a+.5)*o.v;
      const far=hypot((along-.8)*(along>.8?1.5:.72),side*1.1)/reach+.13*sin(a*2.3+b*1.1+i)+.1*sin(b*2.9-a);
      if(far>1 || top(x,z)>-4) continue;
      const up=Math.max(.25,Math.round(peak*(1-far)*1.5/.6)*.6-.2),foot=bedAt(x,z)+.15;
      box(x,sea-foot,z,1,foot+Math.min(peak,up),1,up>peak*.7?0x93908a:up>.5?stone:0x748085);
      rocks.push([x,z,1]);
    }
  }
  // The reef's own boulders: big ones close in, some standing out of the water, smaller ones further off.
  if(Blocks) for(let i=0;i<150;i++){
    const roll=k=>{const v=sin(i*91.7+k*47.3)*43758.5453;return v-Math.floor(v)};
    const x=8+roll(1)*26,z=-31+roll(2)*26;
    if(top(x,z)>-4 || roll(3)>reefAt(x,z)) continue;
    let out=1;
    while(out<9 && ![0,1,2,3,4,5,6,7].some(k=>top(x+out*cos(k*pi/4),z+out*sin(k*pi/4))>-4)) out++;
    const s=(1.1+1.5*roll(4))*(out<5?1:.75),deep=bedAt(x,z),h=Math.min(s*1.15,deep+.9*roll(5));
    if(out>8 || deep>3 || rocks.some(([u,v,t])=>hypot(x-u,z-v)<(s+t)*.5)) continue;
    rocks.push([x,z,s]);
    at(x,sea-deep-.15,z,roll(6),()=>box(0,0,0,s,h+.15,s*(.7+.3*roll(7)),roll(8)<.5?stone:0x748085));
  }
  for(let i=0;i<13;i++) {
    const x=-19+i*.84,z=-19.66+sin(i)*.18;
    box(x,-2.4,z,.79,1.3+rand()*.45,.93,0x87919c);
  }
  // Further out the lane is lost: one home wholly under water, one buried to its roof. up: how much of the walls stands out of the ground.
  const sunkHome=(x,z,a,s,up,roof)=>at(x,sea-bedAt(x,z)+up*s,z,a,()=>{
    wall(0,-up-.1,0,2.17,up+.1,1.74,cream);
    if(up>.5){
      box(-.3,-up-.05,-.9,.5,up,.08,wood);
      box(.55,-.55,-.9,.42,.36,.08,navy);
    }
    for(let i=0;i<5;i++) wall(0,i*.19,0,2.62-i*.49,.19,2.21-i*.05,i===4?gold:roof);
    box(.69,.3,.32,.36,.5,.37,wood);
  },s);
  if(Blocks){
    sunkHome(-10.1,-22.3,-.33,.95,.55,blue);
    sunkHome(-18.3,-23.2,.5,.9,.08,0xd88332);
  }
  // Behind the island those the sea drove out live on it: a pontoon bridge, and makeshift homes on rafts along it.
  const deck=sea+.3,plank=i=>[0xde9857,0xf2b365,0xc98a4e][i%3];
  function pontoon(x,z,long,across){
    for(let i=0;i<long;i++){
      const u=across?x+i:x,v=across?z:z+i,low=i%3===1?-.04:0;
      wall(u,deck-.16+low,v,across?.94:1.7,.16,across?1.7:.94,plank(i*5+(i>>1)));
      if(i%3===1) for(const k of [-1,1]) box(across?u:u+k*.75,sea-.35,across?v+k*.75:v,.5,.5,.5,k>0?0x3f7fa8:0xc4572f);
    }
  }
  function rafthut(x,z,a,c,roof,cloth){
    at(x,deck,z,a,()=>{
      for(let i=0;i<4;i++) wall(-1.5+i,-.2,0,.96,.24,3.6,plank(i+2));
      for(const k of [-1,1]) for(const l of [-1,1]) box(k*1.5,-.7,l*1.35,.62,.55,.62,k===l?0x3f7fa8:0xc4572f);
      wall(0,.04,.35,2.3,1.5,1.9,c);
      box(-.25,.04,-.63,.62,1.1,.1,dark);
      box(.68,.72,-.63,.46,.42,.1,0xffcf51);
      box(-.86,.5,-.63,.44,.5,.08,cream);                 // a patch nailed on
      if(cloth) for(let i=0;i<4;i++) wall(-1.02+i*.68,1.54,.2,.68,.16,2.7,i%2?cream:roof);   // a sail for a roof
      else for(let i=0;i<3;i++) wall(0,1.54+i*.22,.35,2.8-i*.85,.22,2.4-i*.1,roof);
      box(.75,1.6,.85,.24,1,.24,dark);                    // stovepipe
      box(.75,2.6,.85,.38,.1,.38,dark);
      box(1.45,.04,-1.2,.5,.5,.5,0xae6e35);               // all they saved
    });
  }
  if(Blocks){
    // Steps of wood from the road down the bank, and two more from its edge to the pontoon.
    const head=top(1,13.5),stairs=10,tread=i=>[13.75+i*.42,Math.max(head-(i+1)*head/stairs,top(1,13.75+i*.42)+.1,top(1,13.95+i*.42)+.1)];
    for(let i=0;i<stairs;i++){const [z,y]=tread(i);wall(1,y-.16,z,1.5,.16,.41,plank(i))}
    for(const k of [-1,1]) for(const i of [0,4,9]){const [z,y]=tread(i);box(1+k*.8,y-.8,z,.13,1.65,.13,wood)}
    for(const i of [0,1]) wall(1,deck+.02,18.19+i*.38,1.5,.5-i*.25,.36,plank(i+1));
    pontoon(1,18.16,9,false);
    pontoon(-4.5,27.5,12,true);
    rafthut(-6.9,26.9,-pi/2,0xc98a4e,0x3b74b8,true);
    rafthut(-1.8,30.6,0,0xd9b27a,0xd6a23c,false);
    rafthut(4.2,30.7,0,0xb97f48,0xc8452f,true);
    rafthut(5,23.6,pi/2,0xd9b27a,0x8c6a45,false);
    // Washing strung from the one hut to the next.
    for(const k of [-.1,2.5]) box(k,deck,30.1,.12,1.9,.12,wood);
    box(1.2,deck+1.78,30.1,2.6,.04,.04,cream);
    for(const [i,c] of [red,cream,blue].entries()) box(.45+i*.75,deck+1.1,30.1,.5,.68,.05,c);
  }
  shadowless=false;
  if(Blocks){
    // Some have always lived in the ground: a home dug deep into its mound long ago, the earth thick all round, the chimney up through the grass.
    const low=top(8.5,18.5),high=top(8.5,17.5),crest=top(homeX-1,homeZ);
    {
      const x=homeX+.5,z=homeZ+.5;
      wall(x,high+1.42,z,1,crest-.28-high-1.42,1,0xd78b4c);
      wall(x,crest-.28,z,1,.28,1,0x8cce4b);
      box(x,high,z-.28,.98,1.42,.1,blue);                                       // the door, far in
      for(const y of [.22,1]) box(x,high+y,z-.21,.94,.11,.05,dark);
      box(x+.3,high+.62,z-.18,.12,.12,.08,gold);
      for(const k of [-1,1]) box(x+k*.43,high,z+.42,.13,1.3,.2,wood);
      box(x,high+1.3,z+.44,1.3,.17,.24,wood);
      box(x,high,z+.72,.72,.05,.4,0xc9a063);                                    // mat
      // A bone over the door says who lives there.
      box(x,high+1.72,z+.55,.5,.1,.1,cream);
      for(const k of [-1,1]) for(const l of [0,1]) box(x+k*.28,high+1.68+l*.09,z+.55,.13,.085,.12,cream);
      box(x-1.1,crest-.05,z-.7,.46,.62,.46,stone);
      box(x-1.1,crest+.57,z-.7,.6,.13,.6,0x93908a);
    }
    for(const i of [0,1]) wall(8.9,low-.05,18.17+i*.34,1.3,(high-low)*(2-i)/3+.05,.335,i?stone:0x93908a);
    for(const [x,z] of [[7.7,18.6],[6.4,18.3],[5.3,18.5]]) box(x,low-.02,z,.62,.07,.5,stone);
    box(9.6,high-.02,17.6,.55,.07,.46,stone);
    dog(8.35,high,17.5,pi-.3,0x3fae5a);
    // The back door of it all.
    at(4.55,low,18.36,.15,()=>{
      box(0,-.1,0,.98,.13,.9,0x2a170d);
      for(const k of [-1,1]){
        box(k*.58,-.05,.04,.28,.2,.98,stone);
        box(.03*k,-.05,k*.55,.86,.25,.26,k>0?stone:0x93908a);
      }
      dog(0,-1.52,0,pi,red,'peek');
    });
    dog(1,deck,25.2,pi,blue,'wave');
    dog(-3.3,deck,27.4,-.5,red);
    dog(6,deck,27.6,2.4,0x3fae5a);
  }
  // The drowned lane bails out its doorsteps, up to the shins, and at the blue house up to the chest.
  for(const [x,z,a,c] of [[-14.5,-17.75,-.22,blue],[-11.1,-17.6,.2,red],[-8.55,-18.2,.12,0x3fae5a]])
    dog(x,top(x,z),z,a,c,'bail');
  flush(world);
  residentMode='prop';
  let landTris=0;
  world.traverse(m=>{landTris+=(m.geometry?.index.count||0)/3});
  if(new URLSearchParams(location.search).has('stats')){
    $('#stats').textContent='Đảo và dân trên bờ · '+landTris+' tam giác / '+full+' nếu dùng khối kín';
  }

  // One moving batch for the basket, pilot, rigging and striped envelope.
  const balloon=new T.Group();
  world.add(balloon);
  box(0,0,0,2.05,.22,1.75,dark);
  for(const k of [-1,1]){
    box(0,.22,k*.82,2.04,.69,.14,0xc47633);
    box(k*.95,.22,0,.14,.69,1.49,wood);
    for(const j of [-1,1]) box(k*.91,.92,j*.74,.079,2.56,.079,dark);
  }
  box(0,.91,0,2.19,.16,1.91,gold);
  box(0,.22,-.3,.86,.44,.83,wood);
  dog(0,.66,-.3,.23,blue,'wave');
  box(0,2.82,0,.64,.54,.64,0xff9020);
  const rings=[[2.98,1.19],[3.42,1.58],[3.97,2.1],[4.69,2.68],[5.53,3.2],
    [6.5,3.58],[7.66,3.8],[9,3.59],[10.02,3.16],[10.83,2.53],[11.5,1.68],[11.91,.83],[12.16,0]];
  for(let i=0;i<16;i++){
    const a=i*pi/8,b=(i+1)*pi/8;
    const p=(t,y,r)=>[cos(t)*r,y,sin(t)*r];
    for(let j=0;j<rings.length-1;j++){
      const [y,r]=rings[j],[h,s]=rings[j+1];
      const c=j===0||j===11?gold:i%2?cream:red;
      quad('prop',c,[p(a,y,r),p(a,h,r),p(b,y,r),p(b,h,r)]);
      quad('prop',c,[p(a,h,r),p(a,h,s),p(b,h,r),p(b,h,s)]);
    }
  }
  flush(balloon);
  landmarks.balloon=balloon;

  const lantern=new T.Group();
  lantern.position.set(0,9.48,0);
  landmarks.lighthouse.add(lantern);
  const lamp=new T.Mesh(new T.BoxGeometry(1.12,1.48,1.12),new T.MeshBasicMaterial({color:0xffe471}));
  lantern.add(lamp);
  const beam=new T.Mesh(new T.CylinderGeometry(.39,1.58,10,12,1,true),
    new T.ShaderMaterial({transparent:true,depthWrite:false,blending:T.AdditiveBlending,
      vertexShader:`varying float power;
        void main(){power=uv.y;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
      fragmentShader:`varying float power;
        void main(){gl_FragColor=vec4(1.,.82,.36,.36*power*power);}`}));
  beam.rotation.x=pi/2;
  beam.position.z=-5.5;
  lantern.add(beam);

  // The fishing craft ride the same tide as the flagship, each on its own pivot.
  function hull(paint){
    box(0,-.46,0,1.82,.61,4.26,dark);
    box(0,.15,0,2.18,.23,4.63,0xe9ad61);
    for(const k of [-1,1]){
      box(k*1.06,.09,0,.19,.6,4.72,paint);
      box(k*1.06,.69,0,.21,.12,4.78,cream);
      box(0,.38,k*2.23,1.92,.31,.18,paint);
    }
    box(0,.08,-2.57,1.48,.59,.46,paint);
    box(0,.67,-2.57,1.49,.13,.48,cream);
  }
  // A roof over the stern on two posts.
  function awning(paint){
    for(const k of [-1,1]) box(k*.79,.38,1.23,.11,1.81,.11,dark);
    for(let k=-2;k<=2;k++) box(k*.42,2.19,1.21,.415,.18,1.92,k%2?cream:paint);
  }
  // Two lie at the landing: on one the catch is sorted on the bench, on the other the water is bailed out to sea.
  // The day's catch, one fish on the bench and two behind it.
  function haul(){
    fish(0,.61,.24);
    for(let k=1;k<3;k++) fish(0,.38,.77+k*.49);
  }
  function bench(){box(0,.38,.24,1.95,.23,.47,wood)}
  // Floats delineate the net as it trails away from her.
  function net(){
    for(let k=0;k<9;k++){
      const u=k/8;
      box(-1.56-5*u,-.14,1.75-3.5*u*u,.28,.38,.31,k%2?white:red);
    }
    for(let k=0;k<6;k++){
      const u=k/6;
      box(-1.56-5*u,-.17,1.75-3.5*u*u,.075,.07,1.94,0x306565);
    }
  }
  const boats=[[-30.9,-10.1,pi/2,0x119d9b],[-31,-4.36,-pi/2,red]]
    .map(([x,z,yaw,paint],i)=>{
      const boat=new T.Group();
      boat.position.set(x,0,z);
      boat.rotation.order='YXZ';
      boat.rotation.y=yaw;
      world.add(boat);
      hull(paint);
      bench();
      if(i===0){
        dog(.06,.38,-.42,pi,red,'sort');
        haul();
      } else {
        dog(.06,.38,-.83,-pi/2,blue,'bail');
        awning(paint);
      }
      flush(boat);
      return boat;
    });
  // The third works her net off the shore: the player's, there once the fisher's card is. The game seats him and his
  // bucket on her deck (FishingBoat.cs), so the bake has her without them.
  landmark('fishing',-37,0,-14,0,()=>{
    hull(blue);
    bench();
    awning(blue);
    net();
  });
  landmarks.fishing.rotation.order='YXZ';
  landmarks.fishing.rotation.y=.67;
  boats.push(landmarks.fishing);
  const gulls=Array.from({length:4},()=>{
    const bird=new T.Group();
    box(0,0,0,.23,.23,.78,white);
    box(0,.06,-.46,.13,.1,.18,gold);
    for(const k of [-1,1]){
      box(k*.52,.14,0,.96,.11,.32,white,'prop',k*.27);
      box(k*1.13,.21,0,.42,.09,.27,navy,'prop',-k*.35);
    }
    flush(bird);world.add(bird);
    return bird;
  });
  // The gull that leads the first flight over the island; at home she sits on the pier's flagpole. Wings in two joints.
  const scout=new T.Group(),scoutWings=[];
  world.add(scout);
  scout.position.set(30,3.62,5);
  scout.scale.setScalar(1.05);
  box(0,-.02,.05,.4,.34,.98,white);
  box(0,.12,-.58,.32,.32,.4,white);
  box(0,.2,-.88,.13,.12,.28,gold);
  for(const k of [-1,1]) box(k*.17,.29,-.65,.03,.08,.08,dark);
  box(0,.1,.68,.3,.09,.42,white);
  box(0,.1,.93,.34,.09,.12,navy);
  flush(scout);
  for(const k of [-1,1]){
    const wing=new T.Group(),tip=new T.Group();
    scout.add(wing);wing.add(tip);
    wing.position.set(k*.18,.24,-.12);tip.position.set(k*.86,0,0);
    box(k*.43,-.05,0,.88,.1,.5,0xc3ced6);
    flush(wing);
    box(k*.36,-.04,.04,.74,.08,.4,0xc3ced6);
    box(k*.86,-.04,.07,.3,.08,.3,navy);
    flush(tip);
    scoutWings.push(wing,tip);
  }
  // What flies, and the small craft out on the water, cast no shadow.
  for(const o of [...boats,...gulls,scout]) o.traverse(part=>{part.castShadow=false});
  // beat: up and down, -1 to 1; fold: 0 spread, 1 laid along the body.
  function poseScout(beat,fold){
    [-1,1].forEach((k,i)=>{
      const [wing,tip]=[scoutWings[2*i],scoutWings[2*i+1]];
      wing.rotation.set(0,-k*1.35*fold,k*(.12+.5*beat)*(1-fold));
      tip.rotation.set(0,-k*.25*fold,k*(-.2+.34*beat)*(1-fold));
    });
  }
  poseScout(0,1);
  // Two market routes on the upper road. Distance, rather than frame count,
  // drives both the stride and the return trip.
  const couriers=[];   // as the bake takes them down
  function courier(points,produce){
    const carrier=new T.Group(),body=new T.Group();
    world.add(carrier);carrier.add(body);
    const walker=dog(0,0,0,0,produce?red:blue,'carry');
    flush(body);
    const cargo=new T.Group();
    body.add(cargo);
    box(0,.49,-.48,1.06,.26,.48,wood);
    if(produce){
      for(let i=-1;i<=1;i++) box(.32*i,.75,-.57,.28,.25,.26,i?gold:red);
    }else fish(0,.75,-.58);
    flush(cargo);
    const feet=[-1,1].map(k=>{
      const foot=new T.Group();
      box(k*.16,-.28,0,.22,.3,.29,wood);
      flush(foot);foot.position.y=.28;carrier.add(foot);
      return foot;
    });
    const route=points.map(([x,z])=>new T.Vector3(x,plaza,z));
    const path=new T.CurvePath();
    for(let i=1;i<route.length;i++) path.add(new T.LineCurve3(route[i-1],route[i]));
    const speed=produce?1.22:1.43,travel=path.getLength()/speed,pause=1.3,leg=travel+pause;
    const ease=x=>{x=Math.max(0,Math.min(1,x));return x*x*(3-2*x)};
    couriers.push({walker,cargo,feet,points,produce,speed,pause});
    return t=>{
      const cycle=(t+3/speed)%(2*leg),outbound=cycle<leg;
      const elapsed=cycle%leg,stop=elapsed-travel;
      const f=Math.min(elapsed/travel,1);
      carrier.position.copy(path.getPoint(outbound?f:1-f));
      const tangent=path.getTangent(outbound?f:1-f);
      const turn=ease((stop-(outbound ? .68 : 0))/.62);
      carrier.rotation.y=Math.atan2(-tangent.x,-tangent.z)+pi*((outbound?0:1)+turn);
      // Unload before turning at the stall. Pick up only after facing the market again.
      const lift=outbound?1-ease(stop/.68):ease((stop-.62)/.68);
      walker.hold=lift;
      cargo.visible=lift>.32;
      cargo.position.y=-.44*(1-lift);
      cargo.position.z=-.16*(1-lift);
      const phase=walker.stride=sin(elapsed*speed*7)*ease(-stop*5)*ease(elapsed*5);
      feet[0].rotation.x=phase*.52;feet[1].rotation.x=-phase*.52;
      body.position.y=.046*abs(phase);
    };
  }
  const fishRun=courier([[-21.9,-7],[-19.15,-7],[-19.15,9.12],[10.9,9.12]],false);
  const fruitRun=courier([[-19.2,11.42],[-19.2,9.84],[10.9,9.84]],true);

  const water=new T.Group(),surface=new T.Group();   // surface: where the game puts its sea
  water.position.y=sea;world.add(water);water.add(surface);
  surface.userData.palette=[0x5fe3d6,0x24a6d6,0x14609e];
  // Her anchors reach .76 of her width to either side. Leave space for them and for her roll.
  mooring.position.set(27.75,sea+.2*shipScale,pierZ-pierWidth/2-.76*shipScale-.85);
  const SeaBeams=[[24,-9,1.2,.4],[34,9,.8,2.9],[-33,-19,1.1,1.7],[-8,-25,.9,5.5],[8,24,1.1,4.1]];   // where the sun's rays fall: x, z, width, rhythm
  const views=[[-2,5,0,.24,.53,119],[26,.4,0,1.08,.48,39],[-12,.2,-18,.24,.41,26],[0,plaza+1,-12,.31,.52,20],
    [20,13,10,1.02,.29,47],[-24,15,-3,-.74,.24,31],[19,7,-16,.65,.32,33],
    [-31,.4,-9,-.92,.57,41],[-20,4.5,12,-2.76,.54,26],[-25,1,-18,-.5,.67,32],
    [-13.67,4.7,-2.48,-.43,.53,17],[-12,5,13,-2.95,.53,23],[-12.4,4.5,-8.53,-.45,.54,19],
    [0,7,-5,.23,.38,35],[0,7,6,pi,.43,32],[shopX,plaza+2,shopZ,.36,.33,17],
    [27.75,1,-2.41,0,1.35,32],[0,summit+4.5,0,.24,.3,38],[-16,knoll+2.2,6,.3,.5,19],[1,1,25.5,pi-.5,.5,30],[9.3,2.2,17,pi+.3,.38,15],[-2,5,0,pi,.53,119]];
  // Her fisher as the game shows him, for this page alone.
  at(-.35,.38,-.95,pi/2+.24,()=>{
    box(-.03,0,0,.26,.2,.3,wood);
    for(const k of [-1,1]){
      box(.08,.2,k*.1,.3,.12,.12,navy);
      box(.21,0,k*.1,.11,.26,.11,navy);
      box(.2,.42,k*.2,.34,.1,.1,0xffb750);
      box(0,.66,k*.274,.336,.316,.144,wood);
      box(.206,.77,k*.123,.041,.075,.058,dark);
    }
    box(0,.2,0,.3,.36,.38,blue);
    box(0,.56,0,.398,.446,.535,0xffb750);
    box(.219,.61,0,.158,.158,.302,cream);
    box(.309,.72,0,.048,.075,.103,dark);
    box(0,1,0,.76,.05,.84,gold);
    box(0,1.045,0,.44,.13,.5,0xe9aa3a);
    box(1.05,1.12,0,2.4,.04,.04,wood,'prop',40*pi/180);
  },1.32);
  box(.48,.38,-.62,.66,.66,.66,0x85522b);
  box(.48,1.03,-.62,.54,.08,.54,gold);
  flush(landmarks.fishing);
  const depthMap=new T.DataTexture(depths,DepthN,DepthN,T.RedFormat),light=BattleLight.day,seaTime={value:0},rays={value:light.rays};
  DepthSea.sink(T,sea,!!Blocks);
  BattleShade.install(T,false);
  const ocean=DepthSea(T,{waterY:sea,depth:depthMap,area:new T.Vector4(-64,-64,128,128),open:5.2,relief:2.6,falls:.22,fallsFrom:32,murk:.4,rock:1,blocks:Blocks,plain:new URLSearchParams(location.search).has('low'),landAt:(x,z)=>top(x,z)>=0,water:surface.userData.palette,sand:[.84,.76,.55],
    time:seaTime,light:{value:new T.Color(light.sea)},glint:{value:light.glint},deepTint:{value:new T.Color(light.deep)},
    foam:{value:new T.Color(light.foam)},under:{value:light.under},rays,rayTone:{value:new T.Color(light.sun)},sun:sun.position.clone().normalize(),beams:SeaBeams});
  scene.add(ocean.root);
  const life=SeaLife(T,{sea,bed:bedAt,far:56,
    reefs:[{at:[-4,-25.5],reach:[3.4,1.6],out:[[-14,-43],[6,-44]],colour:0xffa21f},{at:[-41,-23],reach:[2,4.5],out:[[-55,-16],[-54,-32]],colour:0xffd23c},
      {at:[-14,27.5],reach:[3.5,2],out:[[-24,42],[-6,43]],colour:0xff6a4a},{at:[29,20],reach:[4,1.6],out:[[46,22],[38,36]],colour:0x7fd6ff}],
    turtles:[{at:[-4,-32.5],reach:[9,2.2],out:[[-20,-46],[12,-48]]},{at:[-17,31.8],reach:[6,2.2],out:[[-32,44],[-4,47]]}]});
  world.add(life.root);
  BattleShade.uniforms.uGrain.value=ocean.grain;
  for(const o of world.children) if(o.userData.land) o.material.userData.natural=true;
  if(location.hash==='#north') views[0]=views.pop();
  const buttons=[...host.querySelectorAll('nav button')];
  const place=$('#place');
  place.onchange=()=>place.value.startsWith('sea:')?seek(place.value.slice(4)):view(buttons.length+place.selectedIndex-1);
  // One of the sea's own comes now, and the camera goes along with it.
  let follow=0;
  function seek(kind){life.call(kind);flight=null;spin(false);buttons.forEach(b=>b.setAttribute('aria-pressed',false));follow=kind==='fish'||kind==='turtle'?13:22}
  const moved=new T.Vector3();
  function chase({x,z},dt){
    const k=1-Math.exp(-2.5*dt);
    moved.set(x,sea,-z).sub(controls.target).multiplyScalar(k);
    controls.target.add(moved);camera.position.add(moved);
    const reach=camera.position.clone().sub(controls.target),far=reach.length();
    if(far>follow) camera.position.copy(controls.target).addScaledVector(reach,(far+(follow-far)*k)/far);
  }
  let selected=0,flight;
  function view(i,instant=false){
    selected=i;follow=0;
    place.selectedIndex=Math.max(0,i-buttons.length+1);
    buttons.forEach((b,j)=>b.setAttribute('aria-pressed',i===j));
    const [x,y,z,a,p,d]=views[i];
    const target=new T.Vector3(x,y,-z);
    const radius=d*Math.max(1,(i?1.22:1.58)/camera.aspect);
    controls.maxDistance=Math.max(180,radius*1.4);
    camera.far=Math.max(480,radius+300);
    camera.updateProjectionMatrix();
    scene.fog.near=Math.max(125,radius+36);
    scene.fog.far=scene.fog.near+140;
    const end=new T.Vector3().setFromSphericalCoords(radius,pi/2-p,a).add(target);
    if(instant){controls.target.copy(target);camera.position.copy(end);flight=null}
    else {
      const offset=camera.position.clone().sub(controls.target);
      const from=new T.Spherical().setFromVector3(offset),start=controls.target.clone();
      const delta=Math.atan2(sin(a-from.theta),cos(a-from.theta));
      flight=t=>{
        controls.target.lerpVectors(start,target,t);
        camera.position.setFromSphericalCoords(from.radius+(radius-from.radius)*t,
          from.phi+(pi/2-p-from.phi)*t,from.theta+t*delta).add(controls.target);
      };
      flight.start=performance.now();
    }
  }
  buttons.forEach((b,i)=>b.onclick=()=>view(i));
  controls.addEventListener('start',()=>{flight=null;spin(false)});
  function spin(on){controls.autoRotate=on;$('#spin').setAttribute('aria-pressed',on)}
  $('#spin').onclick=()=>spin(!controls.autoRotate);
  function resize(){
    camera.aspect=host.clientWidth/host.clientHeight;
    renderer.setSize(host.clientWidth,host.clientHeight);
    features?.resize();
    view(selected,true);
  }
  let features;
  window.addEventListener('resize',resize);resize();
  const updateGems=islandGems(T,host,renderer.domElement,camera,world,water,balloon,boats,mooring,landmarks);
  features=islandFeatures(T,host,renderer.domElement,camera,world,landmarks,updateGems,{
    castle:[12.5,12.5,12],wheel:[4.8,5,2.8],chests:[6.6,5,5.4],ship:[9.7,5.2,8],
    balloon:[7.8,12.4,7.8],lighthouse:[4.6,12.1,4.6],fishing:[5,2.8,5],market:[4.6,3,4.2],lookout:[5.8,18.6,5.8]
  });
  const clock=new T.Clock();
  let lastPose=-1;
  function animate(){
    const dt=Math.min(clock.getDelta(),.06),time=clock.elapsedTime;
    if(flight){
      const u=Math.min(1,(performance.now()-flight.start)/850);
      flight(u*u*(3-2*u));
      if(u===1) flight=null;
    }
    controls.update(dt);
    fishRun(time);fruitRun(time);
    if(time-lastPose>=1/(controls.getDistance()>60?12:30)){
      poseResidents(time);
      lastPose=time;
    }
    springTime.value=time;
    // Every rate is a whole multiple of .31: the bake loops this motion over 2 pi / .31 seconds.
    balloon.position.set(-24+.67*sin(time*.31),9+.48*sin(time*.62),-3+.5*cos(time*.31));
    balloon.rotation.y=-.32+.16*sin(time*.31);
    balloon.rotation.z=.022*cos(time*.62);
    lantern.rotation.y=time*.93;
    boats.forEach((boat,i)=>{
      boat.position.y=water.position.y+.06*sin(time*1.55+i*2);
      boat.rotation.z=.029*sin(time*1.24+i);
      boat.rotation.x=.024*cos(time*.93+i);
    });
    gulls.forEach((bird,i)=>{
      const t=time*.31+i*1.43,r=5+i*.93;
      bird.position.set(-32+r*cos(t),5+i+sin(t*2)*.48,-10+r*sin(t));
      bird.rotation.y=pi-t;
      bird.rotation.z=.29+.11*sin(time*1.86+i);
    });
    ship.update(dt,time,true);
    seaTime.value=time;
    life.update(dt);
    if(follow){
      const at=life.spot();
      if(at) chase(at,dt);else{follow=0;place.selectedIndex=0}
    }
    ocean.follow(camera);
    renderer.render(scene,camera);
    updateGems(time);
    features.update(dt);
    requestAnimationFrame(animate);
  }
  animate();
  $('#loading').remove();
}
