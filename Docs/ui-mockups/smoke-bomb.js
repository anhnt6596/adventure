// Attach to a stable pivot at ground level. Only the visual child is toggled.
function smokeBombFactory(T){
 const geo=new T.IcosahedronGeometry(1,1),mat=new T.MeshLambertMaterial();
 const pose=new T.Object3D(),n=24;
 return function attach(pivot,visual,height){
  const cloud=new T.InstancedMesh(geo,mat,n);
  cloud.frustumCulled=false;cloud.visible=false;pivot.add(cloud);
  for(let i=0;i<n;i++)cloud.setColorAt(i,new T.Color(i<8?0xb6bdc7:i<16?0xedeae1:0xfff3d4));
  let age=1,show=true;
  function set(value,animate=true){
   show=value;
   if(!animate){age=1;cloud.visible=false;visual.visible=value;return}
   age=0;cloud.visible=true;
  }
  function tick(dt){
   if(!cloud.visible)return;
   age+=dt;
   if(age>=.12)visual.visible=show;
   if(age>=.68){cloud.visible=false;return}
   const pop=1-Math.pow(1-Math.min(1,age/.14),3);
   for(let i=0;i<n;i++){
    const band=i>>3,k=i%8,a=k*Math.PI/4+band*.42;
    const u=Math.min(1,age/(.68-.033*(i*5%7)));
    const fade=Math.max(0,(u-.29)/.71),rise=u*u;
    const r=height*([.29,.20,.51][band]*pop+u*[.34,.26,.66][band]);
    const size=height*[.32,.36,.083][band]*pop*(1-fade*fade*(3-2*fade));
    const y=height*([.19,.56,.08][band]*pop+.105*(k%2)*pop+rise*(band===2?.23:.82));
    pose.position.set(r*Math.cos(a),y,r*Math.sin(a));
    pose.rotation.set(a+u,k-u,2*u);
    pose.scale.setScalar(size);pose.updateMatrix();cloud.setMatrixAt(i,pose.matrix);
   }
   cloud.instanceMatrix.needsUpdate=true;
  }
  return {set,tick,get shown(){return show},get busy(){return cloud.visible}};
 };
}
