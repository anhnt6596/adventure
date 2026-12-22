// Same tile frame as the island. Front faces the bridge (-Z).
const CatForts = (() => {
  const names = ['Quán Mèo May Mắn','Chợ Cá Cờ','Hải đăng Đuôi Sọc',
    'Boss · Điện Hoa Mai','Boss · Tàu Mắt Đen','Boss · Đền Mặt Trời',
    'Cối Xay Gió','Tiệm Sushi','Nhà Nấm Đỏ',
    'Boss · Cung Trăng','Boss · Lò Rèn','Boss · Vườn Anh Đào',
    'Trạm Khinh Khí Cầu','Tàu Ngầm Cá Vàng','Ga Hơi Nước',
    'Boss · Điện Băng','Boss · Rương Báu','Boss · Bạch Tuộc'];

  function build(ctx, parent, at, style, occupied=true) {
    const {part,pivot,rgb,CatRed:red,CatDark:dark,Wall:cream,Gold:gold,White:white}=ctx;
    const [ink,wood,honey,sea,navy,pink,amber,jade]=
      [0x301e36,0x80422d,0xd9843b,0x19b6ba,0x203858,0xff807f,0xffdc68,0x117575].map(rgb);
    const root=pivot(parent,at);
    const block=(p,c,x,y,z,w,h,d,r=0,takes=false)=>{
      const m=part(p,[x,y,z],[w,h,d],c,[0,0,r]);
      // Rotating paws expose their undersides when seated and striking.
      if(p!==root && !p.userData?.upright) m.geometry=ctx.box;
      m.receiveShadow=takes;
    };
    function slab(c,x,y,z,w,h,d,r=0){ block(root,c,x,y,z,w,h,d,r,true); }
    const prop=(...a)=>block(root,...a);
    const sides=[-1,1];
    function lantern(x,y,z){
      prop(ink,x,y,z,.16,.53,.16);
      prop(amber,x,y,z,.29,.39,.29);
      prop(red,x,y-.34,z,.09,.19,.09);
    }
    function ears(x,y,z,s,color){
      for(const k of sides){
        prop(color,x+k*.67*s,y,z,.45*s,.54*s,.42*s,k*14);
        prop(pink,x+k*.67*s,y,z-.21*s,.24*s,.31*s,.06*s,k*14);
      }
    }
    function roof(x,y,z,w,d,color){
      for(let i=0;i<3;i++)
        slab(i===0?ink:color,x,y+i*.17,z,w-i*.42,.174,d-i*.38);
      for(const k of sides){
        slab(color,x+k*(w/2-.1),y+.18,z,.43,.18,d-.12,k*26);
        prop(gold,x+k*(w/2+.05),y+.32,z,.16,.21,d-.2);
      }
    }
    function fish(x,y,z){
      prop(gold,x,y,z,1.08,.52,.32);
      prop(amber,x+.08,y+.3,z,.52,.15,.18,9);
      prop(gold,x+.74,y,z,.45,.45,.24,45);
      prop(ink,x-.31,y+.06,z-.17,.1,.11,.05);
    }
    function gate(){
      slab(cream,0,.57,0,3.24,1.14,3.02);
      slab(dark,0,1.16,0,3.51,.18,3.32);
      slab(ink,0,.51,-1.54,1.12,1.04,.13);
      slab(red,0,1.06,-1.67,1.69,.19,.44);
      prop(gold,0,1.1,-1.91,.25,.25,.11,45);
      for(const k of sides){
        slab(wood,k*.62,.5,-1.61,.15,1,.25);
        slab(red,k*1.36,.64,-1.29,.78,1.28,.84);
        slab(dark,k*1.36,1.3,-1.29,.89,.16,.95);
        slab(gold,k*1.36,1.41,-1.29,.81,.068,.87);
        lantern(k*1.35,.84,-1.85);
        ctx.kitten(root,k*1.36,1.444,-1.29,k>0?white:honey,k*12);
      }
    }
    // Second collection. Keep the same entrance and throne coordinates for the animation.
    const [leaf,moss,coral,berry,rose,blush,violet,iris,ice,iron,coal,fire]=
      [0x9cda43,0x31854c,0xff724d,0xc22d52,0xfa759e,0xffbeda,0x473475,0x8755ce,0x80e9ff,0x59617b,0x312b43,0xff551e].map(rgb);
    if(style>=12) return expedition();
    if(style>=6) return collection();

    function expedition(){
      const [blue,frost,plum,orchid,brass]=[0x2678ca,0xcafaff,0x61255e,0xc84399,0xcc7321].map(rgb);
      const balloon=style===12, sub=style===13, glacier=style===15, treasure=style===16;
      if(style<15){
        const hull=balloon?honey:sub?gold:red;
        slab(balloon?wood:navy,0,.28,0,3.21,.56,3.08);
        slab(hull,0,.94,0,3.04,.83,2.96);
        slab(balloon?wood:sub?sea:ink,0,1.41,0,3.38,.19,3.22);
        slab(ink,0,.62,-1.55,1.04,1.24,.21);
        for(const k of sides){
          slab(balloon?wood:sub?iron:coal,k*.61,.64,-1.6,.17,1.28,.26);
          slab(hull,k*1.26,.79,-1.22,.81,1.58,.88);
          slab(balloon?cream:sub?navy:gold,k*1.26,1.62,-1.22,.92,.19,.97);
          ctx.kitten(root,k*1.26,1.715,-1.22,k>0?white:honey,k*15);
        }
        slab(hull,0,1.32,-1.66,1.63,.19,.39);
        prop(amber,0,1.36,-1.87,.23,.23,.09,45);
        if(balloon){
          // Four moorings leave room for the balloon to lift in the breeze.
          for(const k of sides){
            for(const j of sides) prop(wood,k*.84,2.08,.32+j*.66,.08,1.21,.08,-k*10);
            prop(cream,k*1.55,.97,.19,.36,.6,.53);
            prop(wood,k*1.55,1.33,.19,.22,.15,.22);
            lantern(k*1.24,.97,-1.73);
          }
          slab(wood,0,1.75,.32,1.27,.49,1.12);
          slab(amber,0,2.05,.32,1.42,.15,1.21);
          const canopy=pivot(root,[0,2.19,.32]);
          canopy.name='Balloon';
          canopy.userData.upright=true;
          const puff=(...a)=>block(canopy,...a);
          puff(ink,0,.11,0,.8,.24,.72);
          for(const [y,h,w] of [[.38,.32,2.13],[.78,.48,2.77],[1.32,.6,3.13],[1.85,.46,2.58],[2.21,.26,1.69]]){
            for(let i=-2;i<=2;i++) puff(i%2?cream:coral,i*w/5,y,0,w/5-.002,h,w*(1-.09*Math.abs(i)));
          }
          for(const k of sides){
            puff(berry,k*.88,2.28,0,.45,.52,.49,k*17);
            puff(ink,k*.47,1.33,-1.44,.14,.22,.1);
            puff(pink,k*.7,1.18,-1.45,.23,.12,.09);
          }
          puff(ink,0,1.23,-1.59,.19,.12,.1);
          return {root,joints:[canopy],update:t=>{canopy.position.y=2.19+.07*Math.sin(t*1.9);}};
        }
        if(sub){
          slab(gold,0,1.95,.29,2.75,.92,2.09);
          slab(amber,0,2.52,.29,2.18,.24,1.63);
          slab(gold,0,2.89,.59,1.43,.53,1.12);
          slab(navy,0,3.17,.59,1.62,.18,1.26);
          ears(0,3.26,.6,.84,gold);
          for(const k of sides){
            prop(navy,k*.69,2.03,-.78,.61,.61,.19);
            prop(ice,k*.69,2.03,-.89,.43,.43,.12);
            prop(white,k*.78,2.12,-.96,.12,.12,.05);
            slab(sea,k*1.63,.9,.56,.62,.25,1.4);
            prop(navy,k*1.51,1.94,.35,.29,.63,.65);
            prop(ice,k*1.68,1.94,.35,.09,.46,.48);
          }
          prop(coral,0,1.87,-.83,.26,.17,.15);
          prop(iron,0,3.62,.59,.32,.81,.32);
          const scope=pivot(root,[0,4,.59]);
          scope.name='Periscope';
          scope.userData.upright=true;
          block(scope,navy,0,0,-.26,.51,.53,.97);
          block(scope,red,0,0,-.77,.6,.61,.24);
          block(scope,ice,0,0,-.9,.42,.43,.08);
          return {root,joints:[scope],update:t=>{scope.rotation.y=Math.sin(t*1.35)*.92;}};
        }
        // Cab, boiler, smokestack and side drive wheels.
        slab(jade,0,2.36,.94,2.46,1.73,1.09);
        slab(ink,0,3.29,.94,2.91,.22,1.59);
        slab(red,0,3.47,.94,2.53,.16,1.34);
        ears(0,3.71,.96,1.18,jade);
        slab(iron,0,2.13,-.36,1.4,1.21,1.75);
        prop(ink,0,2.14,-1.25,1.19,1.12,.23);
        prop(gold,0,2.14,-1.41,.78,.79,.23);
        prop(cream,0,2.14,-1.55,.57,.58,.1);
        prop(ink,0,3.14,-.56,.47,.88,.49);
        prop(ink,0,3.65,-.56,.83,.27,.83);
        prop(gold,0,3.45,-.56,.61,.14,.64);
        for(const k of sides){
          slab(ice,k*.78,2.7,.37,.61,.72,.14);
          slab(ice,k*1.23,2.68,.94,.13,.66,.71);
          for(const z of [-.29,.91]){
            prop(ink,k*1.59,.51,z,.28,1.02,1.01);
            prop(red,k*1.75,.51,z,.12,.76,.76);
          }
          prop(amber,k*1.82,.48,.31,.12,.18,1.46);
        }
        return {root};
      }

      const frame=glacier?blue:treasure?wood:plum;
      const gem=glacier?ice:treasure?gold:orchid;
      const trim=glacier?frost:treasure?amber:sea;
      slab(frame,0,.4,.62,3.52,.8,2.25);
      slab(trim,0,.89,.62,3.64,.18,2.33);
      for(let i=0;i<5;i++){
        const h=.97*(5-i)/5;
        slab(frame,0,h/2,-.65-.28*i,1.67,h,.278);
        slab(i%2?trim:gem,0,h,-.65-.28*i,1.31,.044,.276);
      }
      for(const k of sides){
        slab(frame,k*1.33,.38,-1.08,.89,.76,1.31);
        slab(trim,k*1.33,.81,-1.08,.96,.16,1.41);
      }
      if(glacier){
        function crystal(x,y,z,h,w,tilt,c){
          const a=tilt*Math.PI/180;
          const shard=(color,t,size,height,r)=>prop(color,x-t*Math.sin(a),y+t*Math.cos(a),z,size,height,size,r);
          shard(c,h/2,w,h,tilt);
          shard(frost,h,w*.7,w*.7,tilt+45);
        }
        crystal(0,.95,1.31,3.24,.92,0,blue);
        for(const k of sides){
          crystal(k*.62,.93,1.28,2.72,.64,-k*8,ice);
          crystal(k*1.15,.89,.48,2.09,.58,-k*11,blue);
          crystal(k*1.28,.85,-1.02,.92,.44,-k*13,ice);
          crystal(k*1.19,.85,-1.38,.55,.29,k*14,blue);
        }
      } else if(treasure){
        // Open lid, gold corner fittings and piles of gems.
        slab(wood,0,2.53,1.49,3.46,3.12,.39);
        slab(berry,0,2.53,1.26,3.09,2.78,.14);
        slab(gold,0,4.12,1.45,3.69,.24,.67);
        prop(brass,0,4.39,1.46,.84,.44,.42);
        prop(ink,0,4.39,1.23,.21,.26,.1);
        for(const k of sides){
          slab(gold,k*1.63,2.51,1.43,.31,3.03,.59);
          slab(honey,k*1.53,1.31,.31,.43,.66,1.85);
          slab(amber,k*1.53,1.73,.31,.52,.19,1.92);
          for(const [x,z,n] of [[1.13,-1.24,3],[1.54,-1.42,2],[1.41,-.79,5]])
            for(let i=0;i<n;i++) prop(i%2?gold:amber,k*x,.944+i*.107,z,.37,.106,.37);
          prop(k>0?sea:rose,k*1.39,1.62,-.79,.36,.36,.39,45);
          prop(amber,k*1.08,2.31,1.01,.53,.53,.41,45);
        }
        prop(gold,0,3.53,1.1,.65,.65,.32,45);
        prop(ice,0,3.53,.91,.41,.41,.12,45);
      } else {
        slab(plum,0,2.56,1.4,1.86,3.19,.62);
        // Recess the head behind the crown's arc as the cat jumps off the seat.
        slab(orchid,0,3.81,1.22,2.41,1.18,1.02);
        slab(rose,0,4.52,1.25,1.81,.31,.94);
        for(const k of sides){
          prop(white,k*.63,3.9,.66,.48,.54,.21);
          prop(ink,k*.58,3.87,.54,.24,.34,.11);
          prop(plum,k*.65,4.23,.56,.64,.15,.24,k*16);
          // Two upward curls and two arms gripping the sides of the stairs.
          slab(orchid,k*1.29,1.86,.69,.46,1.85,.61);
          prop(orchid,k*1.54,2.76,.69,.81,.44,.59);
          prop(rose,k*1.76,3.1,.69,.39,.55,.51);
          prop(orchid,k*1.4,1.12,-.69,.56,.52,1.91);
          prop(rose,k*1.4,1.56,-1.39,.53,.53,.54);
          prop(rose,k*1.15,1.98,-1.39,.81,.38,.48);
          for(const y of [1.19,1.58,1.97]) prop(blush,k*1.39,y,-1.66,.19,.21,.09);
        }
        prop(amber,0,3.62,.66,.3,.29,.36,45);
      }
      prop(frame,0,1.86,.96,1.57,1.79,.23);
      prop(gem,0,1.83,.81,1.38,1.57,.13);
      prop(frame,0,1.12,.34,1.61,.28,1.02);
      prop(trim,0,1.32,.29,1.29,.12,.98);
      for(const k of sides){
        prop(gem,k*.73,1.41,.31,.17,.43,1.03);
        prop(trim,k*.73,1.72,-.09,.23,.23,.26,45);
      }
      return occupied?king():{root};
    }


    function collection(){
      const mill=style===6, sushi=style===7, moon=style===9, forge=style===10;
      if(style<9){
        const trim=mill?jade:sushi?ink:moss;
        slab(trim,0,.19,.02,3.45,.38,3.23);
        slab(mill?white:sushi?honey:cream,0,1.03,.24,2.78,1.41,2.51);
        slab(ink,0,.63,-1.06,1.12,1.26,.21);
        slab(wood,0,.39,-1.43,1.29,.085,.53);
        slab(honey,0,.13,-1.78,1.53,.26,.35);
        for(const k of sides){
          slab(wood,k*.66,.64,-1.12,.21,1.28,.26);
          slab(trim,k*1.37,.54,-1.22,.78,1.08,.88);
          slab(mill?honey:sushi?red:leaf,k*1.37,1.1,-1.22,.89,.18,.99);
          ctx.kitten(root,k*1.37,1.19,-1.22,k>0?white:honey,k*15);
        }
        slab(trim,0,1.36,-1.13,1.69,.23,.52);
        prop(gold,0,1.38,-1.42,.27,.27,.09,45);
        if(mill){
          slab(jade,0,1.78,.32,3.2,.24,2.53);
          slab(white,0,2.55,.34,2.07,1.34,1.94);
          for(let i=0;i<4;i++) slab(i===0?navy:sea,0,3.32+.24*i,.34,2.72-.51*i,.24,2.4-.43*i);
          ears(0,4.26,.27,1.03,jade);
          for(const k of sides){
            slab(navy,k*.71,2.46,-.64,.33,.62,.1);
            prop(amber,k*.71,2.51,-.7,.21,.41,.04);
          }
          prop(wood,0,3.04,-1.19,.24,.24,1.32);
          const wheel=pivot(root,[0,3.04,-1.82]);
          wheel.name='Windmill';
          block(wheel,wood,0,0,0,.11,2.98,.12);
          block(wheel,wood,0,0,0,2.98,.11,.17);
          for(const k of sides){
            block(wheel,amber,k*.2,k*.98,.02,.33,.91,.09);
            block(wheel,amber,k*.98,-k*.2,.02,.91,.33,.09);
            block(wheel,red,k*.2,k*1.45,.02,.34,.15,.11);
            block(wheel,red,k*1.45,-k*.2,.02,.15,.34,.11);
          }
          block(wheel,navy,0,0,-.07,.43,.43,.21);
          block(wheel,gold,0,0,-.2,.25,.25,.14,45);
          return {root,joints:[wheel],update:t=>{wheel.rotation.z=t*.62;}};
        }
        if(sushi){
          slab(ink,0,1.86,.18,3.53,.28,2.79);
          for(const k of sides){
            slab(red,k*1.49,1.03,.53,.34,1.39,1.62);
            prop(wood,k*.56,3.29,1.14,.12,2.09,.12,-k*25);
            lantern(k*.74,1.77,-1.36);
          }
          // Salmon nigiri with a broad nori wrap.
          slab(white,0,2.4,.12,2.58,.8,1.69);
          slab(coral,0,2.93,.12,2.97,.46,1.89);
          slab(ink,0,2.6,.12,.65,1.23,1.97);
          for(const k of sides){
            prop(ink,k*.65,2.42,-.74,.1,.18,.07);
            prop(pink,k*.91,2.31,-.75,.23,.1,.08);
            prop(coral,k*1.05,3.23,.08,.38,.44,.43,k*18);
          }
          prop(leaf,1.19,2.16,-.93,.42,.35,.36,15);
        } else {
          // A spotted cap and two smaller mushrooms growing from the stem.
          slab(cream,0,1.94,.24,2.41,.46,2.29);
          slab(honey,0,2.22,.21,3.33,.23,2.99);
          slab(berry,0,2.51,.21,3.82,.39,3.46);
          slab(red,0,2.98,.21,3.15,.56,2.91);
          slab(red,0,3.46,.21,2.15,.41,2.08);
          ears(0,3.84,.11,1.03,berry);
          prop(white,0,3.46,-.83,.47,.37,.12);
          for(const k of sides){
            prop(white,k*.94,3.01,-1.19,.51,.42,.23);
            prop(white,k*1.51,2.96,.25,.22,.38,.47);
            slab(white,k*1.55,.91,.49,.46,1.08,.51);
            slab(berry,k*1.55,1.52,.49,.86,.27,.93);
            slab(coral,k*1.55,1.79,.49,.57,.28,.67);
            prop(leaf,k*.33,3.8,.16,.66,.24,.37,k*32);
          }
        }
        return {root};
      }

      const base=moon?violet:forge?coal:wood;
      const accent=moon?iris:forge?fire:berry;
      slab(base,0,.4,.67,3.43,.8,2.18);
      slab(moon?ice:forge?iron:cream,0,.89,.67,3.58,.18,2.31);
      for(let i=0;i<5;i++){
        const h=.97*(5-i)/5;
        slab(base,0,h/2,-.61-.29*i,1.75,h,.288);
        slab(i%2?accent:moon?ice:forge?amber:blush,0,h,-.61-.29*i,1.41,.042,.282);
      }
      function star(x,y,z,s){
        prop(amber,x,y,z,.21*s,.76*s,.18*s);
        prop(amber,x,y,z,.66*s,.22*s,.19*s);
        prop(white,x,y,z-.08*s,.31*s,.31*s,.15*s,45);
      }
      if(moon){
        // A stepped crescent, open to the right.
        const rows=[[-.86,1.52],[-1.24,1.24],[-1.42,.99],[-1.52,.83],
          [-1.52,.74],[-1.41,.72],[-1.18,.78],[-.84,.98],[-.43,1.21],[.15,1.04]];
        rows.forEach(([x,w],i)=>slab(i<2?gold:amber,x+w*.5,1.34+i*.34,1.29,w,.34,.59));
        for(const k of sides){
          slab(violet,k*1.34,.58,-.86,.81,1.16,1.53);
          slab(iris,k*1.34,1.2,-.86,.91,.22,1.62);
          prop(ice,k*1.34,1.63,-1.19,.45,.45,.45,45);
          prop(white,k*1.34,1.63,-1.19,.22,.88,.22);
        }
        slab(violet,1.32,1.99,.84,.48,2.04,.54);
        star(1.32,3.39,.84,1.36);
        star(.59,3.59,.95,.72);
        star(-1.45,2.76,.78,.74);
      } else if(forge){
        for(const k of sides){
          const x=k*1.29;
          slab(iron,x,.52,-.89,.79,1.04,1.43);
          slab(coal,x,1.09,-.89,.92,.23,1.59);
          slab(fire,x,.61,-1.61,.58,.54,.11);
          for(let i=-1;i<=1;i++) prop(ink,x+i*.19,.6,-1.68,.07,.63,.09);
          slab(coal,x,2.1,.97,.78,2.27,.81);
          slab(iron,x,3.24,.97,1,.29,1.01);
          prop(fire,x,3.67,.97,.56,.61,.54,k*11);
          prop(fire,x-k*.12,4,.97,.27,.44,.29,-k*17);
          prop(amber,x,3.66,.71,.31,.38,.26,-k*12);
          prop(iron,x,1.36,-.97,.36,.38,.41);
          prop(coal,x,1.69,-.97,.69,.31,.6);
        }
        prop(wood,0,3,1.35,.26,2.26,.3);
        prop(iron,0,4.06,1.31,1.69,.74,.66);
        prop(amber,0,4.06,.94,.4,.4,.13,45);
        for(const k of sides) prop(coal,k*.87,4.06,1.31,.32,.91,.8);
      } else {
        for(const k of sides){
          const x=k*1.33;
          slab(wood,x,.41,-.94,.84,.82,1.46);
          slab(rose,x,.84,-.94,.89,.14,1.55);
          prop(ink,x,1.17,-1.23,.18,.62,.19);
          lantern(x,1.59,-1.23);
          prop(berry,x,1.89,-1.23,.67,.14,.67);
          prop(gold,x,2.04,-1.23,.19,.19,.18,45);
          slab(wood,x,2.12,.93,.45,2.42,.52,-k*8);
          prop(wood,k*.81,3.04,.95,.31,1.4,.39,-k*49);
          prop(berry,x,3.41,.84,1.19,.68,1.69);
          prop(rose,k*1.21,3.86,.61,1.45,.69,1.86);
          prop(blush,k*1.06,4.24,.59,1.21,.43,1.52);
          prop(rose,k*1.62,3.54,-.16,.57,.43,.73);
          // Blossoms project from the canopy at the lantern hooks.
          for(const j of sides){
            prop(blush,k*1.6+j*.19,3.61,-.56,.22,.21,.16);
            prop(blush,k*1.6,3.61+j*.19,-.56,.2,.22,.17);
          }
          prop(amber,k*1.6,3.61,-.65,.18,.18,.14,45);
          lantern(k*1.43,3,-.36);
        }
        prop(rose,0,4.04,1.02,1.44,.87,1.42);
        prop(blush,0,4.55,.99,1.09,.39,1.09);
      }
      prop(base,0,1.81,.96,1.52,1.68,.2);
      prop(accent,0,1.79,.83,1.31,1.51,.14);
      prop(base,0,1.11,.34,1.63,.27,.98);
      prop(accent,0,1.31,.29,1.29,.14,.96);
      for(const k of sides){
        prop(gold,k*.74,1.37,.31,.18,.39,1);
        prop(moon?ice:forge?fire:blush,k*.74,1.65,-.09,.25,.25,.26,45);
      }
      return occupied?king():{root};
    }

    if(style<3) gate();
    if(style===0){
      // Beckoning cat over the tiled shopfront.
      roof(0,1.31,.32,3.27,2.58,red);
      slab(white,0,2.37,.3,2.15,1.36,1.58);
      ears(0,3.16,.12,1.15,white);
      for(const k of sides){
        prop(ink,k*.47,2.46,-.51,.14,.3,.09);
        prop(pink,k*.76,2.25,-.52,.25,.11,.09);
        prop(cream,k*.15,2.16,-.57,.298,.24,.2);
      }
      prop(ink,0,2.29,-.69,.16,.13,.09);
      prop(red,0,1.86,.26,2.21,.23,1.61);
      prop(gold,0,1.86,-.7,.45,.45,.32,45);
      prop(white,-1.32,2.39,.19,.54,1.4,.59);
      prop(red,-1.32,2.82,.19,.59,.15,.65);
      prop(cream,-1.32,3.11,-.02,.62,.43,.61);
      prop(honey,.75,2.93,.32,.69,.28,1.68);
    } else if(style===1){
      slab(wood,0,1.88,.54,2.66,1.27,1.8);
      slab(navy,0,1.94,-.4,2.33,.79,.14);
      for(let i=-3;i<=3;i++){
        const c=i%2?sea:white;
        slab(c,i*.5,2.57,.38,.498,.24,2.53);
        slab(c,i*.5,2.35,-.8,.494,.32,.22);
      }
      for(const k of sides){
        slab(honey,k*1.1,1.9,-.55,.16,1.31,.18);
        prop(wood,k*.6,2.9,.26,.09,.55,.09);
        lantern(k*.77,1.91,-.62);
      }
      fish(0,3.17,.26);
    } else if(style===2){
      for(let i=0;i<4;i++){
        const w=1.81-i*.2;
        slab(i%2?red:white,0,1.45+.41*i,.36,w,.41,w);
      }
      slab(navy,0,2.97,.36,1.73,.18,1.73);
      slab(amber,0,3.33,.36,1.02,.56,1.02);
      for(const k of sides) for(const j of sides)
        prop(navy,k*.5,3.31,.36+j*.5,.13,.62,.13);
      slab(red,0,3.69,.36,1.55,.18,1.55);
      ears(0,3.9,.25,.77,navy);
      for(const k of sides) slab(sea,k*1.29,1.53,.55,.68,.6,1.57);
    } else {
      const temple=style===5, ship=style===4;
      const base=temple?honey:ship?wood:dark, accent=temple?jade:ship?navy:red;
      slab(base,0,.42,.66,3.44,.84,2.16);
      slab(temple?amber:honey,0,.91,.66,3.56,.14,2.24);
      // Clear centre aisle from the seat to the road.
      for(let i=0;i<5;i++){
        const h=.97*(5-i)/5;
        slab(i%2?cream:white,0,h/2,-.59-.29*i,1.58,h,.288);
        slab(accent,0,h-.019,-.59-.29*i,.96,.063,.284);
      }
      for(const k of sides){
        slab(base,k*1.26,.39,-1.06,.9,.78,1.29);
        slab(accent,k*1.26,.81,-1.06,1,.15,1.41);
        slab(gold,k*1.26,.92,-1.06,.88,.08,1.25);
        if(ship){
          prop(ink,k*1.26,1.26,-1.33,.48,.48,1);
          prop(navy,k*1.26,1.26,-1.84,.55,.55,.19);
          prop(ink,k*1.26,1.26,-1.94,.34,.34,.04);
          prop(honey,k*1.26,1.07,-1.13,.66,.23,.65);
        } else if(temple){
          slab(jade,k*1.26,1.28,-1.04,.54,.64,.61);
          prop(gold,k*1.26,1.87,-1.04,.48,.48,.48,45);
        } else {
          prop(ink,k*1.26,1.17,-1.19,.13,.44,.13);
          lantern(k*1.26,1.54,-1.19);
          prop(ink,k*1.26,1.84,-1.19,.49,.13,.49);
        }
      }
      if(style===3){
        for(const k of sides){
          slab(red,k*1.31,2.32,.79,.29,2.7,.32);
          slab(ink,k*1.31,1.17,.79,.48,.42,.51);
          lantern(k*1.36,3.34,-.19);
        }
        roof(0,3.67,.63,3.55,2.3,red);
        roof(0,4.24,.71,2.41,1.55,red);
        prop(gold,0,4.8,.71,.34,.34,.34,45);
      } else if(ship){
        prop(wood,0,2.68,1.54,.19,3.4,.19);
        prop(honey,0,3.96,1.4,3.69,.15,.18);
        for(let i=-1;i<=1;i++) slab(navy,i*1.06,3.08,1.24+.16*Math.abs(i),1.058,1.72,.16);
        fish(0,3.48,1.03);
        prop(red,.41,4.34,1.54,.84,.39,.07);
      } else {
        for(let i=0;i<3;i++) slab(jade,0,1.4+.64*i,1.41,3.27-.57*i,.65,.59-.05*i);
        prop(gold,0,2.9,1.12,1.59,1.59,.32,45);
        for(const k of sides){
          slab(ink,k*1.36,2.04,.47,.47,2.12,.51);
          slab(gold,k*1.36,3.15,.47,.6,.21,.64);
          prop(amber,k*1.36,3.54,.47,.39,.39,.38,45);
        }
      }
      prop(gold,0,1.85,.94,1.56,1.76,.2);
      prop(accent,0,1.85,.8,1.34,1.57,.14);
      prop(ink,0,1.12,.35,1.6,.28,1.03);
      prop(red,0,1.32,.32,1.28,.12,.98);
      for(const k of sides){
        prop(gold,k*.71,1.42,.31,.19,.46,.99);
        prop(amber,k*.71,1.73,-.08,.24,.24,.25,45);
      }
      if(occupied) return king();
    }
    return {root};

    function king(){
      const seat=pivot(root,[0,1.38,.24]); seat.name='BossSeat';
      const gate=pivot(root,[0,0,-2]); gate.name='Gate';
      const actor=pivot(root), body=pivot(actor), head=pivot(body,[0,.73,-.04]);
      body.name='Body'; head.name='Head';
      const joints=[body,head], limbs=[];
      // Practice shield for the preview, outside the model's footprint.
      const target=pivot(root,[0,0,-10.12]);
      target.name='PracticeShield';
      joints.push(target);
      block(target,wood,0,.5,0,.19,1,.17);
      block(target,navy,0,.76,0,.98,.88,.27);
      for(const k of sides){
        block(target,sea,0,.76,k*.12,.86,.76,.14);
        block(target,gold,0,.76,k*.21,.38,.38,.1,45);
      }
      block(target,ink,0,.09,0,1.11,.18,.79);
      const fur=({3:honey,4:navy,9:violet,10:iron,15:white,16:honey,17:navy})[style]??white;
      const scarf=({9:ice,10:fire,11:rose,15:sea,16:berry,17:rose})[style]??red;
      block(body,fur,0,.24,0,.84,.55,.64);
      block(body,cream,0,.22,-.3,.53,.42,.11);
      block(body,scarf,0,.48,0,.93,.17,.77);
      block(body,gold,0,.42,-.43,.19,.19,.1,45);
      block(head,fur,0,.12,0,1.14,.73,.79);
      for(const k of sides){
        block(head,fur,k*.41,.56,0,.27,.33,.31,k*15);
        block(head,pink,k*.41,.57,-.16,.15,.19,.05,k*15);
        block(head,cream,k*.115,-.06,-.41,.23,.16,.12);
        if(k===1 && style===4) block(head,ink,.26,.16,-.42,.32,.29,.09,15);
        else {
          block(head,amber,k*.26,.15,-.4,.2,.17,.048,k*12);
          block(head,ink,k*.26,.15,-.43,.084,.16,.04);
          block(head,ink,k*.26,.26,-.421,.29,.066,.05,k*16);
        }
        const leg=pivot(body,[k*.24,.03,0]),arm=pivot(body,[k*.47,.37,0]);
        leg.name=k<0?'LegL':'LegR';
        arm.name=k<0?'ArmL':'ArmR';
        joints.push(leg,arm); limbs.push({leg,arm,k});
        block(leg,fur,0,-.16,0,.29,.32,.3);
        block(leg,cream,0,-.31,-.05,.32,.16,.414);
        block(arm,fur,0,-.18,0,.23,.42,.29);
        block(arm,cream,0,-.39,0,.26,.16,.31);
      }
      block(head,pink,0,.024,-.48,.14,.08,.07);
      block(head,gold,0,.54,0,.56,.14,.52);
      for(let i=-1;i<=1;i++) block(head,amber,i*.218,.68,0,.12,i?.16:.26,.46);
      block(head,red,0,.59,-.27,.12,.12,.05,45);
      const clamp=x=>Math.max(0,Math.min(1,x));
      function pose(time,elapsed){
        const rise=clamp(elapsed/.46), jump=clamp((elapsed-.46)/.46);
        const run=Math.max(0,elapsed-.92), distance=Math.min(8.5,run*2.55);
        const attack=run>8.5/2.55, phase=run*14;
        const swing=attack?0:Math.sin(phase), bounce=Math.abs(swing);
        const lunge=attack?Math.max(0,Math.sin((run-8.5/2.55)*6)):0;
        target.visible=elapsed>=0;
        target.rotation.x=-.21*Math.max(0,(lunge-.7)/.3);
        actor.position.set(0,1.38-.4*jump+.31*4*jump*(1-jump)
          -.98*clamp(distance/1.45)+bounce*.085,.24-.7*jump-distance-.36*lunge);
        body.position.y=.39*rise+.018*Math.sin(time*3);
        body.rotation.x=.14*(1-rise)-.22*jump-.34*lunge;
        head.rotation.y=.16*Math.sin(time*1.65)*(1-rise);
        head.rotation.x=-body.rotation.x*.73;
        for(const {leg,arm,k} of limbs){
          leg.rotation.x=1.48*(1-rise)+k*swing*.79;
          arm.rotation.x=.95*(1-rise)-k*swing*.86+1.67*lunge+.4*Math.sin(jump*Math.PI);
        }
        return attack?'Tấn công':run>0?'Tiến ra cầu':elapsed>=0?'Rời ngai':'Trên ngai';
      }
      pose(0,-1);
      return {root,actor,joints,pose};
    }
  }
  return {names,build};
})();
