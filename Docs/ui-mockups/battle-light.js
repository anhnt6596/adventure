// The light of a battle, scene by scene, under the names the stage map gives its scenes (stage-wheel.js, `scenes`). One battle, one scene, from start to end.
//   sun, sunPower      the sun's or moon's colour and strength; at: where it stands, from the middle of the island (the low sun of dusk: long shadows)
//   shade, shadow      the cool colour of whatever is turned from it or in shadow; how dark the shadows it casts are, 1 full
//   vivid, glow        how strong the colours of things are, 1 their own; how strongly lamps and windows shine, 1 as by day
//   sky, ground, fill  what fills the shadows, from above and from below, and how strongly
//   fog, from, to      the colour far things fade into, also the background, and where it begins and is full
//   sea                what falls on the water, which takes no light of its own; glint: the sun or moon caught on the ripples; ripple: light playing on the seabed
//   deep, foam, under  the deep water's own tint; the foam's colour; how well the floor shows through the water, 0 to 1
//   rays               the sun's rays, 0 none
//   rain, snow         0 to 1
const BattleLight = {
  day:       {name:'Nắng',      sun:'#fff3d8',sunPower:2.5,at:[-20,50,30], sky:'#cfe4ff',ground:'#dcc08a',fill:1.25,shade:'#d6e2ff',shadow:.62,vivid:1.02,glow:1,  fog:'#a9dcf6',from:40,to:100,sea:'#f4ffff',deep:'#eefcff',foam:'#ffffff',glint:1.4,ripple:1,  under:1,  rays:.22},
  dusk:      {name:'Hoàng hôn', sun:'#ffb27a',sunPower:3.4,at:[-44,21,14], sky:'#cfc8ff',ground:'#b08888',fill:1.25,shade:'#aca2ff',shadow:.7, vivid:1.1, glow:1.3,fog:'#f7a988',from:36,to:96, sea:'#ffdcc8',deep:'#b4bcff',foam:'#ffdcc4',glint:1.2,ripple:.6, under:.75,rays:.2},
  night:     {name:'Đêm',       sun:'#a9bcff',sunPower:1.5,at:[-30,42,-8], sky:'#8ea6ff',ground:'#5a68b0',fill:.62,shade:'#a2aeff',shadow:.6, vivid:1.15,glow:2.2,fog:'#2b468c',from:38,to:98, sea:'#5a72b8',deep:'#8c98dc',foam:'#dbe6ff',glint:.6, ripple:.2, under:.35,rays:0},
  fullMoon:  {name:'Trăng tròn',sun:'#d5e0ff',sunPower:2.6,at:[-32,40,-14],sky:'#9db4ff',ground:'#6878b8',fill:.85,shade:'#98a6ff',shadow:.75,vivid:1.12,glow:1.8,fog:'#4672c6',from:40,to:100,sea:'#86a0e4',deep:'#9ca8ea',foam:'#eef4ff',glint:1.5,ripple:.5, under:.6, rays:.1},
  rain:      {name:'Mưa',       sun:'#c6d6ea',sunPower:1.1,at:[-14,54,20], sky:'#bcd0ea',ground:'#7f90a0',fill:1.55,shade:'#c4d0ee',shadow:.35,vivid:.94,glow:1.4,fog:'#8ba6bd',from:30,to:84, sea:'#a4bccc',deep:'#b8cce0',foam:'#eaf2f8',glint:.1, ripple:.12,under:.6, rays:0,rain:1},
  rainNight: {name:'Mưa đêm',   sun:'#93a9f2',sunPower:1.1,at:[-26,46,-4], sky:'#7f97ea',ground:'#4d5f9c',fill:.8, shade:'#a0acf6',shadow:.45,vivid:1.05,glow:2.2,fog:'#30477c',from:30,to:84, sea:'#5068a4',deep:'#8c9cd4',foam:'#ccdaf4',glint:.1, ripple:.08,under:.3, rays:0,rain:1},
  snow:      {name:'Tuyết',     sun:'#ffe9cc',sunPower:2,  at:[-34,36,20], sky:'#d6e6ff',ground:'#b4c4dc',fill:1.35,shade:'#c4d2ff',shadow:.5, vivid:1.04,glow:1.3,fog:'#b9d4ea',from:34,to:92, sea:'#c0d8ea',deep:'#c4d4f0',foam:'#ffffff',glint:.4, ripple:.35,under:.8, rays:.08,snow:1},
  snowNight: {name:'Tuyết đêm', sun:'#bfceff',sunPower:1.9,at:[-30,42,-8], sky:'#94a8f8',ground:'#6474b0',fill:.8, shade:'#a4b0ff',shadow:.6, vivid:1.1, glow:2.2,fog:'#3a559c',from:34,to:92, sea:'#6c86cc',deep:'#94a2e0',foam:'#e6eeff',glint:.5, ripple:.2, under:.4, rays:0,snow:1},
};
// How a scene's light falls on things, in every lit material of the page: shade with a colour of its own instead of grey, highlights that roll off
// before they burn to white, a breath of sky on the edges. What nature made (natural) is uneven in tone, from the sea's own noise picture (grain):
// grass and leaves in patches, earth and rock a little. install: once, before any material is made; set: a scene's numbers.
const BattleShade = {
  uniforms: {}, 
  // light: false for the uneven tone of the land alone, the page's own light left as it is.
  install(THREE, light = true) {
    const C = THREE.ShaderChunk, U = this.uniforms, proto = THREE.Material.prototype, before = proto.onBeforeCompile;
    Object.assign(U, { uShade: { value: new THREE.Color(1, 1, 1) }, uShadow: { value: 1 }, uVivid: { value: 1 }, uGlow: { value: 1 }, uGrain: { value: null } });
    C.lights_pars_begin = 'uniform vec3 uShade; uniform float uShadow, uVivid, uGlow, uNatural; uniform sampler2D uGrain;\nvec4 grain(vec2 p) { vec2 i = floor(p), f = p - i; return textureLod(uGrain, (i + f * f * (3.0 - 2.0 * f) + 0.5) / 256.0, 0.0); }\n' + C.lights_pars_begin;
    C.lights_fragment_begin = C.lights_fragment_begin.replace('getShadow( directionalShadowMap[ i ]', '1.0 - uShadow + uShadow * getShadow( directionalShadowMap[ i ]');
    C.opaque_fragment = `
#if defined( LAMBERT ) && defined( USE_FOG )
  if (uNatural > 0.5) {
    vec3 up = inverseTransformDirection(normal, viewMatrix), at = vFogWorld;
    vec2 lie = abs(up.y) > 0.5 ? at.xz : vec2(at.x + at.z, at.y * 1.6);   // along a wall: longer than tall, as earth lies
    float broad = grain(lie * 0.28).r * 0.65 + grain(lie * 0.8 + 7.3).g * 0.35, fine = grain(lie * 2.6 + 3.1).b;
    float tone = smoothstep(0.25, 0.75, broad), green = smoothstep(0.02, 0.2, diffuseColor.g - max(diffuseColor.r, diffuseColor.b));
    outgoingLight *= mix(vec3(0.94 + 0.09 * tone), mix(vec3(0.78, 0.89, 0.94), vec3(1.14, 1.05, 0.9), tone), green) * (0.97 + 0.06 * fine);
  }
#endif
` + (light ? `#if defined( LAMBERT ) && NUM_DIR_LIGHTS > 0
  float sunHere = reflectedLight.directDiffuse.g * PI / max(diffuseColor.g * directionalLights[0].color.g, 1e-3);
  outgoingLight *= mix(uShade, vec3(1.0), smoothstep(0.12, 0.6, sunHere));
  outgoingLight = max(vec3(0.0), mix(vec3(dot(outgoingLight, vec3(0.2126, 0.7152, 0.0722))), outgoingLight, uVivid)) + totalEmissiveRadiance * (uGlow - 1.0);
  #if NUM_HEMI_LIGHTS > 0
    float rim = 1.0 - clamp(dot(normal, normalize(vViewPosition)), 0.0, 1.0);
    outgoingLight += diffuseColor.rgb * hemisphereLights[0].skyColor * 0.12 * rim * rim * rim;
  #endif
  float brightest = max(outgoingLight.r, max(outgoingLight.g, outgoingLight.b));
  if (brightest > 0.7) outgoingLight *= (0.7 + 0.3 * (1.0 - exp((0.7 - brightest) / 0.3))) / brightest;
#endif
` : '') + C.opaque_fragment;
    proto.onBeforeCompile = function (sh, renderer) { before.call(this, sh, renderer); Object.assign(sh.uniforms, U); sh.uniforms.uNatural = { value: this.userData.natural ? 1 : 0 }; };
  },
  natural(root) { root.traverse(o => { if (o.isMesh) { o.material = o.material.clone(); o.material.userData.natural = true; } }); },
  set(L) { const U = this.uniforms; U.uShade.value.set(L.shade); U.uShadow.value = L.shadow; U.uVivid.value = L.vivid; U.uGlow.value = L.glow; },
};
if (typeof module !== 'undefined') module.exports = BattleLight;
