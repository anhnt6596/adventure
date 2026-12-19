// The Blender model of the dogs' ship (Tools/Blender/dog_ship.py, written into dog-ship-glb.js as GLB) put on a
// mockup ship from ship-model.js: the mockup keeps its timeline and what Unity adds in code (dogs, rigging, chains,
// flag) and hides the rest, the model shows in its place and is posed as DogShip.cs poses it.
// DogShipFbx(THREE, GLTFLoader, M) answers { update(t) }; call it after M.update each frame.
function DogShipFbx(THREE, GLTFLoader, M) {
  const { Width, Deck, WaterY, RampLength } = M, D = Math.PI / 180;
  const keep = new Set();
  for (const e of M.extras) e.traverse(o => keep.add(o));
  M.ship.traverse(o => { if (o.isMesh && !keep.has(o)) o.layers.set(1); });

  // glTF's axes are Unity's with x turned round; its units are Unity's, the ship's frame is in hold widths.
  const holder = new THREE.Group(); holder.scale.set(-1 / Width, 1 / Width, 1 / Width); M.ship.add(holder);
  const parts = {}, base = {};
  let picture = null, bands = null;
  const pictureMat = () => picture || (picture = (() => {
    const tex = window.DefaultFlag ? new THREE.TextureLoader().load(window.DefaultFlag) : null;
    if (tex) tex.colorSpace = THREE.SRGBColorSpace;
    return new THREE.MeshLambertMaterial(tex ? { map: tex } : { color: 0xf7efdc });
  })());
  const bandsMat = () => bands || (bands = (() => {
    const cv = M.textures.hullBands, tex = cv ? new THREE.CanvasTexture(cv) : null;
    if (tex) { tex.colorSpace = THREE.SRGBColorSpace; tex.magFilter = tex.minFilter = THREE.NearestFilter; tex.generateMipmaps = false; }
    return new THREE.MeshLambertMaterial(tex ? { map: tex } : { vertexColors: true });
  })());
  const data = Uint8Array.from(atob(window.DogShipGlb), c => c.charCodeAt(0)).buffer;
  new GLTFLoader().parse(data, '', gltf => {
    holder.add(gltf.scene);
    gltf.scene.traverse(o => {
      parts[o.name] = o;
      base[o.name] = o.position.clone();
      if (o.isMesh) {
        o.castShadow = o.receiveShadow = true;
        // The model's own UVs: the sails' fronts (and the ensign) show the flag's picture, the hull its band strip.
        const name = o.material && o.material.name;
        o.material = name === 'ClothNoShadows' ? pictureMat() : name === 'HullBands' ? bandsMat()
          : new THREE.MeshLambertMaterial({ vertexColors: true, side: THREE.DoubleSide });
      }
    });
    // The flag hangs where the model's staff has it.
    M.ship.updateMatrixWorld(true);
    if (parts.Ensign) M.ensign.position.copy(M.ship.worldToLocal(parts.Ensign.getWorldPosition(new THREE.Vector3())));
  });

  const span = (r, a, b) => { const u = Math.min(1, Math.max(0, (r - a) / (b - a))); return u * u * (3 - 2 * u); };
  return {
    update(t) {
      if (!parts.Ramp) return;
      const r = M.ready;
      let furl = span(r, 0, 0.23), gather = span(r, 0.23, 0.3), fold = span(r, 0.29, 0.4);
      let sink = span(r, 0.46, 0.89), ramp = span(r, 0.43, 0.83), hatch = span(r, 0.37, 0.46) * (1 - span(r, 0.89, 1));
      if (!M.landed) { hatch = span(r, 1, 0.9) * span(r, 0.37, 0.45); sink = span(r, 0.45, 0.9); ramp = span(r, 0.5, 0.9); }
      // x is turned round in this frame: turns about y and z change sign, turns about x keep it.
      parts.Ramp.position.z = base.Ramp.z - RampLength * Width * ramp;
      let n = 0;
      for (let i = 0; i < 4; i++) {
        const mast = parts['Mast' + i]; if (!mast) continue;
        const top = i < 2 ? 1.1 : 1.25;
        mast.position.y = base['Mast' + i].y - sink * 0.34 * Width;
        mast.scale.y = 1 - sink * (1 - 0.3 / top);
        mast.visible = sink < 0.999;
        for (const [e, s] of [[-1, 'L'], [1, 'R']]) {
          for (const k of [0, 1]) { const y = parts[`Mast${i}_Yard${k}${s}`]; if (y) y.rotation.z = e * fold * 88 * D; }
          const d = parts[`Mast${i}_Door${s}`]; if (d) d.rotation.z = -e * hatch * 110 * D;
        }
        for (const k of [0, 1]) {
          const s = parts[`Mast${i}_Sail${k}`]; if (!s) continue;
          s.rotation.x = (5 + Math.sin(t * 1.7 + n++) * 3) * (1 - furl) * D;
          s.scale.set(Math.max(0.001, (1 - 0.08 * furl) * (1 - gather)), 1 - 0.9 * furl, 1 + 1.5 * furl);
          s.visible = gather < 0.999;
        }
        const pen = parts[`Mast${i}_Pennant`];
        if (pen) { pen.scale.x = 1 - 0.75 * furl; pen.rotation.y = -Math.sin(t * 4 + (i + 1) * 1.3) * 12 * D; }
        const hole = parts[`Mast${i}_Hole`]; if (hole) hole.visible = hatch > 0.01;
      }
      const roofOpen = span(r, 0.5, 0.6), rise = span(r, 0.58, 0.88);
      const door = M.helmDoor;
      if (parts.HelmDoor) parts.HelmDoor.rotation.y = door * 100 * D;
      if (parts.HelmDoorHole) parts.HelmDoorHole.visible = door > 0.01;
      for (let i = 0; i < 3; i++) {
        const up = i < M.admirals ? 1 : 0;
        for (const name of ['Throne' + i, 'Table' + i]) {
          for (const [e, side] of [[-1, 'L'], [1, 'R']]) { const d = parts[`${name}Door${side}`]; if (d) d.rotation.z = -e * roofOpen * up * 110 * D; }
          const hole = parts[`${name}Hole`]; if (hole) hole.visible = roofOpen * up > 0.01;
          const lift = parts[name];
          if (lift) { lift.position.y = base[name].y - 0.5 * Width * (1 - rise * up); lift.visible = rise * up > 0.001; }
        }
      }
      for (const i of [0, 1]) {
        const a = parts['Anchor' + i]; if (!a) continue;
        a.position.y = base['Anchor' + i].y - ramp * (Deck + 0.03 - (WaterY - 0.45)) * Width;
        a.rotation.z = -Math.sin(t * 1.4 + i) * 3 * D * (1 - ramp * 0.7);
      }
    },
  };
}
