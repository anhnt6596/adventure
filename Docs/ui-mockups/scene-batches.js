// Bake opaque blocks into the local frame of each independently moving assembly.
// A textured strip (e.g. hull bands) keeps its own UVs and material.
function batchBlocks(T, root, accept, boundaries = new Set(), sector = null) {
  const buckets = new Map();
  root.updateWorldMatrix(true,true);
  const inverse = root.matrixWorld.clone().invert();
  function collect(o) {
    if (!o.visible) return;
    if (o !== root && boundaries.has(o)) return;
    const m = o.material;
    if (o.isMesh && !o.children.length && accept(o) && m.isMeshLambertMaterial &&
        !m.transparent && !m.vertexColors && !m.emissive.getHex() && o.geometry.index) {
      const key = [m.map ? m.uuid : m.side, o.castShadow, o.receiveShadow, sector && sector(o)].join('/');
      if (!buckets.has(key)) buckets.set(key, []);
      buckets.get(key).push(o);
    }
    o.children.forEach(collect);
  }
  collect(root);
  for (const items of buckets.values()) {
    if (items.length < 2) continue;
    const first = items[0], mat = first.material.clone();
    const positions=[], normals=[], colors=[], uv=[], indices=[];
    for (const o of items) {
      const g=o.geometry.clone().applyMatrix4(new T.Matrix4().multiplyMatrices(inverse,o.matrixWorld));
      const offset=positions.length/3;
      for (const i of g.index.array) indices.push(i+offset);
      positions.push(...g.attributes.position.array);
      normals.push(...g.attributes.normal.array);
      if (mat.map) uv.push(...g.attributes.uv.array);
      else for(let i=0;i<g.attributes.position.count;i++) o.material.color.toArray(colors,colors.length);
      o.removeFromParent();
    }
    const geometry=new T.BufferGeometry();
    for (const [name,data,n] of [['position',positions,3],['normal',normals,3],['color',colors,3],['uv',uv,2]])
      if (data.length) geometry.setAttribute(name,new T.Float32BufferAttribute(data,n));
    geometry.setIndex(indices);
    if (!mat.map) { mat.vertexColors=true; mat.color.set(0xffffff); }
    const mesh=new T.Mesh(geometry,mat);
    mesh.castShadow=first.castShadow; mesh.receiveShadow=first.receiveShadow;
    root.add(mesh);
  }
}

function batchShip(T, model) {
  // Keep named hatches, moving ropes, sails and every hinge in their own frame.
  const parents=new Set();
  model.ship.traverse(o=>{ if (o.isMesh && o.userData.col) parents.add(o.parent); });
  for (const p of parents) {
    if (p.children.length<2) continue;
    batchBlocks(T,p,o=>o.parent===p && !o.name && o.userData.col && !o.userData.picture,
      new Set(p.children.filter(o=>o.isGroup)));
  }
}
