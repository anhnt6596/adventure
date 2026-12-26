// The light of a battle, scene by scene, under the names the stage map gives its scenes (stage-wheel.js, `scenes`). One battle, one scene, from start to end.
//   sun, sunPower      the sun's or moon's colour and strength        shade   how dark its shadows are, 1 full
//   sky, ground, fill  what fills the shadows, from above and from below, and how strongly
//   fog, from, to      the colour far things fade into, also the background, and where it begins and is full
//   sea                what falls on the water, which takes no light of its own; glint: the sun or moon caught on the ripples; ripple: light playing on the seabed
//   rain, snow         0 to 1
const BattleLight = {
  day:       {name:'Nắng',      sun:'#ffffff',sunPower:1.6, sky:'#ffffff',ground:'#88aa77',fill:1.1, fog:'#9fd3ee',from:40,to:100,sea:'#ffffff',glint:1,ripple:1},
  night:     {name:'Đêm',       sun:'#b9c6ff',sunPower:1.15,sky:'#8b9cf0',ground:'#46568c',fill:.95,fog:'#2c4488',from:40,to:100,sea:'#6f86cf',glint:.8,ripple:0.35},
  fullMoon:  {name:'Trăng tròn',sun:'#dbe3ff',sunPower:1.5, sky:'#a0b2fa',ground:'#56699c',fill:1,   fog:'#3c66bd',from:40,to:100,sea:'#93abe8',glint:1.3,ripple:0.55},
  rain:      {name:'Mưa',       sun:'#b9cbe6',sunPower:.75, sky:'#a9c0e0',ground:'#66788c',fill:1.2,fog:'#7f97ae',from:32,to:85, sea:'#a9b9c8',glint:.15,ripple:0.2,rain:1},
  rainNight: {name:'Mưa đêm',   sun:'#93a9ee',sunPower:.75, sky:'#7b93e0',ground:'#43558c',fill:1,fog:'#33446b',from:32,to:85, sea:'#6277a8',glint:.15,ripple:0.12,rain:1},
  snow:      {name:'Tuyết',     sun:'#fff3e2',sunPower:1.05,sky:'#dfeaff',ground:'#a9b9cc',fill:1.2, fog:'#a9c6dc',from:36,to:92, sea:'#c3d6e8',glint:.4,ripple:0.4,snow:1},
  snowNight: {name:'Tuyết đêm', sun:'#c3cfff',sunPower:1.1, sky:'#9dadf2',ground:'#5f70a4',fill:1,   fog:'#33498a',from:36,to:92, sea:'#7a90d2',glint:.5,ripple:0.3,snow:1},
};
if (typeof module !== 'undefined') module.exports = BattleLight;
